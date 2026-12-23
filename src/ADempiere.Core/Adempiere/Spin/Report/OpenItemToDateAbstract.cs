using Compiere.Process;

namespace Adempiere.Spin.Report;

/// <summary>
/// Generated process parameters for (Open Items To Date).
/// Port of <c>org.spin.report.OpenItemToDateAbstract</c> (466 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>prepare()</c> → <see cref="Prepare"/> and
/// <c>getParameterAsString/Int/Boolean/Timestamp</c>/<c>getParameterToAsTimestamp</c>/<c>getParameterToAsInt</c> →
/// the ported <c>SvrProcess.GetParameterAs*</c>/<c>SvrProcess.GetParameterToAs*</c> members.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants. All generated getters and setters
/// are kept even where <see cref="OpenItemToDate"/> reads only a subset of the parameters.</para>
/// </remarks>
public abstract class OpenItemToDateAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "OpenItemToDate";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Open Items To Date";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53998;

    /// <summary>Parameter Name for Organization.</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Business Partner Group.</summary>
    public const string C_BP_GROUP_ID = "C_BP_Group_ID";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for Sales Transaction.</summary>
    public const string ISSOTRX = "IsSOTrx";

    /// <summary>Parameter Name for Document Type.</summary>
    public const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Parameter Name for Payment Term.</summary>
    public const string C_PAYMENTTERM_ID = "C_PaymentTerm_ID";

    /// <summary>Parameter Name for Collection Status.</summary>
    public const string INVOICECOLLECTIONTYPE = "InvoiceCollectionType";

    /// <summary>Parameter Name for Date Invoiced.</summary>
    public const string DATEINVOICED = "DateInvoiced";

    /// <summary>Parameter Name for Account Date.</summary>
    public const string DATEACCT = "DateAcct";

    /// <summary>Parameter Name for Due Date.</summary>
    public const string DUEDATE = "DueDate";

    /// <summary>Parameter Name for Days due.</summary>
    public const string DAYSDUE = "DaysDue";

    /// <summary>Parameter Name for Date To.</summary>
    public const string DATETO = "DateTo";

    /// <summary>Parameter Name for Order.</summary>
    public const string C_ORDER_ID = "C_Order_ID";

    /// <summary>Parameter Name for Invoice.</summary>
    public const string C_INVOICE_ID = "C_Invoice_ID";

    /// <summary>Parameter Name for Project.</summary>
    public const string C_PROJECT_ID = "C_Project_ID";

    /// <summary>Parameter Name for Campaign.</summary>
    public const string C_CAMPAIGN_ID = "C_Campaign_ID";

    /// <summary>Parameter Name for Activity.</summary>
    public const string C_ACTIVITY_ID = "C_Activity_ID";

    /// <summary>Parameter Name for Sales Group.</summary>
    public const string C_BP_SALESGROUP_ID = "C_BP_SalesGroup_ID";

    /// <summary>Parameter Name for Account Type.</summary>
    public const string C_BP_ACCOUNTTYPE_ID = "C_BP_AccountType_ID";

    /// <summary>Parameter Name for Currency.</summary>
    public const string C_CURRENCY_ID = "C_Currency_ID";

    /// <summary>Parameter Name for Price List.</summary>
    public const string M_PRICELIST_ID = "M_PriceList_ID";

    /// <summary>Parameter Name for Sales Representative.</summary>
    public const string SALESREP_ID = "SalesRep_ID";

    /// <summary>Parameter Name for Segment.</summary>
    public const string C_BP_SEGMENT_ID = "C_BP_Segment_ID";

    /// <summary>Parameter Name for Industry Type.</summary>
    public const string C_BP_INDUSTRYTYPE_ID = "C_BP_IndustryType_ID";

    /// <summary>Parameter Name for Sales Region.</summary>
    public const string C_SALESREGION_ID = "C_SalesRegion_ID";

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Sales Transaction.</summary>
    private bool isSOTrx;

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <summary>Parameter Value for Payment Term.</summary>
    private int paymentTermId;

    /// <summary>Parameter Value for Collection Status.</summary>
    private string? invoiceCollectionType;

    /// <summary>Parameter Value for Date Invoiced.</summary>
    private DateTime? dateInvoiced;

    /// <summary>Parameter Value for Date Invoiced(To).</summary>
    private DateTime? dateInvoicedTo;

    /// <summary>Parameter Value for Account Date.</summary>
    private DateTime? dateAcct;

    /// <summary>Parameter Value for Account Date(To).</summary>
    private DateTime? dateAcctTo;

    /// <summary>Parameter Value for Due Date.</summary>
    private DateTime? dueDate;

    /// <summary>Parameter Value for Days due.</summary>
    private int daysDue;

    /// <summary>Parameter Value for Days due(To).</summary>
    private int daysDueTo;

    /// <summary>Parameter Value for Date To.</summary>
    private DateTime? dateTo;

    /// <summary>Parameter Value for Order.</summary>
    private int orderId;

    /// <summary>Parameter Value for Invoice.</summary>
    private int invoiceId;

    /// <summary>Parameter Value for Project.</summary>
    private int projectId;

    /// <summary>Parameter Value for Campaign.</summary>
    private int campaignId;

    /// <summary>Parameter Value for Activity.</summary>
    private int activityId;

    /// <summary>Parameter Value for Sales Group.</summary>
    private int bPSalesGroupId;

    /// <summary>Parameter Value for Account Type.</summary>
    private int bPAccountTypeId;

    /// <summary>Parameter Value for Currency.</summary>
    private int currencyId;

    /// <summary>Parameter Value for Price List.</summary>
    private int priceListId;

    /// <summary>Parameter Value for Sales Representative.</summary>
    private int salesRepId;

    /// <summary>Parameter Value for Segment.</summary>
    private int bPSegmentId;

    /// <summary>Parameter Value for Industry Type.</summary>
    private int bPIndustryTypeId;

    /// <summary>Parameter Value for Sales Region.</summary>
    private int salesRegionId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        orgId = GetParameterAsInt(AD_ORG_ID);
        bPGroupId = GetParameterAsInt(C_BP_GROUP_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        isSOTrx = GetParameterAsBoolean(ISSOTRX);
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
        paymentTermId = GetParameterAsInt(C_PAYMENTTERM_ID);
        invoiceCollectionType = GetParameterAsString(INVOICECOLLECTIONTYPE);
        dateInvoiced = GetParameterAsTimestamp(DATEINVOICED);
        dateInvoicedTo = GetParameterToAsTimestamp(DATEINVOICED);
        dateAcct = GetParameterAsTimestamp(DATEACCT);
        dateAcctTo = GetParameterToAsTimestamp(DATEACCT);
        dueDate = GetParameterAsTimestamp(DUEDATE);
        daysDue = GetParameterAsInt(DAYSDUE);
        daysDueTo = GetParameterToAsInt(DAYSDUE);
        dateTo = GetParameterAsTimestamp(DATETO);
        orderId = GetParameterAsInt(C_ORDER_ID);
        invoiceId = GetParameterAsInt(C_INVOICE_ID);
        projectId = GetParameterAsInt(C_PROJECT_ID);
        campaignId = GetParameterAsInt(C_CAMPAIGN_ID);
        activityId = GetParameterAsInt(C_ACTIVITY_ID);
        bPSalesGroupId = GetParameterAsInt(C_BP_SALESGROUP_ID);
        bPAccountTypeId = GetParameterAsInt(C_BP_ACCOUNTTYPE_ID);
        currencyId = GetParameterAsInt(C_CURRENCY_ID);
        priceListId = GetParameterAsInt(M_PRICELIST_ID);
        salesRepId = GetParameterAsInt(SALESREP_ID);
        bPSegmentId = GetParameterAsInt(C_BP_SEGMENT_ID);
        bPIndustryTypeId = GetParameterAsInt(C_BP_INDUSTRYTYPE_ID);
        salesRegionId = GetParameterAsInt(C_SALESREGION_ID);
    }

    /// <summary>Getter Parameter Value for Organization.</summary>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

    /// <summary>Getter Parameter Value for Business Partner Group.</summary>
    protected int GetBPGroupId() => bPGroupId;

    /// <summary>Setter Parameter Value for Business Partner Group.</summary>
    protected void SetBPGroupId(int bPGroupId) => this.bPGroupId = bPGroupId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for Sales Transaction.</summary>
    protected bool IsSOTrx() => isSOTrx;

    /// <summary>Setter Parameter Value for Sales Transaction.</summary>
    protected void SetIsSOTrx(bool isSOTrx) => this.isSOTrx = isSOTrx;

    /// <summary>Getter Parameter Value for Document Type.</summary>
    protected int GetDocTypeId() => docTypeId;

    /// <summary>Setter Parameter Value for Document Type.</summary>
    protected void SetDocTypeId(int docTypeId) => this.docTypeId = docTypeId;

    /// <summary>Getter Parameter Value for Payment Term.</summary>
    protected int GetPaymentTermId() => paymentTermId;

    /// <summary>Setter Parameter Value for Payment Term.</summary>
    protected void SetPaymentTermId(int paymentTermId) => this.paymentTermId = paymentTermId;

    /// <summary>Getter Parameter Value for Collection Status.</summary>
    protected string? GetInvoiceCollectionType() => invoiceCollectionType;

    /// <summary>Setter Parameter Value for Collection Status.</summary>
    protected void SetInvoiceCollectionType(string? invoiceCollectionType)
        => this.invoiceCollectionType = invoiceCollectionType;

    /// <summary>Getter Parameter Value for Date Invoiced.</summary>
    protected DateTime? GetDateInvoiced() => dateInvoiced;

    /// <summary>Setter Parameter Value for Date Invoiced.</summary>
    protected void SetDateInvoiced(DateTime? dateInvoiced) => this.dateInvoiced = dateInvoiced;

    /// <summary>Getter Parameter Value for Date Invoiced(To).</summary>
    protected DateTime? GetDateInvoicedTo() => dateInvoicedTo;

    /// <summary>Setter Parameter Value for Date Invoiced(To).</summary>
    protected void SetDateInvoicedTo(DateTime? dateInvoicedTo) => this.dateInvoicedTo = dateInvoicedTo;

    /// <summary>Getter Parameter Value for Account Date.</summary>
    protected DateTime? GetDateAcct() => dateAcct;

    /// <summary>Setter Parameter Value for Account Date.</summary>
    protected void SetDateAcct(DateTime? dateAcct) => this.dateAcct = dateAcct;

    /// <summary>Getter Parameter Value for Account Date(To).</summary>
    protected DateTime? GetDateAcctTo() => dateAcctTo;

    /// <summary>Setter Parameter Value for Account Date(To).</summary>
    protected void SetDateAcctTo(DateTime? dateAcctTo) => this.dateAcctTo = dateAcctTo;

    /// <summary>Getter Parameter Value for Due Date.</summary>
    protected DateTime? GetDueDate() => dueDate;

    /// <summary>Setter Parameter Value for Due Date.</summary>
    protected void SetDueDate(DateTime? dueDate) => this.dueDate = dueDate;

    /// <summary>Getter Parameter Value for Days due.</summary>
    protected int GetDaysDue() => daysDue;

    /// <summary>Setter Parameter Value for Days due.</summary>
    protected void SetDaysDue(int daysDue) => this.daysDue = daysDue;

    /// <summary>Getter Parameter Value for Days due(To).</summary>
    protected int GetDaysDueTo() => daysDueTo;

    /// <summary>Setter Parameter Value for Days due(To).</summary>
    protected void SetDaysDueTo(int daysDueTo) => this.daysDueTo = daysDueTo;

    /// <summary>Getter Parameter Value for Date To.</summary>
    protected DateTime? GetDateTo() => dateTo;

    /// <summary>Setter Parameter Value for Date To.</summary>
    protected void SetDateTo(DateTime? dateTo) => this.dateTo = dateTo;

    /// <summary>Getter Parameter Value for Order.</summary>
    protected int GetOrderId() => orderId;

    /// <summary>Setter Parameter Value for Order.</summary>
    protected void SetOrderId(int orderId) => this.orderId = orderId;

    /// <summary>Getter Parameter Value for Invoice.</summary>
    protected int GetInvoiceId() => invoiceId;

    /// <summary>Setter Parameter Value for Invoice.</summary>
    protected void SetInvoiceId(int invoiceId) => this.invoiceId = invoiceId;

    /// <summary>Getter Parameter Value for Project.</summary>
    protected int GetProjectId() => projectId;

    /// <summary>Setter Parameter Value for Project.</summary>
    protected void SetProjectId(int projectId) => this.projectId = projectId;

    /// <summary>Getter Parameter Value for Campaign.</summary>
    protected int GetCampaignId() => campaignId;

    /// <summary>Setter Parameter Value for Campaign.</summary>
    protected void SetCampaignId(int campaignId) => this.campaignId = campaignId;

    /// <summary>Getter Parameter Value for Activity.</summary>
    protected int GetActivityId() => activityId;

    /// <summary>Setter Parameter Value for Activity.</summary>
    protected void SetActivityId(int activityId) => this.activityId = activityId;

    /// <summary>Getter Parameter Value for Sales Group.</summary>
    protected int GetBPSalesGroupId() => bPSalesGroupId;

    /// <summary>Setter Parameter Value for Sales Group.</summary>
    protected void SetBPSalesGroupId(int bPSalesGroupId) => this.bPSalesGroupId = bPSalesGroupId;

    /// <summary>Getter Parameter Value for Account Type.</summary>
    protected int GetBPAccountTypeId() => bPAccountTypeId;

    /// <summary>Setter Parameter Value for Account Type.</summary>
    protected void SetBPAccountTypeId(int bPAccountTypeId) => this.bPAccountTypeId = bPAccountTypeId;

    /// <summary>Getter Parameter Value for Currency.</summary>
    protected int GetCurrencyId() => currencyId;

    /// <summary>Setter Parameter Value for Currency.</summary>
    protected void SetCurrencyId(int currencyId) => this.currencyId = currencyId;

    /// <summary>Getter Parameter Value for Price List.</summary>
    protected int GetPriceListId() => priceListId;

    /// <summary>Setter Parameter Value for Price List.</summary>
    protected void SetPriceListId(int priceListId) => this.priceListId = priceListId;

    /// <summary>Getter Parameter Value for Sales Representative.</summary>
    protected int GetSalesRepId() => salesRepId;

    /// <summary>Setter Parameter Value for Sales Representative.</summary>
    protected void SetSalesRepId(int salesRepId) => this.salesRepId = salesRepId;

    /// <summary>Getter Parameter Value for Segment.</summary>
    protected int GetBPSegmentId() => bPSegmentId;

    /// <summary>Setter Parameter Value for Segment.</summary>
    protected void SetBPSegmentId(int bPSegmentId) => this.bPSegmentId = bPSegmentId;

    /// <summary>Getter Parameter Value for Industry Type.</summary>
    protected int GetBPIndustryTypeId() => bPIndustryTypeId;

    /// <summary>Setter Parameter Value for Industry Type.</summary>
    protected void SetBPIndustryTypeId(int bPIndustryTypeId) => this.bPIndustryTypeId = bPIndustryTypeId;

    /// <summary>Getter Parameter Value for Sales Region.</summary>
    protected int GetSalesRegionId() => salesRegionId;

    /// <summary>Setter Parameter Value for Sales Region.</summary>
    protected void SetSalesRegionId(int salesRegionId) => this.salesRegionId = salesRegionId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
