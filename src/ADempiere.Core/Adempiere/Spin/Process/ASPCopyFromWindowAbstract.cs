using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Copy From Customized Window).
/// Port of <c>org.spin.process.ASPCopyFromWindowAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsInt(String)</c> → <see cref="SvrProcess.GetParameterAsInt"/>. The generated
/// <c>private static final</c> constants become <see langword="const"/>, the parameter-name constant stays
/// <see langword="public"/> <see langword="const"/> and the Java static getters become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// <para>Getter/setter pair for the parameter value is kept verbatim, including the generated
/// <c>setLevelId</c> → <see cref="SetLevelId"/>.</para>
/// </remarks>
public abstract class ASPCopyFromWindowAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "ASPCopyFromCustomizedWindow";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Copy From Customized Window";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54566;

    /// <summary>Parameter Name for ASP Level.</summary>
    public const string ASP_LEVEL_ID = "ASP_Level_ID";

    /// <summary>Parameter Value for ASP Level.</summary>
    private int levelId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        levelId = GetParameterAsInt(ASP_LEVEL_ID);
    }

    /// <summary>Getter Parameter Value for ASP Level.</summary>
    protected int GetLevelId() => levelId;

    /// <summary>Setter Parameter Value for ASP Level.</summary>
    protected void SetLevelId(int levelId) => this.levelId = levelId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
