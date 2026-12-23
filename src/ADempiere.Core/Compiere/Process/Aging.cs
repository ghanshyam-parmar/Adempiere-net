using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Invoice Aging Report.
/// Based on RV_Aging.
/// Port of <c>org.compiere.process.Aging</c> (221 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the concrete <c>Aging</c> process. It extends the ported
/// <see cref="AgingAbstract"/> exactly as Java extends the generated <c>AgingAbstract</c>: the abstract parent reads the
/// process parameters, this class keeps the <c>statementOffset</c> field, overrides <c>prepare()</c> and supplies
/// <c>doIt()</c>.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>getStatementDate()</c>/<c>setStatementDate(…)</c> etc. are the ported protected
/// <see cref="AgingAbstract"/> accessors; <c>isSOTrx()</c>, <c>isDateAcct()</c>, <c>isListInvoices()</c> are the port's
/// <c>IsSOTrx()</c>, <c>IsDateAcct()</c> and <c>IsListInvoices()</c>.</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>;
/// <c>TimeUtil.getDaysBetween(…)</c> → <see cref="TimeUtil.GetDaysBetween(DateTime?, DateTime?, int[])"/>.</item>
/// <item><c>DB.TO_DATE(getStatementDate())</c> → <see cref="DB.To_Date(DateTime)"/>. Java's one-argument
/// <c>TO_DATE</c> formats the date only; the nullable date is pattern-matched instead of dereferenced so the SQL text is
/// built the same way (the value is never null after <see cref="Prepare"/>, and Java's <c>TO_DATE(null)</c> also yields
/// <c>NULL</c>).</item>
/// <item><c>MRole.getDefault(ctx, false).addAccessSQL(sql, "oi", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO)</c> →
/// <see cref="MRole.GetDefault(IDictionary{string,object?}, bool)"/> +
/// <see cref="MRole.AddAccessSQL(string, string, bool, bool)"/> with the ported boolean constants.</item>
/// <item><c>DB.prepareStatement(sql, trxName)</c> → <see cref="DB.PrepareStatement(string, string?)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/> read through the JDBC-NULL coercing
/// <see cref="JdbcRead"/> accessors; Java's one-based column indexes are the same index minus one.</item>
/// <item><c>MAging.getAD_PInstance_ID()/getC_BPartner_ID()/…</c> → the generated properties of
/// <see cref="MAging"/>; <c>setC_Activity_ID(…)</c>, <c>setC_Campaign_ID(…)</c>, <c>setC_Project_ID(…)</c>,
/// <c>setSalesRep_ID(…)</c> and <c>setDateAcct(boolean)</c> → the generated settable properties (the port's Yes/No
/// flags are the <c>"Y"</c>/<c>"N"</c> strings Java writes through <c>setDateAcct(boolean)</c>);
/// <c>set_ValueOfColumn("C_BankAccount_ID", 0)</c> and <c>set_ValueOfColumn("C_CashFlow_ID", 0)</c> →
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (those generated columns are getter-only in the port);
/// <c>aging.add(…)</c> → <see cref="MAging.Add(DateTime?, int, decimal?, decimal?)"/>; <c>aging.saveEx()</c> →
/// <see cref="PO.SaveEx()"/>.</item>
/// <item><c>catch (SQLException e) → throw new DBException(e, finalSql)</c> →
/// <see cref="DBException"/> (no checked exceptions in C#, so the catch is <see cref="Exception"/>);
/// <c>DB.close(rs, pstmt)</c> is performed by the <c>using</c> declarations.</item>
/// <item><c>log.info/fine/finer/finest</c> → <see cref="CLogger.Info(string)"/>,
/// <see cref="CLogger.Fine(string)"/>, <see cref="CLogger.Finer(string)"/>, <see cref="CLogger.Finest(string)"/>.</item>
/// </list>
/// <para>Omitted Java members: none (the class has no other members). There is no Java <c>serialVersionUID</c>.</para>
/// </remarks>
public class Aging : AgingAbstract
{
    /// <summary>Number of days between today and statement date.</summary>
    private int statementOffset;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        base.Prepare();
        if (GetStatementDate() is null)
        {
            SetStatementDate(DateTime.Now);
        }
        else
        {
            statementOffset = TimeUtil.GetDaysBetween(DateTime.Now, GetStatementDate());
        }
    }	//	prepare

    /// <summary>
    /// DoIt.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("StatementDate=" + GetStatementDate() + ", IsSOTrx=" + IsSOTrx()
            + ", C_Currency_ID=" + GetCurrencyId() + ", AD_Org_ID=" + GetOrgId()
            + ", C_BP_Group_ID=" + GetBPGroupId() + ", C_BPartner_ID=" + GetBPartnerId()
            + ", IsListInvoices=" + IsListInvoices());
        //FR 1933937
        var dateacct = GetStatementDate() is { } statementDate ? DB.To_Date(statementDate) : "NULL";

        var sql = new StringBuilder();
        sql.Append("SELECT bp.C_BP_Group_ID, oi.C_BPartner_ID,oi.C_Invoice_ID,oi.C_InvoicePaySchedule_ID, "  // 1..4 
            + "oi.C_Currency_ID, oi.IsSOTrx, "								//	5..6
            + "oi.DateInvoiced, oi.NetDays,oi.DueDate,oi.DaysDue, ");		//	7..10
        if (GetCurrencyId() == 0)
        {
            if (!IsDateAcct())//FR 1933937
            {
                sql.Append(" oi.GrandTotal, oi.PaidAmt, oi.OpenAmt ");			//	11..13
            }
            else
            {
                sql.Append(" oi.GrandTotal, invoicePaidToDate(oi.C_Invoice_ID, oi.C_Currency_ID, 1," + dateacct + ") AS PaidAmt, invoiceOpenToDate(oi.C_Invoice_ID,oi.C_InvoicePaySchedule_ID," + dateacct + ") AS OpenAmt ");			//	11..13
            }
        }
        else
        {
            var s = ",oi.C_Currency_ID," + GetCurrencyId() + ",oi.DateAcct,oi.C_ConversionType_ID,oi.AD_Client_ID,oi.AD_Org_ID)";
            sql.Append("currencyConvert(oi.GrandTotal").Append(s);		//	11
            if (!IsDateAcct())
            {
                sql.Append(", currencyConvert(oi.PaidAmt").Append(s)  // 12
                .Append(", currencyConvert(oi.OpenAmt").Append(s);  // 13
            }
            else
            {
                sql.Append(", currencyConvert(invoicePaidToDate(oi.C_Invoice_ID, oi.C_Currency_ID, 1," + dateacct + ")").Append(s) // 12
                .Append(", currencyConvert(invoiceOpenToDate(oi.C_Invoice_ID,oi.C_InvoicePaySchedule_ID," + dateacct + ")").Append(s);  // 13
            }
        }
        sql.Append(",oi.C_Activity_ID,oi.C_Campaign_ID,oi.C_Project_ID,oi.AD_Org_ID, i.SalesRep_ID ");	//	14..17
        if (!IsDateAcct())//FR 1933937
        {
            sql.Append(" FROM RV_OpenItem oi");
        }
        else
        {
            sql.Append(" FROM RV_OpenItemToDate oi");
        }

        sql.Append(" INNER JOIN C_BPartner bp ON (oi.C_BPartner_ID=bp.C_BPartner_ID) "
                + "INNER JOIN C_Invoice i ON(i.C_Invoice_ID = oi.C_Invoice_ID) "
            + "WHERE oi.ISSoTrx=").Append(IsSOTrx() ? "'Y'" : "'N'");
        if (GetBPartnerId() > 0)
        {
            sql.Append(" AND oi.C_BPartner_ID=").Append(GetBPartnerId());
        }
        else if (GetBPGroupId() > 0)
        {
            sql.Append(" AND bp.C_BP_Group_ID=").Append(GetBPGroupId());
        }
        if (GetOrgId() > 0) // BF 2655587
        {
            sql.Append(" AND oi.AD_Org_ID=").Append(GetOrgId());
        }

        if (IsDateAcct())//FR 1933937
        {
            sql.Append(" AND invoiceOpenToDate(oi.C_Invoice_ID,oi.C_InvoicePaySchedule_ID," + dateacct + ") <> 0 ");
        }
        //	Sales Representative
        if (GetSalesRepId() > 0)
        {
            sql.Append(" AND i.SalesRep_ID=").Append(GetSalesRepId());
        }

        sql.Append(" ORDER BY oi.C_BPartner_ID, oi.C_Currency_ID, oi.C_Invoice_ID");

        log.Finest(sql.ToString());
        var finalSql = MRole.GetDefault(GetCtx(), false).AddAccessSQL(
            sql.ToString(), "oi", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        log.Finer(finalSql);

        //
        MAging? aging = null;
        var counter = 0;
        var rows = 0;
        var adPInstanceId = GetAD_PInstance_ID();
        //
        try
        {
            using var preparedStatement = DB.PrepareStatement(finalSql, Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var bussinessPartnerGroupId = JdbcRead.GetInt(resultSet, 0);
                var businessPartnerId = JdbcRead.GetInt(resultSet, 1);
                var invoiceId = IsListInvoices() ? JdbcRead.GetInt(resultSet, 2) : 0;
                var invoicePayScheduleId = IsListInvoices() ? JdbcRead.GetInt(resultSet, 3) : 0;
                var currencyId = JdbcRead.GetInt(resultSet, 4);
                var isSalesTransaction = "Y".Equals(JdbcRead.GetString(resultSet, 5));
                //
                var dueDate = JdbcRead.GetTimestamp(resultSet, 8);
                //	Days Due
                var daysDue = JdbcRead.GetInt(resultSet, 9)		//	based on today
                    + statementOffset;
                //
                var grandTotal = JdbcRead.GetDecimal(resultSet, 10);
                var openAmt = JdbcRead.GetDecimal(resultSet, 12);
                //
                var activityId = IsListInvoices() ? JdbcRead.GetInt(resultSet, 13) : 0;
                var campaignId = IsListInvoices() ? JdbcRead.GetInt(resultSet, 14) : 0;
                var projectId = IsListInvoices() ? JdbcRead.GetInt(resultSet, 15) : 0;
                var organizationId = JdbcRead.GetInt(resultSet, 16);
                var salesRepresentativeId = JdbcRead.GetInt(resultSet, 17);

                rows++;
                //	New Aging Row
                if (aging is null		//	Key
                    || adPInstanceId != aging.AD_PInstance_ID
                    || businessPartnerId != aging.C_BPartner_ID
                    || currencyId != aging.C_Currency_ID
                    || invoiceId != aging.C_Invoice_ID
                    || invoicePayScheduleId != aging.C_InvoicePaySchedule_ID)
                {
                    if (aging is not null)
                    {
                        aging.SaveEx();
                        log.Fine("#" + ++counter + " - " + aging);
                    }
                    aging = new MAging(GetCtx(), adPInstanceId, GetStatementDate(),
                        businessPartnerId, currencyId,
                        invoiceId, invoicePayScheduleId,
                        bussinessPartnerGroupId, organizationId, dueDate, isSalesTransaction, Get_TrxName());
                    aging.C_Activity_ID = activityId;
                    aging.C_Campaign_ID = campaignId;
                    aging.C_Project_ID = projectId;
                    aging.Set_ValueOfColumn("C_BankAccount_ID", 0);
                    aging.Set_ValueOfColumn("C_CashFlow_ID", 0);
                    aging.SalesRep_ID = salesRepresentativeId;
                    aging.DateAcct = IsDateAcct() ? "Y" : "N";
                }
                //	Fill Buckets
                aging.Add(dueDate, daysDue, grandTotal, openAmt);
            }
            if (aging is not null)
            {
                aging.SaveEx();
                counter++;
                log.Fine("#" + counter + " - " + aging);
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, finalSql);
        }
        //	
        log.Info("#" + counter + " - rows=" + rows);
        return "";
    }	//	doIt
}	//	Aging
