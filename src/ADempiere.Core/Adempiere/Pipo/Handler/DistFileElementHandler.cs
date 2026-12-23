using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Copy the files of a package distribution detail into the application source tree (backing up the replaced files)
/// on import, and export the detail as a <c>distfile</c> element.
/// Port of <c>org.adempiere.pipo.handler.DistFileElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>;
/// <c>org.xml.sax.helpers.AttributesImpl</c> → <see cref="Dictionary{TKey,TValue}"/> of attribute name to value;
/// <c>org.xml.sax.SAXException</c> has no C# counterpart.</item>
/// <item><c>java.io.File</c>/<c>FileInputStream</c>/<c>FileOutputStream</c> → <see cref="FileInfo"/>/
/// <see cref="DirectoryInfo"/> and <see cref="FileStream"/>; <c>File.separator</c> →
/// <see cref="Path.DirectorySeparatorChar"/>; <c>exists()</c> → <see cref="FileSystemInfo.Exists"/>; <c>mkdirs()</c>
/// → <see cref="DirectoryInfo.Create"/> inside a guard that logs Java's "creation failed" message when it throws
/// (<c>mkdirs</c> returns <see langword="false"/> instead of throwing). Java's <c>new File("")</c> means the current
/// directory whereas .NET rejects an empty path, so an empty package directory falls back to <c>"."</c>.</item>
/// <item><c>SimpleDateFormat("yyMMddHHmmssSSSSZ")</c> keeps the <see cref="SimpleDateFormat"/> port of the same
/// pattern; <c>new Date()</c> → <see cref="DateTime.Now"/>.</item>
/// <item><c>Adempiere.MAIN_VERSION</c> is not ported (the C# <c>Compiere.Adempiere</c> class has no version constant),
/// so the Java value is declared locally.</item>
/// <item>When the <c>packages</c> ancestor or the source directory is missing, Java concatenates the literal
/// <c>"null"</c> into the path (a caught <c>IOException</c> leaves the variable null); the port leaves the value
/// <see langword="null"/>, so the string concatenation contributes nothing. The following file operations then fail
/// and are logged, as in Java.</item>
/// </list>
/// </remarks>
public class DistFileElementHandler : AbstractElementHandler
{
    /// <summary>Adempiere release the handler compares the package release against (Java's mutable
    /// <c>Adempiere.MAIN_VERSION</c>, whose value is <c>Release 3.9.4</c>).</summary>
    private const string MAIN_VERSION = "Release 3.9.4";

