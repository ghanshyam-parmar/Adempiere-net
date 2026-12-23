namespace Compiere.Process;

/// <summary>
/// Generated Process for (Create Package).
/// Port of <c>org.compiere.process.PackageCreateAbstract</c> (82 Java lines).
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
public abstract class PackageCreateAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "M_Package_Create";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Package";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 282;

    /// <summary>Parameter Name for Shipment/Receipt.</summary>
    public const string M_INOUT_ID = "M_InOut_ID";

    /// <summary>Parameter Name for Shipper.</summary>
    public const string M_SHIPPER_ID = "M_Shipper_ID";

    /// <summary>Parameter Value for Shipment/Receipt.</summary>
    private int inOutId;

    /// <summary>Parameter Value for Shipper.</summary>
    private int shipperId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        inOutId = GetParameterAsInt(M_INOUT_ID);
        shipperId = GetParameterAsInt(M_SHIPPER_ID);
    }

    /// <summary>Getter Parameter Value for Shipment/Receipt.</summary>
    /// <returns>Shipment/receipt id.</returns>
    protected int GetInOutId() => inOutId;

    /// <summary>Setter Parameter Value for Shipment/Receipt.</summary>
    /// <param name="inOutId">Shipment/receipt id.</param>
    protected void SetInOutId(int inOutId) => this.inOutId = inOutId;

    /// <summary>Getter Parameter Value for Shipper.</summary>
    /// <returns>Shipper id.</returns>
    protected int GetShipperId() => shipperId;

    /// <summary>Setter Parameter Value for Shipper.</summary>
    /// <param name="shipperId">Shipper id.</param>
    protected void SetShipperId(int shipperId) => this.shipperId = shipperId;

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
