using System.Globalization;
using System.Text;
using Adempiere.Exceptions;
using Adempiere.Pdf;
using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Print;
using Compiere.Print.Layout;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.desktop;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using Component = org.adempiere.webui.component;
using DrillEvent = org.adempiere.webui.@event.DrillEvent;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;
using ZoomEvent = org.adempiere.webui.@event.ZoomEvent;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.window;

/// <summary>
/// Print view frame (ZK report viewer window). Port of <c>org.adempiere.webui.window.ZkReportViewer</c> (1319 Java
/// lines): the report viewer window with the preview-type, drill, print-format and report-view combo boxes, the
/// customize/find/send-mail/archive/export/load/refresh tool-bar buttons, the summary check box and the report iframe,
/// plus the report render, export, archive, e-mail, drill-down/drill-across/zoom, find and close actions.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> every field and method of the Java class - the constructor, <c>init</c>, <c>renderReport</c>,
/// <c>makePrefix</c>, <c>dynInit</c>, <c>fillComboReport</c>, <c>fillComboReportView</c>, <c>selectReportView</c>,
/// <c>revalidate</c>, <c>onClose</c>, <c>onEvent</c>, <c>actionPerformed</c>, <c>cmd_render</c>, <c>executeDrill</c>,
/// <c>cmd_window</c>, <c>cmd_sendMail</c>, <c>cmd_archive</c>, <c>cmd_export</c>, <c>cmd_load</c>, <c>exportFile</c>,
/// <c>cmd_report()</c>, <c>cmd_isSummary</c>, <c>cmd_reportView</c>, <c>cmd_report(boolean)</c>, <c>cmd_find</c>,
/// <c>launchProcessPara</c> and <c>cmd_customize</c>. The SQL text, the combo-box fills, the output-type fallbacks,
/// the role checks and the Java quirks (the CSV selection falling through to index 0, the XLSX temp file using the
/// <c>.xls</c> suffix, the unused constructor <c>title</c> argument, the report-view combo reading all rows plus the
/// optional empty pair) are preserved.
/// </para>
/// <para><b>ZK stand-ins:</b> the ported widgets of <c>org.adempiere.webui.component</c> are state stand-ins
/// (<see cref="Component.Window"/>, <see cref="Component.ToolBar"/>, <see cref="Component.ToolBarButton"/>,
/// <see cref="Component.Listbox"/>, <see cref="Component.ListItem"/>, <see cref="Component.Label"/>,
/// <see cref="Component.Checkbox"/>, <see cref="Component.ConfirmPanel"/>, <see cref="Component.Separator"/>,
/// <see cref="Component.Borderlayout"/>, <see cref="Component.North"/>, <see cref="Component.Center"/>,
/// <see cref="Component.Hbox"/>, <see cref="Component.Vbox"/> and <see cref="Component.Button"/>). The component tree is
/// built and kept exactly as in Java, but the ZK DOM, the browser iframe and live event dispatch are not available.
/// The ZK types that have no ported component - <c>Iframe</c>, <c>AMedia</c>, <c>Div</c> and <c>Menuitem</c> - are the
/// small nested stand-ins <see cref="ReportIframe"/>, <see cref="ReportMedia"/>, <see cref="ReportDiv"/> and
/// <c>object?</c> (Menuitem; Java never assigns <c>m_ddM</c>/<c>m_daM</c> either).
/// </para>
/// <para><b>Substitutions:</b></para>
/// <list type="bullet">
/// <item><c>ReportEngine.createHTML</c>/<c>createXLS</c>/<c>createXLSX</c>/<c>createCSV</c> are documented gaps of the
/// ported <see cref="ReportEngine"/>; the same one-line bodies are used here through their <c>ExportFormat*</c>
/// classes (<see cref="ExportFormatHTML"/>, <see cref="ExportFormatXLS"/>, <see cref="ExportFormatXLSX"/>,
/// <see cref="ExportFormatCSV"/>), exactly as the WinForms <c>Viewer</c> port does. The HTML output cannot forward the
/// Java <c>HTMLExtension(contextPath, "rp", getUuid())</c>: the ported <see cref="ExportFormatHTML.CreateHTML(FileInfo,bool)"/>
/// has no <c>IHTMLExtension</c> overload (documented on that class) and <c>Executions.getCurrent()</c>/<c>getUuid()</c>
/// do not exist, so the plain HTML document (Java's null-extension path) is written.</item>
/// <item><c>ArchiveEngine.isValid(layout)</c> is a documented gap of the ported <see cref="ArchiveEngine"/>; the Java
/// body (<c>layout != null &amp;&amp; new ITextDocument().isValid(layout) &amp;&amp; layout.getNumberOfPages() &gt; 0</c>)
/// is reproduced verbatim in <see cref="isArchiveValid"/> over the ported <see cref="ITextDocument.IsValid"/>.</item>
/// <item><c>AReport.getAD_Table_ID(tableName)</c> (the class lives only in the WinForms assembly) is mapped to
/// <see cref="MTable.GetTableID"/>, which is the body of that Java helper.</item>
/// <item><c>AEnv.zoom(MQuery)</c> is not declared by the ported <see cref="AEnv"/> (it only has
/// <c>zoom(int, MQuery)</c>); the Java body is reproduced verbatim in the private <see cref="zoom"/> helper, which ends
/// in the ported <c>AEnv.zoom(AD_Window_ID, query)</c>. <c>DB.isSOTrx</c> is also not ported, so the flag is read with
/// the same query <c>DB.isSOTrx</c> runs (<c>SELECT IsSOTrx FROM table WHERE whereClause</c>).</item>
/// <item><c>DB.getKeyNamePairs(sql, true, AD_Table_ID)</c>: the second Java argument means "prepend the optional
/// (-1, "") pair"; the ported <see cref="DB.GetKeyNamePairs"/> uses that argument as "first row only". The port
/// therefore reads every row (<c>false</c>) and prepends <c>new KeyNamePair(-1, "")</c> itself, reproducing the Java
/// list.</item>
/// <item><c>MPrintFormat.get(ctx, id, true)</c> and the other generated-model accessors use the ported
/// <see cref="MPrintFormat.Get"/>/properties (<c>AD_Table_ID</c>, <c>AD_ReportView_ID</c>, <c>IsSummary</c> == "Y",
/// <c>IsForm</c> == "Y", <c>GetID()</c>, <c>SetLanguage</c>/<c>SetTranslationLanguage</c>,
/// <c>CreateFromTable</c>/<c>CreateFromReportView</c>/<c>CopyToClient</c>). <c>MRole.isCanReport</c>/<c>isCanExport</c>/
/// <c>isCanLoad</c> are <see cref="MRole.CanReportTable"/>/<see cref="MRole.CanExportTable"/>/
/// <see cref="MRole.CanLoadTable"/>; <c>isAllow_HTML_View</c>/<c>isAllow_XLS_View</c> are the generated
/// <see cref="MRole.Allow_HTML_View"/>/<see cref="MRole.Allow_XLS_View"/> properties compared to <c>"Y"</c>.</item>
/// <item><c>File.createTempFile(prefix, suffix, dir)</c> is <see cref="createTempFile"/> (a unique
/// <see cref="Guid"/>-named file created empty under <c>Path.GetTempPath()</c>). <c>System.getProperty("java.io.tmpdir")</c>
/// is <c>Path.GetTempPath()</c>; <c>java.util.logging.Level.FINE</c> is <see cref="LogLevel.Fine"/> with
/// <see cref="CLogMgt.IsEnabled"/>; <c>log.log(Level, ...)</c> is <see cref="CLogger.Log"/>.</item>
/// <item><c>Fileupload.get(true)</c>/<c>Media</c> are not ported. The web layer (or a test) supplies the selected file
/// through <see cref="FileUploadProvider"/> (file name + bytes); when it is unset the action logs and returns, like
/// Java's cancelled file chooser. The bytes are written to a temp file and imported with
/// <see cref="ImpExpUtil.ImportPrintFormat"/> exactly as Java does.</item>
/// <item><c>Filedownload.save(media, name)</c> is not ported (no browser download layer): the exported media is kept on
/// <see cref="LastDownload"/> and the file path/name is logged, the substitution the ported <c>WBrowser</c> documents.
/// <c>AMedia</c> is <see cref="ReportMedia"/>.</item>
/// <item><c>WEMailDialog</c>: Java passes the attachment as the seventh constructor argument; the ported
/// <see cref="WEMailDialog(object?, string?, MUser?, string?, string?, string?)"/> has six arguments, so the attachment
/// produced by <c>m_reportEngine.getPDF(null)</c> is set through <c>WEMailDialog.setAttachment(...)</c>.</item>
/// <item><c>ProcessModalDialog(null, windowNo, pi)</c> is the ported four-argument
/// (<c>asyncProcess</c>, <c>windowNo</c>, <c>pi</c>, <c>autoStart</c> = false) constructor. The ported dialog has
/// <c>isValidDialog</c>/<c>isOK</c>/<c>runProcess</c> but no <c>setPage(Page)</c>/<c>doModal()</c> (no ZK page/modal
/// loop), so those two Java lines are omitted; the parameter dialog's OK/cancel outcome does not exist and the process
/// is run as if it had been confirmed.</item>
/// <item><c>window.getPage()</c>, <c>getUuid()</c>, <c>Executions</c> and ZK <c>addEventListener</c> on the window do not
/// exist on the ported <see cref="Component.Window"/>. The three Java anonymous listeners (<c>onZoom</c>,
/// <c>DrillEvent.ON_DRILL_ACROSS</c>, <c>DrillEvent.ON_DRILL_DOWN</c>) are kept in <c>windowEventListeners</c> and
/// dispatched by <see cref="onEvent"/> when a <see cref="ZkEvent"/> with that name arrives. <c>winExportFile.onClose()</c>
/// is <c>dispose()</c> (<see cref="Component.Window"/> has no <c>onClose</c>).</item>
/// <item><c>toolBar.setHeight("100%")</c>, <c>north.setParent(layout)</c>/<c>setCollapsible(false)</c> and the
/// orientation constructor <c>new Separator("vertical")</c> have no counterpart on the ported stand-ins
/// (<see cref="Component.ToolBar"/> has no size state, <see cref="Component.North"/> has no parent/collapsible state,
/// <see cref="Component.Separator"/> is parameterless); the layout is registered through
/// <see cref="Component.Borderlayout.appendChild"/> and <c>setFlex(true)</c> and the separators are created plain. The
/// <c>Div</c> of the export dialog is <see cref="ReportDiv"/>.</item>
/// <item><b>Layout refresh after a format/query change:</b> the ported <see cref="ReportEngine.SetPrintFormat"/> only
/// assigns the format and <see cref="ReportEngine.SetQuery"/> only regenerates the print data; <c>ReportEngine</c>
/// caches its layout and neither clears it (documented gaps of that class, BR&nbsp;[236]/[237] rely on the Java
/// re-creation). <see cref="reloadReportEngine"/> therefore rebuilds the engine with the same context, print format,
/// query, print info and copied view/type/window/process/summary settings after <c>setPrintFormat</c>/<c>setQuery</c>, so
/// the next <c>renderReport</c>/archive sees fresh print data and a fresh layout. The engine instance passed to the
/// constructor is replaced by that rebuilt engine (the transaction name is not exposed by <c>ReportEngine</c> and is
/// therefore not copied).</item>
/// </list>
/// <para><b>Documented gaps:</b></para>
/// <list type="bullet">
/// <item>The interactive ZK <c>FindWindow</c> dialog is only a thin port (<c>FindWindow(int, String)</c>; no field grid,
/// no editors, no OK/Cancel loop and no extended constructor with table/where/fields/tab id). <c>cmd_find</c> runs all
/// the Java SQL and field discovery and then builds the available <c>FindWindow(m_WindowNo, title)</c>, setting the
/// table name and where-extended values; the dialog itself cannot collect a new query, so the existing engine query is
/// kept and the report is re-rendered/revalidated as if the dialog had been confirmed unchanged. When the table has no
/// tab (<c>findFields == null</c>) the process-parameter path below is used.</item>
/// <item>No ZK page / iframe DOM: <see cref="previewType"/> selects the renderer and <see cref="ReportIframe.Content"/>
/// (also exposed as <see cref="RenderedMedia"/>) holds the generated media (file path, format, content type) for a web
/// layer to serve.</item>
/// </list>
/// </remarks>
public class ZkReportViewer : Component.Window
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 4640088641140012438L;

    private const string EVENT_ON_CLICK = "onClick";

    private const string EVENT_ON_SELECT = "onSelect";

    private const string EVENT_ON_RIGHT_CLICK = "onRightClick";

    /// <summary>Window No.</summary>
    private readonly int m_WindowNo;

    /// <summary>Print Context.</summary>
    private IDictionary<string, object?>? m_ctx;

    /// <summary>Setting Values.</summary>
    private bool m_setting = false;

    /// <summary>Report Engine.</summary>
    private ReportEngine? m_reportEngine;

    /// <summary>Table ID.</summary>
    private int m_AD_Table_ID = 0;

    private bool m_isCanExport;

    private bool m_isAllowHTMLView;

    private bool m_isAllowXLSView;

    /// <summary>Export Handler.</summary>
    private ReportExportHandler? exportHandler = null;

    private MQuery? m_ddQ = null;

    private MQuery? m_daQ = null;

    // The ZK Menuitem type is not ported; the two fields are never assigned in Java either (they stay null).
    private object? m_ddM = null;

    private object? m_daM = null;

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ZkReportViewer));

    private readonly StatusBarPanel statusBar = new StatusBarPanel();

    private readonly Component.ToolBar toolBar = new Component.ToolBar();

    private readonly Component.ToolBarButton bSendMail = new Component.ToolBarButton();

    private readonly Component.ToolBarButton bArchive = new Component.ToolBarButton();

    private readonly Component.ToolBarButton bCustomize = new Component.ToolBarButton();

    private readonly Component.ToolBarButton bFind = new Component.ToolBarButton();

    private readonly Component.ToolBarButton bExport = new Component.ToolBarButton();

    private readonly Component.Listbox comboReport = new Component.Listbox();

    private readonly Component.Label labelDrill = new Component.Label();

    private readonly Component.Listbox comboDrill = new Component.Listbox();

    private readonly Component.Listbox previewType = new Component.Listbox();

    private readonly Component.ToolBarButton bRefresh = new Component.ToolBarButton();

    private ReportIframe? iframe;

    private Component.Window? winExportFile = null;

    private readonly Component.ConfirmPanel confirmPanel = new Component.ConfirmPanel(true);

    private readonly Component.Listbox cboType = new Component.Listbox();

    private readonly Component.Checkbox summary = new Component.Checkbox();

    //	FR [ 237 ]
    private readonly Component.Listbox comboReportView = new Component.Listbox();

    //	BR [1019]
    /// <summary>Is Can Load.</summary>
    private bool m_IsCanLoad = false;

    /// <summary>Load Tool Bar Button.</summary>
    private readonly Component.ToolBarButton bLoad = new Component.ToolBarButton();

    /// <summary>Java window-level anonymous event listeners, by event name (onZoom / onDrillAcross / onDrillDown).</summary>
    private readonly Dictionary<string, Action<ZkEvent>> windowEventListeners = [];

    /// <summary>
    /// The report engine (Java <c>m_reportEngine</c>); kept for the stub's public <see cref="Report"/> accessor and as a
    /// port accessor (the Java field is private).
    /// </summary>
    public object? Report => m_reportEngine;

    /// <summary>Port accessor: the media currently shown in the report iframe (Java <c>iframe.getContent()</c>).</summary>
    public ReportMedia? RenderedMedia => iframe?.Content;

    /// <summary>
    /// Port accessor: the last file handed to the unported ZK <c>Filedownload.save</c> by <c>exportFile()</c>, for the
    /// web layer to serve.
    /// </summary>
    public ReportMedia? LastDownload { get; private set; }

    /// <summary>
    /// Port hook substituting the unported ZK <c>Fileupload.get(true)</c> of <c>cmd_load()</c>: returns the selected
    /// file name and bytes, or <see langword="null"/> when the user cancelled. Not set means the load is cancelled
    /// (logged).
    /// </summary>
    public Func<(string? FileName, byte[]? Data)?>? FileUploadProvider { get; set; }

    /// <summary>
    /// Static layout (Java <c>init()</c>): builds the border layout with the tool bar, the report iframe and the buttons,
    /// renders the report and registers the zoom/drill listeners.
    /// </summary>
    /// <remarks>Java <c>new ZkReportViewer(ReportEngine re, String title)</c> also receives a <c>title</c>; the Java
    /// constructor never uses it (the window title is set by <c>revalidate()</c>), so the argument is ignored here too.</remarks>
    public ZkReportViewer(ReportEngine re, string? title)
    {
        _ = title;

        log.Info("");
        m_WindowNo = (SessionManager.getAppDesktop() as IDesktop)?.registerWindow(this) ?? 0;
        Env.SetContext(re.GetCtx(), m_WindowNo, "_WinInfo_IsReportViewer", "Y");
        m_reportEngine = re;
        m_AD_Table_ID = re.GetPrintFormat().AD_Table_ID;
        if (!MRole.GetDefault().CanReportTable(m_AD_Table_ID))
        {
            FDialog.error(m_WindowNo, this, "AccessCannotReport", m_reportEngine.GetName());
            this.onClose();
        }

        m_isCanExport = MRole.GetDefault().CanExportTable(m_AD_Table_ID);
        //	BR [1019]
        m_IsCanLoad = MRole.GetDefault().CanLoadTable(m_AD_Table_ID);
        var roleCurrent = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
        m_isAllowHTMLView = roleCurrent.Allow_HTML_View == "Y";
        m_isAllowXLSView = roleCurrent.Allow_XLS_View == "Y";
        try
        {
            m_ctx = m_reportEngine.GetCtx();
            //	Load export
            exportHandler = new ReportExportHandler(m_ctx, m_reportEngine);
            init();
            dynInit();

            if (!isArchiveValid(m_reportEngine.GetLayout()))
            {
                log.Warning("Cannot archive Document");
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
            FDialog.error(m_WindowNo, this, "LoadError", getLocalizedMessage(e));
            this.onClose();
        }
    }

    private void init()
    {
        var layout = new Component.Borderlayout();
        layout.setStyle("position: absolute; height: 99%; width: 99%");
        this.appendChild(layout);
        this.setStyle("width: 100%; height: 100%; position: absolute");

        // Java: toolBar.setHeight("100%"); the ported ToolBar stand-in has no size state (ZK layout only).

        previewType.setMold("select");
        previewType.appendItem("PDF", "PDF");
        previewType.appendItem("CSV", "CSV");
        if (m_isAllowHTMLView)
        {
            previewType.appendItem("HTML", "HTML");
        }

        if (m_isAllowXLSView)
        {
            previewType.appendItem("Excel", "XLS");
            previewType.appendItem("XLSX", "XLSX");
        }

        toolBar.appendChild(previewType);
        previewType.addEventListener(EVENT_ON_SELECT, this);
        toolBar.appendChild(new Component.Separator());

        //	set default type
        var engineReportType = m_reportEngine!.GetReportType();
        var type = engineReportType;
        if (type == null)
        {
            type = m_reportEngine.GetPrintFormat().IsForm == "Y"
                ? MSysConfig.GetValue("ZK_REPORT_FORM_OUTPUT_TYPE", Env.GetAD_Client_ID(Env.GetCtx()))
                : MSysConfig.GetValue("ZK_REPORT_TABLE_OUTPUT_TYPE", Env.GetAD_Client_ID(Env.GetCtx()));
        }

        if ("H".Equals(type) && !m_isAllowHTMLView)
        {
            type = "PDF";
        }

        if (("X".Equals(type) && !m_isAllowXLSView) || ("XX".Equals(type) && !m_isAllowXLSView))
        {
            type = "PDF";
        }

        if ("C".Equals(type))
        {
            type = "CSV";
        }

        if ("H".Equals(type))
        {
            type = "HTML";
        }

        if ("X".Equals(type))
        {
            type = "XLS";
        }

        if ("XX".Equals(type))
        {
            type = "XLSX";
        }

        if ("P".Equals(type))
        {
            type = "PDF";
        }

        if ("PDF".Equals(type))
        {
            previewType.setSelectedIndex(0);
        }
        else if ("HTML".Equals(type))
        {
            previewType.setSelectedIndex(1);
        }
        else if ("XLS".Equals(type))
        {
            previewType.setSelectedIndex(2);
        }
        else if ("XLSX".Equals(type))
        {
            previewType.setSelectedIndex(3);
        }
        else
        {
            // XXX - provide hint if unexpected value
            previewType.setSelectedIndex(0); //fallback to PDF
        }

        if (engineReportType != null)
        {
            if (engineReportType.Equals("P"))
            {
                previewType.setSelectedIndex(0);
            }
            else if (engineReportType.Equals("C"))
            {
                previewType.setSelectedIndex(1);
            }
            else if (engineReportType.Equals("H"))
            {
                previewType.setSelectedIndex(2);
            }
            else if (engineReportType.Equals("X"))
            {
                previewType.setSelectedIndex(3);
            }
            else if (engineReportType.Equals("XX"))
            {
                previewType.setSelectedIndex(4);
            }
        }

        labelDrill.setValue(Msg.GetMsg(Env.GetCtx(), "Drill") + ": ");
        toolBar.appendChild(labelDrill);

        comboDrill.setMold("select");
        comboDrill.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Drill"));
        toolBar.appendChild(comboDrill);

        toolBar.appendChild(new Component.Separator());

        comboReport.setMold("select");
        comboReport.setTooltiptext(Msg.Translate(Env.GetCtx(), "AD_PrintFormat_ID"));
        toolBar.appendChild(comboReport);
        //	FR [ 237 ]
        toolBar.appendChild(new Component.Separator());
        comboReportView.setMold("select");
        comboReportView.setTooltiptext(Msg.Translate(Env.GetCtx(), "AD_ReportView_ID"));
        toolBar.appendChild(comboReportView);

        toolBar.appendChild(new Component.Separator());
        bCustomize.setImage("/images/dark/Preference16.png");
        bCustomize.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "PrintCustomize"));
        toolBar.appendChild(bCustomize);
        bCustomize.addEventListener(EVENT_ON_CLICK, this);

        toolBar.appendChild(new Component.Separator());
        bFind.setImage("/images/dark/Find16.png");
        bFind.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Find"));
        toolBar.appendChild(bFind);
        bFind.addEventListener(EVENT_ON_CLICK, this);

        toolBar.appendChild(new Component.Separator());
        bSendMail.setImage("/images/dark/SendMail16.png");
        bSendMail.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "SendMail"));
        toolBar.appendChild(bSendMail);
        bSendMail.addEventListener(EVENT_ON_CLICK, this);

        toolBar.appendChild(new Component.Separator());
        bArchive.setImage("/images/dark/Archive16.png");
        bArchive.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Archive"));
        toolBar.appendChild(bArchive);
        bArchive.addEventListener(EVENT_ON_CLICK, this);

        if (m_isCanExport)
        {
            toolBar.appendChild(new Component.Separator());
            bExport.setImage("/images/dark/ExportX16.png");
            bExport.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Export"));
            toolBar.appendChild(bExport);
            bExport.addEventListener(EVENT_ON_CLICK, this);
        }

        //	BR [1019]
        if (m_IsCanLoad)
        {
            toolBar.appendChild(new Component.Separator());
            bLoad.setImage("/images/dark/Import16.png");
            bLoad.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Load New Report Definition"));
            toolBar.appendChild(bLoad);
            bLoad.addEventListener(EVENT_ON_CLICK, this);
        }

        toolBar.appendChild(new Component.Separator());
        bRefresh.setImage("/images/dark/Refresh16.png");
        bRefresh.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Refresh"));
        toolBar.appendChild(bRefresh);
        bRefresh.addEventListener(EVENT_ON_CLICK, this);

        toolBar.appendChild(new Component.Separator());
        summary.setText(Msg.GetMsg(Env.GetCtx(), "Summary"));
        toolBar.appendChild(summary);

        var north = new Component.North();
        // Java: north.setParent(layout); north.setCollapsible(false); north.setFlex(true); the ported North has no
        // parent/collapsible state; Borderlayout.appendChild registers it as the north region.
        north.setFlex(true);
        layout.appendChild(north);

        var box = new Component.Vbox();
        box.setWidth("100%");
        box.appendChild(toolBar);
        north.appendChild(box);

        var center = new Component.Center();
        center.setFlex(true);
        layout.appendChild(center);
        iframe = new ReportIframe();
        iframe.setId("reportFrame");
        iframe.setHeight("100%");
        iframe.setWidth("100%");
        iframe.addEventListener(EVENT_ON_CLICK, this);
        iframe.addEventListener(EVENT_ON_RIGHT_CLICK, this);
        center.appendChild(iframe);

        try
        {
            renderReport();
        }
        catch (Exception e)
        {
            throw new AdempiereException("Failed to render report", e);
        }

        iframe.setAutohide(true);

        this.setBorder("normal");

        // Java registers three anonymous listeners on this window. The ported Component.Window has no ZK event bus, so
        // they are kept here by event name and dispatched from onEvent.
        windowEventListeners["onZoom"] = onZoomEvent;
        windowEventListeners[DrillEvent.ON_DRILL_ACROSS] = onDrillAcrossEvent;
        windowEventListeners[DrillEvent.ON_DRILL_DOWN] = onDrillDownEvent;
    }

    /// <summary>
    /// Renders the report in the selected preview type (Java <c>renderReport()</c>): a temporary file is created in the
    /// temp directory, filled by the report engine (PDF / HTML / XLS / XLSX / CSV) and stored as the iframe content.
    /// </summary>
    private void renderReport()
    {
        ReportMedia? media = null;
        var selected = previewType.getSelectedItem();
        var selectedValue = selected?.Value;
        if (selected == null || "PDF".Equals(selectedValue))
        {
            var path = Path.GetTempPath();
            var prefix = makePrefix(m_reportEngine!.GetName());
            if (CLogMgt.IsEnabled(LogLevel.Fine))
            {
                log.Log(LogLevel.Fine, "Path=" + path + " Prefix=" + prefix);
            }

            var file = createTempFile(prefix, ".pdf", path);
            _ = m_reportEngine!.CreatePDF(file);
            media = new ReportMedia(getTitle(), "pdf", "application/pdf", file, true);
        }
        else if ("HTML".Equals(selectedValue))
        {
            var path = Path.GetTempPath();
            var prefix = makePrefix(m_reportEngine!.GetName());
            if (CLogMgt.IsEnabled(LogLevel.Fine))
            {
                log.Log(LogLevel.Fine, "Path=" + path + " Prefix=" + prefix);
            }

            var file = createTempFile(prefix, ".html", path);
            // Java: m_reportEngine.createHTML(file, false, new HTMLExtension(Executions.getCurrent().getContextPath(), "rp", this.getUuid()));
            // The ported ExportFormatHTML.CreateHTML(FileInfo, bool) has no IHTMLExtension overload (documented gap of
            // that class) and there is no ZK execution/uuid, so the plain HTML document is written.
            _ = new ExportFormatHTML(m_ctx!, m_reportEngine!).CreateHTML(file, false);
            media = new ReportMedia(getTitle(), "html", "text/html", file, false);
        }
        else if ("XLS".Equals(selectedValue))
        {
            var path = Path.GetTempPath();
            var prefix = makePrefix(m_reportEngine!.GetName());
            if (CLogMgt.IsEnabled(LogLevel.Fine))
            {
                log.Log(LogLevel.Fine, "Path=" + path + " Prefix=" + prefix);
            }

            var file = createTempFile(prefix, ".xls", path);
            // Java: m_reportEngine.createXLS(file) -> new ExportFormatXLS(ctx, this).exportToFile(file)
            _ = new ExportFormatXLS(m_ctx!, m_reportEngine!).ExportToFile(file);
            media = new ReportMedia(getTitle(), "xls", "application/vnd.ms-excel", file, true);
        }
        else if ("XLSX".Equals(selectedValue))
        {
            var path = Path.GetTempPath();
            var prefix = makePrefix(m_reportEngine!.GetName());
            if (CLogMgt.IsEnabled(LogLevel.Fine))
            {
                log.Log(LogLevel.Fine, "Path=" + path + " Prefix=" + prefix);
            }

            // Java itself uses the ".xls" suffix for the XLSX temp file; kept as is.
            var file = createTempFile(prefix, ".xls", path);
            // Java: m_reportEngine.createXLSX(file) -> new ExportFormatXLSX(ctx, this).exportToFile(file)
            _ = new ExportFormatXLSX(m_ctx!, m_reportEngine!).ExportToFile(file);
            media = new ReportMedia(prefix, "xlsx", "application/vnd.ms-excel", file, true);
        }
        else if ("CSV".Equals(selectedValue))
        {
            var path = Path.GetTempPath();
            var prefix = makePrefix(m_reportEngine!.GetName());
            if (CLogMgt.IsEnabled(LogLevel.Fine))
            {
                log.Log(LogLevel.Fine, "Path=" + path + " Prefix=" + prefix);
            }

            var file = createTempFile(prefix, ".csv", path);
            // Java: m_reportEngine.createCSV(file, ',') -> new ExportFormatCSV(ctx, this).createCSV(file, ',', null)
            _ = new ExportFormatCSV(m_ctx!, m_reportEngine!).CreateCSV(file, ',', null);
            media = new ReportMedia(prefix, "csv", "text/csv", file, true);
        }

        iframe!.setContent(media);
    }

    /// <summary>
    /// Prefix for the temporary report file (Java <c>makePrefix(String)</c>): every non letter-or-digit character is
    /// replaced by '_'.
    /// </summary>
    private static string makePrefix(string name)
    {
        var prefix = new StringBuilder();
        foreach (var ch in name)
        {
            if (char.IsLetterOrDigit(ch))
            {
                prefix.Append(ch);
            }
            else
            {
                prefix.Append('_');
            }
        }

        return prefix.ToString();
    }

    /// <summary>
    /// Dynamic Init (Java <c>dynInit()</c>): default summary from the print format, report combo fill, drill options from
    /// <c>AD_Column</c>/<c>AD_Table</c>/<c>AD_Element</c> (translated when not the base language) and revalidate.
    /// </summary>
    private void dynInit()
    {
        //	Default summary from print format
        summary.setSelected(m_reportEngine!.GetPrintFormat().IsSummary == "Y");
        summary.addActionListener(this);

        fillComboReport(m_reportEngine!.GetPrintFormat().GetID());

        //	fill Drill Options (Name, TableName)
        comboDrill.appendItem("", (object?)null);
        var sql = "SELECT t.AD_Table_ID, t.TableName, e.PrintName, NULLIF(e.PO_PrintName,e.PrintName) "
            + "FROM AD_Column c "
            + " INNER JOIN AD_Column used ON (c.ColumnName=used.ColumnName)"
            + " INNER JOIN AD_Table t ON (used.AD_Table_ID=t.AD_Table_ID AND t.IsView='N' AND t.AD_Table_ID <> c.AD_Table_ID)"
            + " INNER JOIN AD_Column cKey ON (t.AD_Table_ID=cKey.AD_Table_ID AND cKey.IsKey='Y')"
            + " INNER JOIN AD_Element e ON (cKey.ColumnName=e.ColumnName) "
            + "WHERE c.AD_Table_ID=? AND c.IsKey='Y' "
            + "ORDER BY 3";
        var trl = !Env.IsBaseLanguage(Env.GetCtx(), "AD_Element");
        if (trl)
        {
            sql = "SELECT t.AD_Table_ID, t.TableName, et.PrintName, NULLIF(et.PO_PrintName,et.PrintName) "
                + "FROM AD_Column c"
                + " INNER JOIN AD_Column used ON (c.ColumnName=used.ColumnName)"
                + " INNER JOIN AD_Table t ON (used.AD_Table_ID=t.AD_Table_ID AND t.IsView='N' AND t.AD_Table_ID <> c.AD_Table_ID)"
                + " INNER JOIN AD_Column cKey ON (t.AD_Table_ID=cKey.AD_Table_ID AND cKey.IsKey='Y')"
                + " INNER JOIN AD_Element e ON (cKey.ColumnName=e.ColumnName)"
                + " INNER JOIN AD_Element_Trl et ON (e.AD_Element_ID=et.AD_Element_ID) "
                + "WHERE c.AD_Table_ID=? AND c.IsKey='Y'"
                + " AND et.AD_Language=? "
                + "ORDER BY 3";
        }

        try
        {
            var parameters = trl
                ? new object?[] { m_reportEngine!.GetPrintFormat().AD_Table_ID, Env.GetAD_Language(Env.GetCtx()) }
                : new object?[] { m_reportEngine!.GetPrintFormat().AD_Table_ID };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var tableName = GetString(rs, 1);
                var name = GetString(rs, 2);
                var poName = GetString(rs, 3);
                if (poName != null)
                {
                    name += "/" + poName;
                }

                comboDrill.appendItem(name, tableName);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        if (comboDrill.getItemCount() == 1)
        {
            labelDrill.setVisible(false);
            comboDrill.setVisible(false);
        }
        else
        {
            comboDrill.addEventListener(EVENT_ON_SELECT, this);
        }

        revalidate();
    }	//	dynInit

    /// <summary>
    /// Fill ComboBox comboReport (report options) (Java <c>fillComboReport(int AD_PrintFormat_ID)</c>): the print formats
    /// of the table (role access SQL, active only) with the given id selected, the "** NewReport **"/"** CopyReport **"
    /// entries, the combo listener and the report-view combo.
    /// </summary>
    /// <param name="AD_PrintFormat_ID">item to be selected.</param>
    private void fillComboReport(int AD_PrintFormat_ID)
    {
        comboReport.removeEventListener(EVENT_ON_SELECT, this);
        comboReport.getItems().Clear();
        Component.ListItem? selectValue = null;
        //	fill Report Options
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT AD_PrintFormat_ID, Name, Description "
                + "FROM AD_PrintFormat "
                + "WHERE AD_Table_ID=? "
                //Added Lines by Armen
                + "AND IsActive='Y' "
                //End of Added Lines
                + "ORDER BY Name",
            "AD_PrintFormat", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        var AD_Table_ID = m_reportEngine!.GetPrintFormat().AD_Table_ID;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_Table_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var pp = new KeyNamePair(GetInt(rs, 0), GetString(rs, 1));
                var li = comboReport.appendItem(pp.Name, pp.Key);
                if (GetInt(rs, 0) == AD_PrintFormat_ID)
                {
                    selectValue = li;
                    comboReport.setSelectedItem(li);
                }
            }

            //	Select Default
            if (selectValue != null)
            {
                comboReport.setSelectedItem(selectValue);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        var sb = new StringBuilder("** ").Append(Msg.GetMsg(Env.GetCtx(), "NewReport")).Append(" **");
        var ppNew = new KeyNamePair(-1, sb.ToString());
        comboReport.appendItem(ppNew.Name, ppNew.Key);

        sb = new StringBuilder("** ").Append(Msg.GetMsg(m_ctx!, "CopyReport")).Append(" **");
        var ppCopy = new KeyNamePair(-2, sb.ToString());
        comboReport.addItem(ppCopy);

        comboReport.addEventListener(EVENT_ON_SELECT, this);
        //	FR [ 237 ]
        fillComboReportView();
    }	//	fillComboReport

    /// <summary>
    /// Fill ComboBox comboReportView (report view options) (Java <c>fillComboReportView()</c>): base-language or
    /// translated report views of the table (role access SQL, active only), with the print format's report view selected.
    /// </summary>
    private void fillComboReportView()
    {
        comboReportView.removeEventListener(EVENT_ON_SELECT, this);
        comboReportView.getItems().Clear();
        Component.ListItem? selectValue = null;
        //	fill Report View Options
        var sql = "";
        //	For base language
        if (Env.IsBaseLanguage(Env.GetCtx(), "AD_ReportView"))
        {
            sql = MRole.GetDefault().AddAccessSQL(
                    "SELECT AD_ReportView_ID, COALESCE(PrintName, Name) AS Name "
                        + "FROM AD_ReportView "
                        + "WHERE AD_Table_ID = ? "
                        + "AND IsActive='Y' "
                        + "ORDER BY Name",
                    "AD_ReportView", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        }
        else
        {
            sql = MRole.GetDefault().AddAccessSQL(
                    "SELECT rv.AD_ReportView_ID, COALESCE(rvt.PrintName, rv.PrintName, rvt.Name, rv.Name) AS Name "
                        + "FROM AD_ReportView rv "
                        + "LEFT JOIN AD_ReportView_Trl rvt ON(rvt.AD_ReportView_ID = rv.AD_ReportView_ID "
                        + "										AND rvt.AD_Language = '" + Env.GetAD_Language(Env.GetCtx()) + "') "
                        + "WHERE rv.AD_Table_ID = ? "
                        + "AND rv.IsActive='Y' "
                        + "ORDER BY rvt.Name",
                    "rv", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        }

        //	Get Table
        var AD_Table_ID = m_reportEngine!.GetPrintFormat().AD_Table_ID;
        //	Get Default Report View
        var AD_ReportView_ID = m_reportEngine!.GetPrintFormat().AD_ReportView_ID;
        //	Get from DB
        // Java: DB.getKeyNamePairs(sql, true, AD_Table_ID) - the second argument prepends the optional (-1, "") pair. The
        // ported DB.GetKeyNamePairs uses its second argument as "first row only", so read all rows and prepend the pair.
        var pairs = new List<KeyNamePair> { new KeyNamePair(-1, "") };
        pairs.AddRange(DB.GetKeyNamePairs(sql, false, AD_Table_ID));
        //	fill combo
        foreach (var view in pairs)
        {
            var li = comboReportView.appendItem(view.Name, view.Key);
            if (view.Key == AD_ReportView_ID)
            {
                selectValue = li;
            }
        }

        //	Select Default
        if (selectValue != null)
        {
            comboReportView.setSelectedItem(selectValue);
        }

        //	Add Listener
        comboReportView.addEventListener(EVENT_ON_SELECT, this);
    }	//	fillComboReport

    /// <summary>
    /// Select a Report view from print format (Java <c>selectReportView(int p_AD_ReportView_ID)</c>).
    /// </summary>
    /// <param name="p_AD_ReportView_ID">the report view id.</param>
    private void selectReportView(int p_AD_ReportView_ID)
    {
        comboReportView.removeEventListener(EVENT_ON_SELECT, this);
        //	Select
        Component.ListItem? selectValue = null;
        for (var i = 0; i < comboReportView.getItemCount(); i++)
        {
            var pp = comboReportView.getItemAtIndex(i);
            if (pp?.Value is int reportViewId && reportViewId == p_AD_ReportView_ID)
            {
                selectValue = pp;
                break;
            }
        }

        //	Select Default
        if (selectValue != null)
        {
            comboReportView.setSelectedItem(selectValue);
        }

        //	Add Listener
        comboReportView.addEventListener(EVENT_ON_SELECT, this);
    }

    /// <summary>
    /// Revalidate settings after change of environment (Java <c>revalidate()</c>): the window title with the report name
    /// and window header, and the status line with the column/row counts.
    /// </summary>
    private void revalidate()
    {
        //	Report Info
        setTitle(Msg.GetMsg(Env.GetCtx(), "Report") + ": " + m_reportEngine!.GetName() + "  " + Env.GetHeader(Env.GetCtx(), 0));
        var sb = new StringBuilder();
        sb.Append(Msg.GetMsg(Env.GetCtx(), "DataCols")).Append("=")
            .Append(m_reportEngine!.GetColumnCount())
            .Append(", ").Append(Msg.GetMsg(Env.GetCtx(), "DataRows")).Append("=")
            .Append(m_reportEngine!.GetRowCount());
        statusBar.setStatusLine(sb.ToString());
        //
    }	//	revalidate

    /// <summary>
    /// Dispose (Java <c>onClose()</c>): unregisters the window number, drops the report engine/context references and
    /// closes the window. The ported <see cref="Component.Window"/> has no <c>onClose</c>, so <c>dispose()</c> stands for
    /// <c>super.onClose()</c>.
    /// </summary>
    public void onClose()
    {
        (SessionManager.getAppDesktop() as IDesktop)?.unregisterWindow(m_WindowNo);
        m_reportEngine = null;
        m_ctx = null;
        dispose();
    }	//	dispose

    /// <summary>
    /// Java <c>onEvent(Event)</c>: ConfirmPanel Cancel closes the export dialog, OK runs <c>exportFile()</c>; onClick /
    /// onSelect run <c>actionPerformed(event)</c>; the summary check box runs <c>cmd_isSummary()</c>.
    /// </summary>
    /// <remarks>The ported window has no ZK event bus. A <see cref="ZkEvent"/> carries the event name and target; a raw
    /// component target is accepted as well (the convention of the other ported dialogs). The three Java anonymous
    /// window listeners (onZoom / onDrillDown / onDrillAcross) are dispatched first by event name to the handlers kept in
    /// <c>windowEventListeners</c>.</remarks>
    public void onEvent(object? eventArg)
    {
        if (eventArg is ZkEvent zkEvent)
        {
            var windowEventName = zkEvent.getName();
            if (windowEventName is not null && windowEventListeners.TryGetValue(windowEventName, out var windowListener))
            {
                windowListener(zkEvent);
                return;
            }
        }

        var target = eventArg is ZkEvent eventWithTarget ? eventWithTarget.getTarget() : eventArg;
        var eventName = eventArg is ZkEvent namedEvent ? namedEvent.getName() : null;
        var targetId = target switch
        {
            string id => id,
            Component.Button button => button.getId(),
            _ => null,
        };

        if (Component.ConfirmPanel.A_CANCEL.Equals(targetId, StringComparison.Ordinal))
        {
            closeExportWindow();
        }
        else if (Component.ConfirmPanel.A_OK.Equals(targetId, StringComparison.Ordinal))
        {
            exportFile();
        }
        else if (EVENT_ON_CLICK.Equals(eventName, StringComparison.Ordinal) || EVENT_ON_SELECT.Equals(eventName, StringComparison.Ordinal))
        {
            actionPerformed(eventArg);
        }
        else if (ReferenceEquals(target, summary))
        {
            //	FR [ 238 ]
            //m_reportEngine.setSummary(summary.isSelected());
            cmd_isSummary();
        }
        else if (eventArg is not ZkEvent && target is not null)
        {
            // Direct-dispatch convenience: the port has no ZK event bus, so a raw component target acts as a click (the
            // same convention as WAccountDialog/WLocationDialog).
            actionPerformed(eventArg);
        }
    }

    /**************************************************************************
     * 	Action Listener
     * 	@param e event
     **************************************************************************/

    /// <summary>
    /// Action Listener (Java <c>actionPerformed(Event e)</c>): dispatches on the event target (report combo, report-view
    /// combo, find/export/load/preview-type/send-mail/archive/customize/refresh buttons, window menu entries).
    /// </summary>
    /// <param name="e">a <see cref="ZkEvent"/> or the target component directly.</param>
    public void actionPerformed(object? e)
    {
        if (m_setting)
        {
            return;
        }

        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        if (ReferenceEquals(target, comboReport))
        {
            cmd_report();
        }
        else if (ReferenceEquals(target, comboReportView))
        {
            cmd_reportView();
        }
        else if (ReferenceEquals(target, bFind))
        {
            cmd_find();
        }
        else if (ReferenceEquals(target, bExport))
        {
            cmd_export();
        }
        //	BR [1019]
        else if (ReferenceEquals(target, bLoad))
        {
            cmd_load();
        }
        else if (ReferenceEquals(target, previewType))
        {
            cmd_render();
        }
        else if (ReferenceEquals(target, bSendMail))
        {
            cmd_sendMail();
        }
        else if (ReferenceEquals(target, bArchive))
        {
            cmd_archive();
        }
        else if (ReferenceEquals(target, bCustomize))
        {
            cmd_customize();
        }
        else if (ReferenceEquals(target, bRefresh))
        {
            cmd_report();
        }
        //
        else if (ReferenceEquals(target, m_ddM))
        {
            cmd_window(m_ddQ);
        }
        else if (ReferenceEquals(target, m_daM))
        {
            cmd_window(m_daQ);
        }
    }	//	actionPerformed

    private void cmd_render()
    {
        try
        {
            renderReport();
        }
        catch (Exception e)
        {
            throw new AdempiereException("Failed to render report", e);
        }
    }

    /// <summary>
    /// Execute Drill to Query (Java <c>executeDrill(MQuery query, Component component)</c>): checks the role's report
    /// access for the query table and opens the report starter <c>WReport</c> with the query.
    /// </summary>
    /// <param name="query">query.</param>
    /// <param name="component">the event target.</param>
    private void executeDrill(MQuery query, object? component)
    {
        // Java: AReport.getAD_Table_ID(query.getTableName()); AReport is not part of the Server/Core assembly - the same
        // helper body is MTable.GetTableID.
        var AD_Table_ID = MTable.GetTableID(query.GetTableName());
        if (!MRole.GetDefault().CanReportTable(AD_Table_ID))
        {
            FDialog.error(m_WindowNo, this, "AccessCannotReport", query.GetTableName());
            return;
        }

        if (AD_Table_ID != 0)
        {
            _ = new WReport(AD_Table_ID, query, component, 0, null);
        }
        else
        {
            log.Warning("No Table found for " + query.GetWhereClause(true));
        }
    }	//	executeDrill

    /// <summary>
    /// Open Window (Java <c>cmd_window(MQuery query)</c>).
    /// </summary>
    /// <param name="query">query.</param>
    private void cmd_window(MQuery? query)
    {
        if (query == null)
        {
            return;
        }

        zoom(query);
    }	//	cmd_window

    /// <summary>
    /// Send Mail (Java <c>cmd_sendMail()</c>): builds the e-mail dialog from the current user and the report name, with the
    /// report rendered to a PDF file as the attachment.
    /// </summary>
    private void cmd_sendMail()
    {
        var to = "";
        var from = MUser.Get(Env.GetCtx(), Env.GetAD_User_ID(Env.GetCtx()));
        var subject = m_reportEngine!.GetName();
        var message = "";
        FileInfo? attachment = null;
        try
        {
            attachment = m_reportEngine!.GetPDF(null);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        // Java: new WEMailDialog(this, Msg.getMsg(...), from, to, subject, message, attachment). The ported WEMailDialog
        // constructor has no attachment parameter; the attachment is set through setAttachment.
        var dialog = new WEMailDialog(this, Msg.GetMsg(Env.GetCtx(), "SendMail"), from, to, subject, message);
        dialog.setAttachment(attachment);
    }	//	cmd_sendMail

    /// <summary>
    /// Archive Report directly (Java <c>cmd_archive()</c>): renders the layout to PDF bytes, stores them in a new
    /// <see cref="MArchive"/> from the print info and reports success/failure.
    /// </summary>
    private void cmd_archive()
    {
        var success = false;
        var layout = m_reportEngine!.GetLayout();
        var pageable = layout.GetPageable(false);	//	No Copy
        byte[]? data = pageable is null ? null : new ITextDocument().GetPDFAsArray(pageable);
        if (data != null)
        {
            var archive = new MArchive(Env.GetCtx(), m_reportEngine!.GetPrintInfo(), null);
            archive.SetBinaryData(data);
            success = archive.Save();
        }

        if (success)
        {
            FDialog.info(m_WindowNo, this, "Archived");
        }
        else
        {
            FDialog.error(m_WindowNo, this, "ArchiveError");
        }
    }	//	cmd_archive

    /// <summary>
    /// Export (Java <c>cmd_export()</c>): builds (on first use) the export dialog with the file-type combo from the
    /// report export handler's format list (arxml only when the role may load), defaulting to PDF, and shows it centered.
    /// </summary>
    private void cmd_export()
    {
        log.Config("");
        if (!m_isCanExport)
        {
            FDialog.error(m_WindowNo, this, "AccessCannotExport", getTitle());
            return;
        }

        if (winExportFile == null)
        {
            winExportFile = new Component.Window();
            winExportFile.setTitle(Msg.GetMsg(Env.GetCtx(), "Export") + ": " + getTitle());
            winExportFile.setWidth("450px");
            winExportFile.setClosable(true);
            winExportFile.setBorder("normal");
            winExportFile.setStyle("position:absolute");

            cboType.setMold("select");

            cboType.getItems().Clear();
            //
            var defaultItem = 0;
            exportHandler = new ReportExportHandler(m_ctx!, m_reportEngine!);
            if (exportHandler.GetExportFormatList() != null)
            {
                foreach (var exportFormat in exportHandler.GetExportFormatList()!)
                {
                    if (exportFormat.GetExtension().Equals("arxml", StringComparison.Ordinal)
                            && !m_IsCanLoad)
                    {
                        continue;
                    }

                    //	For all
                    cboType.appendItem(exportFormat.GetName(), exportFormat.GetExtension());
                    //	For default
                    if (exportFormat.GetExtension().Equals("pdf", StringComparison.Ordinal))
                    {
                        defaultItem = cboType.getItemCount() - 1;
                    }
                }
            }

            //	Set Default
            cboType.setSelectedIndex(defaultItem);
            var hb = new Component.Hbox();
            var div = new ReportDiv();
            div.setAlign("right");
            div.appendChild(new Component.Label(Msg.GetMsg(Env.GetCtx(), "FilesOfType")));
            hb.appendChild(div);
            hb.appendChild(cboType);
            cboType.setWidth("100%");
            var vb = new Component.Vbox();
            vb.setWidth("390px");
            winExportFile.appendChild(vb);
            vb.appendChild(hb);
            vb.appendChild(confirmPanel);
            confirmPanel.addActionListener(this);
        }

        AEnv.showCenterScreen(winExportFile);
    }	//	cmd_export

    /// <summary>
    /// Load Data Command (Java <c>cmd_load()</c>): checks the load permission, takes the uploaded report definition
    /// (<c>.arxml</c>) through <see cref="FileUploadProvider"/> (the ZK <c>Fileupload.get(true)</c> substitute), writes it
    /// to a temp file and imports it with <see cref="ImpExpUtil.ImportPrintFormat"/>; on success the report combo is
    /// refilled.
    /// </summary>
    private void cmd_load()
    {
        log.Config("");
        if (!m_IsCanLoad)
        {
            FDialog.error(m_WindowNo, this, "AccessCannotLoad", getTitle());
            return;
        }

        //  Show File Open Dialog
        // Java: Media file = Fileupload.get(true); ... read in-memory bytes (getByteData) or stream bytes (getStreamData).
        // There is no ZK Fileupload/Media in the port: the web layer supplies the selected file through FileUploadProvider.
        if (FileUploadProvider == null)
        {
            log.Warning("Fileupload.get(true) is not ported and no FileUploadProvider is set - load cancelled");
            return;
        }

        var upload = FileUploadProvider();
        if (upload == null || string.IsNullOrEmpty(upload.Value.FileName))
        {
            return;
        }

        var fileName = Path.GetFileName(upload.Value.FileName!);
        var bytes = upload.Value.Data ?? [];
        var tempFile = createTempFile("adempiere_", "_" + fileName);
        try
        {
            File.WriteAllBytes(tempFile.FullName, bytes);
            if (ImpExpUtil.ImportPrintFormat(tempFile))
            {
                FDialog.info(m_WindowNo, this, "Report Definition Loaded", getTitle());
                fillComboReport(m_reportEngine!.GetPrintFormat().GetID());
            }
        }
        catch (IOException e)
        {
            log.Log(LogLevel.Severe, e.Message, e);
            return;
        }
    }

    /// <summary>
    /// Export to file (Java <c>exportFile()</c>): runs the exporter chosen in <c>cboType</c> into a temp file, closes the
    /// export dialog, and either hands the result to "download" (kept on <see cref="LastDownload"/> + logged, since
    /// <c>Filedownload.save</c> is not ported) or shows the exporter's message for <c>SEND_FILE</c> exporters.
    /// </summary>
    private void exportFile()
    {
        try
        {
            var li = cboType.getSelectedItem();
            if (li == null || li.Value == null)
            {
                FDialog.error(m_WindowNo, winExportFile, "FileInvalidExtension");
                return;
            }

            //
            var ext = li.Value.ToString() ?? string.Empty;
            var exportName = li.Label ?? string.Empty;
            var inputFile = createTempFile("Export", "." + ext);
            var exporter = exportHandler?.GetExporter(exportName);
            if (exporter == null)
            {
                closeExportWindow();
                return;
            }

            var isOk = exporter.ExportTo(inputFile);
            closeExportWindow();
            if (isOk)
            {
                if (exporter.GetAction().Equals(AbstractExportFormat.EXPORT_FILE, StringComparison.Ordinal))
                {
                    var media = new ReportMedia(m_reportEngine!.GetPrintFormat().Name + "." + ext, null,
                        "application/octet-stream", inputFile, true);
                    var suggestedName = m_reportEngine!.GetPrintFormat().Name + "." + ext;
                    // Java: Filedownload.save(media, suggestedName). ZK's browser download is not ported; the media is
                    // kept on the viewer and its path logged (the WBrowser substitution) for the web layer to serve.
                    LastDownload = media;
                    log.Info("Download " + suggestedName + " -> " + inputFile.FullName);
                }
                else if (exporter.GetAction().Equals(AbstractExportFormat.SEND_FILE, StringComparison.Ordinal))
                {
                    if (!Util.IsEmpty(exporter.GetMessage()))
                    {
                        FDialog.info(m_WindowNo, this, "user.info", Msg.ParseTranslation(m_ctx!, exporter.GetMessage()));
                    }
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "Failed to export content.", e);
            FDialog.error(m_WindowNo, this, "ExportError", e.Message);
        }
    }

    /// <summary>
    /// Report Combo - Start other Report or create new one (Java <c>cmd_report()</c>): when an existing print format is
    /// selected its default report view is selected too, then the report is called.
    /// </summary>
    private void cmd_report()
    {
        var pp = comboReport.getSelectedItem();
        if (pp != null
                && pp.Value is int selectedFormatId
                && selectedFormatId >= 0)
        {
            //	Set Default Report View
            var pf = MPrintFormat.Get(Env.GetCtx(), selectedFormatId, true);
            if (pf != null)
            {
                selectReportView(pf.AD_ReportView_ID);
            }
        }

        //	Call Report
        cmd_report(false);
    }

    /// <summary>
    /// Call report with change in property is Summary (Java <c>cmd_isSummary()</c>, FR [ 238 ]).
    /// </summary>
    private void cmd_isSummary()
    {
        //	FR [ 238 ]
        cmd_report(true);
    }

    /// <summary>
    /// Report View Combo - Start the same report with other where clause (Java <c>cmd_reportView()</c>, FR [ 237 ]).
    /// </summary>
    private void cmd_reportView()
    {
        //	FR [ 237 ]
        cmd_report(false);
    }

    /// <summary>
    /// Report Combo - Start other Report or create new one (Java <c>cmd_report(boolean isSummaryChanged)</c>): handles
    /// "** NewReport **" (-1, create from the report view or the table), "** CopyReport **" (-2, copy the current print
    /// format to the client) and an existing print format; carries over summary flag, language and report view; sets
    /// the print format; renders and revalidates.
    /// </summary>
    /// <param name="isSummaryChanged">for when the check Is Summary is changed.</param>
    private void cmd_report(bool isSummaryChanged)
    {
        var li = comboReport.getSelectedItem();
        if (li == null || li.Value == null)
        {
            return;
        }

        //
        MPrintFormat? pf;
        var AD_PrintFormat_ID = int.Parse(li.Value.ToString() ?? string.Empty, CultureInfo.InvariantCulture);

        //	create new
        if (AD_PrintFormat_ID == -1)
        {
            var AD_ReportView_ID = m_reportEngine!.GetPrintFormat().AD_ReportView_ID;
            if (AD_ReportView_ID != 0)
            {
                var name = m_reportEngine!.GetName();
                var index = name.LastIndexOf('_');
                if (index != -1)
                {
                    name = name[..index];
                }

                pf = MPrintFormat.CreateFromReportView(m_ctx!, AD_ReportView_ID, name);
            }
            else
            {
                var AD_Table_ID = m_reportEngine!.GetPrintFormat().AD_Table_ID;
                pf = MPrintFormat.CreateFromTable(m_ctx!, AD_Table_ID);
            }

            if (pf != null)
            {
                fillComboReport(pf.GetID());
            }
            else
            {
                return;
            }
        }
        else if (AD_PrintFormat_ID == -2)
        {
            var current = m_reportEngine!.GetPrintFormat();
            if (current != null)
            {
                pf = MPrintFormat.CopyToClient(m_ctx!,
                        current.AD_PrintFormat_ID,
                        Env.GetAD_Client_ID(m_ctx!));

                if (pf != null)
                {
                    fillComboReport(pf.GetID());
                }
                else
                {
                    return;
                }
            }
            else
            {
                return;
            }
        }
        else
        {
            pf = MPrintFormat.Get(Env.GetCtx(), AD_PrintFormat_ID, true);
        }

        //	FR [ 238 ]
        if (pf == null)
        {
            return;
        }

        //
        if (!isSummaryChanged)
        {
            summary.setSelected(pf.IsSummary == "Y");
        }

        // Set Summary for report
        m_reportEngine!.SetSummary(summary.isSelected());
        //	Get Language from previous - thanks Gunther Hoppe
        if (m_reportEngine!.GetPrintFormat() != null)
        {
            pf.SetLanguage(m_reportEngine.GetPrintFormat().GetLanguage());		//	needs to be re-set - otherwise viewer will be blank
            pf.SetTranslationLanguage(m_reportEngine.GetPrintFormat().GetLanguage());
        }

        //	FR [ 237 ]
        var reportView = comboReportView.getSelectedItem();
        if (reportView != null && reportView.Value is int reportViewId)
        {
            m_reportEngine.SetAD_ReportView_ID(reportViewId);
        }

        m_reportEngine.SetPrintFormat(pf);
        // The ported ReportEngine.SetPrintFormat only assigns the format (its layout re-creation is a gap), so rebuild
        // the engine to regenerate the print data and drop the cached layout (BR [236]/[237]).
        reloadReportEngine();

        try
        {
            renderReport();
        }
        catch (Exception e)
        {
            throw new AdempiereException("Failed to render report", e);
        }

        revalidate();
    }	//	cmd_report

    /// <summary>
    /// Query Report (Java <c>cmd_find()</c>): finds the first tab of the report table (with the ASP filter when the client
    /// uses ASP), reads its translated name/table name, builds the find fields and opens the find dialog with the
    /// extended where clause; when the table has no tab, launches the process parameters instead. Both paths re-render
    /// and revalidate when confirmed.
    /// </summary>
    /// <remarks>The ported <c>FindWindow</c> is a thin port without the ZK find grid/editors or the extended constructor
    /// (<c>tableId</c>, <c>tableName</c>, <c>whereExtended</c>, <c>findFields</c>, <c>minRecords</c>, <c>adTabId</c>).
    /// The values are set through <c>setTableName</c>/<c>setWhereExtended</c>; the dialog cannot collect a new query yet,
    /// so the existing query is kept when <c>getQuery()</c> answers null.</remarks>
    private void cmd_find()
    {
        var tableId = m_reportEngine!.GetPrintFormat().AD_Table_ID;

        string? title = null;
        string? tableName = null;

        //	Get Find Tab Info
        var sql = "SELECT t.AD_Tab_ID "
            //	,w.Name, t.Name, w.IsDefault, t.SeqNo, ABS (tt.AD_Window_ID-t.AD_Window_ID)
            + "FROM AD_Tab t"
            + " INNER JOIN AD_Window w ON (t.AD_Window_ID=w.AD_Window_ID)"
            + " INNER JOIN AD_Table tt ON (t.AD_Table_ID=tt.AD_Table_ID) "
            + "WHERE tt.AD_Table_ID=? "
            + "ORDER BY w.IsDefault DESC, t.SeqNo, ABS (tt.AD_Window_ID-t.AD_Window_ID)";
        var AD_Tab_ID = DB.GetSQLValue(null, sql, tableId);
        // ASP
        var client = MClient.Get(Env.GetCtx());
        var aSPFilter = "";
        if (client.IsUseASP == "Y")
        {
            aSPFilter =
            "     AND (   AD_Tab_ID IN ( "
            // Just ASP subscribed tabs for client "
            + "              SELECT t.AD_Tab_ID "
            + "                FROM ASP_Tab t, ASP_Window w, ASP_Level l, ASP_ClientLevel cl "
            + "               WHERE w.ASP_Level_ID = l.ASP_Level_ID "
            + "                 AND cl.AD_Client_ID = " + client.AD_Client_ID
            + "                 AND cl.ASP_Level_ID = l.ASP_Level_ID "
            + "                 AND t.ASP_Window_ID = w.ASP_Window_ID "
            + "                 AND t.IsActive = 'Y' "
            + "                 AND w.IsActive = 'Y' "
            + "                 AND l.IsActive = 'Y' "
            + "                 AND cl.IsActive = 'Y' "
            + "                 AND t.ASP_Status = 'S') " // Show
            + "OR "
            //	+ show ASP exceptions for client
            + "	EXISTS(SELECT 1 FROM ASP_ClientException ce "
            + "				WHERE ce.AD_Tab_ID = t.AD_Tab_ID "
            + "				AND ce.AD_Client_ID = " + client.AD_Client_ID
            + "				AND ce.IsActive = 'Y' "
            + "				AND ce.AD_Tab_ID IS NOT NULL "
            + "				AND ce.AD_Field_ID IS NULL "
            + "				AND ce.ASP_Status = 'S')"	//	Show
            //	minus hide ASP exceptions for client
            + "AND EXISTS(SELECT 1 FROM ASP_ClientException ce "
            + "				WHERE ce.AD_Tab_ID = t.AD_Tab_ID "
            + "				AND ce.AD_Client_ID = " + client.AD_Client_ID
            + "				AND ce.IsActive = 'Y' "
            + "				AND ce.AD_Tab_ID IS NOT NULL "
            + "				AND ce.AD_Field_ID IS NULL "
            + "				AND ce.ASP_Status = 'H')"	//	Hide
            + " OR EXISTS(SELECT 1 FROM ASP_Level l "
            + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
            + "				WHERE cl.AD_Client_ID = " + client.AD_Client_ID
            + "				AND l.IsActive = 'Y' "
            + "				AND cl.IsActive = 'Y' "
            + "				AND l.Type = 'C') "	//	Show
            + ") ";
        }

        //
        sql = "SELECT t.Name, t.TableName FROM AD_Tab_v t WHERE t.AD_Tab_ID=? " + aSPFilter;
        if (!Env.IsBaseLanguage(Env.GetCtx(), "AD_Tab"))
        {
            sql = "SELECT t.Name, t.TableName FROM AD_Tab_vt t WHERE t.AD_Tab_ID=?"
                + " AND t.AD_Language='" + Env.GetAD_Language(Env.GetCtx()) + "' " + aSPFilter;
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_Tab_ID });
            using var rs = pstmt.ExecuteReader();
            //
            if (rs.Read())
            {
                title = GetString(rs, 0);
                tableName = GetString(rs, 1);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        GridField[]? findFields = null;
        if (tableName != null)
        {
            findFields = GridField.CreateFields(m_ctx!, m_WindowNo, 0, AD_Tab_ID);
        }

        //	FR [ 295 ]
        if (findFields == null)	//	No Tab for Table exists
        {
            if (launchProcessPara())
            {
                try
                {
                    renderReport();
                }
                catch (Exception e)
                {
                    throw new AdempiereException("Failed to render report", e);
                }

                revalidate();
            }
            else
            {
                return;
            }
        }
        else
        {
            var whereExtended = m_reportEngine.GetWhereExtended() ?? "";
            // Java: new FindWindow(m_WindowNo, title, tableId, tableName, whereExtended, findFields, 1, AD_Tab_ID).
            // Only the two-argument constructor exists in the ported FindWindow; the table/where values are passed with
            // the setters. The dialog's find grid/editors are not ported (documented gap), so its query is null unless
            // the dialog produced one.
            var find = new FindWindow(m_WindowNo, title);
            find.setTableName(tableName);
            find.setWhereExtended(whereExtended);
            if (!find.isCancel)
            {
                var query = find.getQuery();
                if (query != null)
                {
                    m_reportEngine.SetQuery(query);
                    reloadReportEngine();
                }

                try
                {
                    renderReport();
                }
                catch (Exception e)
                {
                    throw new AdempiereException("Failed to render report", e);
                }

                revalidate();
            }

            find = null;
        }
    }	//	cmd_find

    /// <summary>
    /// Launch Parameters for re-query (Java <c>launchProcessPara()</c>, FR [ 295 ]): builds a new <see cref="ProcessInfo"/>
    /// from the report's process info, runs the process-parameter dialog, and when confirmed runs the process and copies
    /// the resulting report query to this engine.
    /// </summary>
    /// <returns>isOk - whether the report was re-queried.</returns>
    /// <remarks>The ported <see cref="ProcessModalDialog"/> has no <c>setPage</c>/<c>doModal</c> (no ZK page or modal
    /// loop) and its <c>isOK()</c> is true; the Java body is otherwise kept (the process is run when valid).</remarks>
    private bool launchProcessPara()
    {
        var processInfo = m_reportEngine!.GetProcessInfo();
        if (processInfo == null)
        {
            log.Warning("No ProcessInfo to launch process parameters");
            return false;
        }

        //	Create new Instance
        var pi = new ProcessInfo(processInfo.GetTitle(),
                processInfo.GetAD_Process_ID(),
                processInfo.GetTable_ID(),
                processInfo.GetRecord_ID());
        //	Launch dialog
        var processModalDialog = new ProcessModalDialog(null, m_WindowNo, pi, false);
        if (processModalDialog.isValidDialog())
        {
            try
            {
                // Java: processModalDialog.setPage(this.getPage()); processModalDialog.doModal(); - the ZK Page and the
                // modal loop are not ported, so the dialog's outcome is the ported isOK() (true).
                //	Valid
                if (processModalDialog.isOK())
                {
                    //	execute
                    //ProcessCtl worker = new ProcessCtl(null, m_WindowNo, pi, true, null);
                    //synchrous
                    //worker.run();
                    processModalDialog.runProcess();
                    //
                    var re = ReportEngine.Get(Env.GetCtx(), pi);
                    //
                    if (re != null)
                    {
                        m_reportEngine.SetQuery(re.GetQuery());
                        reloadReportEngine();
                    }

                    //
                    return true;
                }
            }
            catch (Exception e)
            {
                // Java catches InterruptedException; C# has no checked exceptions and runProcess may throw any exception.
                log.Severe(getLocalizedMessage(e));
            }
        }
        else
        {
            processModalDialog.runProcess();
        }

        //	Default
        return false;
    }

    /// <summary>
    /// Call Customize (Java <c>cmd_customize()</c>): zooms to the hardcoded print-format window (240) filtered by the
    /// current print format id.
    /// </summary>
    private void cmd_customize()
    {
        const int AD_Window_ID = 240;		//	hardcoded
        var AD_PrintFormat_ID = m_reportEngine!.GetPrintFormat().GetID();
        AEnv.zoom(AD_Window_ID, MQuery.GetEqualQuery("AD_PrintFormat_ID", AD_PrintFormat_ID));
    }	//	cmd_customize

    /**************************************************************************
     * 	Zoom / drill event listeners (Java anonymous EventListener bodies)
     **************************************************************************/

    /// <summary>Java anonymous listener for <c>"onZoom"</c>: zooms to the <see cref="MQuery"/> carried as event data.</summary>
    private void onZoomEvent(ZkEvent eventArg)
    {
        if (eventArg is ZoomEvent ze)
        {
            if (ze.getData() != null && ze.getData() is MQuery query)
            {
                zoom(query);
            }
        }
    }

    /// <summary>Java anonymous listener for <c>DrillEvent.ON_DRILL_ACROSS</c>: sets the table name of the event query to
    /// the selected drill table and executes the drill with the event target.</summary>
    private void onDrillAcrossEvent(ZkEvent eventArg)
    {
        if (eventArg is DrillEvent de)
        {
            if (de.getData() != null && de.getData() is MQuery query)
            {
                var item = comboDrill.getSelectedItem();
                if (item != null && item.Value != null && item.ToString().Trim().Length > 0)
                {
                    query.SetTableName(item.Value.ToString());
                    executeDrill(query, de.getTarget());
                }
            }
        }
    }

    /// <summary>Java anonymous listener for <c>DrillEvent.ON_DRILL_DOWN</c>: executes the drill of the event query.</summary>
    private void onDrillDownEvent(ZkEvent eventArg)
    {
        if (eventArg is DrillEvent de)
        {
            if (de.getData() != null && de.getData() is MQuery query)
            {
                executeDrill(query, de.getTarget());
            }
        }
    }

    /**************************************************************************
     * 	Private helpers (substitutions documented on the class)
     **************************************************************************/

    /// <summary>
    /// Opens the window of a query - a behaviour-verbatim copy of the Java <c>AEnv.zoom(MQuery)</c> (not declared by the
    /// ported <see cref="AEnv"/>), built on the ported <see cref="DB"/> and <see cref="AEnv.zoom(int, MQuery?)"/>.
    /// </summary>
    /// <param name="query">the query, or <see langword="null"/>.</param>
    private static void zoom(MQuery? query)
    {
        if (query == null || query.GetTableName() == null || query.GetTableName()!.Length == 0)
        {
            return;
        }

        var tableName = query.GetTableName()!;
        var AD_Window_ID = 0;
        var PO_Window_ID = 0;
        var sql = "SELECT AD_Window_ID, PO_Window_ID FROM AD_Table WHERE TableName=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { tableName });
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                AD_Window_ID = GetInt(rs, 0);
                PO_Window_ID = GetInt(rs, 1);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //  Nothing to Zoom to
        if (AD_Window_ID == 0)
        {
            return;
        }

        //	PO Zoom ?
        var isSOTrx = true;
        if (PO_Window_ID != 0)
        {
            //	Java: DB.isSOTrx(TableName, query.getWhereClause(false)). DB.isSOTrx is not ported; the same query is read
            //	here (the WinForms Viewer.Zoom helper uses the same substitution).
            try
            {
                var value = DB.GetSQLValueStringEx(null,
                    "SELECT IsSOTrx FROM " + tableName + " WHERE " + query.GetWhereClause(false));
                isSOTrx = value == null || value == "Y";
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "zoom - isSOTrx", e);
            }

            if (!isSOTrx)
            {
                AD_Window_ID = PO_Window_ID;
            }
        }

        log.Config(query + " (IsSOTrx=" + isSOTrx + ")");

        AEnv.zoom(AD_Window_ID, query);
    }

    /// <summary>
    /// Reproduces the Java <c>ArchiveEngine.isValid(LayoutEngine)</c> body (omitted from the ported
    /// <see cref="ArchiveEngine"/> as a documented gap): <c>layout != null &amp;&amp; new ITextDocument().isValid(layout)
    /// &amp;&amp; layout.getNumberOfPages() &gt; 0</c>.
    /// </summary>
    /// <param name="layout">the layout, or <see langword="null"/>.</param>
    /// <returns>whether the document can be archived.</returns>
    private static bool isArchiveValid(LayoutEngine? layout)
    {
        return layout != null
            && new ITextDocument().IsValid(layout)
            && layout.GetNumberOfPages() > 0;
    }

    /// <summary>
    /// Rebuilds the report engine after a print-format or query change so that the print data and the cached layout are
    /// regenerated. The ported <see cref="ReportEngine.SetPrintFormat"/> only assigns the format, its
    /// <see cref="ReportEngine.SetQuery"/> only regenerates the print data and <c>GetLayout()</c> caches <c>m_layout</c>
    /// forever (their Java re-creation branches are documented gaps), so the same context, print format, query, print
    /// info and view/type/where/window/process/summary settings are copied onto a fresh engine.
    /// </summary>
    private void reloadReportEngine()
    {
        var previous = m_reportEngine;
        if (previous == null)
        {
            return;
        }

        var ctx = previous.GetCtx();
        var reportEngine = new ReportEngine(ctx, previous.GetPrintFormat(), previous.GetQuery(), previous.GetPrintInfo());
        reportEngine.SetAD_ReportView_ID(previous.GetAD_ReportView_ID());
        reportEngine.SetReportType(previous.GetReportType());
        reportEngine.SetWhereExtended(previous.GetWhereExtended());
        reportEngine.SetWindowNo(previous.GetWindowNo());
        reportEngine.SetProcessInfo(previous.GetProcessInfo());
        // Java's setPrintFormat/setQuery regenerate the print data with the current m_summary. The ported constructor
        // already generated the data with the format's default summary, so apply the check-box state and regenerate once
        // more (Java's summary-only change path, FR [ 238 ]).
        reportEngine.SetSummary(summary.isSelected());
        reportEngine.SetQuery(previous.GetQuery());
        m_reportEngine = reportEngine;
        m_ctx = ctx;
        exportHandler = new ReportExportHandler(ctx, reportEngine);
    }

    /// <summary>
    /// Closes the export dialog (Java <c>winExportFile.onClose()</c>): the ported <see cref="Component.Window"/> has no
    /// <c>onClose</c>, so <c>dispose()</c> is used.
    /// </summary>
    private void closeExportWindow()
    {
        winExportFile?.dispose();
    }

    /// <summary>
    /// Creates an empty unique temporary file (Java <c>File.createTempFile(prefix, suffix, dir)</c>): under
    /// <see cref="Path.GetTempPath"/> when <paramref name="directory"/> is null, with a 32-digit GUID between prefix and
    /// suffix.
    /// </summary>
    /// <param name="prefix">file name prefix.</param>
    /// <param name="suffix">file name suffix (including the dot).</param>
    /// <param name="directory">target directory, or <see langword="null"/> for the temp path.</param>
    /// <returns>the created file.</returns>
    private static FileInfo createTempFile(string prefix, string suffix, string? directory = null)
    {
        var path = Path.Combine(directory ?? Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N") + suffix);
        using (File.Create(path))
        {
        }

        return new FileInfo(path);
    }

    /// <summary>Java <c>e.getLocalizedMessage()</c>: <see cref="AdempiereException.GetLocalizedMessage"/> when available,
    /// else the .NET <see cref="Exception.Message"/>.</summary>
    private static string getLocalizedMessage(Exception e)
    {
        return e is AdempiereException adempiereException ? adempiereException.GetLocalizedMessage() : e.Message;
    }

    /// <summary>Reads a nullable string column from a data reader (Java <c>rs.getString(index)</c> with 1-based index).</summary>
    private static string? GetString(System.Data.Common.DbDataReader reader, int index)
    {
        return reader.IsDBNull(index) ? null : reader.GetString(index);
    }

    /// <summary>Reads an integer column from a data reader (Java <c>rs.getInt(index)</c> with 1-based index).</summary>
    private static int GetInt(System.Data.Common.DbDataReader reader, int index)
    {
        return reader.IsDBNull(index) ? 0 : reader.GetInt32(index);
    }

    /**************************************************************************
     * 	ZK stand-ins without a ported component (documented on the class)
     **************************************************************************/

    /// <summary>
    /// Stand-in for <c>org.zkoss.util.media.AMedia</c>: the generated report medium - name, format, content type, temp
    /// file and in-memory flag - shown in the report iframe (or handed to "download").
    /// </summary>
    public sealed class ReportMedia
    {
        /// <summary>Creates the medium.</summary>
        /// <param name="name">the name (Java <c>getName</c>).</param>
        /// <param name="format">the format (Java <c>getFormat</c>).</param>
        /// <param name="contentType">the content type (Java <c>getContentType</c>).</param>
        /// <param name="file">the backing temp file (Java <c>getFile</c>).</param>
        /// <param name="inMemory">whether the medium is in memory (Java <c>isInMemory</c>).</param>
        public ReportMedia(string? name, string? format, string? contentType, FileInfo? file, bool inMemory)
        {
            Name = name;
            Format = format;
            ContentType = contentType;
            File = file;
            InMemory = inMemory;
        }

        /// <summary>The medium name (Java <c>getName</c>).</summary>
        public string? Name { get; }

        /// <summary>The medium format (Java <c>getFormat</c>).</summary>
        public string? Format { get; }

        /// <summary>The content type (Java <c>getContentType</c>).</summary>
        public string? ContentType { get; }

        /// <summary>The backing file (Java <c>getFile</c>).</summary>
        public FileInfo? File { get; }

        /// <summary>Whether the medium is in memory (Java <c>isInMemory</c>).</summary>
        public bool InMemory { get; }

        /// <summary>Java <c>getName()</c>.</summary>
        public string? getName() => Name;

        /// <summary>Java <c>getFormat()</c>.</summary>
        public string? getFormat() => Format;

        /// <summary>Java <c>getContentType()</c>.</summary>
        public string? getContentType() => ContentType;

        /// <summary>Java <c>getFile()</c>.</summary>
        public FileInfo? getFile() => File;

        /// <summary>Java <c>isInMemory()</c>.</summary>
        public bool isInMemory() => InMemory;

        /// <inheritdoc />
        public override string ToString() => Name ?? string.Empty;
    }

    /// <summary>
    /// Stand-in for <c>org.zkoss.zul.Iframe</c>: the report frame state (id "reportFrame", size, autohide, content and
    /// event listeners); the ZK DOM/iframe itself is not ported.
    /// </summary>
    public sealed class ReportIframe
    {
        /// <summary>The component id (Java <c>setId</c>/<c>getId</c>).</summary>
        public string? Id { get; private set; }

        /// <summary>The height (Java ZK <c>setHeight</c>).</summary>
        public string? Height { get; private set; }

        /// <summary>The width (Java ZK <c>setWidth</c>).</summary>
        public string? Width { get; private set; }

        /// <summary>Autohide (Java ZK <c>setAutohide</c>).</summary>
        public bool Autohide { get; private set; }

        /// <summary>The iframe content (Java <c>getContent</c>): the generated <see cref="ReportMedia"/>.</summary>
        public ReportMedia? Content { get; private set; }

        /// <summary>The registered event listeners by event name.</summary>
        public Dictionary<string, object?> EventListeners { get; } = [];

        /// <summary>Java ZK <c>setId(String)</c>.</summary>
        public void setId(string? id) => Id = id;

        /// <summary>Java ZK <c>getId()</c>.</summary>
        public string? getId() => Id;

        /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
        public void setHeight(string? height) => Height = height;

        /// <summary>Java ZK <c>getHeight()</c>.</summary>
        public string? getHeight() => Height;

        /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
        public void setWidth(string? width) => Width = width;

        /// <summary>Java ZK <c>getWidth()</c>.</summary>
        public string? getWidth() => Width;

        /// <summary>Java ZK <c>setAutohide(boolean)</c>.</summary>
        public void setAutohide(bool autohide) => Autohide = autohide;

        /// <summary>Java ZK <c>isAutohide()</c>.</summary>
        public bool isAutohide() => Autohide;

        /// <summary>Java ZK <c>setContent(Media)</c>.</summary>
        public void setContent(ReportMedia? content) => Content = content;

        /// <summary>Java ZK <c>getContent()</c>.</summary>
        public ReportMedia? getContent() => Content;

        /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>.</summary>
        public void addEventListener(string? evt, object? listener)
        {
            if (evt is not null && listener is not null)
            {
                EventListeners[evt] = listener;
            }
        }
    }

    /// <summary>Stand-in for the ZK <c>Div</c> used by the export dialog (alignment + children).</summary>
    private sealed class ReportDiv
    {
        /// <summary>Alignment (Java ZK <c>setAlign</c>).</summary>
        public string? Align { get; private set; }

        /// <summary>Children (Java ZK <c>getChildren</c>).</summary>
        public List<object?> Children { get; } = [];

        /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
        public void setAlign(string? align) => Align = align;

        /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
        public void appendChild(object? child)
        {
            if (child is not null)
            {
                Children.Add(child);
            }
        }
    }
}
