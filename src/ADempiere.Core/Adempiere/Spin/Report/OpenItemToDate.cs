using System.Text;

using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Report;

/// <summary>
/// Open Items To Date. You can choose between date invoiced or accounting date; the rows are inserted into
/// <c>T_OpenItemToDate</c>.
/// Port of <c>org.spin.report.OpenItemToDate</c> (278 lines) plus its generated parent
/// <c>org.spin.report.OpenItemToDateAbstract</c> (466 lines, ported in <see cref="OpenItemToDateAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>java.sql.PreparedStatement</c> → the provider-neutral statement returned by
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>; <c>ResultSet</c> is not used
/// (the process only executes the insert); <c>get_TrxName()</c> → <see cref="SvrProcess.Get_TrxName"/>;
/// <c>log.fine(...)</c> → <see cref="CLogger.Fine"/>.</para>
/// <para><c>DB.prepareStatement(sql, trxName)</c> followed by the sequential
/// <c>setTimestamp(i++, ...)</c>/<c>setInt(i++, ...)</c> calls becomes one positional parameter list bound when the
/// statement is created. The values are added in the exact order of the Java setters, so placeholder positions and
/// values stay identical: the nine leading <c>getDateTo()</c> values first (the outer <c>DateTo</c> column plus the
/// function arguments in the SELECT/UNION text), then the optional <c>WHERE</c> values in clause order.</para>
/// <para>Java's checked <c>SQLException</c> has no checked counterpart; database failures surface as
/// <see cref="Adempiere.Exceptions.DBException"/> from
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>.
/// The SQL text is kept verbatim, including the database functions <c>paymentTermDueDate</c>,
/// <c>paymentTermDueDays</c>, <c>addDays</c>, <c>invoicePaidToDate</c>, <c>invoiceOpenToDate</c> and
/// <c>daysBetween</c>, because the PostgreSQL ADempiere schema defines them; no client-side substitution is made for
/// an absent Java class (<c>AbstractOpenItem</c> does not exist in Java either — the report is pure SQL, as here).
/// <c>System.currentTimeMillis()</c> → <see cref="Environment.TickCount64"/> (monotonic milliseconds; only the
/// elapsed difference is logged, as in the Java source). The <c>m_start</c> field is <c>startTime</c> per the port's
/// camel-case field convention.</para>
/// </remarks>
public class OpenItemToDate : OpenItemToDateAbstract
{
    /// <summary>Start Time.</summary>
    private readonly long startTime = Environment.TickCount64;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var sql = new StringBuilder();
        var whereClause = new StringBuilder();
        //	Organization
        if (GetOrgId() != 0)
        {
            whereClause.Append(" AND i.AD_Org_ID = ?");
        }

        //	Business Partner Group
        if (GetBPGroupId() != 0)
        {
            whereClause.Append(" AND i.C_BP_Group_ID = ?");
        }

        //	Business Partner
        if (GetBPartnerId() != 0)
        {
            whereClause.Append(" AND i.C_BPartner_ID = ?");
        }

        //	Document Type
        if (GetDocTypeId() != 0)
        {
            whereClause.Append(" AND i.C_DocType_ID = ?");
        }

        //	Collection Status
        if (!global::Compiere.Util.Util.IsEmpty(GetInvoiceCollectionType()))
        {
            whereClause.Append(" AND i.InvoiceCollectionType = ?");
        }

        //	Date Invoiced From
        if (GetDateInvoiced() is not null)
        {
            whereClause.Append(" AND i.DateInvoiced >= ?");
        }

        //	Date Invoiced To
        if (GetDateInvoicedTo() is not null)
        {
            whereClause.Append(" AND i.DateInvoiced <= ?");
        }

        //	Accounting Date From
        if (GetDateAcct() is not null)
        {
            whereClause.Append(" AND i.DateAcct >= ?");
        }

        //	Accounting Date To
        if (GetDateAcctTo() is not null)
        {
            whereClause.Append(" AND i.DateAcct <= ?");
        }

