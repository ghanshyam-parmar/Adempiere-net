namespace Compiere.Process;

/// <summary>
/// Generated Process for (Create Tax Declaration).
/// Port of <c>org.compiere.process.TaxDeclarationCreateAbstract</c> (97 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>boolean</c> stays <see cref="bool"/> (Y/N parameter flags are read as booleans by the Java helper).</item>
/// <item><c>SvrProcess.getParameterAsBoolean(name)</c> → <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class TaxDeclarationCreateAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_TaxDeclaration Create";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Tax Declaration";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 336;

    /// <summary>Parameter Name for Delete old/existing records.</summary>
    public const string DELETEOLD = "DeleteOld";

    /// <summary>Parameter Name for UseDateAcct.</summary>
    public const string USEDATEACCT = "UseDateAcct";

    /// <summary>Parameter Name for OnlyPosted.</summary>
    public const string ONLYPOSTED = "OnlyPosted";

    /// <summary>Parameter Value for Delete old/existing records.</summary>
    private bool isDeleteOld;

    /// <summary>Parameter Value for UseDateAcct.</summary>
    private bool isUseDateAcct;

    /// <summary>Parameter Value for OnlyPosted.</summary>
    private bool isOnlyPosted;

    /// <inheritdoc />
    protected override void Prepare()
    {
        isDeleteOld = GetParameterAsBoolean(DELETEOLD);
        isUseDateAcct = GetParameterAsBoolean(USEDATEACCT);
        isOnlyPosted = GetParameterAsBoolean(ONLYPOSTED);
    }

    /// <summary>Getter Parameter Value for Delete old/existing records.</summary>
    /// <returns>Whether old/existing records are deleted.</returns>
    protected bool IsDeleteOld() => isDeleteOld;

    /// <summary>Setter Parameter Value for Delete old/existing records.</summary>
    /// <param name="isDeleteOld">Whether old/existing records are deleted.</param>
    protected void SetDeleteOld(bool isDeleteOld) => this.isDeleteOld = isDeleteOld;

    /// <summary>Getter Parameter Value for UseDateAcct.</summary>
    /// <returns>Whether the account date is used.</returns>
    protected bool IsUseDateAcct() => isUseDateAcct;

    /// <summary>Setter Parameter Value for UseDateAcct.</summary>
    /// <param name="isUseDateAcct">Whether the account date is used.</param>
    protected void SetUseDateAcct(bool isUseDateAcct) => this.isUseDateAcct = isUseDateAcct;

    /// <summary>Getter Parameter Value for OnlyPosted.</summary>
    /// <returns>Whether only posted records are used.</returns>
    protected bool IsOnlyPosted() => isOnlyPosted;

    /// <summary>Setter Parameter Value for OnlyPosted.</summary>
    /// <param name="isOnlyPosted">Whether only posted records are used.</param>
    protected void SetOnlyPosted(bool isOnlyPosted) => this.isOnlyPosted = isOnlyPosted;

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
