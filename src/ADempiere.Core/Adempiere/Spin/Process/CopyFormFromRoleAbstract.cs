using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Copy Forms From Role).
/// Port of <c>org.spin.process.CopyFormFromRoleAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsBoolean(String)</c> → <see cref="SvrProcess.GetParameterAsBoolean"/>. The generated
/// <c>private static final</c> constants become <see langword="const"/>, the parameter-name constant stays
/// <see langword="public"/> <see langword="const"/> and the Java static getters become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// <para>Getter/setter pair for the boolean parameter value is kept verbatim, including the generated
/// <c>isReadWrite</c> → <see cref="IsReadWrite"/> and <c>setIsReadWrite</c> → <see cref="SetIsReadWrite"/>.</para>
/// </remarks>
public abstract class CopyFormFromRoleAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_RoleCopyForm";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Copy Forms From Role";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54402;

    /// <summary>Parameter Name for Read Write.</summary>
    public const string ISREADWRITE = "IsReadWrite";

    /// <summary>Parameter Value for Read Write.</summary>
    private bool isReadWrite;

    /// <inheritdoc />
    protected override void Prepare()
    {
        isReadWrite = GetParameterAsBoolean(ISREADWRITE);
    }

    /// <summary>Getter Parameter Value for Read Write.</summary>
    protected bool IsReadWrite() => isReadWrite;

    /// <summary>Setter Parameter Value for Read Write.</summary>
    protected void SetIsReadWrite(bool isReadWrite) => this.isReadWrite = isReadWrite;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