        //	Activity
        if (GetActivityId() != 0)
        {
            whereClause.Append(" AND i.C_Activity_ID = ?");
        }

        //	Business Partner Account Type
        if (GetBPAccountTypeId() != 0)
        {
            whereClause.Append(" AND i.C_BP_AccountType_ID = ?");
        }

        //	Industry Type
        if (GetBPIndustryTypeId() != 0)
        {
            whereClause.Append(" AND i.C_BP_IndustryType_ID = ?");
        }

        //	Business Partner Sales Group
        if (GetBPSalesGroupId() != 0)
        {
            whereClause.Append(" AND i.C_BP_SalesGroup_ID = ?");
        }

        //	Segment
        if (GetBPSegmentId() != 0)
        {
            whereClause.Append(" AND i.C_BP_Segment_ID = ?");
        }

        //	Sales Representative
        if (GetSalesRepId() != 0)
        {
            whereClause.Append(" AND i.SalesRep_ID = ?");
        }

        //	Price List
        if (GetPriceListId() != 0)
        {
            whereClause.Append(" AND i.M_PriceList_ID = ?");
        }

        //	Sales Region
        if (GetSalesRegionId() != 0)
        {
            whereClause.Append(" AND i.C_SalesRegion_ID = ?");
        }

        //	Insert
        sql.Append("INSERT INTO T_OpenItemToDate(AD_Org_ID, AD_Client_ID, DocumentNo, C_Invoice_ID, "
                   + "C_Order_ID, C_BPartner_ID, IsSOTrx, DateInvoiced, "
                   + "DateAcct, NetDays, DueDate, DaysDue, DiscountDate, "
                   + "DiscountAmt, GrandTotal, PaidAmt, OpenAmt,"
                   + "C_Currency_ID, C_ConversionType_ID, C_PaymentTerm_ID,"
                   + "IsPayScheduleValid, C_InvoicePaySchedule_ID, InvoiceCollectionType, "
                   + "C_Campaign_ID, C_Project_ID, C_Activity_ID, C_DocType_ID, DateTo, "
                   + "AD_PInstance_ID, Created, Updated, CreatedBy, UpdatedBy, "
                   + "SalesRep_ID, C_BP_Group_ID, C_BP_AccountType_ID, C_BP_IndustryType_ID, C_BP_SalesGroup_ID, "
                   + "C_BP_Segment_ID, M_PriceList_ID, C_SalesRegion_ID) ");

        //	Main Select
        sql.Append("SELECT i.AD_Org_ID, i.AD_Client_ID, i.DocumentNo, i.C_Invoice_ID, "
                   + "i.C_Order_ID, i.C_BPartner_ID, i.IsSOTrx, i.DateInvoiced, "
                   + "i.DateAcct, i.NetDays, i.DueDate, i.DaysDue, i.DiscountDate, "
                   + "i.DiscountAmt, i.GrandTotal, i.PaidAmt, i.OpenAmt, "
                   + "i.C_Currency_ID, i.C_ConversionType_ID, i.C_PaymentTerm_ID, "
                   + "i.IsPayScheduleValid, i.C_InvoicePaySchedule_ID, i.InvoiceCollectionType, "
                   + "i.C_Campaign_ID, i.C_Project_ID, i.C_Activity_ID, i.C_DocType_ID, ? , ")
            //	Instance, Created, Updated, CreatedBy, UpdatedBy
            .Append(GetAD_PInstance_ID()).Append(", getdate(), getdate(), ").Append(GetAD_User_ID()).Append(", ")
            .Append(GetAD_User_ID()).Append(", ")
            .Append("i.SalesRep_ID, "
                    + "i.C_BP_Group_ID, i.C_BP_AccountType_ID, i.C_BP_IndustryType_ID, i.C_BP_SalesGroup_ID, "
                    + "i.C_BP_Segment_ID, i.M_PriceList_ID, i.C_SalesRegion_ID ");

