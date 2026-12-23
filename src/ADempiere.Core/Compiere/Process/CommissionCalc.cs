using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Commission Calculation.
/// Port of <c>org.compiere.process.CommissionCalc</c> (392 Java lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>PreparedStatement</c> → <see cref="SqlStatement"/> from
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/> with the JDBC-null behaviour supplied by
/// <see cref="JdbcRead"/>; <c>java.util.GregorianCalendar</c> date arithmetic → the equivalent
/// <see cref="DateTime"/> field operations.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>GregorianCalendar</c> is only used for plain calendar arithmetic (zero the time, then move to the
/// period start/end). The port performs exactly the same field operations on <see cref="DateTime"/>: zero time,
/// first day of the year/quarter/month, and Sunday for the weekly period. Java sets <c>DAY_OF_WEEK = SUNDAY</c>
/// against the login locale's first-day-of-week; the port uses <c>DateTime.DayOfWeek</c> (Sunday = 0), which is the
/// same result for the week definition the Java code assumes.</item>
/// <item><c>Language.getLoginLanguage().getLocale()</c> only feeds that calendar, so it has no separate port
/// counterpart.</item>
/// <item><c>MCurrency.getISO_Code(ctx, id)</c> → <see cref="MCurrency.GetISO_Code"/>.</item>
/// <item><c>MCommission.getLines()</c>/<c>setDateLastRun()</c>/<c>getDocBasisType()</c>/
/// <c>isListDetails()</c>/<c>getFrequencyType()</c> come from the ported <see cref="MCommission"/> (the boolean
/// <c>isListDetails()</c> accessor is the generated <c>ListDetails</c> flag, compared with <c>"Y"</c>).</item>
/// <item>The generated <c>X_C_CommissionLine</c> accessors replace the Java generated getters:
/// <c>isCommissionOrders()</c> → <c>CommissionOrders == "Y"</c>, <c>getOrg_ID()</c> → <c>Org_ID</c>,
/// <c>getLine()</c> → <c>Line</c>, etc.</item>
/// <item><c>MCommissionRun</c> is the ported Stage3 model (<c>Compiere.Model</c>); <c>setStartDate</c>/
/// <c>setDescription</c> are the generated setters.</item>
/// <item><c>AdempiereUserError</c>/<c>AdempiereSystemError</c> are not ported as separate types; the project
/// convention uses <see cref="AdempiereException"/> with the same message (the Java
/// <c>AdempiereSystemError("System Error: " + e.getLocalizedMessage(), e)</c> keeps its cause).
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>.</item>
/// <item><c>rs.getBigDecimal</c>/<c>getTimestamp</c>/<c>getInt</c>/<c>getString</c> → the <see cref="JdbcRead"/>
/// helpers, which reproduce JDBC's NULL semantics (0 / null).</item>
/// </list>
/// </remarks>
public class CommissionCalc : SvrProcess
{
    /// <summary>Start Date.</summary>
    private DateTime? p_StartDate;

    /// <summary>End Date.</summary>
    private DateTime? m_EndDate;

    /// <summary>Commission.</summary>
    private MCommission? m_com;

