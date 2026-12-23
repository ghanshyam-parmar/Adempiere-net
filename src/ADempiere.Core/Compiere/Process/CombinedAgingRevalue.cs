using System.Text;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Invoice Aging Report (combined open items with revaluation).
/// Based on RV_Aging / RV_CombinedOpenItem.
/// Port of <c>org.compiere.process.CombinedAgingRevalue</c> (273 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>java.math.BigDecimal</c> (parameter values were read with the Java cast <c>((BigDecimal)…).intValue()</c>) →
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; <c>(Timestamp)…</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsTimestamp()"/>; <c>(String)…</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsString()"/> (the port field keeps Java's <c>"B"</c> default and string
/// comparisons on it are the port's null-tolerant equivalent of <c>String.equals</c>);
/// <c>"Y".equals(…)</c> → <see cref="string.Equals(string?)"/>.</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/> (the port-wide substitution);
/// <c>TimeUtil.getDaysBetween(…)</c> → <see cref="TimeUtil.GetDaysBetween(DateTime?, DateTime?, int[])"/>.</item>
/// <item><c>MAcctSchema.get(ctx, id)</c> → <see cref="MAcctSchema.Get(IDictionary{string,object?}, int)"/>;
/// <c>as.getC_Currency_ID()</c> → the generated <c>C_Currency_ID</c> property. Java's local variable is named
/// <c>as</c>, which is a C# keyword, so it is named <c>acctSchema</c> here; nothing else about it changes.</item>
/// <item><c>MRole.getDefault(ctx, false).addAccessSQL(sql, "oi", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO)</c> →
/// <see cref="MRole.GetDefault(IDictionary{string,object?}, bool)"/> +
/// <see cref="MRole.AddAccessSQL(string, string, bool, bool)"/> with the ported boolean
/// <see cref="MRole.SQL_FULLYQUALIFIED"/>/<see cref="MRole.SQL_RO"/> constants.</item>
/// <item><c>PreparedStatement</c> + ten <c>pstmt.setDate(1..10, date)</c> calls → the port's JDBC-parameter
/// substitution: <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> binds the same ten
/// positional values at prepare time. Java's <c>new java.sql.Date(p_StatementDate.getTime())</c> is a date-only value, so
/// it is the port's <see cref="DateOnly"/> (the parameter binder maps it to <see cref="System.Data.DbType.Date"/>, which
/// is what JDBC <c>setDate</c> sends). <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/> read through the
/// JDBC-NULL coercing <see cref="JdbcRead"/> accessors; Java's one-based column indexes are the same index minus one.</item>
/// <item><c>aging.getC_Activity_ID()/setC_Activity_ID(…)</c> etc. → the generated properties of
/// <see cref="MCombinedAging"/>; <c>setIsIncludePayments(boolean)</c> → the <c>"Y"</c>/<c>"N"</c> flag assignment the
/// generated setter performs; <c>aging.add(…)</c> → <see cref="MCombinedAging.Add(DateTime?, int, decimal?, decimal?)"/>;
/// <c>aging.save()</c> → <see cref="PO.Save()"/>.</item>
/// <item><c>log.info/fine/finer</c> → <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>/
/// <see cref="CLogger.Finer(string)"/>; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/> with <see cref="LogLevel.Severe"/>.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the second, defensive
/// <c>try { pstmt.close(); }</c> block at the end of <c>doIt</c> (Java lines 257-266) has no counterpart because the C#
/// <c>using</c> declarations dispose the statement and the result set exactly once. The <c>String + null</c> vs C#
/// concatenation difference (Java renders <c>"null"</c>, C# the empty string) can only affect the diagnostic log lines,
/// as does <c>Timestamp.toString()</c> vs <see cref="DateTime"/> formatting and <c>Boolean.toString()</c> vs
/// <see cref="bool"/> formatting.</para>
/// </remarks>
public class CombinedAgingRevalue : SvrProcess
{
    /// <summary>Accounting schema.</summary>
    private int p_C_AcctSchema_ID;

    /// <summary>Currency conversion type.</summary>
    private int p_C_ConversionType_ID;

    /// <summary>The date to calculate the days due from.</summary>
    private DateTime? p_StatementDate;

    /// <summary>Y for AP, N for AR, B for both.</summary>
    private string? p_IsSOTrx = "B";

    /// <summary>Currency.</summary>
    private int p_C_Currency_ID;

    /// <summary>Currency of the accounting schema.</summary>
    private int as_C_Currency_ID;

    /// <summary>Organization.</summary>
    private int p_AD_Org_ID;

    /// <summary>Business partner group.</summary>
    private int p_C_BP_Group_ID;

    /// <summary>Business partner.</summary>
    private int p_C_BPartner_ID;

    /// <summary>List sources (invoices/payments) in the buckets.</summary>
    private bool p_ListSources;

    /// <summary>Number of days between today and statement date.</summary>
    private int m_statementOffset;

    /// <summary>Include payments.</summary>
    private bool p_IncludePayments = true;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do.
            }
            else if ("C_AcctSchema_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_AcctSchema_ID = para[i].GetParameterAsInt();
            }
            else if ("C_ConversionType_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_ConversionType_ID = para[i].GetParameterAsInt();
            }
            else if ("StatementDate".Equals(name, StringComparison.Ordinal))
            {
                p_StatementDate = para[i].GetParameterAsTimestamp();
            }
            else if ("IsSOTrx".Equals(name, StringComparison.Ordinal) && para[i].GetParameter() is not null)
            {
                p_IsSOTrx = para[i].GetParameterAsString();
            }
            else if ("C_Currency_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_Currency_ID = para[i].GetParameterAsInt();
            }
            else if ("AD_Org_ID".Equals(name, StringComparison.Ordinal))
            {
                p_AD_Org_ID = para[i].GetParameterAsInt();
            }
            else if ("C_BP_Group_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_BP_Group_ID = para[i].GetParameterAsInt();
            }
            else if ("C_BPartner_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if ("ListSources".Equals(name, StringComparison.Ordinal))
            {
                p_ListSources = "Y".Equals(para[i].GetParameter());
            }
            else if ("IsIncludePayments".Equals(name, StringComparison.Ordinal))
            {
                p_IncludePayments = "Y".Equals(para[i].GetParameter());
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        //	get currency_id for account schema
        var acctSchema = MAcctSchema.Get(GetCtx(), p_C_AcctSchema_ID);
        as_C_Currency_ID = acctSchema.C_Currency_ID;

        if (p_StatementDate == null)
        {
            p_StatementDate = DateTime.Now;
        }
        else
        {
            m_statementOffset = TimeUtil.GetDaysBetween(
                DateTime.Now, p_StatementDate);
        }
    }	//	prepare

    /// <summary>
    /// DoIt.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("StatementDate=" + p_StatementDate + ", IsSOTrx=" + p_IsSOTrx
                 + ", C_Currency_ID=" + as_C_Currency_ID + ", AD_Org_ID=" + p_AD_Org_ID
                 + ", C_BP_Group_ID=" + p_C_BP_Group_ID + ", C_BPartner_ID=" + p_C_BPartner_ID
                 + ", ListSources=" + p_ListSources);
        //
        var sql = new StringBuilder();
        sql.Append("SELECT bp.C_BP_Group_ID, oi.C_BPartner_ID,oi.C_Invoice_ID,oi.C_InvoicePaySchedule_ID, "
                   + "oi.C_Currency_ID, oi.IsSOTrx, "								//	5..6
                   + "oi.DateInvoiced, oi.NetDays,oi.DueDate,oi.DaysDue, ");		//	7..10
        string? s = ",oi.C_Currency_ID," + as_C_Currency_ID + ",?,"
                    + (p_C_ConversionType_ID == 0 ? "oi.C_ConversionType_ID" : p_C_ConversionType_ID.ToString())
                    + ",oi.AD_Client_ID,oi.AD_Org_ID)";
        sql.Append("currencyConvert(oi.GrandTotal").Append(s)		//	11..
            .Append(", currencyConvert((oi.GrandTotal - (CASE WHEN oi.C_Invoice_ID IS NOT NULL"
                    + " THEN invoiceOpenToDate(oi.C_Invoice_ID, 0, ?)"
                    + " ELSE paymentAvailableToDate(oi.C_Payment_ID, ?)*CASE WHEN oi.ISSoTrx='Y' THEN -1 ELSE 1 END"
                    + " END ))").Append(s)
            .Append(", currencyConvert((CASE WHEN oi.C_Invoice_ID IS NOT NULL"
                    + " THEN invoiceOpenToDate(oi.C_Invoice_ID, 0, ?)"
                    + " ELSE paymentAvailableToDate(oi.C_Payment_ID, ?)*CASE WHEN oi.ISSoTrx='Y' THEN -1 ELSE 1 END"
                    + " END )").Append(s);
        sql.Append(",oi.C_Activity_ID,oi.C_Campaign_ID,oi.C_Project_ID, "	//	14
                   + "oi.C_Payment_ID, oi.AD_Org_ID  "
                   + "FROM RV_CombinedOpenItem oi"
                   + " INNER JOIN C_BPartner bp ON (oi.C_BPartner_ID=bp.C_BPartner_ID) ");
        s = p_IsSOTrx == "B" ? "Y','N" : p_IsSOTrx;
        sql.Append("WHERE oi.ISSoTrx IN ('" + s + "') ");
        if (!p_IncludePayments)
        {
            sql.Append(" AND oi.C_Invoice_ID IS NOT NULL ");
        }

        if (p_C_Currency_ID != 0)
        {
            sql.Append(" AND oi.C_Currency_ID = " + p_C_Currency_ID);
        }

        if (p_C_BPartner_ID > 0)
        {
            sql.Append(" AND oi.C_BPartner_ID=").Append(p_C_BPartner_ID);
        }
        else if (p_C_BP_Group_ID > 0)
        {
            sql.Append(" AND bp.C_BP_Group_ID=").Append(p_C_BP_Group_ID);
        }

        if (p_AD_Org_ID > 0) // BF 2655587
        {
            sql.Append(" AND oi.AD_Org_ID=").Append(p_AD_Org_ID);
        }

        sql.Append(" AND oi.DateInvoiced <= ?");
        sql.Append(" AND (CASE WHEN oi.C_Invoice_ID IS NOT NULL"
                   + " THEN invoiceOpenToDate(oi.C_Invoice_ID, 0, ?)"
                   + " ELSE paymentAvailableToDate(oi.C_Payment_ID, ?)"
                   + " END ) <> 0");
        sql.Append(" ORDER BY oi.C_BPartner_ID, oi.C_Currency_ID, oi.C_Invoice_ID, oi.C_Payment_ID ");

        log.Fine("SQL: " + sql.ToString());

        var finalSql = MRole.GetDefault(GetCtx(), false).AddAccessSQL(
            sql.ToString(), "oi", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        log.Finer(finalSql);

        //
        MCombinedAging? aging = null;
        var counter = 0;
        var rows = 0;
        var AD_PInstance_ID = GetAD_PInstance_ID();
        //
        try
        {
            var date = DateOnly.FromDateTime(p_StatementDate!.Value);
            //	Java binds the same java.sql.Date to the statement-date and open-amount '?' placeholders (ten in total).
            object?[] parameters = [date, date, date, date, date, date, date, date, date, date];
            using var preparedStatement = DB.PrepareStatement(finalSql, parameters, Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var C_BP_Group_ID = JdbcRead.GetInt(resultSet, 0);
                var C_BPartner_ID = JdbcRead.GetInt(resultSet, 1);
                var C_Invoice_ID = p_ListSources ? JdbcRead.GetInt(resultSet, 2) : 0;
                var C_InvoicePaySchedule_ID = p_ListSources ? JdbcRead.GetInt(resultSet, 3) : 0;
                var C_Currency_ID = JdbcRead.GetInt(resultSet, 4);
                var IsSOTrx = "Y".Equals(JdbcRead.GetString(resultSet, 5));
                //
                var DueDate = JdbcRead.GetTimestamp(resultSet, 8);
                //	Days Due
                var DaysDue = JdbcRead.GetInt(resultSet, 9)		//	based on today
                              + m_statementOffset;
                //
                var GrandTotal = JdbcRead.GetDecimal(resultSet, 10) ?? 0m;
                var OpenAmt = JdbcRead.GetDecimal(resultSet, 12) ?? 0m;
                //
                var C_Activity_ID = p_ListSources ? JdbcRead.GetInt(resultSet, 13) : 0;
                var C_Campaign_ID = p_ListSources ? JdbcRead.GetInt(resultSet, 14) : 0;
                var C_Project_ID = p_ListSources ? JdbcRead.GetInt(resultSet, 15) : 0;

                var C_Payment_ID = p_ListSources ? JdbcRead.GetInt(resultSet, 16) : 0;
                var AD_Org_ID = JdbcRead.GetInt(resultSet, 17);

                rows++;
                //	New Aging Row
                if (aging is null		//	Key
                    || AD_PInstance_ID != aging.AD_PInstance_ID
                    || C_BPartner_ID != aging.C_BPartner_ID
                    || C_Currency_ID != aging.C_Currency_ID
                    || C_Invoice_ID != aging.C_Invoice_ID
                    || C_InvoicePaySchedule_ID != aging.C_InvoicePaySchedule_ID
                    || C_Payment_ID != aging.C_Payment_ID)
                {
                    if (aging is not null)
                    {
                        log.Fine("Attempting to save" + aging);
                        if (aging.Save())
                        {
                            log.Fine("#" + ++counter + " - " + aging);
                        }
                        else
                        {
                            log.Log(LogLevel.Severe, "Not saved " + aging);
                            break;
                        }
                    }

                    aging = new MCombinedAging(GetCtx(), AD_PInstance_ID, p_StatementDate,
                        C_BPartner_ID, C_Currency_ID,
                        C_Invoice_ID, C_Payment_ID, C_InvoicePaySchedule_ID,
                        C_BP_Group_ID, AD_Org_ID, DueDate, IsSOTrx, Get_TrxName());
                    aging.C_Activity_ID = C_Activity_ID;
                    aging.C_Campaign_ID = C_Campaign_ID;
                    aging.C_Project_ID = C_Project_ID;
                    aging.IsIncludePayments = p_IncludePayments ? "Y" : "N";
                }

                //	Fill Buckets
                var multiplier = 1;
                if (p_IsSOTrx == "B" && !IsSOTrx)		// if showing both at once reverse AP sign
                {
                    multiplier = -1;
                }

                aging.Add(DueDate, DaysDue, GrandTotal * multiplier,
                    OpenAmt * multiplier);
            }

            if (aging is not null)
            {
                if (aging.Save())
                {
                    log.Fine("#" + ++counter + " - " + aging);
                }
                else
                {
                    log.Log(LogLevel.Severe, "Not saved " + aging);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, finalSql, e);
        }

        //	Java's second try/catch only closed the statement a second time; the using declarations above do that once.
        //	
        log.Info("#" + counter + " - rows=" + rows);
        return "";
    }	//	doIt
}	//	Aging
