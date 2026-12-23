using System.Text;
using System.Xml;
using Adempiere.Process;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Print.Export;

/// <summary>
/// Export a record (or the records of an export format) as an XML replication document and write it to a file.
/// Port of <c>org.adempiere.process.rpl.exp.ModelExporter</c> (161 Java lines); Java package
/// <c>org.adempiere.process.rpl.exp</c> → C# namespace <c>Adempiere.Print.Export</c> per the staging batch that groups
/// the exporter family here (its natural home is <c>Adempiere\Process\Rpl\Exp\</c> — see the rebase note).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// the lead relocates it by its declared namespace after integration.</para>
/// <para><b>Ported members</b> (Java line ranges): the class (50), the fields (53-66), <c>prepare</c> (72-108),
/// <c>doIt</c> (115-146) and <c>main</c> (148-160). The process body is ported unchanged; it uses the ported
/// <see cref="SvrProcess"/> template and the ported replication helpers (<see cref="ExportHelper"/>,
/// <c>MEXPFormat</c>, <see cref="MReplicationStrategy"/>).</para>
/// <para><b>Documented omissions</b>:</para>
/// <list type="bullet">
/// <item>The <c>p_C_DocType_ID</c> field (56): Java declares it with an unused "Document Type Parameter" comment and
/// never reads or assigns it. It is omitted under the house rule against unused members; no parameter branch ever
/// assigned it (the process parameters are <c>EXP_Format_ID</c> and <c>FileName</c> only).</item>
/// <item>The first half of the <c>if (p_FileName == null)</c> default file name (97-106): it is unreachable. The field
/// is initialised to <c>""</c> (63) and the only assignment is from a non-null parameter, because the null-parameter
/// branch (85-86) does nothing — so <c>p_FileName</c> can never be null there. The block's reason for existing is
/// deleted Java behaviour anyway (<c>org.compiere.util.Ini.findAdempiereHome()</c> is not exposed by the ported
/// <c>Ini</c>, which documents the gap).</item>
/// <item>The in-memory transform (131-134): Java serialises the DOM once into a <c>StringWriter</c> and never reads the
/// result (only the second transform, to the file, is observable; the later <c>writer.flush()/close()</c> calls on that
/// dead writer are equally inert). The text is produced once, directly into the file.</item>
/// <item>The <c>TransformerException</c> rethrow with <c>ex.printStackTrace()</c> (141-143): the catch logs the failure
/// through <see cref="CLogger"/> (the port's only stack-trace channel) and rethrows; C# has no checked
/// <c>TransformerException</c>, so the catch is <see cref="Exception"/>.</item>
/// </list>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>; <c>javax.xml.transform.TransformerFactory</c>/
/// <c>Transformer</c>/<c>DOMSource</c>/<c>StreamResult</c> → <see cref="XmlWriter"/> over the DOM document:
/// <c>OutputKeys.METHOD = "xml"</c> is the serializer default, <c>OutputKeys.INDENT = "yes"</c> →
/// <see cref="XmlWriterSettings.Indent"/>, and Java's commented-out <c>indent-number</c> property is a comment. The
/// UTF-8 output (Java's transformer default) is written without a BOM, and
/// <see cref="XmlWriterSettings.NewLineHandling"/> is <see cref="NewLineHandling.None"/> so element text newlines are not
/// rewritten (the same settings the ported <c>PackOut</c> transformer replacement documents).</item>
/// <item><c>X_AD_ReplicationTable.REPLICATIONTYPE_Merge</c>: the generated C# class does not emit the
/// reference-list constants, so the Java value <c>"M"</c> is declared as a private const — the same substitution the
/// ported <c>ExportModelValidator</c> and <c>ImportHelper</c> document. <c>ModelValidator.TYPE_AFTER_CHANGE</c> →
/// <see cref="ModelValidator.TYPE_AFTER_CHANGE"/>.</item>
/// <item><c>ProcessInfoParameter[]</c>/<c>getParameter()</c> → <see cref="SvrProcess.GetParameter"/>; <c>StringBuffer</c>
/// → <see cref="StringBuilder"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>throws Exception</c> has no
/// C# counterpart.</item>
/// <item><c>new File("")</c> vs <see cref="FileInfo"/>: an empty file name is accepted by Java's <c>File</c> (and only
/// fails when the stream is opened); <see cref="FileInfo"/> rejects it in the constructor with
/// <see cref="ArgumentException"/>. The failure is still raised before anything is exported, as in Java.</item>
/// <item><c>main</c>: <c>Adempiere.startupEnvironment(true)</c> (151) and <c>CLogMgt.setLoggerLevel(Level.INFO, null)</c>
/// (150) are not available — <c>Compiere.Adempiere</c> is a documented partial port (no connection/client/system boot)
/// and <see cref="CLogMgt"/> exposes <see cref="CLogMgt.SetLevel"/> only. The ported entry point therefore assumes an
/// already-started environment (it keeps the level setting) and starts the process through the normal
/// <see cref="SvrProcess.StartProcess"/> with a <see langword="null"/> transaction (Java passes <c>null</c> too; the
/// port's parameter is non-nullable, hence the null-forgiving operator).</item>
/// </list>
/// <para><b>Rebase note</b>: the natural home is <c>Adempiere\Process\Rpl\Exp\ModelExporter.cs</c> (namespace
/// <c>Adempiere.Process.Rpl.Exp</c>); it shares <see cref="ExportHelper"/> with <c>Adempiere.Process.Export</c> and the
/// replication wrappers. Nothing outside this file needs to change for the move.</para>
/// </remarks>
public class ModelExporter : SvrProcess
{
    /// <summary>Replication type: merge (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Merge</c>; not emitted by the
    /// generated class).</summary>
    private const string REPLICATIONTYPE_Merge = "M";

