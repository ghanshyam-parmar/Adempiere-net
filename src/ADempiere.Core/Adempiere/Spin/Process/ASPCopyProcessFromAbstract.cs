using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Copy Process from other ASP).
/// Port of <c>org.spin.process.ASPCopyProcessFromAbstract</c> (52 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>; <c>prepare()</c> → <see cref="Prepare"/>. The
/// generated <c>private static final</c> constants become <see langword="const"/> and the Java static getters
/// <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c> become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// <para>This process declares no parameters, so <see cref="Prepare"/> is empty exactly as in Java.</para>
/// </remarks>
public abstract class ASPCopyProcessFromAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_ASPCopyFromProcess";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Copy Process from other ASP";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54409;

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
