namespace Compiere.Process;

/// <summary>
/// Generated Process for (Update Quantity).
/// Port of <c>org.compiere.process.InventoryCountUpdateAbstract</c> (82 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>String</c> → <see cref="string"/>? because the Java parameter value is unset until <c>prepare()</c> reads it
/// (Java allows <see langword="null"/>); <c>boolean</c> stays <see cref="bool"/>.</item>
/// <item><c>SvrProcess.getParameterAsString/Boolean(name)</c> →
/// <see cref="SvrProcess.GetParameterAsString(string)"/> /
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and parameter-name constants become
/// <c>const</c> fields with the Java values unchanged (unlike most generated siblings this class declares its
/// parameter names private, so they stay private); the Java <c>public static final</c> identity getters become static
/// methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class InventoryCountUpdateAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "M_Inventory Update";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Update Quantity";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 106;

    /// <summary>Parameter Name for Set Inventory Count to.</summary>
    private const string INVENTORYCOUNTSET = "InventoryCountSet";

    /// <summary>Parameter Name for Is Update Count Qty.</summary>
    private const string ISUPDATECOUNTQTY = "IsUpdateCountQty";

    /// <summary>Parameter Value for Set Inventory Count to.</summary>
    private string? inventoryCountSet;

    /// <summary>Parameter Value for Is Update Count Qty.</summary>
    private bool isUpdateCountQty;

    /// <inheritdoc />
    protected override void Prepare()
    {
        inventoryCountSet = GetParameterAsString(INVENTORYCOUNTSET);
        isUpdateCountQty = GetParameterAsBoolean(ISUPDATECOUNTQTY);
    }

    /// <summary>Getter Parameter Value for Set Inventory Count to.</summary>
    /// <returns>Set inventory count to.</returns>
    protected string? GetInventoryCountSet() => inventoryCountSet;

    /// <summary>Setter Parameter Value for Set Inventory Count to.</summary>
    /// <param name="inventoryCountSet">Set inventory count to.</param>
    protected void SetInventoryCountSet(string? inventoryCountSet) => this.inventoryCountSet = inventoryCountSet;

    /// <summary>Getter Parameter Value for Is Update Count Qty.</summary>
    /// <returns>Whether the count quantity is updated.</returns>
    protected bool IsUpdateCountQty() => isUpdateCountQty;

    /// <summary>Setter Parameter Value for Is Update Count Qty.</summary>
    /// <param name="isUpdateCountQty">Whether the count quantity is updated.</param>
    protected void SetIsUpdateCountQty(bool isUpdateCountQty) => this.isUpdateCountQty = isUpdateCountQty;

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
