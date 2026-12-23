namespace Compiere.Process;

/// <summary>
/// Generated Process for (SB_C_Order_Process).
/// Port of <c>org.compiere.process.OrderBatchProcessAbstract</c> (65 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constant, the
/// same parameter field, the same <c>prepare()</c> body and the same getter/setter, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>String</c> → <see cref="string"/>? because the Java parameter value is unset until <c>prepare()</c> reads it
/// (Java allows <see langword="null"/>).</item>
/// <item><c>SvrProcess.getParameterAsString(name)</c> → <see cref="SvrProcess.GetParameterAsString(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c> parameter-name
/// constant become <c>const</c> fields with the Java values unchanged; the Java <c>public static final</c> identity
/// getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class OrderBatchProcessAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SB_C_Order_Process";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "SB_C_Order_Process";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53924;

    /// <summary>Parameter Name for Document Action.</summary>
    public const string DOCACTION = "DocAction";

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <inheritdoc />
    protected override void Prepare()
    {
        docAction = GetParameterAsString(DOCACTION);
    }

    /// <summary>Getter Parameter Value for Document Action.</summary>
    /// <returns>Document action.</returns>
    protected string? GetDocAction() => docAction;

    /// <summary>Setter Parameter Value for Document Action.</summary>
    /// <param name="docAction">Document action.</param>
    protected void SetDocAction(string? docAction) => this.docAction = docAction;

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
