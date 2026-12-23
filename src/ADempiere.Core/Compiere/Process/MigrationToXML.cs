using System.Text;
using System.Xml;
using Compiere.Cm;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process to export an AD migration script as xml.
/// Port of <c>org.compiere.process.MigrationToXML</c> (239 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the migration export: the same <c>AD_Migration_ID</c> parameter (falling back to the
/// record id when run from the Migration window), the same XML document (<c>Migrations</c> root with
/// <c>MMigration.toXmlNode</c>), the same file name (<c>ReleaseNo_SeqNo_Name.xml</c>) and the same return messages.</para>
/// <para>Substitutions for the Java XML stack (which .NET does not provide):</para>
/// <list type="bullet">
/// <item><c>DocumentBuilderFactory</c>/<c>DocumentBuilder</c>/<c>newDocument()</c> → <see cref="XmlDocument"/>
/// (the <see cref="System.Xml"/> DOM, which is what <see cref="MMigration.ToXmlNode(XmlDocument)"/> returns nodes for).</item>
/// <item><c>TransformerFactory.setAttribute("indent-number", 2)</c> plus the <c>Transformer</c> with
/// <c>OMIT_XML_DECLARATION=no</c>, <c>INDENT=yes</c> and <c>STANDALONE=yes</c> → <see cref="XmlWriterSettings"/> with
/// <see cref="XmlWriterSettings.Indent"/> and a two-space <see cref="XmlWriterSettings.IndentChars"/>, writing the
/// document with <see cref="XmlDocument.Save(XmlWriter)"/>; the XML declaration is kept (the writer's default).
/// <c>STANDALONE=yes</c> has no <see cref="XmlWriterSettings"/> counterpart, so the declaration is written without the
/// standalone pseudo-attribute.</item>
/// <item><c>java.io.FileWriter</c>/<c>StreamResult</c>/<c>DOMSource</c> → <see cref="XmlWriter.Create(string, XmlWriterSettings)"/>
/// over the target path.</item>
/// <item><c>java.io.File</c> → the file path (<see cref="string"/>?), the substitution the ported
/// <c>DocAction.createTempFile</c> note documents. <c>File.createTempFile("adempiere_", "_" + fileName)</c> → a unique
/// path built in <see cref="Path.GetTempPath"/>, with the same <c>adempiere_</c> prefix and <c>"_" + fileName</c>
/// suffix; the file itself is created by <see cref="XmlWriter"/> when the document is written.
/// <c>tempFile.isFile()</c> → <see cref="File.Exists(string)"/>, <c>getAbsolutePath()</c> → the path itself.</item>
/// <item><c>log.log(Level.FINE, …)</c> → <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Fine"/>; <c>StringUtil.replace</c> → <see cref="StringUtil.Replace(string?, string, string)"/>.</item>
/// </list>
/// <para>Documented gaps (UI-only Java code, which has no counterpart here):</para>
/// <list type="bullet">
/// <item>The SWING file chooser (Java lines 102-142: <c>JFileChooser</c>, <c>FileNameExtensionFilter</c>,
/// <c>Env.getContext/setContext("Last Used Path")</c>, the <c>@OperationCancelled@</c> return and the
/// <c>HeadlessException</c> handling) is not ported: the port has no Swing UI. Its only effect was to let the user pick
/// the target file (and set the context value); without it the method always takes Java's temporary-file path below.</item>
/// <item>The ZK download (Java lines 167-210: reflection on <c>org.zkoss.zul.Filedownload</c>,
/// <c>ProcessUtil</c> class-loader fallback, <c>deleteOnExit()</c> and the <c>@XMLDownloadSuccessMessage@</c> return) is
/// not ported: the port has no ZK client, so the temporary file is written and
/// <c>@ExportedMigrationXMLTo@</c> with its path is returned, exactly as Java does for a programmatic/non-UI run.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port).</para>
/// </remarks>
public class MigrationToXML : SvrProcess
{
    /// <summary>Migration.</summary>
    private int migrationId = 0;

    /// <summary>File name.</summary>
    private string? fileName;

    /// <summary>Temporary file (a path, see the type remarks).</summary>
    private string? tempFile;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var migration = new MMigration(GetCtx(), migrationId, Get_TrxName());
        if (migration is null || migration.Is_New())
        {
            return "@NoMigrationFound@";  // No migration found
        }

        log.Log(LogLevel.Fine, "Creating xml document for migration: " + migration);
        var document = new XmlDocument();
        var root = document.CreateElement("Migrations");
        document.AppendChild(root);
        root.AppendChild(migration.ToXmlNode(document));

        //set up a transformer
        //  Java's TransformerFactory/Transformer (indent-number 2, OMIT_XML_DECLARATION=no, INDENT=yes,
        //  STANDALONE=yes) is replaced by the XmlWriterSettings below; see the type remarks.

        //  Come up with a temporary filename.
        fileName = migration.ReleaseNo + "_" + migration.SeqNo
                   + "_" + StringUtil.Replace(migration.Name!.Trim(), " ", "")
                   + ".xml";

        tempFile = null;

        //  #1926 - fix how the export process works.  The process needs to
        //  ask the user for the target file name in SWING and ZK.  Programmatic
        //  invocation of the process will default to a temporary file name
        //  saved in the user's default directory.
        //  Interface type is set by the UI dialogs.
        //
        //  Documented gap: the SWING file chooser (Java lines 102-142) and the ZK download (Java lines 167-210)
        //  have no counterpart in this port and are omitted; the temporary-file path below is the one Java takes for
        //  a programmatic (non-UI) invocation.

        // If tempFile has not been initialized or is not a file
        // then create a temporary file - this will happen if the
        // interface type is not Swing, in which case a temporary
        // file is needed, or if something went wrong in the file
        // chooser above. The later shouldn't happen but "Au cas ou..."
        if (tempFile is null || !File.Exists(tempFile))
        {
            // Create the temporary file
            tempFile = Path.Combine(Path.GetTempPath(),
                "adempiere_" + Guid.NewGuid().ToString("N") + "_" + fileName);
        }

        // The tempFile should now exist somewhere
        fileName = tempFile;

        log.Log(LogLevel.Fine, "Writing xml to file " + fileName);
        //create string from xml tree
        var settings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "  ",
            Encoding = Encoding.UTF8,
        };
        using (var writer = XmlWriter.Create(fileName!, settings))
        {
            document.Save(writer);
        }

        // "Exported migration to: " + fileName
        return "@ExportedMigrationXMLTo@: " + fileName;
    }

    /// <inheritdoc />
    protected override void Prepare()
    {
        var paras = GetParameter();
        foreach (var para in paras)
        {
            if ("AD_Migration_ID".Equals(para.GetParameterName()))
            {
                migrationId = para.GetParameterAsInt();
            }

            // File name removed as a parameter - #1926
        }

        // if run from Migration window
        if (migrationId == 0)
        {
            migrationId = GetRecord_ID();
        }

        log.Log(LogLevel.Fine, "AD_Migration_ID = " + migrationId);
    }
}
