using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Close Expired Sessions).
/// Port of <c>org.spin.process.CloseExpiredSessionsAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsInt(String)</c> → <see cref="SvrProcess.GetParameterAsInt"/>. The generated
/// <c>private static final</c> constants become <see langword="const"/>, the parameter-name constant stays
/// <see langword="public"/> <see langword="const"/> and the Java static getters become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// <para>Getter/setter pair for the parameter value is kept verbatim, including the generated
/// <c>setTimeout</c> → <see cref="SetTimeout"/>.</para>
/// </remarks>
public abstract class CloseExpiredSessionsAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "CloseExpiredSessions";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Close Expired Sessions";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54408;

    /// <summary>Parameter Name for Timeout.</summary>
    public const string TIMEOUT = "Timeout";

    /// <summary>Parameter Value for Timeout.</summary>
    private int timeout;

    /// <inheritdoc />
    protected override void Prepare()
    {
        timeout = GetParameterAsInt(TIMEOUT);
    }

    /// <summary>Getter Parameter Value for Timeout.</summary>
    protected int GetTimeout() => timeout;

    /// <summary>Setter Parameter Value for Timeout.</summary>
    protected void SetTimeout(int timeout) => this.timeout = timeout;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
