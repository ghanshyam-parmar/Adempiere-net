namespace Compiere.Process;

/// <summary>
/// Generated Process for (Generate Token for Third Party Access).
/// Port of <c>org.spin.process.GenerateTokenForThirdPartyAccessAbstract</c> (97 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para><b>Staged provenance</b>: the Java source lives in package <c>org.spin.process</c>; this batch stages every
/// generated abstract class under <c>Compiere.Process</c> / <c>Compiere\Process\Staging</c> as instructed.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>boolean</c> stays <see cref="bool"/> (Y/N parameter flag).</item>
/// <item><c>SvrProcess.getParameterAsInt/Boolean(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> and the <c>import org.compiere.process.SvrProcess</c> line (no
/// Java serialization; <see cref="SvrProcess"/> is in the same namespace). None else in this class.</para>
/// </remarks>
public abstract class GenerateTokenForThirdPartyAccessAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "GenerateTokenForThirdPartyAccess";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Generate Token for Third Party Access";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54462;

    /// <summary>Parameter Name for User/Contact.</summary>
    public const string AD_USER_ID = "AD_User_ID";

    /// <summary>Parameter Name for Role.</summary>
    public const string AD_ROLE_ID = "AD_Role_ID";

    /// <summary>Parameter Name for Revoke All Tokens.</summary>
    public const string ISREVOKEALLTOKENS = "IsRevokeAllTokens";

    /// <summary>Parameter Value for User/Contact.</summary>
    private int userId;

    /// <summary>Parameter Value for Role.</summary>
    private int roleId;

    /// <summary>Parameter Value for Revoke All Tokens.</summary>
    private bool isRevokeAllTokens;

    /// <inheritdoc />
    protected override void Prepare()
    {
        userId = GetParameterAsInt(AD_USER_ID);
        roleId = GetParameterAsInt(AD_ROLE_ID);
        isRevokeAllTokens = GetParameterAsBoolean(ISREVOKEALLTOKENS);
    }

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

    /// <summary>Getter Parameter Value for Revoke All Tokens.</summary>
    /// <returns>Whether all tokens are revoked.</returns>
    protected bool IsRevokeAllTokens() => isRevokeAllTokens;

    /// <summary>Setter Parameter Value for Revoke All Tokens.</summary>
    /// <param name="isRevokeAllTokens">Whether all tokens are revoked.</param>
    protected void SetIsRevokeAllTokens(bool isRevokeAllTokens) => this.isRevokeAllTokens = isRevokeAllTokens;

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
