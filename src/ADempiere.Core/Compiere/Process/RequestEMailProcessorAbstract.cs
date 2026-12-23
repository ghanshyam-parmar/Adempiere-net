namespace Compiere.Process;

/// <summary>
/// Generated Process for (Request EMail Processor).
/// Port of <c>org.compiere.process.RequestEMailProcessorAbstract</c> (247 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>String</c> → <see cref="string"/>? because the Java parameter
/// values are unset until <c>prepare()</c> reads them (Java allows <see langword="null"/>).</item>
/// <item><c>SvrProcess.getParameterAsInt/String(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> / <see cref="SvrProcess.GetParameterAsString(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c> parameter-name
/// constants become <c>const</c> fields with the Java values unchanged; the Java <c>public static final</c> identity
/// getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port).</para>
/// </remarks>
public abstract class RequestEMailProcessorAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "Request EMail Processor";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Request EMail Processor";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 50012;

    /// <summary>Parameter Name for EMail Configuration.</summary>
    public const string AD_EMAILCONFIG_ID = "AD_EMailConfig_ID";

    /// <summary>Parameter Name for IMAP User.</summary>
    public const string REQUESTUSER = "RequestUser";

    /// <summary>Parameter Name for IMAP Password.</summary>
    public const string REQUESTUSERPW = "RequestUserPW";

    /// <summary>Parameter Name for Request Folder.</summary>
    public const string REQUESTFOLDER = "RequestFolder";

    /// <summary>Parameter Name for Inbox Folder.</summary>
    public const string INBOXFOLDER = "InboxFolder";

    /// <summary>Parameter Name for Error Folder.</summary>
    public const string ERRORFOLDER = "ErrorFolder";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for User/Contact.</summary>
    public const string AD_USER_ID = "AD_User_ID";

    /// <summary>Parameter Name for Role.</summary>
    public const string AD_ROLE_ID = "AD_Role_ID";

    /// <summary>Parameter Name for Sales Representative.</summary>
    public const string SALESREP_ID = "SalesRep_ID";

    /// <summary>Parameter Name for Request Type.</summary>
    public const string R_REQUESTTYPE_ID = "R_RequestType_ID";

    /// <summary>Parameter Name for User Importance.</summary>
    public const string PRIORITYRULE = "PriorityRule";

    /// <summary>Parameter Name for Confidentiality.</summary>
    public const string CONFIDENTIALTYPE = "ConfidentialType";

    /// <summary>Parameter Value for EMail Configuration.</summary>
    private int eMailConfigId;

    /// <summary>Parameter Value for IMAP User.</summary>
    private string? requestUser;

    /// <summary>Parameter Value for IMAP Password.</summary>
    private string? requestUserPW;

    /// <summary>Parameter Value for Request Folder.</summary>
    private string? requestFolder;

    /// <summary>Parameter Value for Inbox Folder.</summary>
    private string? inboxFolder;

    /// <summary>Parameter Value for Error Folder.</summary>
    private string? errorFolder;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for User/Contact.</summary>
    private int userId;

    /// <summary>Parameter Value for Role.</summary>
    private int roleId;

    /// <summary>Parameter Value for Sales Representative.</summary>
    private int salesRepId;

    /// <summary>Parameter Value for Request Type.</summary>
    private int requestTypeId;

    /// <summary>Parameter Value for User Importance.</summary>
    private string? priorityRule;

    /// <summary>Parameter Value for Confidentiality.</summary>
    private string? confidentialType;

    /// <inheritdoc />
    protected override void Prepare()
    {
        eMailConfigId = GetParameterAsInt(AD_EMAILCONFIG_ID);
        requestUser = GetParameterAsString(REQUESTUSER);
        requestUserPW = GetParameterAsString(REQUESTUSERPW);
        requestFolder = GetParameterAsString(REQUESTFOLDER);
        inboxFolder = GetParameterAsString(INBOXFOLDER);
        errorFolder = GetParameterAsString(ERRORFOLDER);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        userId = GetParameterAsInt(AD_USER_ID);
        roleId = GetParameterAsInt(AD_ROLE_ID);
        salesRepId = GetParameterAsInt(SALESREP_ID);
        requestTypeId = GetParameterAsInt(R_REQUESTTYPE_ID);
        priorityRule = GetParameterAsString(PRIORITYRULE);
        confidentialType = GetParameterAsString(CONFIDENTIALTYPE);
    }

    /// <summary>Getter Parameter Value for EMail Configuration.</summary>
    /// <returns>EMail configuration id.</returns>
    protected int GetEMailConfigId() => eMailConfigId;

    /// <summary>Setter Parameter Value for EMail Configuration.</summary>
    /// <param name="eMailConfigId">EMail configuration id.</param>
    protected void SetEMailConfigId(int eMailConfigId) => this.eMailConfigId = eMailConfigId;

    /// <summary>Getter Parameter Value for IMAP User.</summary>
    /// <returns>IMAP user.</returns>
    protected string? GetRequestUser() => requestUser;

    /// <summary>Setter Parameter Value for IMAP User.</summary>
    /// <param name="requestUser">IMAP user.</param>
    protected void SetRequestUser(string? requestUser) => this.requestUser = requestUser;

    /// <summary>Getter Parameter Value for IMAP Password.</summary>
    /// <returns>IMAP password.</returns>
    protected string? GetRequestUserPW() => requestUserPW;

    /// <summary>Setter Parameter Value for IMAP Password.</summary>
    /// <param name="requestUserPW">IMAP password.</param>
    protected void SetRequestUserPW(string? requestUserPW) => this.requestUserPW = requestUserPW;

    /// <summary>Getter Parameter Value for Request Folder.</summary>
    /// <returns>Request folder.</returns>
    protected string? GetRequestFolder() => requestFolder;

    /// <summary>Setter Parameter Value for Request Folder.</summary>
    /// <param name="requestFolder">Request folder.</param>
    protected void SetRequestFolder(string? requestFolder) => this.requestFolder = requestFolder;

    /// <summary>Getter Parameter Value for Inbox Folder.</summary>
    /// <returns>Inbox folder.</returns>
    protected string? GetInboxFolder() => inboxFolder;

    /// <summary>Setter Parameter Value for Inbox Folder.</summary>
    /// <param name="inboxFolder">Inbox folder.</param>
    protected void SetInboxFolder(string? inboxFolder) => this.inboxFolder = inboxFolder;

    /// <summary>Getter Parameter Value for Error Folder.</summary>
    /// <returns>Error folder.</returns>
    protected string? GetErrorFolder() => errorFolder;

    /// <summary>Setter Parameter Value for Error Folder.</summary>
    /// <param name="errorFolder">Error folder.</param>
    protected void SetErrorFolder(string? errorFolder) => this.errorFolder = errorFolder;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    /// <returns>Business partner id.</returns>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    /// <param name="bPartnerId">Business partner id.</param>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for User/Contact.</summary>
    /// <returns>User id.</returns>
    protected int GetUserId() => userId;

    /// <summary>Setter Parameter Value for User/Contact.</summary>
    /// <param name="userId">User id.</param>
    protected void SetUserId(int userId) => this.userId = userId;

    /// <summary>Getter Parameter Value for Role.</summary>
    /// <returns>Role id.</returns>
    protected int GetRoleId() => roleId;

    /// <summary>Setter Parameter Value for Role.</summary>
    /// <param name="roleId">Role id.</param>
    protected void SetRoleId(int roleId) => this.roleId = roleId;

    /// <summary>Getter Parameter Value for Sales Representative.</summary>
    /// <returns>Sales representative id.</returns>
    protected int GetSalesRepId() => salesRepId;

    /// <summary>Setter Parameter Value for Sales Representative.</summary>
    /// <param name="salesRepId">Sales representative id.</param>
    protected void SetSalesRepId(int salesRepId) => this.salesRepId = salesRepId;

    /// <summary>Getter Parameter Value for Request Type.</summary>
    /// <returns>Request type id.</returns>
    protected int GetRequestTypeId() => requestTypeId;

    /// <summary>Setter Parameter Value for Request Type.</summary>
    /// <param name="requestTypeId">Request type id.</param>
    protected void SetRequestTypeId(int requestTypeId) => this.requestTypeId = requestTypeId;

    /// <summary>Getter Parameter Value for User Importance.</summary>
    /// <returns>Priority rule.</returns>
    protected string? GetPriorityRule() => priorityRule;

    /// <summary>Setter Parameter Value for User Importance.</summary>
    /// <param name="priorityRule">Priority rule.</param>
    protected void SetPriorityRule(string? priorityRule) => this.priorityRule = priorityRule;

    /// <summary>Getter Parameter Value for Confidentiality.</summary>
    /// <returns>Confidential type.</returns>
    protected string? GetConfidentialType() => confidentialType;

    /// <summary>Setter Parameter Value for Confidentiality.</summary>
    /// <param name="confidentialType">Confidential type.</param>
    protected void SetConfidentialType(string? confidentialType) => this.confidentialType = confidentialType;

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