        //	Without Payment Schedule
        sql.Append("FROM (SELECT i.AD_Org_ID, i.AD_Client_ID,\t"
                   + "i.DocumentNo, i.C_Invoice_ID, i.C_Order_ID, i.C_BPartner_ID, i.IsSOTrx, "
                   + "i.DateInvoiced, i.DateAcct, "
                   + "p.NetDays, "
                   + "paymentTermDueDate(i.C_PaymentTerm_ID, i.DateInvoiced) AS DueDate, "
                   + "paymentTermDueDays(i.C_PaymentTerm_ID, i.DateInvoiced, ?) AS DaysDue, "
                   + "addDays(i.DateInvoiced,p.DiscountDays) AS DiscountDate, "
                   + "ROUND(i.GrandTotal*p.Discount/100,2) AS DiscountAmt, "
                   + "i.GrandTotal, "
                   + "invoicePaidToDate(i.C_Invoice_ID, i.C_Currency_ID, 1, ?) AS PaidAmt, "
                   + "invoiceOpenToDate(i.C_Invoice_ID, 0, ?) AS OpenAmt, "
                   + "i.C_Currency_ID, i.C_ConversionType_ID, "
                   + "i.C_PaymentTerm_ID, "
                   + "i.IsPayScheduleValid, cast(null as numeric) AS C_InvoicePaySchedule_ID, i.InvoiceCollectionType, "
                   + "i.C_Campaign_ID, i.C_Project_ID, i.C_Activity_ID, i.C_DocType_ID "
                   + ", i.SalesRep_ID, "
                   + "i.C_BP_Group_ID, i.C_BP_AccountType_ID, i.C_BP_IndustryType_ID, i.C_BP_SalesGroup_ID, "
                   + "i.C_BP_Segment_ID, i.M_PriceList_ID, i.C_SalesRegion_ID "
                   + "FROM RV_C_Invoice i "
                   + "INNER JOIN C_PaymentTerm p ON (i.C_PaymentTerm_ID = p.C_PaymentTerm_ID) "
                   + "WHERE invoiceOpenToDate(i.C_Invoice_ID, 0, ?) <> 0 "
                   + "AND i.IsPayScheduleValid<>'Y' "
                   + "AND i.DocStatus IN ('CO','CL') ");
        //	Union
        sql.Append("UNION ");
        //	With Payment Schedule
        sql.Append("SELECT i.AD_Org_ID, i.AD_Client_ID, "
                   + "i.DocumentNo, i.C_Invoice_ID, i.C_Order_ID, i.C_BPartner_ID, i.IsSOTrx, "
                   + "i.DateInvoiced, i.DateAcct, "
                   + "daysBetween(ips.DueDate,i.DateInvoiced) AS NetDays, "
                   + "ips.DueDate, "
                   + "daysBetween(?, ips.DueDate) AS DaysDue, "
                   + "ips.DiscountDate, "
                   + "ips.DiscountAmt, "
                   + "ips.DueAmt AS GrandTotal, "
                   + "invoicePaidToDate(i.C_Invoice_ID, i.C_Currency_ID, 1, ?) AS PaidAmt, "
                   + "invoiceOpenToDate(i.C_Invoice_ID, ips.C_InvoicePaySchedule_ID, ?) AS OpenAmt, "
                   + "i.C_Currency_ID, i.C_ConversionType_ID, "
                   + "i.C_PaymentTerm_ID, "
                   + "i.IsPayScheduleValid, ips.C_InvoicePaySchedule_ID, i.InvoiceCollectionType, "
                   + "i.C_Campaign_ID, i.C_Project_ID, i.C_Activity_ID, i.C_DocType_ID "
                   + ", i.SalesRep_ID, "
                   + "i.C_BP_Group_ID, i.C_BP_AccountType_ID, i.C_BP_IndustryType_ID, i.C_BP_SalesGroup_ID, "
                   + "i.C_BP_Segment_ID, i.M_PriceList_ID, i.C_SalesRegion_ID "
                   + "FROM RV_C_Invoice i "
                   + "INNER JOIN C_InvoicePaySchedule ips ON (i.C_Invoice_ID = ips.C_Invoice_ID)\t"
                   + "WHERE invoiceOpenToDate(i.C_Invoice_ID, ips.C_InvoicePaySchedule_ID, ? ) <> 0 "
                   + "AND i.IsPayScheduleValid='Y' "
                   + "AND i.DocStatus IN ('CO','CL') "
                   + "AND ips.IsValid='Y') i ");
        //	Sales Order Transaction
        sql.Append("WHERE i.IsSOTrx = ").Append(IsSOTrx() ? "'Y'" : "'N'");
        sql.Append(whereClause);
        //
        log.Fine("SQL = " + sql.ToString());

