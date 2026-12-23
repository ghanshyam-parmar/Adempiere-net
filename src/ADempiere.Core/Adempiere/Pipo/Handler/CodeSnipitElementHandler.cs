using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Apply a code snippet (search/replace in a source file) on import, after backing the file up into the package, and
/// export it as a <c>codesnipit</c> element.
/// Port of <c>org.adempiere.pipo.handler.CodeSnipitElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>;
/// <c>org.xml.sax.helpers.AttributesImpl</c> → <see cref="Dictionary{TKey,TValue}"/> of attribute name to value;
/// <c>org.xml.sax.SAXException</c> has no C# counterpart.</item>
/// <item><c>java.io.File</c>/<c>FileInputStream</c>/<c>FileWriter</c> → <see cref="FileInfo"/>,
/// <see cref="FileStream"/>, <see cref="StreamReader"/>/<see cref="StreamWriter"/>; <c>File.separator</c> →
/// <see cref="Path.DirectorySeparatorChar"/>; <c>File.getParentFile()</c>/<c>getCanonicalPath()</c> →
/// <see cref="FileSystemInfo"/> <c>Parent</c>/<c>FullName</c>. Java's <c>new File("")</c> means the current directory
/// whereas .NET rejects an empty path, so an empty package directory falls back to <c>"."</c>; and where Java would
/// throw a <c>NullPointerException</c> when no <c>packages</c> ancestor exists, the port keeps the same failure with the
/// null-forgiving operator.</item>
/// <item><c>SimpleDateFormat("yyMMddHHmmssSSSSZ")</c> keeps the <see cref="SimpleDateFormat"/> port of the same
/// pattern (its Java-to-.NET pattern translation is that class's substitution).</item>
/// <item><c>Adempiere.MAIN_VERSION</c> is not ported (the C# <c>Compiere.Adempiere</c> class has no version constant),
/// so the Java value is declared locally. Java also dereferences a missing <c>ReleaseNo</c> attribute
/// (<c>releaseNumber.equals("all")</c> throws a <c>NullPointerException</c>); the port compares with
/// <see cref="string.Equals(string?, string?, StringComparison)"/> instead, which simply does not match.</item>
/// <item><c>String.replaceAll(regex, replacement)</c> → <see cref="Regex.Replace(string, string, string)"/>;
/// <c>readReplace</c> keeps Java's "escape for a later regex" purpose but uses <see cref="Regex.Escape"/> for the
/// search side and the <c>$$</c> escape for the replacement side, because .NET replacement strings treat a backslash
/// literally (Java escapes it). The chain of Java <c>replaceAll</c> calls therefore becomes the two documented
/// escapes.</item>
/// <item>Java catches <c>Throwable</c> in <c>readReplace</c>; the port catches <see cref="Exception"/> (the only
/// catchable base type in .NET) and keeps the same <c>-1</c> result.</item>
/// </list>
/// </remarks>
public class CodeSnipitElementHandler : AbstractElementHandler
{
    /// <summary>Adempiere release the handler compares the package release against (Java's mutable
    /// <c>Adempiere.MAIN_VERSION</c>, whose value is <c>Release 3.9.4</c>).</summary>
    private const string MAIN_VERSION = "Release 3.9.4";

