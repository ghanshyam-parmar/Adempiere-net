using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Delete Temporary Tables).
/// Port of <c>org.spin.process.DeleteTemporaryTablesAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsInt(String)</c> → <see cref="SvrProcess.GetParameterAsInt"/>. The generated
/// <c>private static final</c> constants become <see langword="const"/>, the parameter-name constant stays
/// <see langword="public"/> <see langword="const"/> and the Java static getters become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// <para>Getter/setter pair for the parameter value is kept verbatim, including the generated
/// <c>setKeepLogDays</c> → <see cref="SetKeepLogDays"/>.</para>
/// </remarks>
public abstract class DeleteTemporaryTablesAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "DeleteTemporaryTables";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Delete Temporary Tables";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54407;

    /// <summary>Parameter Name for Days to keep Log.</summary>
    public const string KEEPLOGDAYS = "KeepLogDays";

    /// <summary>Parameter Value for Days to keep Log.</summary>
    private int keepLogDays;

    /// <inheritdoc />
    protected override void Prepare()
    {
        keepLogDays = GetParameterAsInt(KEEPLOGDAYS);
    }

    /// <summary>Getter Parameter Value for Days to keep Log.</summary>
    protected int GetKeepLogDays() => keepLogDays;

    /// <summary>Setter Parameter Value for Days to keep Log.</summary>
    protected void SetKeepLogDays(int keepLogDays) => this.keepLogDays = keepLogDays;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