    /// <summary>Client parameter (Java <c>p_AD_Client_ID</c>).</summary>
    protected int p_AD_Client_ID = 0;

    /// <summary>Record ID (Java <c>p_Record_ID</c>).</summary>
    protected int p_Record_ID = 0;

    /// <summary>Export format ID (Java <c>p_EXP_Format_ID</c>).</summary>
    protected int p_EXP_Format_ID = 0;

    /// <summary>File name (Java <c>p_FileName</c>).</summary>
    protected string p_FileName = "";

    /// <summary>Table ID (Java <c>AD_Table_ID</c>).</summary>
    private int AD_Table_ID = 0;

    /// <summary>
    /// Get Parameters (Java <c>prepare</c>).
    /// </summary>
    /// <remarks>
    /// The Java <c>p_C_DocType_ID</c> field and the unreachable <c>p_FileName == null</c> default-file-name block are
    /// omitted (see the type remarks).
    /// </remarks>
    protected override void Prepare()
    {
        p_Record_ID = GetRecord_ID();
        if (p_AD_Client_ID == 0)
        {
            p_AD_Client_ID = Env.GetAD_Client_ID(GetCtx());
        }

        AD_Table_ID = GetTable_ID();

        var sb = new StringBuilder("AD_Table_ID=").Append(AD_Table_ID);
        sb.Append("; Record_ID=").Append(GetRecord_ID());
        //	Parameter
        var parameters = GetParameter();
        foreach (var parameter in parameters)
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() is null)
            {
                //	Java has an empty statement here.
            }
            else if (name == "EXP_Format_ID")
            {
                p_EXP_Format_ID = parameter.GetParameterAsInt();
            }
            else if (name == "FileName")
            {
                p_FileName = (string)parameter.GetParameter()!;
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        if (p_EXP_Format_ID == 0)
        {
            p_EXP_Format_ID = p_Record_ID;
        }

        log.Info(sb.ToString());
    }

    /// <summary>
    /// Process — export the format and write the XML file (Java <c>doIt</c>).
    /// </summary>
    /// <returns><c>"Exported"</c>.</returns>
    protected override string? DoIt()
    {
        var exportHelper = new ExportHelper(GetCtx(), p_AD_Client_ID);
        var exportFormat = new MEXPFormat(GetCtx(), p_EXP_Format_ID, Get_TrxName());
        var file = new FileInfo(p_FileName);
        var document = exportHelper.ExportRecord(exportFormat, "", MReplicationStrategy.REPLICATION_TABLE,
            REPLICATIONTYPE_Merge, ModelValidator.TYPE_AFTER_CHANGE);
        //	Save the document to the disk file: Java's Transformer with METHOD=xml and INDENT=yes over a DOMSource.
        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true,
            NewLineHandling = NewLineHandling.None,
        };

        //	=================================== Write to Disk
        try
        {
            using var writer = XmlWriter.Create(file.FullName, settings);
            //	Java dereferences the document through the DOMSource; an export format without matching records makes
            //	exportRecord answer null, which fails at the transform in Java too.
            document!.Save(writer);
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "export", ex);	//	Java: ex.printStackTrace();
            throw;
        }

        return "Exported";
    }

    /// <summary>
    /// Test entry point (Java <c>main</c>).
    /// </summary>
    /// <remarks>The Java arguments are unused; <c>Adempiere.startupEnvironment(true)</c> and
    /// <c>CLogMgt.setLoggerLevel</c> are not ported (see the type remarks).</remarks>
    public static void Main()
    {
        CLogMgt.SetLevel(LogLevel.Info);

        var pi = new ProcessInfo("Test Import Model", 1000000);
        pi.SetAD_Client_ID(11);
        pi.SetAD_User_ID(100);

        var modelExporter = new ModelExporter();
        modelExporter.StartProcess(Env.GetCtx(), pi, null!);
    }
}
