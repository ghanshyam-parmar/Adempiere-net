using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Copy From Customized Tab).
/// Port of <c>org.spin.process.ASPCopyFromTabAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsInt(String)</c> → <see cref="SvrProcess.GetParameterAsInt"/>. The generated
/// <c>private static final</c> constants become <see langword="const"/>, the parameter-name constant stays
/// <see langword="public"/> <see langword="const"/> and the Java static getters become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// <para>Getter/setter pair for the parameter value is kept verbatim, including the generated
/// <c>setTabCustomId</c> → <see cref="SetTabCustomId"/>.</para>
/// </remarks>
public abstract class ASPCopyFromTabAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "ASPCopyFromCustomizedTab";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Copy From Customized Tab";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54395;

    /// <summary>Parameter Name for Custom Tab.</summary>
    public const string AD_TABCUSTOM_ID = "AD_TabCustom_ID";

    /// <summary>Parameter Value for Custom Tab.</summary>
    private int tabCustomId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        tabCustomId = GetParameterAsInt(AD_TABCUSTOM_ID);
    }

    /// <summary>Getter Parameter Value for Custom Tab.</summary>
    protected int GetTabCustomId() => tabCustomId;

    /// <summary>Setter Parameter Value for Custom Tab.</summary>
    protected void SetTabCustomId(int tabCustomId) => this.tabCustomId = tabCustomId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