        //	Bind the values the Java code sets after prepareStatement, in the same order.
        var parameters = new List<object?>
        {
            //	DateTo: outer select column plus the eight function arguments of the two sub-selects.
            GetDateTo(),
            GetDateTo(),
            GetDateTo(),
            GetDateTo(),
            GetDateTo(),
            GetDateTo(),
            GetDateTo(),
            GetDateTo(),
            GetDateTo(),
        };
        //	Organization
        if (GetOrgId() != 0)
        {
            parameters.Add(GetOrgId());
        }

        //	Business Partner Group
        if (GetBPGroupId() != 0)
        {
            parameters.Add(GetBPGroupId());
        }

        //	Business Partner
        if (GetBPartnerId() != 0)
        {
            parameters.Add(GetBPartnerId());
        }

        //	Document Type
        if (GetDocTypeId() != 0)
        {
            parameters.Add(GetDocTypeId());
        }

        //	Collection Status
        if (!global::Compiere.Util.Util.IsEmpty(GetInvoiceCollectionType()))
        {
            parameters.Add(GetInvoiceCollectionType());
        }

        //	Date Invoiced From
        if (GetDateInvoiced() is not null)
        {
            parameters.Add(GetDateInvoiced());
        }

        //	Date Invoiced To
        if (GetDateInvoicedTo() is not null)
        {
            parameters.Add(GetDateInvoicedTo());
        }

        //	Accounting Date From
        if (GetDateAcct() is not null)
        {
            parameters.Add(GetDateAcct());
        }

        //	Accounting Date To
        if (GetDateAcctTo() is not null)
        {
            parameters.Add(GetDateAcctTo());
        }

        //	Activity
        if (GetActivityId() != 0)
        {
            parameters.Add(GetActivityId());
        }

        //	Business Partner Account Type
        if (GetBPAccountTypeId() != 0)
        {
            parameters.Add(GetBPAccountTypeId());
        }

        //	Industry Type
        if (GetBPIndustryTypeId() != 0)
        {
            parameters.Add(GetBPIndustryTypeId());
        }

        //	Business Partner Sales Group
        if (GetBPSalesGroupId() != 0)
        {
            parameters.Add(GetBPSalesGroupId());
        }

        //	Segment
        if (GetBPSegmentId() != 0)
        {
            parameters.Add(GetBPSegmentId());
        }

        //	Sales Representative
        if (GetSalesRepId() != 0)
        {
            parameters.Add(GetSalesRepId());
        }

        //	Price List
        if (GetPriceListId() != 0)
        {
            parameters.Add(GetPriceListId());
        }

        //	Sales Region
        if (GetSalesRegionId() != 0)
        {
            parameters.Add(GetSalesRegionId());
        }

        //	Prepare statement and execute the insert
        using var pstmtInsert = DB.PrepareStatement(sql.ToString(), parameters, Get_TrxName());
        var noInserts = pstmtInsert.ExecuteUpdate();
        //
        log.Fine((Environment.TickCount64 - startTime) + " ms");
        //
        return "@Created@ = " + noInserts;
    }   //	doIt
}
