using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Setup Storage for Files System).
/// Port of <c>org.spin.process.SetupFileStorageSystemAbstract</c> (82 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>getParameterAsInt</c> → the ported <c>SvrProcess.GetParameterAsInt</c>.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class SetupFileStorageSystemAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SetupFileStorageSystem";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Setup Storage for Files System";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54240;

    /// <summary>Parameter Name for App Support.</summary>
    public const string AD_APPSUPPORT_ID = "AD_AppSupport_ID";

    /// <summary>Parameter Name for File Handler.</summary>
    public const string FILEHANDLER_ID = "FileHandler_ID";

    /// <summary>Parameter Value for App Support.</summary>
    private int appSupportId;

    /// <summary>Parameter Value for File Handler.</summary>
    private int fileHandlerId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        appSupportId = GetParameterAsInt(AD_APPSUPPORT_ID);
        fileHandlerId = GetParameterAsInt(FILEHANDLER_ID);
    }

    /// <summary>Getter Parameter Value for App Support.</summary>
    protected int GetAppSupportId() => appSupportId;

    /// <summary>Setter Parameter Value for App Support.</summary>
    protected void SetAppSupportId(int appSupportId) => this.appSupportId = appSupportId;

    /// <summary>Getter Parameter Value for File Handler.</summary>
    protected int GetFileHandlerId() => fileHandlerId;

    /// <summary>Setter Parameter Value for File Handler.</summary>
    protected void SetFileHandlerId(int fileHandlerId) => this.fileHandlerId = fileHandlerId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
