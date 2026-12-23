using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Pipo;

/// <summary>
/// IntPackIn process: expands the package archive and imports its <c>dict/PackOut.xml</c> through
/// <see cref="PackInHandler"/>.
/// Port of <c>org.adempiere.pipo.PackIn</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>Java extends the generated <c>PackInAbstract</c> (process metadata only) which extends <c>SvrProcess</c>;
/// the generated abstract class is not part of this port, so this class extends <see cref="SvrProcess"/> directly and
/// carries the same identity constants (<c>PackIn</c> / 50008) plus the empty <see cref="Prepare"/>.</item>
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>java.io.File</c> →
/// <see cref="FileInfo"/>/<see cref="DirectoryInfo"/>; <c>File.separator</c> → <see cref="Path.DirectorySeparatorChar"/>.</item>
/// <item><c>SAXParserFactory</c>/<c>SAXParser</c>/<c>XMLUtils.setDefaultFeatures</c> and the forced
/// <c>javax.xml.parsers.SAXParserFactory</c> system property (Xerces) are replaced by a <see cref="XmlDocument"/>
/// load plus a depth-first walk that issues the same <c>startElement</c>/<c>endElement</c> callbacks in document order
/// (<see cref="PackInHandler"/> overrides only those two SAX callbacks; text nodes are not used).</item>
/// <item>Java's private logger field named <c>"PackIn"</c> is dropped in favour of the inherited
/// <see cref="SvrProcess.log"/> (same level; its name is the type instead of the literal).</item>
/// <item><c>X_AD_Package_Imp_Proc.isAD_Override_Dict()</c> / <c>isRequiresSync()</c> are not emitted by the generated
/// C# class, which exposes the stored flags as strings: they are read as <c>"Y"</c> (the Java <c>boolean</c> equivalent),
/// like every other generated flag in this port.</item>
/// <item>Java's <c>main(String[])</c> command-line entry point is omitted: it performs a standalone
/// <c>Adempiere.startup</c>/<c>Ini</c>/<c>CLogMgt</c>/<c>CConnection.setDBTarget</c> bootstrap and <c>System.exit</c>,
/// none of which exist as library entry points in this port (the C# application is not a CLI).</item>
/// </list>
/// </remarks>
public class PackIn : SvrProcess
{
    /// <summary>Set from the import record: override the dictionary (Java static field).</summary>
    public static bool updateMode = true;

    /// <summary>Database type the package was built for (Java static field).</summary>
    public static string database = "Oracle";

    /// <summary>Directory of the expanded package (Java static field).</summary>
    public static string? packageDirectory;

    /// <summary>Whether the imported columns are synchronized (Java static field).</summary>
    public static bool isRequiresSync = true;

    /// <summary>Process value (from the generated <c>PackInAbstract</c>).</summary>
    public const string ProcessValue = "PackIn";

    /// <summary>Process name (from the generated <c>PackInAbstract</c>).</summary>
    public const string ProcessName = "PackIn";

    /// <summary>Process id (from the generated <c>PackInAbstract</c>).</summary>
    public const int ProcessId = 50008;

    /// <inheritdoc />
    protected override void Prepare()
    {
    }

    /// <summary>Import an XML package file with <see cref="PackInHandler"/>.</summary>
    /// <param name="fileName">XML file to read.</param>
    /// <param name="ctx">Context.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>Status message.</returns>
    public string? ImportXML(string fileName, IDictionary<string, object?> ctx, string? trxName)
    {
        log.Info("importXML:" + fileName);
        var inputFile = new FileInfo(fileName);
        if (!inputFile.Exists)
        {
            var missing = "File does not exist: " + fileName;
            log.Info("importXML:" + missing);
            return missing;
        }

        try
        {
            log.Info("starting");
            var handler = new PackInHandler();
            handler.Set_TrxName(trxName);
            handler.SetCtx(ctx);
            handler.SetProcess(this);
            var msg = "Start Parser";
            log.Info(msg);
            Parse(inputFile, handler);
            msg = "End Parser";
            log.Info(msg);
            return "OK.";
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "importXML:", e);
            throw;
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var packageToImport = new X_AD_Package_Imp_Proc(GetCtx(), GetRecord_ID(), Get_TrxName());

        // clear cache of previous runs
        IDFinder.ClearIDCache();

        // Create Target directory if required
        var packageDir = packageToImport.AD_Package_Dir;
        if (string.IsNullOrEmpty(packageDir?.Trim()))
        {
            //	Java: Adempiere.getAdempiereHome() - the class lives in the Compiere namespace of this port.
            packageDir = global::Compiere.Adempiere.GetAdempiereHome();
        }

        var packagesPath = packageDir + Path.DirectorySeparatorChar + "packages";
        if (!Directory.Exists(packagesPath))
        {
            try
            {
                Directory.CreateDirectory(packagesPath);
            }
            catch (Exception e)
            {
                log.Info("Target directory creation failed: " + e.Message);
            }
        }

        // Unzip package
        var zipFilepath = new FileInfo(packageToImport.AD_Package_Source!);
        log.Info("zipFilepath->" + zipFilepath);
        var packageName = CreateZipFile.GetParentDir(zipFilepath);
        CreateZipFile.UnpackFile(zipFilepath, new DirectoryInfo(packagesPath));

        var dictFile = packageDir + Path.DirectorySeparatorChar + "packages" + Path.DirectorySeparatorChar
                       + packageName + Path.DirectorySeparatorChar + "dict" + Path.DirectorySeparatorChar
                       + "PackOut.xml";
        log.Info("dict file->" + dictFile);
        var packIn = new PackIn();
        //	Set from record
        PackIn.updateMode = packageToImport.AD_Override_Dict == "Y";
        PackIn.isRequiresSync = packageToImport.RequiresSync == "Y";

        PackIn.packageDirectory = packageDir + Path.DirectorySeparatorChar + "packages"
                                  + Path.DirectorySeparatorChar + packageName + Path.DirectorySeparatorChar;
        if (DB.IsOracle())
        {
            PackIn.database = "Oracle";
        }
        else if (DB.IsPostgreSQL())
        {
            PackIn.database = "PostgreSQL";
        }

        // call XML Handler
        var msg = packIn.ImportXML(dictFile, GetCtx(), Get_TrxName());
        return msg;
    }

    /// <summary>
    /// Load the XML file and issue the SAX callback sequence of <see cref="PackInHandler"/> in document order.
    /// </summary>
    /// <param name="inputFile">XML file.</param>
    /// <param name="handler">Import handler.</param>
    private static void Parse(FileInfo inputFile, PackInHandler handler)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.Load(inputFile.FullName);
        if (document.DocumentElement is not { } root)
        {
            return;
        }

        Walk(root);

        void Walk(XmlElement element)
        {
            handler.StartElement(element.NamespaceURI, element.LocalName, element.Name, element);
            foreach (XmlNode child in element.ChildNodes)
            {
                if (child is XmlElement childElement)
                {
                    Walk(childElement);
                }
            }

            handler.EndElement(element.NamespaceURI, element.LocalName, element.Name);
        }
    }
}
