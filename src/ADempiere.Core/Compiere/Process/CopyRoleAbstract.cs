namespace Compiere.Process;

/// <summary>
/// Generated Process for (Copy Role).
/// Port of <c>org.compiere.process.CopyRoleAbstract</c> (112 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/> (Java <c>int</c>).</item>
/// <item><c>SvrProcess.getParameterAsInt(name)</c> → <see cref="SvrProcess.GetParameterAsInt(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class CopyRoleAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "CopyRole";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Copy Role";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 50010;

    /// <summary>Parameter Name for Role From.</summary>
    public const string AD_ROLE_ID = "AD_Role_ID";

    /// <summary>Parameter Name for Role To.</summary>
    public const string AD_ROLE_TO_ID = "AD_Role_To_ID";

    /// <summary>Parameter Name for Client.</summary>
    public const string AD_CLIENT_ID = "AD_Client_ID";

    /// <summary>Parameter Name for Organization.</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Value for Role From.</summary>
    private int roleId;

    /// <summary>Parameter Value for Role To.</summary>
    private int roleToId;

    /// <summary>Parameter Value for Client.</summary>
    private int clientId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        roleId = GetParameterAsInt(AD_ROLE_ID);
        roleToId = GetParameterAsInt(AD_ROLE_TO_ID);
        clientId = GetParameterAsInt(AD_CLIENT_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
    }

    /// <summary>Getter Parameter Value for Role From.</summary>
    /// <returns>Source role id.</returns>
    protected int GetRoleId() => roleId;

    /// <summary>Setter Parameter Value for Role From.</summary>
    /// <param name="roleId">Source role id.</param>
    protected void SetRoleId(int roleId) => this.roleId = roleId;

    /// <summary>Getter Parameter Value for Role To.</summary>
    /// <returns>Target role id.</returns>
    protected int GetRoleToId() => roleToId;

    /// <summary>Setter Parameter Value for Role To.</summary>
    /// <param name="roleToId">Target role id.</param>
    protected void SetRoleToId(int roleToId) => this.roleToId = roleToId;

    /// <summary>Getter Parameter Value for Client.</summary>
    /// <returns>Client id.</returns>
    protected int GetClientId() => clientId;

    /// <summary>Setter Parameter Value for Client.</summary>
    /// <param name="clientId">Client id.</param>
    protected void SetClientId(int clientId) => this.clientId = clientId;

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization id.</returns>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    /// <param name="orgId">Organization id.</param>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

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
