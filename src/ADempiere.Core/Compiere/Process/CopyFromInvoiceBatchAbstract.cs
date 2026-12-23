namespace Compiere.Process;

/// <summary>
/// Generated Process for (Copy Lines).
/// Port of <c>org.compiere.process.CopyFromInvoiceBatchAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constant, the
/// same parameter field, the same <c>prepare()</c> body and the same getter/setter, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/> (Java <c>int</c>).</item>
/// <item><c>SvrProcess.getParameterAsInt(name)</c> → <see cref="SvrProcess.GetParameterAsInt(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c> parameter-name
/// constant become <c>const</c> fields with the Java values unchanged; the Java <c>public static final</c> identity
/// getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class CopyFromInvoiceBatchAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_InvoiceBatch CopyFrom";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Copy Lines";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54181;

    /// <summary>Parameter Name for Invoice Batch.</summary>
    public const string C_INVOICEBATCH_ID = "C_InvoiceBatch_ID";

    /// <summary>Parameter Value for Invoice Batch.</summary>
    private int invoiceBatchId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        invoiceBatchId = GetParameterAsInt(C_INVOICEBATCH_ID);
    }

    /// <summary>Getter Parameter Value for Invoice Batch.</summary>
    /// <returns>Invoice batch id.</returns>
    protected int GetInvoiceBatchId() => invoiceBatchId;

    /// <summary>Setter Parameter Value for Invoice Batch.</summary>
    /// <param name="invoiceBatchId">Invoice batch id.</param>
    protected void SetInvoiceBatchId(int invoiceBatchId) => this.invoiceBatchId = invoiceBatchId;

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
