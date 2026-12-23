using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Order (RMA) Create From Invoice).
/// Port of <c>org.spin.process.OrderRMACreateFromInvoiceAbstract</c> (52 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; the generated <c>prepare()</c> is empty, so the override is empty.</para>
/// <para>The process id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class OrderRMACreateFromInvoiceAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_OrderCreateFromInvoice";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Order (RMA) Create From Invoice";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54365;

    /// <inheritdoc />
    protected override void Prepare()
    {
    }

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