    /// <summary>Distribute the file described by a parsed <c>distfile</c> element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void StartElement(IDictionary<string, object?> ctx, Element element)
    {
        var elementValue = element.GetElementValue();
        string? objectStatus = null;
        var atts = element.Attributes;
        log.Info(elementValue + " " + GetStringValue(atts, "name"));

        var releaseNumber = GetStringValue(atts, "ReleaseNo");
        //	Check Release Number
        if (releaseNumber is null
            || string.Equals(MAIN_VERSION, releaseNumber, StringComparison.Ordinal)
            || string.Equals(releaseNumber, "all", StringComparison.Ordinal))
        {
            var fileName = GetStringValue(atts, "name");
            var sourceDirectory = GetStringValue(atts, "sourceDirectory");
            var targetDirectory = GetStringValue(atts, "targetDirectory");

            objectStatus = "New";
            var idDetail = 0;
            FileStream? inputStream; // Stream for reading from the source file.
            FileStream? outputStream; // Stream for writing the copy.

            string? packagePath = null;
            string? adempiereSourcePath = null;

            //	get adempiere-all directory
            try
            {
                packagePath = GetPackageDirectory(ctx);
                var parentDirectory = new DirectoryInfo(packagePath.Length == 0 ? "." : packagePath);
                while (!string.Equals(parentDirectory.Name, "packages", StringComparison.Ordinal))
                {
                    parentDirectory = parentDirectory.Parent!;
                }

                parentDirectory = parentDirectory.Parent!;
                adempiereSourcePath = parentDirectory.FullName;
            }
            catch (IOException)
            {
                Console.WriteLine("Can't find adempiere-all directory.");
            }

            //	Create backup directory if required
            var backupDir = new DirectoryInfo(Path.Combine(packagePath ?? "", "backup"));
            if (!backupDir.Exists)
            {
                try
                {
                    backupDir.Create();
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    log.Info("Backup directory creation failed");
                }
            }

            //	Correct target directory for proper file separator
            var fullTargetPath = adempiereSourcePath + targetDirectory;
            var slash1 = '\\';
            var slash2 = '/';
            if (Path.DirectorySeparatorChar == '/')
            {
                fullTargetPath = fullTargetPath.Replace(slash1, slash2);
            }
            else
            {
                fullTargetPath = fullTargetPath.Replace(slash2, slash1);
            }

            var file = new FileInfo(fullTargetPath + fileName);
            //	TODO: derive force from user parameter
            var force = true;
            string? fileDate = null;
            //	check to see if overwrites are allowed
            if (file.Exists && force == false)
            {
                Console.WriteLine(
                    "Output file exists.  Use the -f option to replace it.");
                return;
            }
            //	backup file to package directory
            else if (file.Exists && force == true)
            {
                objectStatus = "Update";
                log.Info("Target Backup:" + fullTargetPath + fileName);
                inputStream = OpenInputfile(fullTargetPath + fileName);
                var formatterFile = new SimpleDateFormat("yyMMddHHmmssSSSSZ");
                var today = DateTime.Now;
                fileDate = formatterFile.Format(today);
                outputStream = OpenOutputfile(Path.Combine(packagePath ?? "", "backup", fileDate + "_" + fileName));
                log.Info("Source Backup:"
                         + Path.Combine(packagePath ?? "", "backup", fileDate + "_" + fileName));
                CopyFile(inputStream!, outputStream!);
                log.Info("Backup Complete");
            }

            //	Correct dist directory for proper file separator
            string? fullSourcePath;
            if (Path.DirectorySeparatorChar == '/')
            {
                fullSourcePath = sourceDirectory!.Replace(slash1, slash2);
            }
            else
            {
                fullSourcePath = sourceDirectory!.Replace(slash2, slash1);
            }

            inputStream = OpenInputfile(packagePath + fullSourcePath + fileName);

            //	Create Target directory if required
            var targetDir = new DirectoryInfo(fullTargetPath);
            if (!targetDir.Exists)
            {
                try
                {
                    targetDir.Create();
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    log.Info("Target directory creation failed");
                }
            }

            outputStream = OpenOutputfile(fullTargetPath + fileName);
            //	Copy File
            var success = CopyFile(inputStream!, outputStream!);
            //	Record in log
            var idBackup = DB.GetNextID(GetClientId(ctx), "AD_Package_Imp_Backup", GetTrxName(ctx));
            if (success != -1)
            {
                try
                {
                    idDetail = RecordLog(ctx, 1, fileName, "file", 0, 0, objectStatus, fileName, 0);
                }
                catch (Exception e)
                {
                    log.Info("setfile:" + e);
                }
            }
            else
            {
                try
                {
                    idDetail = RecordLog(ctx, 0, fileName, "file", 0, 0, objectStatus, fileName, 0);
                }
                catch (Exception e)
                {
                    log.Info("setfile:" + e);
                }
            }

            //	Record in transaction file
            var sqlB = new StringBuilder("INSERT INTO AD_Package_Imp_Backup")
                .Append("(AD_Client_ID, AD_Org_ID, CreatedBy, UpdatedBy, ")
                .Append("AD_PACKAGE_IMP_BACKUP_ID, AD_PACKAGE_IMP_DETAIL_ID, AD_PACKAGE_IMP_ID,")
                .Append(" AD_PACKAGE_IMP_ORG_DIR, AD_PACKAGE_IMP_BCK_DIR)")
                .Append("VALUES(")
                .Append(' ').Append(Env.GetAD_Client_ID(ctx))
                .Append(", ").Append(Env.GetAD_Org_ID(ctx))
                .Append(", ").Append(Env.GetAD_User_ID(ctx))
                .Append(", ").Append(Env.GetAD_User_ID(ctx))
                .Append(", ").Append(idBackup)
                .Append(", ").Append(idDetail)
                .Append(", ").Append(GetPackageImpId(ctx))
                .Append(", '").Append(fullTargetPath + fileName)
                .Append("', '").Append(Path.Combine(packagePath ?? "", "backup", fileDate + "_" + fileName))
                .Append("')");

            var no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: GetTrxName(ctx));
            if (no == -1)
            {
                log.Info("Insert to import backup failed");
            }
        }
    }

    /// <summary>Handle the end of the element (nothing to do).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void EndElement(IDictionary<string, object?> ctx, Element element)
    {
    }

    /// <summary>Write the <c>distfile</c> element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var fileName = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_FileName);
        var sourceDirectory = Env.GetContext(ctx, "Source_Directory");
        var targetDirectory = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_Target_Directory);
        var releaseNo = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_ReleaseNo);
        var atts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["name"] = fileName,
            ["sourceDirectory"] = sourceDirectory,
            ["targetDirectory"] = targetDirectory,
            ["ReleaseNo"] = releaseNo,
        };
        StartElement(document, "distfile", atts);
        document.WriteEndElement();
    }

    /// <summary>Write an element with its attributes (Java's <c>startElement("", "", name, atts)</c>).</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="name">Element name.</param>
    /// <param name="atts">Attribute name/value pairs.</param>
    private static void StartElement(XmlWriter document, string name, Dictionary<string, string> atts)
    {
        document.WriteStartElement(name);
        foreach (var attribute in atts)
        {
            document.WriteAttributeString(attribute.Key, attribute.Value);
        }
    }
}
