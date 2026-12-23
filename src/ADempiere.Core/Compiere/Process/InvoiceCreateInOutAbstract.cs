namespace Compiere.Process;

/// <summary>
/// Generated Process for (Generate Receipt from Invoice).
/// Port of <c>org.compiere.process.InvoiceCreateInOutAbstract</c> (67 Java lines).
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
public abstract class InvoiceCreateInOutAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_Invoice_CreateInOut";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Generate Receipt from Invoice";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 142;

    /// <summary>Parameter Name for Warehouse.</summary>
    public const string M_WAREHOUSE_ID = "M_Warehouse_ID";

    /// <summary>Parameter Value for Warehouse.</summary>
    private int warehouseId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        warehouseId = GetParameterAsInt(M_WAREHOUSE_ID);
    }

    /// <summary>Getter Parameter Value for Warehouse.</summary>
    /// <returns>Warehouse id.</returns>
    protected int GetWarehouseId() => warehouseId;

    /// <summary>Setter Parameter Value for Warehouse.</summary>
    /// <param name="warehouseId">Warehouse id.</param>
    protected void SetWarehouseId(int warehouseId) => this.warehouseId = warehouseId;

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
