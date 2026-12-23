using Adempiere.Process;
using Adempiere.Process.Rpl;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Print.Export;

/// <summary>
/// Import an XML replication document produced by <c>ModelExporter</c>.
/// Port of <c>org.adempiere.process.rpl.imp.ModelImporter</c> (154 Java lines); Java package
/// <c>org.adempiere.process.rpl.imp</c> → C# namespace <c>Adempiere.Print.Export</c> per the staging batch that groups
/// the exporter family here (its natural home is <c>Adempiere\Process\Rpl\Imp\</c> — see the rebase note).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// the lead relocates it by its declared namespace after integration.</para>
/// <para><b>Ported members</b> (Java line ranges): the class (51), the fields (54-67), <c>prepare</c> (73-110),
/// <c>doIt</c> (117-136) and <c>main</c> (138-152). It runs on the ported <see cref="SvrProcess"/> template and the
/// ported <see cref="ImportHelper"/>, whose <c>importXMLDocument</c>/<c>getResultLog</c> it calls exactly as Java
/// does.</para>
/// <para><b>Documented omissions</b>:</para>
/// <list type="bullet">
/// <item>The <c>p_C_DocType_ID</c> field (57): declared in Java with an unused "Document Type Parameter" comment and
/// never read or assigned; omitted under the house rule against unused members.</item>
/// <item>The commented-out <c>fileNameOr</c>/<c>XmlExport-test.xml</c> block (120-126) is Java comment, not code.</item>
/// <item>The <c>if (p_FileName == null)</c> default file name (98-107): unreachable, because <c>p_FileName</c> is
/// initialised to <c>""</c> (64) and only assigned from a non-null parameter (the null-parameter branch at 86-87 does
/// nothing). Its purpose (<c>Ini.findAdempiereHome()</c>) is not exposed by the ported <c>Ini</c> either.</item>
/// </list>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>org.adempiere.process.rpl.XMLHelper.createDocumentFromFile(String)</c> → the ported
/// <see cref="XMLHelper.CreateDocumentFromFile(string)"/> (the <c>Adempiere.Process.Rpl.XMLHelper</c> port is on disk
/// now, so the Java call is reproduced literally — the 144-line Java helper is not inlined here). The Java
/// <c>ParserConfigurationException</c>/<c>SAXException</c>/<c>IOException</c> surface as
/// <see cref="System.Xml.XmlException"/>/<see cref="IOException"/>; C# has no checked exceptions, so none is
/// declared.</item>
/// <item><c>org.w3c.dom.Document</c> → <see cref="System.Xml.XmlDocument"/>; the file reading/schema-hardening stays in
/// <see cref="XMLHelper"/>; <c>ProcessInfoParameter[]</c>/<c>getParameter()</c> → <see cref="SvrProcess.GetParameter"/>;
/// <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>System.out.println</c> → <see cref="Console.WriteLine"/>; <c>throws Exception</c> has no C# counterpart.</item>
/// <item><c>Msg.getMsg(getCtx(), "ImportModelProcessResult")</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string)"/>;
/// <c>addLog(0, null, null, msg)</c> → <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string)"/>.</item>
/// <item><c>main</c>: <c>Adempiere.startupEnvironment(false)</c> (143) and <c>CLogMgt.setLoggerLevel(Level.INFO, null)</c>
/// (140) are not available — <c>Compiere.Adempiere</c> is a documented partial port and <see cref="CLogMgt"/> exposes
/// <see cref="CLogMgt.SetLevel"/> only. The port keeps the level setting and assumes an already-started environment;
/// the process is started with a <see langword="null"/> transaction as in Java (the ported parameter is non-nullable,
/// hence the null-forgiving operator).</item>
/// </list>
/// <para><b>Rebase notes</b>: the natural home is <c>Adempiere\Process\Rpl\Imp\ModelImporter.cs</c> (namespace
/// <c>Adempiere.Process.Rpl.Imp</c>), next to the <c>XMLHelper</c> and <c>ImportHelper</c> it already uses.</para>
/// </remarks>
public class ModelImporter : SvrProcess
{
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

        var sb = new System.Text.StringBuilder("AD_Table_ID=").Append(AD_Table_ID);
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
    /// Process — parse the XML file and import it (Java <c>doIt</c>).
    /// </summary>
    /// <returns>The import result log.</returns>
    protected override string? DoIt()
    {
        //	Load XML file and parse it
        var documentToBeImported = XMLHelper.CreateDocumentFromFile(p_FileName);

        var importHelper = new ImportHelper(GetCtx());
        importHelper.ImportXMLDocument(documentToBeImported, Get_TrxName());

        var resultMsg = importHelper.GetResultLog();

        AddLog(0, null, null, Msg.GetMsg(GetCtx(), "ImportModelProcessResult") + "\n" + resultMsg);
        return resultMsg;
    }

    /// <summary>
    /// Test entry point (Java <c>main</c>).
    /// </summary>
    /// <remarks>The Java arguments are unused; <c>Adempiere.startupEnvironment(false)</c> and
    /// <c>CLogMgt.setLoggerLevel</c> are not ported (see the type remarks).</remarks>
    public static void Main()
    {
        CLogMgt.SetLevel(LogLevel.Info);

        var pi = new ProcessInfo("Test Import Model", 1000000);
        pi.SetAD_Client_ID(11);
        pi.SetAD_User_ID(100);

        var modelImporter = new ModelImporter();
        modelImporter.StartProcess(Env.GetCtx(), pi, null!);

        Console.WriteLine("Process=" + pi.GetTitle() + " Error=" + pi.IsError() + " Summary=" + pi.GetSummary());
    }
}
