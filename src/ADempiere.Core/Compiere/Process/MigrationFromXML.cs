using System.Data.Common;
using System.Text;
using System.Xml;
using Adempiere.Eevolution.Services.Dsl;
using Adempiere.Exceptions;
using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Loads migration definitions from XML files (called from the Application Dictionary menu and by
/// <c>MigrationLoader</c>/<c>RUN_MigrateXML</c>).
/// Port of <c>org.compiere.process.MigrationFromXML</c> (209 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends <c>MigrationFromXMLAbstract</c>. That generated parent is not on disk as a separate port,
/// so its parameters (<c>FilePathOrName</c>, the renamed <c>FileName</c>, <c>Apply</c> and <c>IsForce</c>), its four
/// fields, its <c>prepare()</c> body and its three getters are folded into this class (the established house pattern
/// used by <c>Compiere.Process.MigrationApply</c>). The parent's setters and its process-id/value/name accessors are
/// not reproduced (no unused members); <c>MigrationApply.getProcessId()</c>, which <see cref="ApplyMigration"/> needs,
/// is the parent's <c>ID_FOR_PROCESS</c> value <c>53173</c> (see <see cref="MIGRATIONAPPLY_PROCESS_ID"/>).
/// </para>
/// <para>Language and platform mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>;
/// <c>getParameterAsString</c>/<c>getParameterAsBoolean</c> →
/// <see cref="SvrProcess.GetParameterAsString(string?)"/> / <see cref="SvrProcess.GetParameterAsBoolean(string?)"/>.</item>
/// <item><c>java.io.File</c> → the file path (<see cref="string"/>), the substitution the ported
/// <c>MigrationToXML</c> documents. <c>file.exists()</c>/<c>isDirectory()</c>/<c>getAbsolutePath()</c>/<c>getName()</c>
/// → <see cref="File.Exists(string)"/>/<see cref="Directory.Exists(string)"/>/<see cref="Path.GetFullPath(string)"/>/
/// <see cref="Path.GetFileName(string)"/>.</item>
/// <item><c>org.apache.commons.io.FileUtils.listFiles(file, new String[]{"xml"}, true)</c> → the recursive
/// <see cref="Directory.GetFiles(string, string, SearchOption)"/> enumeration filtered with
/// <c>EndsWith(".xml", StringComparison.OrdinalIgnoreCase)</c> (Commons IO's <c>SuffixFileFilter</c> is
/// case-insensitive and matches the extension exactly, which is what the filter reproduces).</item>
/// <item><c>Collections.sort(migrationFiles, fileComparator)</c> → <see cref="List{T}.Sort(Comparison{T})"/> with the
/// ported comparator comparing <see cref="Path.GetFileName(string)"/> using
/// <see cref="StringComparison.OrdinalIgnoreCase"/> (Java's <c>compareToIgnoreCase</c>).</item>
/// <item><c>javax.xml.parsers.DocumentBuilderFactory</c>/<c>DocumentBuilder</c> → a hardened
/// <see cref="XmlReaderSettings"/> plus a fresh <see cref="XmlDocument"/> per file (see the type remark on
/// <see cref="builder"/>). <c>XMLUtils.setDefaultFeatures(dbf)</c> →
/// <see cref="XMLUtils.SetDefaultFeatures(XmlReaderSettings)"/>; <c>setNamespaceAware(true)</c> and
/// <c>setIgnoringElementContentWhitespace(true)</c> are <see cref="XmlDocument"/> defaults in .NET;
/// <c>org.w3c.dom.Document</c>/<c>Element</c>/<c>NodeList</c> → <see cref="XmlDocument"/>,
/// <see cref="XmlElement"/> and <see cref="XmlNodeList"/>; <c>SAXException</c> → <see cref="XmlException"/>
/// (<c>ParserConfigurationException</c> has no .NET counterpart: the settings object cannot fail to build a reader).</item>
/// <item><c>java.nio.file.Files.readAllBytes</c>/<c>new String (bytes, charset)</c> → <see cref="File.ReadAllBytes(string)"/>
/// plus <see cref="Encoding.GetString(byte[])"/>.</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/> and the inherited <see cref="CLogger"/>;
/// <c>e.printStackTrace()</c> → the exception recorded through <see cref="CLogger.Log(LogLevel, string, Exception?)"/>
/// (the substitution the ported <c>ImportHelper</c> documents), because .NET has no <c>printStackTrace</c>.</item>
/// <item><c>Trx.run(trxName -&gt; …)</c> → <see cref="Trx.Run(Action{string})"/> (a new transaction, the same lambda
/// contract); <c>Env.getCtx()</c> → <see cref="Env.GetCtx"/>; the Java multi-catch
/// <c>catch (AdempiereException | SQLException e)</c> → <c>catch (Exception e) when (e is AdempiereException or
/// DbException)</c> (<c>DbException</c> is the CLR type of <c>SQLException</c>).</item>
/// <item>The <c>ProcessBuilder</c> DSL is the ported <c>Adempiere.Eevolution.Services.Dsl.ProcessBuilder</c>:
/// <c>create</c>/<c>process</c>/<c>withTitle</c>/<c>withRecordId</c>/<c>withParameter</c>/<c>execute</c> →
/// <see cref="ProcessBuilder.Create"/>, <see cref="ProcessBuilder.Process(int?)"/>,
/// <see cref="ProcessBuilder.WithTitle"/>, <see cref="ProcessBuilder.WithRecordId(int?, int?)"/>,
/// <see cref="ProcessBuilder.WithParameter(string, object?)"/> and <see cref="ProcessBuilder.Execute(string?)"/>.</item>
/// </list>
/// <para>Documented substitutions / gaps:</para>
/// <list type="bullet">
/// <item><c>new File(getFilePathOrName())</c> threw a <c>NullPointerException</c> for a null parameter; the port treats
/// a missing path as "No file or directory found" (the message Java logs for a path that does not exist), so a
/// process run without the parameter reports the same warning instead of an NPE.</item>
/// <item><c>MigrationApply.getProcessId()</c> lives in the un-ported generated parent
/// <c>MigrationApplyAbstract</c>; the C# <c>Compiere.Process.MigrationApply</c> does not carry the generated identity
/// accessors, so its audited Java value (<c>53173</c>) is declared once in <see cref="MIGRATIONAPPLY_PROCESS_ID"/>.
/// Nothing is invented: the value is the Java <c>ID_FOR_PROCESS</c> constant.</item>
/// <item>Java's commented-out <c>clean()</c> method (lines 190-208) is dead code in Java; it is kept as a comment at
/// the call site only. <c>serialVersionUID</c> is omitted (no Java serialization).</item>
/// </list>
/// </remarks>
public class MigrationFromXML : SvrProcess
{
    /// <summary>Parameter Name for File Path or Name.</summary>
    private const string FILEPATHORNAME = "FilePathOrName";

    /// <summary>Parameter Name for File Name (parameter changed name in DB).</summary>
    private const string FILENAME = "FileName";

    /// <summary>Parameter Name for Apply.</summary>
    private const string APPLY = "Apply";

    /// <summary>Parameter Name for Force.</summary>
    private const string ISFORCE = "IsForce";

    /// <summary>
    /// Process id of <c>MigrationApply</c> (Java's <c>MigrationApplyAbstract.ID_FOR_PROCESS</c>, exposed there through
    /// <c>getProcessId()</c>; see the type remarks).
    /// </summary>
    private const int MIGRATIONAPPLY_PROCESS_ID = 53173;

    /// <summary>
    /// The hardened reader settings every migration file is parsed with (Java's <c>DocumentBuilder</c> field
    /// <c>builder</c>; see the type remarks: in .NET the parsed object is the <see cref="XmlDocument"/>, so the reusable
    /// value is the settings of the reader that Java's <c>DocumentBuilderFactory</c> produced).
    /// </summary>
    private XmlReaderSettings? builder;

    /// <summary>Success flag (Java's <c>Boolean success = false</c>).</summary>
    private bool success;

    /// <summary>Compares two files by file name, ignoring case (Java's <c>fileComparator</c>).</summary>
    public Comparison<string> fileComparator = (f1, f2) =>
        string.Compare(Path.GetFileName(f1), Path.GetFileName(f2), StringComparison.OrdinalIgnoreCase);

    /// <summary>Parameter Value for File Path or Name.</summary>
    private string? filePathOrName;

    /// <summary>Parameter Value for Apply.</summary>
    private bool isApply;

    /// <summary>Parameter Value for Force.</summary>
    private bool isForce;

    /// <inheritdoc />
    /// <remarks>The body of the un-ported generated parent's <c>prepare()</c> (folded).</remarks>
    protected override void Prepare()
    {
        filePathOrName = GetParameterAsString(FILEPATHORNAME);
        if (filePathOrName is null)
        {
            filePathOrName = GetParameterAsString(FILENAME);
        }

        isApply = GetParameterAsBoolean(APPLY);
        isForce = GetParameterAsBoolean(ISFORCE);
    }

    /// <summary>Getter Parameter Value for File Path or Name.</summary>
    /// <returns>File path or name.</returns>
    protected string? GetFilePathOrName() => filePathOrName;

    /// <summary>Getter Parameter Value for Apply.</summary>
    /// <returns>Whether the loaded migrations are applied.</returns>
    protected bool IsApply() => isApply;

    /// <summary>Getter Parameter Value for Force.</summary>
    /// <returns>Whether errors are forced through.</returns>
    protected bool IsForce() => isForce;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (Ini.IsPropertyBool(Ini.P_LOGMIGRATIONSCRIPT))
        {
            AddLog(Msg.GetMsg(GetCtx(), "LogMigrationScriptFlagIsSetMessage"));
            return "@Error@" + Msg.GetMsg(GetCtx(), "LogMigrationScriptFlagIsSet");
        }

        LoadXML();
        //	clean();

        return "Import complete";
    }

    /// <summary>
    /// Reads a file with the given encoding (Java's package-private static <c>readFile</c>; retained because it is part
    /// of the Java class's package-visible surface, although this class does not call it).
    /// </summary>
    /// <param name="file">File path.</param>
    /// <param name="encoding">Encoding.</param>
    /// <returns>File content.</returns>
    internal static string ReadFile(string file, Encoding encoding) => encoding.GetString(File.ReadAllBytes(file));

    /// <summary>
    /// Load the XML migration file or files.
    /// </summary>
    private void LoadXML()
    {
        var dbf = new XmlReaderSettings();
        //	Java: dbf.setNamespaceAware(true); dbf.setIgnoringElementContentWhitespace(true);
        //	Namespace awareness and the ignoring of insignificant element whitespace are XmlDocument defaults.

        //	file can be a file or directory
        var file = GetFilePathOrName();	//	Java: new File(getFilePathOrName())

        try
        {
            XMLUtils.SetDefaultFeatures(dbf);
            builder = dbf;	//	Java: builder = dbf.newDocumentBuilder();

            var migrationFiles = new List<string>();

            if (file is null || (!File.Exists(file) && !Directory.Exists(file)))
            {
                log.Log(LogLevel.Warning, "No file or directory found");
                return;
            }
            else if (Directory.Exists(file))	//	file exists
            {
                log.Log(LogLevel.Config, "Processing migration files in directory: " + Path.GetFullPath(file));
                //	Recursively find files
                migrationFiles = Directory.GetFiles(file, "*", SearchOption.AllDirectories)
                    .Where(static name => name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                migrationFiles.Sort(fileComparator);
            }
            else
            {
                log.Log(LogLevel.Config, "Processing migration file: " + Path.GetFullPath(file));
                migrationFiles.Add(file);
            }

            success = true;
            foreach (var migFile in migrationFiles)
            {
                LoadFile(migFile);
                if (!success)
                {
                    break;
                }
            }
        }
        catch (Exception e) when (e is XmlException or IOException)
        {
            //	Java: e.printStackTrace();
            log.Log(LogLevel.Severe, e.ToString());
        }
        catch (AdempiereException e)
        {
            if (!IsForce())
            {
                throw new AdempiereException("Loading Migration from XML failed.", e);
            }
        }
    }

    /// <summary>
    /// Loads the migrations of one XML file.
    /// </summary>
    /// <param name="file">File path.</param>
    private void LoadFile(string file)
    {
        if (!File.Exists(file))
        {
            return;
        }

        if (!file.EndsWith(".xml", StringComparison.Ordinal))
        {
            return;
        }

        if ("build.xml".Equals(Path.GetFileName(file), StringComparison.Ordinal))
        {
            return;
        }

        log.Log(LogLevel.Config, "Loading file: " + file);
        //	Java: Document doc = builder.parse(file) (a new document per file).
        var doc = new XmlDocument();
        using (var reader = XmlReader.Create(file, builder!))
        {
            doc.Load(reader);
        }

        var migrations = doc.DocumentElement!.GetElementsByTagName("Migration");
        for (var i = 0; i < migrations.Count; i++)
        {
            var element = (XmlElement)migrations[i]!;

            //	Top level - create a new transaction for every migration and commit
            Trx.Run((string trxName) =>
            {
                var ctx = Env.GetCtx();
                MMigration? migration;
                try
                {
                    migration = MMigration.FromXmlNode(ctx, element, trxName);
                    if (migration is null)
                    {
                        log.Log(LogLevel.Info, "XML file not a Migration. Skipping.");
                        return;
                    }

                    if (IsApply())
                    {
                        if (MMigration.STATUSCODE_Applied.Equals(migration.StatusCode))
                        {
                            log.Log(LogLevel.Info, migration + " ---> Migration already applied - skipping.");
                            return;
                        }

                        if (MMigration.STATUSCODE_Failed.Equals(migration.StatusCode)
                            || MMigration.STATUSCODE_PartiallyApplied.Equals(migration.StatusCode))
                        {
                            log.Log(LogLevel.Info, migration + " ---> Migration exists but has to be rolled back.");
                            //	Rollback the migration to try and correct the error.
                            ApplyMigration(migration.GetCtx(), migration.AD_Migration_ID, trxName);
                        }

                        //	Apply the migration
                        ApplyMigration(migration.GetCtx(), migration.AD_Migration_ID, trxName);
                    }
                }
                catch (Exception e) when (e is AdempiereException or DbException)
                {
                    if (!IsForce())
                    {
                        throw new AdempiereException("Loading migration from " + file + " failed.", e);
                    }
                    else
                    {
                        log.Log(LogLevel.Severe, e.Message);
                    }
                }
            });
        }
    }

    /// <summary>
    /// Applies one migration through the <c>MigrationApply</c> process.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="migrationId">AD_Migration_ID.</param>
    /// <param name="trxName">Transaction.</param>
    private void ApplyMigration(IDictionary<string, object?> ctx, int migrationId, string? trxName)
    {
        var processInfo = ProcessBuilder.Create(ctx)
            .Process(MIGRATIONAPPLY_PROCESS_ID)	//	Java: MigrationApply.getProcessId()
            .WithTitle("Apply migration")
            .WithRecordId(MMigration.Table_ID, migrationId)
            .WithParameter("FailOnError", true)
            .WithParameter(ISFORCE, IsForce())
            .Execute(trxName);

        log.Log(LogLevel.Info,
            "Process=" + processInfo.GetTitle() + " Error=" + processInfo.IsError() + " Summary=" + processInfo.GetSummary());
        if (processInfo.IsError())
        {
            throw new AdempiereException(processInfo.GetSummary());
        }
    }
}
