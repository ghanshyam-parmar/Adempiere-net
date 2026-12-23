using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Functionality Setup Process).
/// Port of <c>org.spin.process.FunctionalitySetupProcessAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsInt(String)</c> → <see cref="SvrProcess.GetParameterAsInt"/>. The generated
/// <c>private static final</c> constants become <see langword="const"/>, the parameter-name constant stays
/// <see langword="public"/> <see langword="const"/> and the Java static getters become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// <para>Getter/setter pair for the parameter value is kept verbatim, including the generated
/// <c>setSetupDefinitionId</c> → <see cref="SetSetupDefinitionId"/>.</para>
/// </remarks>
public abstract class FunctionalitySetupProcessAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "FunctionalitySetupProcess";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Functionality Setup Process";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54465;

    /// <summary>Parameter Name for Setup Definition.</summary>
    public const string AD_SETUPDEFINITION_ID = "AD_SetupDefinition_ID";

    /// <summary>Parameter Value for Setup Definition.</summary>
    private int setupDefinitionId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        setupDefinitionId = GetParameterAsInt(AD_SETUPDEFINITION_ID);
    }

    /// <summary>Getter Parameter Value for Setup Definition.</summary>
    protected int GetSetupDefinitionId() => setupDefinitionId;

    /// <summary>Setter Parameter Value for Setup Definition.</summary>
    protected void SetSetupDefinitionId(int setupDefinitionId) => this.setupDefinitionId = setupDefinitionId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
