namespace Compiere.Process;

/// <summary>
/// Generated Process for (Apply migration).
/// Port of <c>org.compiere.process.MigrationApplyAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constant, the
/// same parameter field, the same <c>prepare()</c> body and the same getter/setter, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>boolean</c> → <see cref="bool"/>; the Java <c>isForce()</c> getter keeps its name, Pascal-cased
/// (<c>IsForce()</c>), exactly as the ported siblings map <c>isXxx()</c>.</item>
/// <item><c>SvrProcess.getParameterAsBoolean(name)</c> → <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c> parameter-name
/// constant become <c>const</c> fields with the Java values unchanged; the Java <c>public static final</c> identity
/// getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class MigrationApplyAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "AD_Migration Apply";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Apply migration";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53173;

    /// <summary>Parameter Name for Force.</summary>
    public const string ISFORCE = "IsForce";

    /// <summary>Parameter Value for Force.</summary>
    private bool isForce;

    /// <inheritdoc />
    protected override void Prepare()
    {
        isForce = GetParameterAsBoolean(ISFORCE);
    }

    /// <summary>Getter Parameter Value for Force.</summary>
    /// <returns>Whether apply is forced.</returns>
    protected bool IsForce() => isForce;

    /// <summary>Setter Parameter Value for Force.</summary>
    /// <param name="isForce">Whether apply is forced.</param>
    protected void SetIsForce(bool isForce) => this.isForce = isForce;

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
