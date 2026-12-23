namespace Compiere.Process;

/// <summary>
/// Generated Process for (Role Access Update).
/// Port of <c>org.compiere.process.RoleAccessUpdateAbstract</c> (84 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> field → <see cref="decimal"/>? (the Java field is a <c>BigDecimal</c> that can be
/// unset); the Java cast <c>(BigDecimal) getParameter(AD_ROLE_ID)</c> →
/// <see cref="SvrProcess.GetParameterAsBigDecimal(string)"/>.</item>
/// <item>The Java role getter returns <c>roleId.intValue()</c> (which truncates) and <c>-1</c> when the value is
/// <see langword="null"/>; the port keeps both with a pattern test (<c>roleId is decimal value ? (int)value : -1</c>),
/// so the nullable field is pattern-tested rather than dereferenced. The setter keeps Java's
/// <c>BigDecimal.valueOf(roleId)</c> by assigning the <see cref="int"/> to the <see cref="decimal"/>? field.</item>
/// <item><c>SvrProcess.getParameterAsInt(name)</c> → <see cref="SvrProcess.GetParameterAsInt(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class RoleAccessUpdateAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "AD_Role_AccessUpdate";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Role Access Update";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 295;

    /// <summary>Parameter Name for Client.</summary>
    public const string AD_CLIENT_ID = "AD_Client_ID";

    /// <summary>Parameter Name for Role.</summary>
    public const string AD_ROLE_ID = "AD_Role_ID";

    /// <summary>Parameter Value for Client.</summary>
    private int clientId;

    /// <summary>Parameter Value for Role (Java <c>BigDecimal</c>).</summary>
    private decimal? roleId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        clientId = GetParameterAsInt(AD_CLIENT_ID);
        roleId = GetParameterAsBigDecimal(AD_ROLE_ID);
    }

    /// <summary>Getter Parameter Value for Client.</summary>
    /// <returns>Client id.</returns>
    protected int GetClientId() => clientId;

    /// <summary>Setter Parameter Value for Client.</summary>
    /// <param name="clientId">Client id.</param>
    protected void SetClientId(int clientId) => this.clientId = clientId;

    /// <summary>Getter Parameter Value for Role.</summary>
    /// <returns>Role id, or -1 when no role was passed.</returns>
    protected int GetRoleId() => roleId is decimal value ? (int)value : -1;

    /// <summary>Setter Parameter Value for Role.</summary>
    /// <param name="roleId">Role id.</param>
    protected void SetRoleId(int roleId) => this.roleId = roleId;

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
