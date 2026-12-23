using Compiere.Process;

namespace Compiere.Report;

/// <summary>
/// Generated Process for (Statement of Accounts).
/// Line-for-line port of <c>org.compiere.report.FinStatementAbstract</c> (306 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The generated abstract process class: the same process identity constants (<c>VALUE_FOR_PROCESS</c>,
/// <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the same parameter fields, the same
/// <c>prepare()</c> body and the same getters/setters, in the same order.
/// </para>
/// <para>
/// Type substitutions: <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>int</c>/<c>String</c> stay
/// <see cref="int"/>/<see cref="string"/>?. <c>SvrProcess.getParameterAsInt/String/Timestamp(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/>/<see cref="SvrProcess.GetParameterAsString(string)"/>/
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>, and <c>getParameterToAsTimestamp(DATEACCT)</c> →
/// <see cref="SvrProcess.GetParameterToAsTimestamp(string)"/>; <c>prepare()</c> overrides the abstract template method
/// <see cref="SvrProcess.Prepare"/>. Java's <c>private static final</c>/<c>public static final</c> constants become
/// <c>const</c> fields with the Java values unchanged, and Java's <c>public static final</c> process-id/value/name getters
/// become static methods of the same (Pascal-cased) names.
/// </para>
/// <para>
/// <b>Concrete class.</b> The Java concrete <c>FinStatement</c> — the <c>doIt()</c> implementation that consumes these
/// parameters — exists on disk (<c>base/src/org/compiere/report/FinStatement.java</c>, 12,238 bytes) but is <b>not
/// ported</b>; <c>Compiere\Report</c> currently holds only <c>FinReport</c>, <c>FinReport.PartB</c> and
/// <c>TrialBalance</c>. The abstract class is therefore ported with every generated member: the concrete class is its
/// only consumer, so all getters/setters are kept here (they are not unused members of the generated contract, they are
/// simply not yet called). When <c>FinStatement</c> is ported it can derive from this class unchanged.
/// </para>
/// <para>
/// This mirrors the established pattern of the ported <c>FinReportAbstract</c> (staged as
/// <c>Compiere\Model\Stage10\FinReportAbstract.cs</c>, namespace <c>Compiere.Report</c>): the generated class is
/// reproduced completely rather than inlined into its consumer, so a concrete process can derive from it directly. The
/// concrete local class of that pair (<c>FinReport</c>) still carries a temporary inlined copy and can rebase onto
/// <c>FinReportAbstract</c>; <c>FinStatement</c> is not ported at all, so there is nothing to inline here.
/// </para>
/// <para>
/// <b>doIt().</b> Java's abstract class declares no <c>doIt()</c> — the concrete process supplies it — so this class
/// overrides only <c>prepare()</c>, exactly like the Java source (an abstract class may leave
/// <see cref="SvrProcess.DoIt"/> unimplemented).
/// </para>
/// <para>Omitted Java members: none (<c>serialVersionUID</c> does not exist: no Java serialization in the port).</para>
/// </remarks>
public abstract class FinStatementAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "FinStatement";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Statement of Accounts";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 204;

    /// <summary>Parameter Name for Accounting Schema.</summary>
    public const string C_ACCTSCHEMA_ID = "C_AcctSchema_ID";

    /// <summary>Parameter Name for Posting Type.</summary>
    public const string POSTINGTYPE = "PostingType";

    /// <summary>Parameter Name for Period.</summary>
    public const string C_PERIOD_ID = "C_Period_ID";

    /// <summary>Parameter Name for Account Date.</summary>
    public const string DATEACCT = "DateAcct";

    /// <summary>Parameter Name for Organization.</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Account.</summary>
    public const string ACCOUNT_ID = "Account_ID";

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

    /// <summary>Parameter Name for Reporting Hierarchy.</summary>
    public const string PA_HIERARCHY_ID = "PA_Hierarchy_ID";

    /// <summary>Parameter Name for Account Type.</summary>
    public const string ACCOUNTTYPE = "AccountType";

    /// <summary>Parameter Value for Accounting Schema.</summary>
    private int acctSchemaId;

    /// <summary>Parameter Value for Posting Type.</summary>
    private string? postingType;

    /// <summary>Parameter Value for Period.</summary>
    private int periodId;

    /// <summary>Parameter Value for Account Date.</summary>
    private DateTime? dateAcct;

    /// <summary>Parameter Value for Account Date(To).</summary>
    private DateTime? dateAcctTo;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Account.</summary>
    private int accountId;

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

    /// <summary>Parameter Value for Reporting Hierarchy.</summary>
    private int hierarchyId;

    /// <summary>Parameter Value for Account Type.</summary>
    private string? accountType;

    /// <inheritdoc />
    protected override void Prepare()
    {
        acctSchemaId = GetParameterAsInt(C_ACCTSCHEMA_ID);
        postingType = GetParameterAsString(POSTINGTYPE);
        periodId = GetParameterAsInt(C_PERIOD_ID);
        dateAcct = GetParameterAsTimestamp(DATEACCT);
        dateAcctTo = GetParameterToAsTimestamp(DATEACCT);
        orgId = GetParameterAsInt(AD_ORG_ID);
        accountId = GetParameterAsInt(ACCOUNT_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        productId = GetParameterAsInt(M_PRODUCT_ID);
        projectId = GetParameterAsInt(C_PROJECT_ID);
        activityId = GetParameterAsInt(C_ACTIVITY_ID);
        salesRegionId = GetParameterAsInt(C_SALESREGION_ID);
        campaignId = GetParameterAsInt(C_CAMPAIGN_ID);
        user1Id = GetParameterAsInt(USER1_ID);
        user2Id = GetParameterAsInt(USER2_ID);
        hierarchyId = GetParameterAsInt(PA_HIERARCHY_ID);
        accountType = GetParameterAsString(ACCOUNTTYPE);
    }

    /// <summary>Getter Parameter Value for Accounting Schema.</summary>
    /// <returns>Accounting schema id.</returns>
    protected int GetAcctSchemaId() => acctSchemaId;

    /// <summary>Setter Parameter Value for Accounting Schema.</summary>
    /// <param name="acctSchemaId">Accounting schema id.</param>
    protected void SetAcctSchemaId(int acctSchemaId) => this.acctSchemaId = acctSchemaId;

    /// <summary>Getter Parameter Value for Posting Type.</summary>
    /// <returns>Posting type.</returns>
    protected string? GetPostingType() => postingType;

    /// <summary>Setter Parameter Value for Posting Type.</summary>
    /// <param name="postingType">Posting type.</param>
    protected void SetPostingType(string? postingType) => this.postingType = postingType;

    /// <summary>Getter Parameter Value for Period.</summary>
    /// <returns>Period id.</returns>
    protected int GetPeriodId() => periodId;

    /// <summary>Setter Parameter Value for Period.</summary>
    /// <param name="periodId">Period id.</param>
    protected void SetPeriodId(int periodId) => this.periodId = periodId;

    /// <summary>Getter Parameter Value for Account Date.</summary>
    /// <returns>Account date.</returns>
    protected DateTime? GetDateAcct() => dateAcct;

    /// <summary>Setter Parameter Value for Account Date.</summary>
    /// <param name="dateAcct">Account date.</param>
    protected void SetDateAcct(DateTime? dateAcct) => this.dateAcct = dateAcct;

    /// <summary>Getter Parameter Value for Account Date(To).</summary>
    /// <returns>Account date (to).</returns>
    protected DateTime? GetDateAcctTo() => dateAcctTo;

    /// <summary>Setter Parameter Value for Account Date(To).</summary>
    /// <param name="dateAcctTo">Account date (to).</param>
    protected void SetDateAcctTo(DateTime? dateAcctTo) => this.dateAcctTo = dateAcctTo;

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization id.</returns>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    /// <param name="orgId">Organization id.</param>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

    /// <summary>Getter Parameter Value for Account.</summary>
    /// <returns>Account id.</returns>
    protected int GetAccountId() => accountId;

    /// <summary>Setter Parameter Value for Account.</summary>
    /// <param name="accountId">Account id.</param>
    protected void SetAccountId(int accountId) => this.accountId = accountId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    /// <returns>Business partner id.</returns>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    /// <param name="bPartnerId">Business partner id.</param>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for Product.</summary>
    /// <returns>Product id.</returns>
    protected int GetProductId() => productId;

    /// <summary>Setter Parameter Value for Product.</summary>
    /// <param name="productId">Product id.</param>
    protected void SetProductId(int productId) => this.productId = productId;

    /// <summary>Getter Parameter Value for Project.</summary>
    /// <returns>Project id.</returns>
    protected int GetProjectId() => projectId;

    /// <summary>Setter Parameter Value for Project.</summary>
    /// <param name="projectId">Project id.</param>
    protected void SetProjectId(int projectId) => this.projectId = projectId;

    /// <summary>Getter Parameter Value for Activity.</summary>
    /// <returns>Activity id.</returns>
    protected int GetActivityId() => activityId;

    /// <summary>Setter Parameter Value for Activity.</summary>
    /// <param name="activityId">Activity id.</param>
    protected void SetActivityId(int activityId) => this.activityId = activityId;

    /// <summary>Getter Parameter Value for Sales Region.</summary>
    /// <returns>Sales region id.</returns>
    protected int GetSalesRegionId() => salesRegionId;

    /// <summary>Setter Parameter Value for Sales Region.</summary>
    /// <param name="salesRegionId">Sales region id.</param>
    protected void SetSalesRegionId(int salesRegionId) => this.salesRegionId = salesRegionId;

    /// <summary>Getter Parameter Value for Campaign.</summary>
    /// <returns>Campaign id.</returns>
    protected int GetCampaignId() => campaignId;

    /// <summary>Setter Parameter Value for Campaign.</summary>
    /// <param name="campaignId">Campaign id.</param>
    protected void SetCampaignId(int campaignId) => this.campaignId = campaignId;

    /// <summary>Getter Parameter Value for User List 1.</summary>
    /// <returns>User list 1 id.</returns>
    protected int GetUser1Id() => user1Id;

    /// <summary>Setter Parameter Value for User List 1.</summary>
    /// <param name="user1Id">User list 1 id.</param>
    protected void SetUser1Id(int user1Id) => this.user1Id = user1Id;

    /// <summary>Getter Parameter Value for User List 2.</summary>
    /// <returns>User list 2 id.</returns>
    protected int GetUser2Id() => user2Id;

    /// <summary>Setter Parameter Value for User List 2.</summary>
    /// <param name="user2Id">User list 2 id.</param>
    protected void SetUser2Id(int user2Id) => this.user2Id = user2Id;

    /// <summary>Getter Parameter Value for Reporting Hierarchy.</summary>
    /// <returns>Reporting hierarchy id.</returns>
    protected int GetHierarchyId() => hierarchyId;

    /// <summary>Setter Parameter Value for Reporting Hierarchy.</summary>
    /// <param name="hierarchyId">Reporting hierarchy id.</param>
    protected void SetHierarchyId(int hierarchyId) => this.hierarchyId = hierarchyId;

    /// <summary>Getter Parameter Value for Account Type.</summary>
    /// <returns>Account type.</returns>
    protected string? GetAccountType() => accountType;

    /// <summary>Setter Parameter Value for Account Type.</summary>
    /// <param name="accountType">Account type.</param>
    protected void SetAccountType(string? accountType) => this.accountType = accountType;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    /// <returns>Process id.</returns>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    /// <returns>Process value.</returns>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    /// <returns>Process name.</returns>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
