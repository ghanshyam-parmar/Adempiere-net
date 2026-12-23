using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Material Return Create From Return Order).
/// Port of <c>org.spin.process.InOutRMACreateFromAbstract</c> (67 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>getParameterAsInt</c> → the ported <c>SvrProcess.GetParameterAsInt</c>.</para>
/// <para>The Java parameter-name constant is <c>public static final String</c> and is kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class InOutRMACreateFromAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_InOutCreateFromRMA";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Material Return Create From Return Order";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54325;

    /// <summary>Parameter Name for Locator.</summary>
    public const string M_LOCATOR_ID = "M_Locator_ID";

    /// <summary>Parameter Value for Locator.</summary>
    private int locatorId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        locatorId = GetParameterAsInt(M_LOCATOR_ID);
    }

    /// <summary>Getter Parameter Value for Locator.</summary>
    protected int GetLocatorId() => locatorId;

    /// <summary>Setter Parameter Value for Locator.</summary>
    protected void SetLocatorId(int locatorId) => this.locatorId = locatorId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
