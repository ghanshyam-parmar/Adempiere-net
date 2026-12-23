using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Create From Table).
/// Port of <c>org.spin.process.ExportFormatCreateFromTableAbstract</c> (97 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>prepare()</c> → <see cref="Prepare"/>
/// and <c>getParameterAsBoolean/String</c> → the ported <c>SvrProcess.GetParameterAs*</c> members.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class ExportFormatCreateFromTableAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "EXP_Format_CreateFromTable";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create From Table";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54376;

    /// <summary>Parameter Name for Delete old/existing records.</summary>
    public const string DELETEOLD = "DeleteOld";

    /// <summary>Parameter Name for Version.</summary>
    public const string VERSION = "Version";

    /// <summary>Parameter Name for Suffix.</summary>
    public const string SUFFIX = "Suffix";

    /// <summary>Parameter Value for Delete old/existing records.</summary>
    private bool isDeleteOld;

    /// <summary>Parameter Value for Version.</summary>
    private string? version;

    /// <summary>Parameter Value for Suffix.</summary>
    private string? suffix;

    /// <inheritdoc />
    protected override void Prepare()
    {
        isDeleteOld = GetParameterAsBoolean(DELETEOLD);
        version = GetParameterAsString(VERSION);
        suffix = GetParameterAsString(SUFFIX);
    }

    /// <summary>Getter Parameter Value for Delete old/existing records.</summary>
    protected bool IsDeleteOld() => isDeleteOld;

    /// <summary>Setter Parameter Value for Delete old/existing records.</summary>
    protected void SetDeleteOld(bool isDeleteOld) => this.isDeleteOld = isDeleteOld;

    /// <summary>Getter Parameter Value for Version.</summary>
    protected string? GetVersion() => version;

    /// <summary>Setter Parameter Value for Version.</summary>
    protected void SetVersion(string? version) => this.version = version;

    /// <summary>Getter Parameter Value for Suffix.</summary>
    protected string? GetSuffix() => suffix;

    /// <summary>Setter Parameter Value for Suffix.</summary>
    protected void SetSuffix(string? suffix) => this.suffix = suffix;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
