using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Generate Documentation from Menu).
/// Port of <c>org.spin.process.GenerateDocsFromMenuAbstract</c> (82 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>prepare()</c> → <see cref="Prepare"/> and
/// <c>getParameterAsString</c> → the ported <c>SvrProcess.GetParameterAsString</c> (nullable return, as the
/// ported accessor is).</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class GenerateDocsFromMenuAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "GenerateDocsFromMenu";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Generate Documentation from Menu";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54128;

    /// <summary>Parameter Name for Export Format.</summary>
    public const string DOCSEXPORTFORMAT = "DocsExportFormat";

    /// <summary>Parameter Name for File_Directory.</summary>
    public const string FILE_DIRECTORY = "File_Directory";

    /// <summary>Parameter Value for Export Format.</summary>
    private string? docsExportFormat;

    /// <summary>Parameter Value for File_Directory.</summary>
    private string? directory;

    /// <inheritdoc />
    protected override void Prepare()
    {
        docsExportFormat = GetParameterAsString(DOCSEXPORTFORMAT);
        directory = GetParameterAsString(FILE_DIRECTORY);
    }

    /// <summary>Getter Parameter Value for Export Format.</summary>
    protected string? GetDocsExportFormat() => docsExportFormat;

    /// <summary>Setter Parameter Value for Export Format.</summary>
    protected void SetDocsExportFormat(string? docsExportFormat) => this.docsExportFormat = docsExportFormat;

    /// <summary>Getter Parameter Value for File_Directory.</summary>
    protected string? GetDirectory() => directory;

    /// <summary>Setter Parameter Value for File_Directory.</summary>
    protected void SetDirectory(string? directory) => this.directory = directory;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