    /// <summary>Apply the code snippet described by a parsed <c>codesnipit</c> element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void StartElement(IDictionary<string, object?> ctx, Element element)
    {
        var elementValue = element.GetElementValue();
        string? objectStatus;
        log.Info(elementValue);
        objectStatus = "Update";
        var atts = element.Attributes;
        var releaseNumber = GetStringValue(atts, "ReleaseNo");
        //	Check Release Number
        if (string.Equals(MAIN_VERSION, releaseNumber, StringComparison.Ordinal)
            || string.Equals(releaseNumber, "all", StringComparison.Ordinal))
        {
            var sourceName = GetStringValue(atts, "filename");
            var targetDirectory = GetStringValue(atts, "filedir");
            var oldCode = GetStringValue(atts, "oldcode");
            var newCode = GetStringValue(atts, "newcode");

            var idDetail = 0;
            FileStream? source; // Stream for reading from the source file.
            FileStream? copy; // Stream for writing the copy.

            string? packagePath = null;
            string? sourcePath = null;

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
                sourcePath = parentDirectory.FullName;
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
            var fullDirectory = sourcePath + targetDirectory;
            string? targetDirectoryModified;
            string? fileDate = null;
            var slash1 = '\\';
            var slash2 = '/';
            if (Path.DirectorySeparatorChar == '/')
            {
                targetDirectoryModified = fullDirectory.Replace(slash1, slash2);
            }
            else
            {
                targetDirectoryModified = fullDirectory.Replace(slash2, slash1);
            }

            var file = new FileInfo(targetDirectoryModified + sourceName);
            log.Info(targetDirectoryModified + sourceName);
            //	TODO: derived force from user parameter
            var force = true;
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
                log.Info("Target Backup:" + targetDirectoryModified + sourceName);
                source = OpenInputfile(targetDirectoryModified + sourceName);
                var formatterFile = new SimpleDateFormat("yyMMddHHmmssSSSSZ");
                var today = DateTime.Now;
                fileDate = formatterFile.Format(today);
                copy = OpenOutputfile(Path.Combine(packagePath ?? "", "backup", fileDate + "_" + sourceName));
                log.Info("Source Backup:"
                         + Path.Combine(packagePath ?? "", "backup", fileDate + "_" + sourceName));
                CopyFile(source!, copy!);
                log.Info("Backup Complete");
            }

            var success = ReadReplace(targetDirectoryModified + sourceName, oldCode, newCode);

            //			Record in log
            var idBackup = DB.GetNextID(GetClientId(ctx), "AD_Package_Imp_Backup", GetTrxName(ctx));
            if (success != -1)
            {
                try
                {
                    idDetail = RecordLog(ctx, 1, sourceName, "codesnipit", 0, 0, objectStatus, sourceName, 0);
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
                    idDetail = RecordLog(ctx, 0, sourceName, "codesnipit", 0, 0, objectStatus, sourceName, 0);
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
                .Append(", '").Append(targetDirectoryModified + sourceName)
                .Append("', '").Append(Path.Combine(packagePath ?? "", "backup", fileDate + "_" + sourceName))
                .Append("')");

            var no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: GetTrxName(ctx));
            if (no == -1)
            {
                log.Info("Insert to import backup failed");
            }
        }
    }

    /// <summary>Find and replace code in a file (Java's <c>readReplace</c>).</summary>
    /// <param name="fname">File name.</param>
    /// <param name="oldPattern">Search pattern (already escaped for a regular expression at export).</param>
    /// <param name="replPattern">Replacement pattern.</param>
    /// <returns>0 on success, -1 when the replacement failed.</returns>
    public static int ReadReplace(string fname, string? oldPattern, string? replPattern)
    {
        var sb = new StringBuilder();

        try
        {
            using (var reader = new StreamReader(fname))
            {
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    line = Regex.Replace(line, oldPattern!, replPattern!);
                    Console.Error.WriteLine(line);
                    sb.Append(line).Append('\n');
                }
            }

            File.WriteAllText(fname, sb.ToString());
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("error replacing codesnipit " + e);
            return -1;
        }

        return 0;
    }

    /// <summary>Handle the end of the element (nothing to do).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void EndElement(IDictionary<string, object?> ctx, Element element)
    {
    }

    /// <summary>Write the <c>codesnipit</c> element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var fileDir = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_File_Directory);
        var fileName = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_FileName);
        var oldCode = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_Package_Code_Old);
        var newCode = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_Package_Code_New);
        var releaseNo = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_ReleaseNo);
        var atts = CreateSnipitBinding(new Dictionary<string, string>(StringComparer.Ordinal), fileDir, fileName,
            oldCode, newCode, releaseNo);
        StartElement(document, "codesnipit", atts);
        document.WriteEndElement();
    }

    /// <summary>Fill the attributes of the element (Java's <c>createSnipitBinding</c>).</summary>
    /// <param name="atts">Attribute bag to fill.</param>
    /// <param name="fileDir">File directory.</param>
    /// <param name="fileName">File name.</param>
    /// <param name="oldCode">Old code.</param>
    /// <param name="newCode">New code.</param>
    /// <param name="releaseNo">Release number.</param>
    /// <returns>The filled attribute bag.</returns>
    private static Dictionary<string, string> CreateSnipitBinding(Dictionary<string, string> atts, string fileDir,
        string fileName, string oldCode, string newCode, string releaseNo)
    {
        atts.Clear();
        atts["filedir"] = fileDir;
        atts["filename"] = fileName;
        var preOldCode = oldCode;
        var preNewCode = newCode;
        //	Java escapes a subset of the regex metacharacters so the code can be used by String.replaceAll later; this
        //	uses the complete .NET counterparts (pattern escape, replacement dollar escape) - see the type remarks.
        var modOldCode = Regex.Escape(preOldCode);
        var modNewCode = preNewCode.Replace("$", "$$", StringComparison.Ordinal);
        atts["oldcode"] = modOldCode;
        atts["newcode"] = modNewCode;
        atts["ReleaseNo"] = releaseNo;
        return atts;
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
