namespace Compiere.Process;

/// <summary>
/// Generated Process for (Import migration from XML).
/// Port of <c>org.compiere.process.MigrationFromXMLAbstract</c> (101 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>String</c> → <see cref="string"/>? because the Java parameter value is unset until <c>prepare()</c> reads it
/// (Java allows <see langword="null"/>); <c>boolean</c> stays <see cref="bool"/> (Y/N parameter flags).</item>
/// <item><c>SvrProcess.getParameterAsString/Boolean(name)</c> →
/// <see cref="SvrProcess.GetParameterAsString(string)"/> /
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>if (filePathOrName == null)</c> fallback to the legacy <c>FILENAME</c> parameter is written with
/// <c>global::Compiere.Util.Util.IsEmpty</c>, the port's house helper for Java null/empty string tests (it also covers
/// the empty-string case, which Java's generated parameter load never produces).</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names. The
/// <c>FILENAME</c> constant is kept even though it is a legacy DB name for the same parameter ("Parameter changed name
/// in DB" in the Java source).</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class MigrationFromXMLAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "AD_Migration import";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Import migration from XML";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53175;

    /// <summary>Parameter Name for File Path or Name.</summary>
    public const string FILEPATHORNAME = "FilePathOrName";

    /// <summary>Parameter Name for File Name (legacy DB parameter name).</summary>
    public const string FILENAME = "FileName";

    /// <summary>Parameter Name for Apply.</summary>
    public const string APPLY = "Apply";

    /// <summary>Parameter Name for Force.</summary>
    public const string ISFORCE = "IsForce";

    /// <summary>Parameter Value for File Path or Name.</summary>
    private string? filePathOrName;

    /// <summary>Parameter Value for Apply.</summary>
    private bool isApply;

    /// <summary>Parameter Value for Force.</summary>
    private bool isForce;

    /// <inheritdoc />
    protected override void Prepare()
    {
        filePathOrName = GetParameterAsString(FILEPATHORNAME);
        if (global::Compiere.Util.Util.IsEmpty(filePathOrName))
        {
            //	Java: if (filePathOrName == null) filePathOrName = getParameterAsString(FILENAME);
            filePathOrName = GetParameterAsString(FILENAME);
        }

        isApply = GetParameterAsBoolean(APPLY);
        isForce = GetParameterAsBoolean(ISFORCE);
    }

    /// <summary>Getter Parameter Value for File Path or Name.</summary>
    /// <returns>File path or name.</returns>
    protected string? GetFilePathOrName() => filePathOrName;

    /// <summary>Setter Parameter Value for File Path or Name.</summary>
    /// <param name="filePathOrName">File path or name.</param>
    protected void SetFilePathOrName(string? filePathOrName) => this.filePathOrName = filePathOrName;

    /// <summary>Getter Parameter Value for Apply.</summary>
    /// <returns>Whether the migration is applied.</returns>
    protected bool IsApply() => isApply;

    /// <summary>Setter Parameter Value for Apply.</summary>
    /// <param name="isApply">Whether the migration is applied.</param>
    protected void SetApply(bool isApply) => this.isApply = isApply;

    /// <summary>Getter Parameter Value for Force.</summary>
    /// <returns>Whether the import is forced.</returns>
    protected bool IsForce() => isForce;

    /// <summary>Setter Parameter Value for Force.</summary>
    /// <param name="isForce">Whether the import is forced.</param>
    protected void SetIsForce(bool isForce) => this.isForce = isForce;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    /// <returns>Process id.</returns>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    /// <returns>Process value.</returns>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    /// <returns>Process name.</returns>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