    /// <summary>Prepare - e.g., get Parameters.</summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("StartDate".Equals(name))
            {
                p_StartDate = para[i].GetParameterAsTimestamp();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>Perform process.</summary>
    /// <returns>Message (text with variables).</returns>
    protected override string? DoIt()
    {
        log.Info("C_Commission_ID=" + GetRecord_ID() + ", StartDate=" + p_StartDate);
        p_StartDate ??= DateTime.Now;
        m_com = new MCommission(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (m_com!.GetID() == 0)
        {
            throw new AdempiereException("No Commission");
        }

        //	Create Commission
        var comRun = new MCommissionRun(m_com!);
        SetStartEndDate();
        //	Java dereferences p_StartDate directly (it is non-null after the default above).
        var startDate = p_StartDate ?? DateTime.Now;
        //	Java dereferences m_EndDate directly; the fallback only keeps the port's nullable field analyzable.
        var endDate = m_EndDate ?? startDate;
        comRun.StartDate = startDate;
        //	01-Jan-2000 - 31-Jan-2001 - USD
        var format = DisplayType.GetDateFormat(DisplayType.Date);
        var description = format.Format(startDate)
                          + " - " + format.Format(endDate)
                          + " - " + MCurrency.GetISO_Code(GetCtx(), m_com!.C_Currency_ID);
        comRun.Description = description;
        if (!comRun.Save())
        {
            throw new AdempiereException("Could not save Commission Run");
        }

        var lines = m_com!.GetLines();
        for (var i = 0; i < lines.Length; i++)
        {
            //	Amt for Line - Updated By Trigger
            var comAmt = new MCommissionAmt(comRun, lines[i].C_CommissionLine_ID);
            if (!comAmt.Save())
            {
                throw new AdempiereException("Could not save Commission Amt");
            }

            //
            var sql = new StringBuilder();
            if (MCommission.DOCBASISTYPE_Receipt.Equals(m_com!.DocBasisType))
            {
                if (IsListDetails(m_com!))
                {
                    sql.Append("SELECT h.C_Currency_ID, (l.LineNetAmt*al.Amount/h.GrandTotal) AS Amt,"
                               + " (l.QtyInvoiced*al.Amount/h.GrandTotal) AS Qty,"
                               + " NULL, l.C_InvoiceLine_ID, p.DocumentNo||'_'||h.DocumentNo,"
                               + " COALESCE(prd.Value,l.Description), h.DateInvoiced "
                               + "FROM C_Payment p"
                               + " INNER JOIN C_AllocationLine al ON (p.C_Payment_ID=al.C_Payment_ID)"
                               + " INNER JOIN C_Invoice h ON (al.C_Invoice_ID = h.C_Invoice_ID)"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                               + " LEFT OUTER JOIN M_Product prd ON (l.M_Product_ID = prd.M_Product_ID) "
                               + "WHERE p.DocStatus IN ('CL','CO','RE')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND p.AD_Client_ID = ?"
                               + " AND p.DateTrx BETWEEN ? AND ?");
                }
                else
                {
                    sql.Append("SELECT h.C_Currency_ID, SUM(l.LineNetAmt*al.Amount/h.GrandTotal) AS Amt,"
                               + " SUM(l.QtyInvoiced*al.Amount/h.GrandTotal) AS Qty,"
                               + " NULL, NULL, NULL, NULL, MAX(h.DateInvoiced) "
                               + "FROM C_Payment p"
                               + " INNER JOIN C_AllocationLine al ON (p.C_Payment_ID=al.C_Payment_ID)"
                               + " INNER JOIN C_Invoice h ON (al.C_Invoice_ID = h.C_Invoice_ID)"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                               + "WHERE p.DocStatus IN ('CL','CO','RE')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND p.AD_Client_ID = ?"
                               + " AND p.DateTrx BETWEEN ? AND ?");
                }
            }
            else if (MCommission.DOCBASISTYPE_Order.Equals(m_com!.DocBasisType))
            {
                if (IsListDetails(m_com!))
                {
                    sql.Append("SELECT h.C_Currency_ID, l.LineNetAmt, l.QtyOrdered, "
                               + "l.C_OrderLine_ID, NULL, h.DocumentNo,"
                               + " COALESCE(prd.Value,l.Description),h.DateOrdered "
                               + "FROM C_Order h"
                               + " INNER JOIN C_OrderLine l ON (h.C_Order_ID = l.C_Order_ID)"
                               + " LEFT OUTER JOIN M_Product prd ON (l.M_Product_ID = prd.M_Product_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateOrdered BETWEEN ? AND ?");
                }
                else
                {
                    sql.Append("SELECT h.C_Currency_ID, SUM(l.LineNetAmt) AS Amt,"
                               + " SUM(l.QtyOrdered) AS Qty, "
                               + "NULL, NULL, NULL, NULL, MAX(h.DateOrdered) "
                               + "FROM C_Order h"
                               + " INNER JOIN C_OrderLine l ON (h.C_Order_ID = l.C_Order_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateOrdered BETWEEN ? AND ?");
                }
            }
            else	//	Invoice Basis
            {
                if (IsListDetails(m_com!))
                {
                    sql.Append("SELECT h.C_Currency_ID, l.LineNetAmt, l.QtyInvoiced, "
                               + "NULL, l.C_InvoiceLine_ID, h.DocumentNo,"
                               + " COALESCE(prd.Value,l.Description),h.DateInvoiced "
                               + "FROM C_Invoice h"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID)"
                               + " LEFT OUTER JOIN M_Product prd ON (l.M_Product_ID = prd.M_Product_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO','RE')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateInvoiced BETWEEN ? AND ?");
                }
                else
                {
                    sql.Append("SELECT h.C_Currency_ID, SUM(l.LineNetAmt) AS Amt,"
                               + " SUM(l.QtyInvoiced) AS Qty, "
                               + "NULL, NULL, NULL, NULL, MAX(h.DateInvoiced) "
                               + "FROM C_Invoice h"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO','RE')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateInvoiced BETWEEN ? AND ?");
                }
            }

            //	CommissionOrders/Invoices
            if (lines[i].CommissionOrders == "Y")
            {
                var users = MUser.GetOfBPartner(GetCtx(), m_com!.C_BPartner_ID, Get_TrxName());
                if (users is null || users.Length == 0)
                {
                    throw new AdempiereException("Commission Business Partner has no Users/Contact");
                }

                if (users.Length == 1)
                {
                    var salesRep_ID = users[0].AD_User_ID;
                    sql.Append(" AND h.SalesRep_ID=").Append(salesRep_ID);
                }
                else
                {
                    log.Warning("Not 1 User/Contact for C_BPartner_ID="
                                + m_com!.C_BPartner_ID + " but " + users.Length);
                    sql.Append(" AND h.SalesRep_ID IN (SELECT AD_User_ID FROM AD_User WHERE C_BPartner_ID=")
                        .Append(m_com!.C_BPartner_ID).Append(")");
                }
            }

            //	Organization
            if (lines[i].Org_ID != 0)
            {
                sql.Append(" AND h.AD_Org_ID=").Append(lines[i].Org_ID);
            }

            //	BPartner
            if (lines[i].C_BPartner_ID != 0)
            {
                sql.Append(" AND h.C_BPartner_ID=").Append(lines[i].C_BPartner_ID);
            }

            //	BPartner Group
            if (lines[i].C_BP_Group_ID != 0)
            {
                sql.Append(" AND h.C_BPartner_ID IN "
                           + "(SELECT C_BPartner_ID FROM C_BPartner WHERE C_BP_Group_ID=")
                    .Append(lines[i].C_BP_Group_ID).Append(")");
            }

            //	Sales Region
            if (lines[i].C_SalesRegion_ID != 0)
            {
                sql.Append(" AND h.C_BPartner_Location_ID IN "
                           + "(SELECT C_BPartner_Location_ID FROM C_BPartner_Location WHERE C_SalesRegion_ID=")
                    .Append(lines[i].C_SalesRegion_ID).Append(")");
            }

            //	Product
            if (lines[i].M_Product_ID != 0)
            {
                sql.Append(" AND l.M_Product_ID=").Append(lines[i].M_Product_ID);
            }

            //	Product Category
            if (lines[i].M_Product_Category_ID != 0)
            {
                sql.Append(" AND l.M_Product_ID IN "
                           + "(SELECT M_Product_ID FROM M_Product WHERE M_Product_Category_ID=")
                    .Append(lines[i].M_Product_Category_ID).Append(")");
            }

            //	Payment Rule
            if (lines[i].PaymentRule is not null)
            {
                sql.Append(" AND h.PaymentRule='").Append(lines[i].PaymentRule).Append("'");
            }

            //	Grouping
            if (!IsListDetails(m_com!))
            {
                sql.Append(" GROUP BY h.C_Currency_ID");
            }

            //
            log.Fine("Line=" + lines[i].Line + " - " + sql);
            //
            CreateDetail(sql.ToString(), comAmt);
            comAmt.UpdateCommissionAmount();
            comAmt.SaveEx();
        }	//	for all commission lines

        //	comRun.updateFromAmt();
        //	comRun.saveEx();

        //	Save Last Run
        m_com!.SetDateLastRun(p_StartDate);
        m_com!.SaveEx();

        return "@C_CommissionRun_ID@ = " + comRun.DocumentNo
               + " - " + comRun.Description;
    }   //	doIt

    /// <summary>Java's generated boolean accessor <c>isListDetails()</c> over the flag column.</summary>
    /// <param name="commission">Commission.</param>
    /// <returns>Whether details are listed.</returns>
    private static bool IsListDetails(MCommission commission) => commission.ListDetails == "Y";

    /// <summary>Set Start and End Date.</summary>
    private void SetStartEndDate()
    {
        var commission = m_com!;
        var start = p_StartDate ?? DateTime.Now;
        //	cal.setTimeInMillis(p_StartDate.getTime()); set HOUR_OF_DAY/MINUTE/SECOND/MILLISECOND to 0
        start = new DateTime(start.Year, start.Month, start.Day);

        //	Yearly
        if (MCommission.FREQUENCYTYPE_Yearly.Equals(commission.FrequencyType))
        {
            start = new DateTime(start.Year, 1, 1);	//	cal.set(DAY_OF_YEAR, 1)
            p_StartDate = start;
            //
            m_EndDate = start.AddYears(1).AddDays(-1);	//	cal.add(YEAR, 1); cal.add(DAY_OF_YEAR, -1)
        }
        //	Quarterly
        else if (MCommission.FREQUENCYTYPE_Quarterly.Equals(commission.FrequencyType))
        {
            var month = start.Month;	//	cal.get(MONTH)
            int quarterMonth;
            if (month < 4)
            {
                quarterMonth = 1;	//	JANUARY
            }
            else if (month < 7)
            {
                quarterMonth = 4;	//	APRIL
            }
            else if (month < 10)
            {
                quarterMonth = 7;	//	JULY
            }
            else
            {
                quarterMonth = 10;	//	OCTOBER
            }

            start = new DateTime(start.Year, quarterMonth, 1);	//	cal.set(DAY_OF_MONTH, 1); cal.set(MONTH, ...)
            p_StartDate = start;
            //
            m_EndDate = start.AddMonths(3).AddDays(-1);	//	cal.add(MONTH, 3); cal.add(DAY_OF_YEAR, -1)
        }
        //	Weekly
        else if (MCommission.FREQUENCYTYPE_Weekly.Equals(commission.FrequencyType))
        {
            start = start.AddDays(-(int)start.DayOfWeek);	//	cal.set(DAY_OF_WEEK, SUNDAY)
            p_StartDate = start;
            //
            m_EndDate = start.AddDays(7);	//	cal.add(DAY_OF_YEAR, 7)
        }
        //	Monthly
        else
        {
            start = new DateTime(start.Year, start.Month, 1);	//	cal.set(DAY_OF_MONTH, 1)
            p_StartDate = start;
            //
            m_EndDate = start.AddMonths(1).AddDays(-1);	//	cal.add(MONTH, 1); cal.add(DAY_OF_YEAR, -1)
        }

        log.Fine("setStartEndDate = " + p_StartDate + " - " + m_EndDate);

        /**
        String sd = DB.TO_DATE(p_StartDate, true);
        StringBuffer sql = new StringBuffer ("SELECT ");
        if (MCommission.FREQUENCYTYPE_Quarterly.equals(m_com.getFrequencyType()))
            sql.append("TRUNC(").append(sd).append(", 'Q'), TRUNC(").append(sd).append("+92, 'Q')-1");
        else if (MCommission.FREQUENCYTYPE_Weekly.equals(m_com.getFrequencyType()))
            sql.append("TRUNC(").append(sd).append(", 'DAY'), TRUNC(").append(sd).append("+7, 'DAY')-1");
        else	//	Month
            sql.append("TRUNC(").append(sd).append(", 'MM'), TRUNC(").append(sd).append("+31, 'MM')-1");
        sql.append(" FROM DUAL");
        **/
    }   //	setStartEndDate

    /// <summary>Create Commission Detail.</summary>
    /// <param name="sql">SQL statement.</param>
    /// <param name="comAmt">Parent.</param>
    private void CreateDetail(string sql, MCommissionAmt comAmt)
    {
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                new object?[] { m_com!.GetAD_Client_ID(), p_StartDate, m_EndDate }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //	CommissionAmount, C_Currency_ID, Amt, Qty,
                var cd = new MCommissionDetail(comAmt,
                    JdbcRead.GetInt(rs, 0), JdbcRead.GetDecimal(rs, 1), JdbcRead.GetDecimal(rs, 2));

                //	C_OrderLine_ID, C_InvoiceLine_ID,
                cd.SetLineIDs(JdbcRead.GetInt(rs, 3), JdbcRead.GetInt(rs, 4));

                //	Reference, Info,
                var s = JdbcRead.GetString(rs, 5);
                if (s is not null)
                {
                    cd.Reference = s;
                }

                s = JdbcRead.GetString(rs, 6);
                if (s is not null)
                {
                    cd.Info = s;
                }

                //	Date
                var date = JdbcRead.GetTimestamp(rs, 7);
                cd.SetConvertedAmt(date);

                //
                if (!cd.Save())
                {
                    throw new ArgumentException("CommissionCalc - Detail Not saved");
                }
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException("System Error: " + e.Message, e);
        }
        //	Java's finally calls DB.close(rs, pstmt); the using declarations dispose both.
    }   //	createDetail
}   //	CommissionCalc
