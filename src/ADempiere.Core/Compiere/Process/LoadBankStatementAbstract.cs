namespace Compiere.Process;

/// <summary>
/// Generated Process for (Load Bank Statement).
/// Port of <c>org.compiere.process.LoadBankStatementAbstract</c> (82 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>String</c> → <see cref="string"/>? because the Java parameter
/// value is unset until <c>prepare()</c> reads it (Java allows <see langword="null"/>).</item>
/// <item><c>SvrProcess.getParameterAsInt/String(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsString(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class LoadBankStatementAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "Load_BankStatement";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Load Bank Statement";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 247;

    /// <summary>Parameter Name for Bank Statement Loader.</summary>
    public const string C_BANKSTATEMENTLOADER_ID = "C_BankStatementLoader_ID";

    /// <summary>Parameter Name for File Name.</summary>
    public const string FILENAME = "FileName";

    /// <summary>Parameter Value for Bank Statement Loader.</summary>
    private int bankStatementLoaderId;

    /// <summary>Parameter Value for File Name.</summary>
    private string? fileName;

    /// <inheritdoc />
    protected override void Prepare()
    {
        bankStatementLoaderId = GetParameterAsInt(C_BANKSTATEMENTLOADER_ID);
        fileName = GetParameterAsString(FILENAME);
    }

    /// <summary>Getter Parameter Value for Bank Statement Loader.</summary>
    /// <returns>Bank statement loader id.</returns>
    protected int GetBankStatementLoaderId() => bankStatementLoaderId;

    /// <summary>Setter Parameter Value for Bank Statement Loader.</summary>
    /// <param name="bankStatementLoaderId">Bank statement loader id.</param>
    protected void SetBankStatementLoaderId(int bankStatementLoaderId)
        => this.bankStatementLoaderId = bankStatementLoaderId;

    /// <summary>Getter Parameter Value for File Name.</summary>
    /// <returns>File name.</returns>
    protected string? GetFileName() => fileName;

    /// <summary>Setter Parameter Value for File Name.</summary>
    /// <param name="fileName">File name.</param>
    protected void SetFileName(string? fileName) => this.fileName = fileName;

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
