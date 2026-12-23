using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Create Process Access from Windows).
/// Port of <c>org.spin.process.RoleCreateFromWindowProcessAbstract</c> (82 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/> and
/// <c>getParameterAsBoolean</c> → the ported <c>SvrProcess.GetParameterAsBoolean</c>.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class RoleCreateFromWindowProcessAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_RoleCreateFromWindowProcess";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Process Access from Windows";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54202;

    /// <summary>Parameter Name for Read Write.</summary>
    public const string ISREADWRITE = "IsReadWrite";

    /// <summary>Parameter Name for Dependent Entities.</summary>
    public const string ISDEPENDENTENTITIES = "IsDependentEntities";

    /// <summary>Parameter Value for Read Write.</summary>
    private bool isReadWrite;

    /// <summary>Parameter Value for Dependent Entities.</summary>
    private bool isDependentEntities;

    /// <inheritdoc />
    protected override void Prepare()
    {
        isReadWrite = GetParameterAsBoolean(ISREADWRITE);
        isDependentEntities = GetParameterAsBoolean(ISDEPENDENTENTITIES);
    }

    /// <summary>Getter Parameter Value for Read Write.</summary>
    protected bool IsReadWrite() => isReadWrite;

    /// <summary>Setter Parameter Value for Read Write.</summary>
    protected void SetIsReadWrite(bool isReadWrite) => this.isReadWrite = isReadWrite;

    /// <summary>Getter Parameter Value for Dependent Entities.</summary>
    protected bool IsDependentEntities() => isDependentEntities;

    /// <summary>Setter Parameter Value for Dependent Entities.</summary>
    protected void SetIsDependentEntities(bool isDependentEntities) => this.isDependentEntities = isDependentEntities;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
