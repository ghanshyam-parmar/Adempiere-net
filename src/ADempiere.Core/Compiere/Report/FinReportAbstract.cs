using Compiere.Process;

namespace Compiere.Report;

/// <summary>
/// Generated process parameters for (Create Report).
/// Port of <c>org.compiere.report.FinReportAbstract</c> (367 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Line-for-line port.</b> Java's generated abstract class extends <c>SvrProcess</c>; this port extends
/// <see cref="SvrProcess"/> and implements the only abstract member the generated class implements, <c>prepare()</c>
/// (<see cref="Prepare"/>). Its body is the Java body verbatim: it only assigns the parameter values. As an abstract
/// class it leaves <see cref="SvrProcess.DoIt"/> to the concrete subclass, exactly like Java's abstract class.</para>
/// <para><b>Language mappings.</b> <c>String</c> → <see cref="string"/>?; <c>getParameterAsInt</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/>; <c>getParameterAsString</c> →
/// <see cref="SvrProcess.GetParameterAsString(string)"/>; <c>getParameterAsBoolean</c> →
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>. The <c>String</c> parameters are nullable in this port because
/// <see cref="SvrProcess.GetParameterAsString(string)"/> returns <see langword="null"/> for an absent value (Java's
/// generated getter also returns a nullable <c>String</c>).</para>
/// <para><b>All generated members are kept.</b> Unlike the temporary inlining in <see cref="FinReport"/> (which carried
/// only the getters/setters its own body calls), the generated base class is reproduced completely: the process
/// value/name/id constants and their static getters, the twenty-one parameter-name constants, the twenty-one value fields,
/// the <see cref="Prepare"/> body and every getter/setter. That is what gives a later rebase API parity:
/// <see cref="FinReport"/> can derive from this class again and delete its inlined block.</para>
/// <para>No Java member is omitted (the generated class declares no <c>serialVersionUID</c>). Java's getters/setters are
/// <c>protected</c>, so they are <c>protected</c> here; the process metadata getters are <c>public static</c> in Java and
/// are <c>public static</c> here.</para>
/// </remarks>
public abstract class FinReportAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "FinReport";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Report";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 202;

    /// <summary>Parameter Name for Period.</summary>
    public const string C_PERIOD_ID = "C_Period_ID";

    /// <summary>Parameter Name for Organization.</summary>
    public const string ORG_ID = "Org_ID";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for Product.</summary>
    public const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Parameter Name for Project.</summary>
    public const string C_PROJECT_ID = "C_Project_ID";

    /// <summary>Parameter Name for Activity.</summary>
    public const string C_ACTIVITY_ID = "C_Activity_ID";

    /// <summary>Parameter Name for Sales Region.</summary>
    public const string C_SALESREGION_ID = "C_SalesRegion_ID";

    /// <summary>Parameter Name for Campaign.</summary>
    public const string C_CAMPAIGN_ID = "C_Campaign_ID";

    /// <summary>Parameter Name for User List 1.</summary>
    public const string USER1_ID = "User1_ID";

    /// <summary>Parameter Name for User List 2.</summary>
    public const string USER2_ID = "User2_ID";

    /// <summary>Parameter Name for User List 3.</summary>
    public const string USER3_ID = "User3_ID";

    /// <summary>Parameter Name for User List 4.</summary>
    public const string USER4_ID = "User4_ID";

    /// <summary>Parameter Name for User Element 1.</summary>
    public const string USERELEMENT1_ID = "UserElement1_ID";

    /// <summary>Parameter Name for User Element 2.</summary>
    public const string USERELEMENT2_ID = "UserElement2_ID";

    /// <summary>Parameter Name for Posting Type.</summary>
    public const string POSTINGTYPE = "PostingType";

    /// <summary>Parameter Name for Budget.</summary>
    public const string GL_BUDGET_ID = "GL_Budget_ID";

    /// <summary>Parameter Name for List Sources.</summary>
    public const string LISTSOURCES = "ListSources";

    /// <summary>Parameter Name for List Transactions.</summary>
    public const string LISTTRX = "ListTrx";

    /// <summary>Parameter Name for Details/Source First.</summary>
    public const string DETAILSSOURCEFIRST = "DetailsSourceFirst";

    /// <summary>Parameter Name for Reporting Hierarchy.</summary>
    public const string PA_HIERARCHY_ID = "PA_Hierarchy_ID";

    /// <summary>Parameter Name for Report Cube.</summary>
    public const string PA_REPORTCUBE_ID = "PA_ReportCube_ID";

    /// <summary>Parameter Value for Period.</summary>
    private int periodId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Product.</summary>
    private int productId;

    /// <summary>Parameter Value for Project.</summary>
    private int projectId;

    /// <summary>Parameter Value for Activity.</summary>
    private int activityId;

    /// <summary>Parameter Value for Sales Region.</summary>
    private int salesRegionId;

    /// <summary>Parameter Value for Campaign.</summary>
    private int campaignId;

    /// <summary>Parameter Value for User List 1.</summary>
    private int user1Id;

    /// <summary>Parameter Value for User List 2.</summary>
    private int user2Id;

    /// <summary>Parameter Value for User List 3.</summary>
    private int user3Id;

    /// <summary>Parameter Value for User List 4.</summary>
    private int user4Id;

    /// <summary>Parameter Value for User Element 1.</summary>
    private int userElement1Id;

    /// <summary>Parameter Value for User Element 2.</summary>
    private int userElement2Id;

    /// <summary>Parameter Value for Posting Type.</summary>
    private string? postingType;

    /// <summary>Parameter Value for Budget.</summary>
    private int budgetId;

    /// <summary>Parameter Value for List Sources.</summary>
    private string? listSources;

    /// <summary>Parameter Value for List Transactions.</summary>
    private string? listTrx;

    /// <summary>Parameter Value for Details/Source First.</summary>
    private bool isDetailsSourceFirst;

    /// <summary>Parameter Value for Reporting Hierarchy.</summary>
    private int hierarchyId;

    /// <summary>Parameter Value for Report Cube.</summary>
    private int reportCubeId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        periodId = GetParameterAsInt(C_PERIOD_ID);
        orgId = GetParameterAsInt(ORG_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        productId = GetParameterAsInt(M_PRODUCT_ID);
        projectId = GetParameterAsInt(C_PROJECT_ID);
        activityId = GetParameterAsInt(C_ACTIVITY_ID);
        salesRegionId = GetParameterAsInt(C_SALESREGION_ID);
        campaignId = GetParameterAsInt(C_CAMPAIGN_ID);
        user1Id = GetParameterAsInt(USER1_ID);
        user2Id = GetParameterAsInt(USER2_ID);
        user3Id = GetParameterAsInt(USER3_ID);
        user4Id = GetParameterAsInt(USER4_ID);
        userElement1Id = GetParameterAsInt(USERELEMENT1_ID);
        userElement2Id = GetParameterAsInt(USERELEMENT2_ID);
        postingType = GetParameterAsString(POSTINGTYPE);
        budgetId = GetParameterAsInt(GL_BUDGET_ID);
        listSources = GetParameterAsString(LISTSOURCES);
        listTrx = GetParameterAsString(LISTTRX);
        isDetailsSourceFirst = GetParameterAsBoolean(DETAILSSOURCEFIRST);
        hierarchyId = GetParameterAsInt(PA_HIERARCHY_ID);
        reportCubeId = GetParameterAsInt(PA_REPORTCUBE_ID);
    }

    /// <summary>Getter Parameter Value for Period.</summary>
    protected int GetPeriodId() => periodId;

    /// <summary>Setter Parameter Value for Period.</summary>
    protected void SetPeriodId(int periodId) => this.periodId = periodId;

    /// <summary>Getter Parameter Value for Organization.</summary>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for Product.</summary>
    protected int GetProductId() => productId;

    /// <summary>Setter Parameter Value for Product.</summary>
    protected void SetProductId(int productId) => this.productId = productId;

    /// <summary>Getter Parameter Value for Project.</summary>
    protected int GetProjectId() => projectId;

    /// <summary>Setter Parameter Value for Project.</summary>
    protected void SetProjectId(int projectId) => this.projectId = projectId;

    /// <summary>Getter Parameter Value for Activity.</summary>
    protected int GetActivityId() => activityId;

    /// <summary>Setter Parameter Value for Activity.</summary>
    protected void SetActivityId(int activityId) => this.activityId = activityId;

    /// <summary>Getter Parameter Value for Sales Region.</summary>
    protected int GetSalesRegionId() => salesRegionId;

    /// <summary>Setter Parameter Value for Sales Region.</summary>
    protected void SetSalesRegionId(int salesRegionId) => this.salesRegionId = salesRegionId;

    /// <summary>Getter Parameter Value for Campaign.</summary>
    protected int GetCampaignId() => campaignId;

    /// <summary>Setter Parameter Value for Campaign.</summary>
    protected void SetCampaignId(int campaignId) => this.campaignId = campaignId;

    /// <summary>Getter Parameter Value for User List 1.</summary>
    protected int GetUser1Id() => user1Id;

    /// <summary>Setter Parameter Value for User List 1.</summary>
    protected void SetUser1Id(int user1Id) => this.user1Id = user1Id;

    /// <summary>Getter Parameter Value for User List 2.</summary>
    protected int GetUser2Id() => user2Id;

    /// <summary>Setter Parameter Value for User List 2.</summary>
    protected void SetUser2Id(int user2Id) => this.user2Id = user2Id;

    /// <summary>Getter Parameter Value for User List 3.</summary>
    protected int GetUser3Id() => user3Id;

    /// <summary>Setter Parameter Value for User List 3.</summary>
    protected void SetUser3Id(int user3Id) => this.user3Id = user3Id;

    /// <summary>Getter Parameter Value for User List 4.</summary>
    protected int GetUser4Id() => user4Id;

    /// <summary>Setter Parameter Value for User List 4.</summary>
    protected void SetUser4Id(int user4Id) => this.user4Id = user4Id;

    /// <summary>Getter Parameter Value for User Element 1.</summary>
    protected int GetUserElement1Id() => userElement1Id;

    /// <summary>Setter Parameter Value for User Element 1.</summary>
    protected void SetUserElement1Id(int userElement1Id) => this.userElement1Id = userElement1Id;

    /// <summary>Getter Parameter Value for User Element 2.</summary>
    protected int GetUserElement2Id() => userElement2Id;

    /// <summary>Setter Parameter Value for User Element 2.</summary>
    protected void SetUserElement2Id(int userElement2Id) => this.userElement2Id = userElement2Id;

    /// <summary>Getter Parameter Value for Posting Type.</summary>
    protected string? GetPostingType() => postingType;

    /// <summary>Setter Parameter Value for Posting Type.</summary>
    protected void SetPostingType(string? postingType) => this.postingType = postingType;

    /// <summary>Getter Parameter Value for Budget.</summary>
    protected int GetBudgetId() => budgetId;

    /// <summary>Setter Parameter Value for Budget.</summary>
    protected void SetBudgetId(int budgetId) => this.budgetId = budgetId;

    /// <summary>Getter Parameter Value for List Sources.</summary>
    protected string? GetListSources() => listSources;

    /// <summary>Setter Parameter Value for List Sources.</summary>
    protected void SetListSources(string? listSources) => this.listSources = listSources;

    /// <summary>Getter Parameter Value for List Transactions.</summary>
    protected string? GetListTrx() => listTrx;

    /// <summary>Setter Parameter Value for List Transactions.</summary>
    protected void SetListTrx(string? listTrx) => this.listTrx = listTrx;

    /// <summary>Getter Parameter Value for Details/Source First.</summary>
    protected bool IsDetailsSourceFirst() => isDetailsSourceFirst;

    /// <summary>Setter Parameter Value for Details/Source First.</summary>
    protected void SetDetailsSourceFirst(bool isDetailsSourceFirst) => this.isDetailsSourceFirst = isDetailsSourceFirst;

    /// <summary>Getter Parameter Value for Reporting Hierarchy.</summary>
    protected int GetHierarchyId() => hierarchyId;

    /// <summary>Setter Parameter Value for Reporting Hierarchy.</summary>
    protected void SetHierarchyId(int hierarchyId) => this.hierarchyId = hierarchyId;

    /// <summary>Getter Parameter Value for Report Cube.</summary>
    protected int GetReportCubeId() => reportCubeId;

    /// <summary>Setter Parameter Value for Report Cube.</summary>
    protected void SetReportCubeId(int reportCubeId) => this.reportCubeId = reportCubeId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
