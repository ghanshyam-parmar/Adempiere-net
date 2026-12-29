using System.Text;
using Adempiere.Impexp;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Report.Core;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.desktop;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using org.zkoss.zk.ui.@event;
using Component = org.adempiere.webui.component;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.acct;

/// <summary>
/// Port of <c>org.adempiere.webui.acct.WAcctViewer</c> (1516 Java lines): the Account Viewer window. The constructors
/// register the window on the application desktop, create the <see cref="WAcctViewerData"/> query state, run
/// <see cref="init"/> (the full ZK window: selection and display panels with the accounting-schema, document/table/record,
/// posting-type, date, organisation, account and schema-element pickers, the sort/group selectors, the result table with
/// paging, the query/result tabs and the re-post/force/zoom/export/print/query button bar), then <see cref="dynInit"/>
/// (fills the pickers, applies the initial document selection and query) and shows the window through
/// <c>AEnv.showWindow</c>. <see cref="actionAcctSchema"/> rebuilds the schema-element and sort entries; <see cref="actionQuery"/>
/// collects every filter and display choice, runs the Fact_Acct report model, builds the column headers (with the user-list
/// element names), and loads the first page into the <c>WListbox</c>; <see cref="actionDocument"/> toggles the document vs
/// date/organisation/account filters; <see cref="actionTable"/> resets the selected record for a newly chosen table;
/// <see cref="actionButton"/> opens the modal <c>InfoPanel</c> for a schema-element/record lookup and stores the selected
/// key, query fragment and button text; <see cref="actionZoom"/> zooms to the selected fact's document;
/// <see cref="actionRePost"/> asks and posts the selected document immediately (with the optional force flag);
/// <see cref="actionExportExcel"/> re-queries and writes the report model to a temporary Excel file;
/// <see cref="onEvent"/> dispatches all the component events, including the paging handler which slices
/// <see cref="queryData"/> and reloads the table model; <see cref="stateChanged"/> shows the re-post/force buttons only for
/// document queries on the result tab; <see cref="dispose"/> disposes the data and detaches the window.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><b>ZK component stand-ins:</b> <c>Listbox</c>, <c>WListbox</c>, <c>Button</c>, <c>Checkbox</c>, <c>Datebox</c>,
/// <c>Label</c>, <c>Tabbox</c>/<c>Tab</c>/<c>Tabs</c>/<c>Tabpanel</c>/<c>Tabpanels</c>, <c>Hbox</c>, <c>VerticalBox</c>,
/// <c>Groupbox</c>/<c>Caption</c>, <c>Separator</c>, <c>ListHead</c>/<c>ListHeader</c>, <c>Paging</c>,
/// <c>Borderlayout</c>/<c>Center</c>/<c>South</c> and <c>Window</c> are the ported lightweight stand-ins
/// (<see cref="Component"/>): they keep the state, layout children, attributes, listener registrations and visibility,
/// but the ZK browser DOM is not built. The ZK client-side look (widths, styles, images, tooltips, row rendering) is
/// therefore recorded, not painted.</item>
/// <item><b>Events:</b> <c>Events.ON_CLICK</c>/<c>ON_CHECK</c>/<c>ON_SELECT</c> and the literal <c>"onPaging"</c> are the
/// ported event-name constants/strings. <see cref="onEvent"/> is the dispatch entry: the argument may be a
/// <see cref="ZkEvent"/>, a ZK <see cref="Event"/> or the raw target component. Listener registration on the stand-ins
/// only records the listener; the host layer invokes <see cref="onEvent"/> as in the sibling full ports.</item>
/// <item><b>Layout:</b> <c>Borderlayout.setParent(this)</c> only records the parent, so <see cref="init"/> also appends
/// the layout to the window's children; the ported <c>Tabbox</c> has no <c>setParent</c>, so the center region adds the
/// tabbox with <c>appendChild</c> (the Java <c>tabbedPane.setParent(center)</c>); the <c>Hbox</c> south panel uses its
/// ported <c>setParent</c> (which appends it to the <c>South</c>).</item>
/// <item><b>Nested Iframe:</b> ZK's <c>org.zkoss.zul.Iframe</c> is not a ported top-level class and WAcctViewer only ever
/// calls <c>iframe.setContent(null)</c>; the local <see cref="Iframe"/> stand-in records the content.</item>
/// <item><b>Listbox clear:</b> Java's <c>sortByN.getChildren().clear()</c> is the ported
/// <c>removeAllItems()</c> plus <c>clearSelection()</c> (the ported <c>Listbox</c> selects through
/// <c>selectedIndex</c>, which <c>removeAllItems</c> alone does not reset).</item>
/// <item><b>Select-mold auto-selection:</b> in Java ZK, <c>Listbox.appendItem</c> inserts a <c>Listitem</c> whose
/// <c>afterInsert</c> selects item 0 in the "select" mold. The ported <c>Listbox.appendItem</c> does not run that hook;
/// this class therefore invokes <c>afterInsert</c> in <see cref="sortAddItem"/> and selects the first table after
/// <c>fillTable</c> in <see cref="dynInit"/>, reproducing the selection Java gets (notably <c>actionTable</c> depends on
/// a selected table).</item>
/// <item><b>Table rendering:</b> the ported <c>WListbox.setModel</c> only stores the model; Java's ZK setModel re-renders,
/// so the port calls <c>table.renderAll()</c> after setting the model in <see cref="actionQuery"/> and in the paging branch
/// of <see cref="onEvent"/>. The ported <c>WListbox</c> expects a <c>ListModelTable&lt;object?&gt;</c>; the raw Java
/// <c>new ListModelTable(rows)</c> is built by <see cref="newListModelTable"/> from <c>RModel.getRows()</c> (whose ported
/// rows are nullable lists, mapped to empty lists). <c>table.setItemRenderer(new WListItemRenderer())</c> sets the
/// inherited <c>Listbox</c> slot; the <c>WListbox</c>'s own empty renderer is equivalent and is the one used by
/// <c>renderAll</c>.</item>
/// <item><b>Headers:</b> <c>Listhead</c>/<c>Listheader</c> types are the ported <see cref="Component.ListHead"/> /
/// <see cref="Component.ListHeader"/>; <c>getListhead()</c> is <c>getListHead()</c>.</item>
/// <item><b>Row data:</b> Java <c>ArrayList&lt;ArrayList&lt;Object&gt;&gt;</c> → <c>List&lt;List&lt;object?&gt;&gt;</c>;
/// the paging <c>subList(start, end)</c> is <c>GetRange(start, end - start)</c>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>Timestamp</c>/<c>Date</c> → <see cref="DateTime"/>.</item>
/// <item><b>Export / download:</b> <c>RModelExcelExporter</c> is ported only in the WinForms client assembly
/// (<c>Compiere.Report.Core.RModelExcelExporter</c> in <c>ADempiere.Client.WinForms</c>), which the Server project does not
/// reference. The nested <see cref="RModelExcelExporter"/> adapter implements the identical
/// <see cref="AbstractExcelExporter"/> member mapping here (reported gap: move the exporter to the Core assembly and
/// delete the adapter). <c>File.createTempFile</c> → a unique <c>&lt;prefix&gt;&lt;guid&gt;.xls</c> file in
/// <c>Path.GetTempPath()</c>; <c>exporter.export(file, null, false)</c> is the ported
/// <see cref="AbstractExcelExporter.Export(FileInfo?, Language?, bool)"/>, which detects ".xls" as
/// <see cref="TextExportFormat.Xlsx"/> and writes the in-house OOXML workbook (the POI/binary gap is documented on
/// <see cref="AbstractExcelExporter"/>). ZK's <c>Filedownload.save(file, "application/msexcel")</c> has no ported
/// download channel: the temp file is exposed on <see cref="ExportFile"/>/<see cref="ExportFileName"/>/<see cref="LastDownload"/>
/// and <see cref="ExportReady"/> is raised for the web layer, the substitution the ported <c>WTrialBalance</c> uses.</item>
/// <item><b>Lookup tables:</b> <c>MAcctSchemaElement.getAD_Column().getAD_Table().getTableName()</c> (UserElement1/2) is
/// not expressible on the ported model (no <c>GetAD_Column()</c>); the local <see cref="getAD_ColumnTableName"/> reads
/// the same dictionary navigation through <c>MColumn.Get(...).GetAD_Table_ID()</c> and
/// <c>MTable.Get(...).Get_ValueAsString("TableName")</c>. <c>Query(...).setClient_ID().firstOnly()</c> →
/// <c>Query.SetClient_ID()</c> + <c>Query.First&lt;MAcctSchemaElement&gt;()</c>.</item>
/// <item><b>Models:</b> <c>MAcctSchema.get(ctx, id)</c> → <see cref="MAcctSchema.Get(IDictionary{string, object?}, int)"/>;
/// <c>accountViewerData.ASchema</c> is typed <c>object?</c> in the ported <see cref="WAcctViewerData"/>, so it is cast to
/// <see cref="MAcctSchema"/> at use sites. The schema-element type strings come from
/// <see cref="MAcctSchemaElement"/>'s constants instead of the generated <c>X_C_AcctSchema_Element</c> constants (same
/// values).</item>
/// <item><b>Desktop / sizing:</b> <c>SessionManager.getAppDesktop()</c> returns <c>object?</c> in the port: it is cast to
/// <see cref="IDesktop"/> for <c>registerWindow(this)</c> and <c>getClientInfo()</c>, with a 0 window number / 0 desktop
/// size fallback when no desktop is registered (Java assumed non-null). <c>getClientInfo().desktopHeight/Width</c> are
/// the ported <see cref="ClientInfo"/> fields.</item>
/// <item><b>Dialogs / actions:</b> <c>AEnv.showWindow</c>, <c>AEnv.zoom(AD_Table_ID, Record_ID)</c>,
/// <c>AEnv.postImmediate(...)</c>, <c>FDialog.ask/error</c> and <c>InfoPanel.create(...)</c> are the ported APIs. The
/// <c>InfoPanel</c> is nullable; a null result is treated like <c>!loadedOK()</c>. The Java sequential check of
/// <c>info.isCancelled()/isOk()</c> right after <c>AEnv.showWindow(info)</c> is kept; the ported
/// <c>AEnv.showWindow</c> delegates to the desktop and does not itself block on the modal dialog.</item>
/// <item><b>Logging:</b> <c>log.info/config</c> → <c>log.Info/Config</c>; <c>log.isLoggable(Level.FINE)</c> →
/// <c>CLogMgt.IsEnabled(LogLevel.Fine)</c>; <c>CLogMgt.isLevelFinest()</c> → <c>CLogMgt.IsLevelFinest()</c>;
/// <c>e.getLocalizedMessage()</c> → <c>e.Message</c>; <c>System.getProperty("java.io.tmpdir")</c> →
/// <c>Path.GetTempPath()</c>. <c>makePrefix(null)</c> returns <c>""</c> instead of throwing as Java would (the title is
/// set by <see cref="init"/> in both modes).</item>
/// <item><b>WAcctViewerData access:</b> Java's seven protected/package-access data methods are <c>protected</c> in the
/// C# port; since this class is in the same package but is not a subclass, they were widened to
/// <c>protected internal</c> in <see cref="WAcctViewerData"/> (same-assembly access mirrors Java package access). That
/// file is not otherwise changed here. Its <c>buttonRecordID</c> is a <c>Dictionary&lt;string,int&gt;</c>: Java's null
/// entries are represented by removing the key (both read back as 0 via <c>getButtonRecordID</c>); <c>whereInfo</c>
/// entries with <c>""</c> are kept.</item>
/// </list>
/// <para><b>Preserved upstream quirks:</b></para>
/// <list type="bullet">
/// <item>In <see cref="actionButton"/>, the final <c>else if (!(isCancelled ^ isOK))</c> branch does not reload the key
/// from the data; Java leaves <c>key</c> at 0 and, for <c>selRecord</c>, assigns 0 to <c>accountViewerData.Record_ID</c>
/// even though the comment says "no change". The port reproduces that exact assignment.</item>
/// <item><see cref="actionQuery"/> only overwrites <c>sortBy2..4</c> when a non-empty sort is selected; an empty/null
/// selection leaves the previous value in the data. <see cref="actionDocument"/> only enables/disables <c>sel1..sel8</c>,
/// not <c>sel9..sel13</c>, exactly as Java. <see cref="onEvent"/> has the duplicate <c>bExport</c> branch and the
/// no-op <c>bPrint</c> branch (Java's <c>PrintScreenPainter</c> is not ported and Java itself commented the call out).</item>
/// <item><see cref="dynInit"/> sets <c>displayQty</c> and <c>displayDocumentInfo</c> to selected only at its end, after
/// any initial document query, exactly as Java.</item>
/// </list>
/// <para><b>Not ported / remaining gaps:</b> the ZK browser rendering and client event bus; the print-screen action (a
/// no-op in Java); the modal blocking semantics of the InfoPanel window (the desktop's <c>showWindow</c> controls it) and
/// the ZK <c>Filedownload</c> channel (exposed through <see cref="ExportReady"/> instead). All fields, constructors,
/// methods and SQL of the Java class are otherwise present; there are no empty stubs except the intentional no-op print
/// branch.</para>
/// </remarks>
public class WAcctViewer : Component.Window
{
    /// <summary>Java <c>serialVersionUID</c>.</summary>
    private const long serialVersionUID = -223185724918504685L;

    /// <summary>Java <c>PAGE_SIZE</c>: rows per result page.</summary>
    private const int PAGE_SIZE = 1000;

    /// <summary>State info (Java <c>accountViewerData</c>).</summary>
    private WAcctViewerData? accountViewerData;

    //  Selection fields (Java field names).

    /// <summary>Java <c>selAcctSchema</c>.</summary>
    private readonly Component.Listbox selAcctSchema = new();

    /// <summary>Java <c>selTable</c>.</summary>
    private readonly Component.Listbox selTable = new();

    /// <summary>Java <c>selPostingType</c>.</summary>
    private readonly Component.Listbox selPostingType = new();

    /// <summary>Java <c>selOrg</c>.</summary>
    private readonly Component.Listbox selOrg = new();

    /// <summary>Java <c>sortBy1</c>.</summary>
    private readonly Component.Listbox sortBy1 = new();

    /// <summary>Java <c>sortBy2</c>.</summary>
    private readonly Component.Listbox sortBy2 = new();

    /// <summary>Java <c>sortBy3</c>.</summary>
    private readonly Component.Listbox sortBy3 = new();

    /// <summary>Java <c>sortBy4</c>.</summary>
    private readonly Component.Listbox sortBy4 = new();

    /// <summary>Java <c>selRecord</c>.</summary>
    private readonly Component.Button selRecord = new();

    /// <summary>Java <c>selAcct</c>.</summary>
    private readonly Component.Button selAcct = new();

    /// <summary>Java <c>bQuery</c>.</summary>
    private readonly Component.Button bQuery = new();

    /// <summary>Java <c>bRePost</c>.</summary>
    private readonly Component.Button bRePost = new();

    /// <summary>Java <c>bPrint</c>.</summary>
    private readonly Component.Button bPrint = new();

    /// <summary>Java <c>bExport</c>.</summary>
    private readonly Component.Button bExport = new();

    /// <summary>Java <c>bZoom</c>.</summary>
    private readonly Component.Button bZoom = new();

    /// <summary>Java <c>sel1</c>.</summary>
    private readonly Component.Button sel1 = new();

    /// <summary>Java <c>sel2</c>.</summary>
    private readonly Component.Button sel2 = new();

    /// <summary>Java <c>sel3</c>.</summary>
    private readonly Component.Button sel3 = new();

    /// <summary>Java <c>sel4</c>.</summary>
    private readonly Component.Button sel4 = new();

    /// <summary>Java <c>sel5</c>.</summary>
    private readonly Component.Button sel5 = new();

    /// <summary>Java <c>sel6</c>.</summary>
    private readonly Component.Button sel6 = new();

    /// <summary>Java <c>sel7</c>.</summary>
    private readonly Component.Button sel7 = new();

    /// <summary>Java <c>sel8</c>.</summary>
    private readonly Component.Button sel8 = new();

    /// <summary>Java <c>sel9</c>.</summary>
    private readonly Component.Button sel9 = new();

    /// <summary>Java <c>sel10</c>.</summary>
    private readonly Component.Button sel10 = new();

    /// <summary>Java <c>sel11</c>.</summary>
    private readonly Component.Button sel11 = new();

    /// <summary>Java <c>sel12</c>.</summary>
    private readonly Component.Button sel12 = new();

    /// <summary>Java <c>sel13</c>.</summary>
    private readonly Component.Button sel13 = new();

    /// <summary>Java <c>statusLine</c>.</summary>
    private readonly Component.Label statusLine = new();

    /// <summary>Java <c>lsel1</c>.</summary>
    private readonly Component.Label lsel1 = new();

    /// <summary>Java <c>lsel2</c>.</summary>
    private readonly Component.Label lsel2 = new();

    /// <summary>Java <c>lsel3</c>.</summary>
    private readonly Component.Label lsel3 = new();

    /// <summary>Java <c>lsel4</c>.</summary>
    private readonly Component.Label lsel4 = new();

    /// <summary>Java <c>lsel5</c>.</summary>
    private readonly Component.Label lsel5 = new();

    /// <summary>Java <c>lsel6</c>.</summary>
    private readonly Component.Label lsel6 = new();

    /// <summary>Java <c>lsel7</c>.</summary>
    private readonly Component.Label lsel7 = new();

    /// <summary>Java <c>lsel8</c>.</summary>
    private readonly Component.Label lsel8 = new();

    /// <summary>Java <c>lsel9</c>.</summary>
    private readonly Component.Label lsel9 = new();

    /// <summary>Java <c>lsel10</c>.</summary>
    private readonly Component.Label lsel10 = new();

    /// <summary>Java <c>lsel11</c>.</summary>
    private readonly Component.Label lsel11 = new();

    /// <summary>Java <c>lsel12</c>.</summary>
    private readonly Component.Label lsel12 = new();

    /// <summary>Java <c>lsel13</c>.</summary>
    private readonly Component.Label lsel13 = new();

    /// <summary>Java <c>lacctSchema</c>.</summary>
    private readonly Component.Label lacctSchema = new();

    /// <summary>Java <c>lpostingType</c>.</summary>
    private readonly Component.Label lpostingType = new();

    /// <summary>Java <c>lOrg</c>.</summary>
    private readonly Component.Label lOrg = new();

    /// <summary>Java <c>lAcct</c>.</summary>
    private readonly Component.Label lAcct = new();

    /// <summary>Java <c>lDate</c>.</summary>
    private readonly Component.Label lDate = new();

    /// <summary>Java <c>lSort</c>.</summary>
    private readonly Component.Label lSort = new();

    /// <summary>Java <c>lGroup</c>.</summary>
    private readonly Component.Label lGroup = new();

    /// <summary>Java <c>selDateFrom</c>.</summary>
    private readonly Component.Datebox selDateFrom = new();

    /// <summary>Java <c>selDateTo</c>.</summary>
    private readonly Component.Datebox selDateTo = new();

    /// <summary>Java <c>selDocument</c>.</summary>
    private readonly Component.Checkbox selDocument = new();

    /// <summary>Java <c>displayQty</c>.</summary>
    private readonly Component.Checkbox displayQty = new();

    /// <summary>Java <c>displaySourceAmt</c>.</summary>
    private readonly Component.Checkbox displaySourceAmt = new();

    /// <summary>Java <c>displayDocumentInfo</c>.</summary>
    private readonly Component.Checkbox displayDocumentInfo = new();

    /// <summary>Java <c>group1</c>.</summary>
    private readonly Component.Checkbox group1 = new();

    /// <summary>Java <c>group2</c>.</summary>
    private readonly Component.Checkbox group2 = new();

    /// <summary>Java <c>group3</c>.</summary>
    private readonly Component.Checkbox group3 = new();

    /// <summary>Java <c>group4</c>.</summary>
    private readonly Component.Checkbox group4 = new();

    /// <summary>Java <c>forcePost</c>.</summary>
    private readonly Component.Checkbox forcePost = new();

    /// <summary>Java <c>tabbedPane</c>.</summary>
    private readonly Component.Tabbox tabbedPane = new();

    /// <summary>Java <c>iframe</c>.</summary>
    private readonly Iframe iframe = new();

    /// <summary>Java <c>table</c> (the result WListbox).</summary>
    private readonly Component.WListbox table = new();

    /// <summary>Java <c>paging</c>.</summary>
    private readonly Component.Paging paging = new();

    /// <summary>Java <c>displayPanel</c>.</summary>
    private readonly Component.VerticalBox displayPanel = new();

    /// <summary>Java <c>selectionPanel</c>.</summary>
    private readonly Component.VerticalBox selectionPanel = new();

    /// <summary>Java <c>tabQuery</c>.</summary>
    private readonly Component.Tab tabQuery = new();

    /// <summary>Java <c>tabResult</c>.</summary>
    private readonly Component.Tab tabResult = new();

    /// <summary>Java <c>tabs</c>.</summary>
    private readonly Component.Tabs tabs = new();

    /// <summary>Java <c>result</c> (the result tab panel).</summary>
    private readonly Component.Tabpanel result = new();

    /// <summary>Java <c>query</c> (the query tab panel).</summary>
    private readonly Component.Tabpanel query = new();

    /// <summary>Java <c>tabpanels</c>.</summary>
    private readonly Component.Tabpanels tabpanels = new();

    /// <summary>Java <c>southPanel</c>.</summary>
    private readonly Component.Hbox southPanel = new();

    /// <summary>Java <c>windowNo</c>.</summary>
    private int windowNo;

    /// <summary>Java <c>isLookup</c> (modal lookup flag). The compatibility property <see cref="lookup"/> exposes it.</summary>
    private bool m_isLookup;

    /// <summary>Java <c>queryData</c>: the full result rows of the last query (all pages).</summary>
    private List<List<object?>>? queryData;

    /// <summary>Java <c>pagingPanel</c>.</summary>
    private Component.South pagingPanel = new();

    /// <summary>Java <c>resultPanel</c>.</summary>
    private Component.Borderlayout resultPanel = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WAcctViewer));

    /// <summary>Port-only: the last exported temp file (Java hands it to <c>Filedownload.save</c>).</summary>
    public FileInfo? LastDownload { get; private set; }

    /// <summary>Port-only: path of the last exported file (the web layer serves it).</summary>
    public string? ExportFile { get; private set; }

    /// <summary>Port-only: file name of the last exported file.</summary>
    public string? ExportFileName { get; private set; }

    private Action<string, string>? exportReady;

    /// <summary>Port-only: raised with (path, file name) after a successful Excel export, replacing ZK's
    /// <c>Filedownload.save(file, "application/msexcel")</c> (same convention as the ported <c>WTrialBalance</c>).</summary>
    public event Action<string, string>? ExportReady
    {
        add => exportReady += value;
        remove => exportReady -= value;
    }

    /// <summary>The client id passed to the constructor (compatibility member of the previous partial port; Java keeps it
    /// in <see cref="WAcctViewerData.AD_Client_ID"/>).</summary>
    public int AD_Client_ID { get; }

    /// <summary>The table id passed to the constructor (compatibility member of the previous partial port; Java keeps it
    /// in <see cref="WAcctViewerData.AD_Table_ID"/>).</summary>
    public int AD_Table_ID { get; }

    /// <summary>The record id passed to the constructor (compatibility member of the previous partial port; Java keeps it
    /// in <see cref="WAcctViewerData.Record_ID"/>).</summary>
    public int record_ID { get; }

    /// <summary>Compatibility alias of Java <c>isLookup()</c> (the previous partial port's property).</summary>
    public bool lookup => m_isLookup;

    /// <summary>Java <c>WAcctViewer()</c>: the default constructor delegates to <c>this(0, 0, 0)</c>.</summary>
    public WAcctViewer()
        : this(0, 0, 0)
    {
    }

    /// <summary>Java <c>WAcctViewer(int clientId, int tableId, int recordId)</c>: delegates with <c>isLookup = false</c>.</summary>
    public WAcctViewer(int clientId, int tableId, int recordId)
        : this(clientId, tableId, recordId, false)
    {
    }

    /// <summary>Java <c>WAcctViewer(int clientId, int tableId, int recordId, Boolean isLookup)</c>: registers the window,
    /// creates the <see cref="WAcctViewerData"/>, builds and initialises the UI and shows the window. Exceptions are logged
    /// as SEVERE, as in Java.</summary>
    public WAcctViewer(int clientId, int tableId, int recordId, bool isLookup)
    {
        log.Info("AD_Table_ID=" + tableId + ", Record_ID=" + recordId);

        AD_Client_ID = clientId;
        AD_Table_ID = tableId;
        record_ID = recordId;

        windowNo = SessionManager.getAppDesktop() is IDesktop desktop ? desktop.registerWindow(this) : 0;
        accountViewerData = new WAcctViewerData(Env.GetCtx(), windowNo, clientId, tableId);
        m_isLookup = isLookup;

        try
        {
            init();
            dynInit(tableId, recordId);
            AEnv.showWindow(this);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
    }

    /// <summary>Java <c>init()</c>: build the complete window - title/mode/size, the selection panel (accounting schema,
    /// document/table/record, posting type, date range, organisation, account and the thirteen schema-element pickers),
    /// the display panel (document/source/quantity info and the four sort/group rows), the query/display group boxes,
    /// the south button bar (re-post, force, status, zoom, export, print, query), the result layout (WListbox, paging),
    /// the query/result tabs, and the outer border layout carrying the tab box and the south panel.</summary>
    private void init()
    {
        //  Modal or non-modal
        if (isLookup())
        {
            setTitle(Msg.GetMsg(Env.GetCtx(), "Posting"));
            setAttribute(Component.Window.MODE_KEY, Component.Window.MODE_MODAL);
            setBorder("normal");
            setClosable(true);
            var clientInfo = (SessionManager.getAppDesktop() as IDesktop)?.getClientInfo();
            var height = (clientInfo?.desktopHeight ?? 0) * 85 / 100;
            var width = (clientInfo?.desktopWidth ?? 0) * 80 / 100;
            setWidth(width + "px");
            setHeight(height + "px");
            setContentStyle("overflow: auto");
            setSizable(true);
            setMaximizable(true);
        }
        else
        {
            setTitle(Msg.GetMsg(Env.GetCtx(), "InfoAccount"));
            setAttribute(Component.Window.MODE_KEY, Component.Window.MODE_EMBEDDED);
            setBorder("none");
            setWidth("100%");
            setHeight("100%");
            setStyle("position: absolute");
        }

        // Selection Panel

        // Accounting Schema

        var boxAcctSchema = new Component.Hbox();
        boxAcctSchema.setWidth("100%");
        boxAcctSchema.setWidths("30%, 70%");

        lacctSchema.setValue(Msg.Translate(Env.GetCtx(), "C_AcctSchema_ID"));
        lacctSchema.setAttribute("zk_component_ID", "Lookup_Criteria_Label_C_AcctSchema_ID");

        selAcctSchema.setMold("select");
        selAcctSchema.setRows(1);
        selAcctSchema.setAttribute("zk_component_ID", "Lookup_Criteria_C_AcctSchema_ID");

        boxAcctSchema.appendChild(lacctSchema);
        boxAcctSchema.appendChild(selAcctSchema);

        var boxSelDoc = new Component.Hbox();
        boxSelDoc.setWidth("100%");
        boxSelDoc.setWidths("30%, 50%, 20%");

        selDocument.setLabel(Msg.GetMsg(Env.GetCtx(), "SelectDocument"));
        selDocument.setAttribute("zk_component_ID", "Lookup_Criteria_selDocument");
        selDocument.addEventListener(Events.ON_CHECK, this);

        selTable.setMold("select");
        selTable.setRows(1);
        selTable.setAttribute("zk_component_ID", "Lookup_Criteria_selTable");
        selRecord.setAttribute("zk_component_ID", "Lookup_Criteria_selRecord");

        boxSelDoc.appendChild(selDocument);
        boxSelDoc.appendChild(selTable);
        boxSelDoc.appendChild(selRecord);

        // Posting Type

        var boxPostingType = new Component.Hbox();
        boxPostingType.setWidth("100%");
        boxPostingType.setWidths("30%, 70%");

        lpostingType.setValue(Msg.Translate(Env.GetCtx(), "PostingType"));
        selPostingType.setMold("select");
        selPostingType.setRows(1);
        selPostingType.addEventListener(Events.ON_CLICK, this);
        selPostingType.setAttribute("zk_component_ID", "Lookup_Criteria_selPostingType");

        boxPostingType.appendChild(lpostingType);
        boxPostingType.appendChild(selPostingType);

        // Date

        var boxDate = new Component.Hbox();
        boxDate.setWidth("100%");
        boxDate.setWidths("30%, 35%, 35%");

        lDate.setValue(Msg.Translate(Env.GetCtx(), "DateAcct"));
        lDate.setAttribute("zk_component_ID", "Lookup_Criteria_Label_Date");
        selDateFrom.setAttribute("zk_component_ID", "Lookup_Criteria_selDateFrom");
        selDateTo.setAttribute("zk_component_ID", "Lookup_Criteria_selDateTo");

        boxDate.appendChild(lDate);
        boxDate.appendChild(selDateFrom);
        boxDate.appendChild(selDateTo);

        // Organization

        var boxOrg = new Component.Hbox();
        boxOrg.setWidth("100%");
        boxOrg.setWidths("30%, 70%");

        lOrg.setValue(Msg.Translate(Env.GetCtx(), "AD_Org_ID"));
        selOrg.setMold("select");
        selOrg.setRows(1);
        selOrg.addEventListener(Events.ON_SELECT, this);
        lOrg.setAttribute("zk_component_ID", "Lookup_Criteria_Label_Org");
        selOrg.setAttribute("zk_component_ID", "Lookup_Criteria_selOrg");

        boxOrg.appendChild(lOrg);
        boxOrg.appendChild(selOrg);

        // Account

        var boxAcct = new Component.Hbox();
        boxAcct.setWidth("100%");
        boxAcct.setWidths("30%, 70%");

        lAcct.setValue(Msg.Translate(Env.GetCtx(), "Account_ID"));
        lAcct.setAttribute("zk_component_ID", "Lookup_Criteria_Label_Acct");
        selAcct.setAttribute("zk_component_ID", "Lookup_Criteria_selAcct");

        boxAcct.appendChild(lAcct);
        boxAcct.appendChild(selAcct);

        var boxSel1 = new Component.Hbox();
        boxSel1.setWidth("100%");
        boxSel1.setWidths("30%, 70%");
        boxSel1.appendChild(lsel1);
        boxSel1.appendChild(sel1);

        var boxSel2 = new Component.Hbox();
        boxSel2.setWidth("100%");
        boxSel2.setWidths("30%, 70%");
        boxSel2.appendChild(lsel2);
        boxSel2.appendChild(sel2);

        var boxSel3 = new Component.Hbox();
        boxSel3.setWidth("100%");
        boxSel3.setWidths("30%, 70%");
        boxSel3.appendChild(lsel3);
        boxSel3.appendChild(sel3);

        var boxSel4 = new Component.Hbox();
        boxSel4.setWidth("100%");
        boxSel4.setWidths("30%, 70%");
        boxSel4.appendChild(lsel4);
        boxSel4.appendChild(sel4);

        var boxSel5 = new Component.Hbox();
        boxSel5.setWidth("100%");
        boxSel5.setWidths("30%, 70%");
        boxSel5.appendChild(lsel5);
        boxSel5.appendChild(sel5);

        var boxSel6 = new Component.Hbox();
        boxSel6.setWidth("100%");
        boxSel6.setWidths("30%, 70%");
        boxSel6.appendChild(lsel6);
        boxSel6.appendChild(sel6);

        var boxSel7 = new Component.Hbox();
        boxSel7.setWidth("100%");
        boxSel7.setWidths("30%, 70%");
        boxSel7.appendChild(lsel7);
        boxSel7.appendChild(sel7);

        var boxSel8 = new Component.Hbox();
        boxSel8.setWidth("100%");
        boxSel8.setWidths("30%, 70%");
        boxSel8.appendChild(lsel8);
        boxSel8.appendChild(sel8);

        var boxSel9 = new Component.Hbox();
        boxSel9.setWidth("100%");
        boxSel9.setWidths("30%, 70%");
        boxSel9.appendChild(lsel9);
        boxSel9.appendChild(sel9);

        var boxSel10 = new Component.Hbox();
        boxSel10.setWidth("100%");
        boxSel10.setWidths("30%, 70%");
        boxSel10.appendChild(lsel10);
        boxSel10.appendChild(sel10);

        var boxSel11 = new Component.Hbox();
        boxSel11.setWidth("100%");
        boxSel11.setWidths("30%, 70%");
        boxSel11.appendChild(lsel11);
        boxSel11.appendChild(sel11);

        var boxSel12 = new Component.Hbox();
        boxSel12.setWidth("100%");
        boxSel12.setWidths("30%, 70%");
        boxSel12.appendChild(lsel12);
        boxSel12.appendChild(sel12);

        var boxSel13 = new Component.Hbox();
        boxSel13.setWidth("100%");
        boxSel13.setWidths("30%, 70%");
        boxSel13.appendChild(lsel13);
        boxSel13.appendChild(sel13);

        selectionPanel.setWidth("100%");
        selectionPanel.appendChild(boxAcctSchema);
        selectionPanel.appendChild(boxSelDoc);
        selectionPanel.appendChild(boxPostingType);
        selectionPanel.appendChild(boxDate);
        selectionPanel.appendChild(boxOrg);
        selectionPanel.appendChild(boxAcct);
        selectionPanel.appendChild(boxSel1);
        selectionPanel.appendChild(boxSel2);
        selectionPanel.appendChild(boxSel3);
        selectionPanel.appendChild(boxSel4);
        selectionPanel.appendChild(boxSel5);
        selectionPanel.appendChild(boxSel6);
        selectionPanel.appendChild(boxSel7);
        selectionPanel.appendChild(boxSel8);
        selectionPanel.appendChild(boxSel9);
        selectionPanel.appendChild(boxSel10);
        selectionPanel.appendChild(boxSel11);
        selectionPanel.appendChild(boxSel12);
        selectionPanel.appendChild(boxSel13);

        // Display Panel
        // Display Document Info
        displayDocumentInfo.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "DisplayDocumentInfo")));
        displayDocumentInfo.addEventListener(Events.ON_CHECK, this);
        displayDocumentInfo.setSelected(true);

        // Display Source Info
        displaySourceAmt.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "DisplaySourceInfo")));
        displaySourceAmt.addEventListener(Events.ON_CHECK, this);

        // Display Quantity
        displayQty.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "DisplayQty")));
        displayQty.addEventListener(Events.ON_CHECK, this);

        var boxSortDisplay = new Component.Hbox();
        boxSortDisplay.setWidth("100%");
        boxSortDisplay.setWidths("70%, 30%");

        lSort.setValue(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "SortBy")));
        lGroup.setValue(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "GroupBy")));

        boxSortDisplay.appendChild(lSort);
        boxSortDisplay.appendChild(lGroup);

        var boxSort1 = new Component.Hbox();
        boxSort1.setWidth("100%");
        boxSort1.setWidths("70%, 30%");
        sortBy1.setMold("select");
        sortBy1.setRows(1);
        boxSort1.appendChild(sortBy1);
        boxSort1.appendChild(group1);

        var boxSort2 = new Component.Hbox();
        boxSort2.setWidth("100%");
        boxSort2.setWidths("70%, 30%");
        sortBy2.setMold("select");
        sortBy2.setRows(1);
        boxSort2.appendChild(sortBy2);
        boxSort2.appendChild(group2);

        var boxSort3 = new Component.Hbox();
        boxSort3.setWidth("100%");
        boxSort3.setWidths("70%, 30%");
        sortBy3.setMold("select");
        sortBy3.setRows(1);
        boxSort3.appendChild(sortBy3);
        boxSort3.appendChild(group3);

        var boxSort4 = new Component.Hbox();
        boxSort4.setWidth("100%");
        boxSort4.setWidths("70%, 30%");
        sortBy4.setMold("select");
        sortBy4.setRows(1);
        boxSort4.appendChild(sortBy4);
        boxSort4.appendChild(group4);

        displayPanel.setWidth("100%");
        displayPanel.appendChild(displayDocumentInfo);
        displayPanel.appendChild(displaySourceAmt);
        displayPanel.appendChild(displayQty);
        displayPanel.appendChild(boxSortDisplay);
        displayPanel.appendChild(boxSort1);
        displayPanel.appendChild(boxSort2);
        displayPanel.appendChild(boxSort3);
        displayPanel.appendChild(boxSort4);

        var groupDisplay = new Component.Groupbox();
        var capDisplay = new Component.Caption("Display");
        groupDisplay.appendChild(capDisplay);
        groupDisplay.appendChild(displayPanel);

        var groupSelection = new Component.Groupbox();
        var capSelection = new Component.Caption("Selection");
        groupSelection.appendChild(capSelection);
        groupSelection.appendChild(selectionPanel);

        var boxQueryPanel = new Component.Hbox();
        boxQueryPanel.setWidth("98%");
        boxQueryPanel.setWidths("63%,1%,36%");
        boxQueryPanel.appendChild(groupSelection);

        var separator = new Component.Separator();
        separator.setOrient("vertical");
        boxQueryPanel.appendChild(separator);
        boxQueryPanel.appendChild(groupDisplay);

        // South Panel

        bRePost.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "RePost")));
        bRePost.setTooltiptext(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "RePostInfo")));
        bRePost.addEventListener(Events.ON_CLICK, this);
        bRePost.setVisible(false);

        forcePost.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Force")));
        forcePost.setTooltiptext(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "ForceInfo")));
        forcePost.setVisible(false);

        bQuery.setImage("/images/Refresh16.png");
        bQuery.setTooltiptext(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Refresh")));
        bQuery.addEventListener(Events.ON_CLICK, this);

        bZoom.setImage("/images/Zoom16.png");
        bZoom.setTooltiptext(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Zoom")));
        bZoom.setVisible(displayDocumentInfo.isSelected());
        bZoom.addEventListener(Events.ON_CLICK, this);

        bExport.setImage("/images/Export16.png");
        bExport.setTooltiptext(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Export")));
        bExport.addEventListener(Events.ON_CLICK, this);

        bPrint.setImage("/images/Print16.png");
        bPrint.setTooltiptext(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Print")));
        bPrint.addEventListener(Events.ON_CLICK, this);

        southPanel.setWidth("100%");
        southPanel.setWidths("2%, 12%, 82%, 2% , 2%, 2%");
        southPanel.appendChild(bRePost);
        southPanel.appendChild(forcePost);
        southPanel.appendChild(statusLine);
        southPanel.appendChild(bZoom);
        southPanel.appendChild(bExport);
        southPanel.appendChild(bPrint);
        southPanel.appendChild(bQuery);

        // Result Tab

        resultPanel = new Component.Borderlayout();
        resultPanel.setStyle("position: absolute");
        resultPanel.setWidth("99%");
        resultPanel.setHeight("99%");
        result.appendChild(resultPanel);

        var resultCenter = new Component.Center();
        resultCenter.setFlex(true);
        resultPanel.appendChild(resultCenter);
        table.setWidth("96%");
        table.setHeight("98%");
        table.setVflex(true);
        table.setStyle("overflow: auto; position: absolute;");
        resultCenter.appendChild(table);

        pagingPanel = new Component.South();
        resultPanel.appendChild(pagingPanel);
        pagingPanel.appendChild(paging);

        result.setWidth("100%");
        result.setHeight("100%");
        result.setStyle("position: relative");

        paging.addEventListener("onPaging", this);
        paging.setAutohide(true);
        paging.setDetailed(true);

        // Query Tab

        query.setWidth("100%");
        query.appendChild(boxQueryPanel);

        // Tabbox

        tabQuery.addEventListener(Events.ON_SELECT, this);
        tabQuery.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "ViewerQuery")));

        tabResult.addEventListener(Events.ON_SELECT, this);
        tabResult.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "ViewerResult")));

        tabs.appendChild(tabQuery);
        tabs.appendChild(tabResult);

        tabpanels.setWidth("100%");
        tabpanels.appendChild(query);
        tabpanels.appendChild(result);

        tabbedPane.setWidth("100%");
        tabbedPane.setHeight("100%");
        tabbedPane.appendChild(tabs);
        tabbedPane.appendChild(tabpanels);

        var layout = new Component.Borderlayout();
        layout.setParent(this);
        appendChild(layout);    //  Java setParent attaches the layout to the window; the stand-in only records it.
        layout.setHeight("100%");
        layout.setWidth("100%");
        layout.setStyle("background-color: transparent");

        var center = new Component.Center();
        center.setParent(layout);
        center.setFlex(true);
        center.setStyle("background-color: transparent");
        center.appendChild(tabbedPane); //  Java: tabbedPane.setParent(center) - the ported Tabbox has no setParent.

        var south = new Component.South();
        south.setParent(layout);
        south.setFlex(true);
        south.setStyle("background-color: transparent");
        southPanel.setParent(south);
    }

    /// <summary>Java <c>dynInit(int tableId, int recordId)</c>: fill the accounting-schema, table, posting-type and
    /// organisation pickers; set up the record/account buttons; initialise the sort boxes; apply the document mode; and,
    /// for a document (tableId/recordId) call, run the initial query and label the record button.</summary>
    private void dynInit(int tableId, int recordId)
    {
        var data = accountViewerData!;

        data.fillAcctSchema(selAcctSchema);
        selAcctSchema.addEventListener(Events.ON_SELECT, this);

        selAcctSchema.setSelectedIndex(0);
        actionAcctSchema();

        data.fillTable(selTable);
        //  Java's Listbox.appendItem selects the first item in the "select" mold (afterInsert); the ported appendItem
        //  does not run that hook, so reproduce the selection here - actionTable below depends on a selected table.
        if (selTable.getSelectedIndex() < 0 && selTable.getItemCount() > 0)
        {
            selTable.setSelectedIndex(0);
        }

        selTable.addEventListener(Events.ON_SELECT, this);

        selRecord.setImage("/images/Find16.png");
        selRecord.addEventListener(Events.ON_CLICK, this);
        selRecord.setLabel("");

        data.fillPostingType(selPostingType);
        selPostingType.setSelectedIndex(0);

        // Mandatory Elements

        data.fillOrg(selOrg);
        selAcct.setName("Account_ID");
        selAcct.addEventListener(Events.ON_CLICK, this);
        selAcct.setLabel("");
        selAcct.setImage("/images/Find16.png");

        statusLine.setValue(" " + Msg.GetMsg(Env.GetCtx(), "ViewerOptions"));

        // Initial Query
        selOrg.setSelectedIndex(0);
        sortBy1.setSelectedIndex(0);
        sortBy2.setSelectedIndex(0);
        sortBy3.setSelectedIndex(0);
        sortBy4.setSelectedIndex(0);

        // Document Select
        var haveDocument = tableId != 0 && recordId != 0;
        selDocument.setChecked(haveDocument);
        actionDocument();
        actionTable();
        statusLine.setText(" " + Msg.GetMsg(Env.GetCtx(), "ViewerOptions"));

        // Initial Query
        if (haveDocument)
        {
            data.AD_Table_ID = tableId;
            data.Record_ID = recordId;
            actionQuery();
            var keyColumn = selRecord.getName();
            if (keyColumn is not null)
            {
                var tableName = keyColumn[..^3];
                var selectSQL = keyColumn + "=" + recordId;
                data.buttonRecordID[keyColumn] = recordId;
                selRecord.setLabel(data.getButtonText(tableName, keyColumn, selectSQL));
            }
        }

        if (tabResult.isSelected())
        {
            stateChanged();
        }

        // Display quantity as default
        displayQty.setSelected(true);
        displayDocumentInfo.setSelected(true);
    }

    /// <summary>Java <c>dispose()</c>: disposes the query data, clears the field, detaches (and disposes) the window.</summary>
    public new void dispose()
    {
        accountViewerData?.dispose();
        accountViewerData = null;
        detach();
        base.dispose();
    }

    /**************************************************************************
     *  Tab Changed
     */

    /// <summary>Java <c>stateChanged()</c>: clears the iframe content and shows the re-post (and, with
    /// <c>Ini.P_SHOW_ADVANCED</c>, the force-post) buttons only when the last query was a document query and the result
    /// tab is selected.</summary>
    public void stateChanged()
    {
        iframe.setContent(null);
        var visible = accountViewerData is not null && accountViewerData.documentQuery && tabResult.isSelected();
        bRePost.setVisible(visible);

        if (Ini.IsPropertyBool(Ini.P_SHOW_ADVANCED))
        {
            forcePost.setVisible(visible);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: clears the iframe content and dispatches the event by target - result
    /// tab, display-document-info check box (toggles the zoom button), query tab, schema/table/org/posting/document
    /// pickers, query/re-post/zoom/export/print buttons, any other button (the lookup segment/record buttons) and the
    /// paging component, whose event re-slices <see cref="queryData"/> for the active page and reloads the table.</summary>
    /// <param name="e">a <see cref="ZkEvent"/>, a ZK <see cref="Event"/>, or the raw target component.</param>
    public void onEvent(object? e)
    {
        iframe.setContent(null);

        var source = e is ZkEvent zkEvent ? zkEvent.getTarget()
            : e is Event zkEvent2 ? zkEvent2.getTarget()
            : e;

        if (ReferenceEquals(source, tabResult))
        {
            stateChanged();
        }

        if (ReferenceEquals(source, displayDocumentInfo))
        {
            if (displayDocumentInfo.isChecked())
            {
                bZoom.setVisible(true);
            }
            else
            {
                bZoom.setVisible(false);
            }
        }
        else if (ReferenceEquals(source, tabQuery))
        {
            stateChanged();
        }
        else if (ReferenceEquals(source, selAcctSchema))
        {
            actionAcctSchema();
        }
        else if (ReferenceEquals(source, bQuery))
        {
            actionQuery();
        }
        else if (ReferenceEquals(source, selDocument))
        {
            actionDocument();
        }
        else if (ReferenceEquals(source, selTable))
        {
            actionTable();
        }
        else if (ReferenceEquals(source, bRePost))
        {
            actionRePost();
        }
        else if (ReferenceEquals(source, bZoom))
        {
            actionZoom();
        }
        else if (ReferenceEquals(source, bExport))
        {
            actionExportExcel();
        }
        else if (ReferenceEquals(source, bPrint))
        {
            //  Java: PrintScreenPainter.printScreen(this); - not ported, and commented out in Java.
        }
        //  InfoButtons
        else if (ReferenceEquals(source, bExport))
        {
            actionExportExcel(); // Export the table. (unreachable duplicate kept from Java)
        }
        else if (source is Component.Button button)
        {
            actionButton(button);
        }
        else if (ReferenceEquals(source, paging))
        {
            var pgno = paging.getActivePage();
            var start = pgno * PAGE_SIZE;
            var end = start + PAGE_SIZE;
            if (end > paging.getTotalSize())
            {
                end = paging.getTotalSize();
            }

            if (queryData is not null && start >= 0 && end >= start && end <= queryData.Count)
            {
                var list = queryData.GetRange(start, end - start);
                var model = newListModelTable(list);
                table.setModel(model);
                table.renderAll();
            }
        }
    }

    /// <summary>Java <c>actionAcctSchema()</c>: a new accounting schema - sets the schema, clears the four sort boxes,
    /// fills them with the empty entry, DateAcct, DateTrx, C_Period_ID and every schema element; the non-organisation,
    /// non-account elements also get label/button rows (User1..User4 named by the element name, others by the display
    /// column name); unused label/button rows are hidden.</summary>
    private void actionAcctSchema()
    {
        var data = accountViewerData!;
        var keyNamePair = selAcctSchema.getSelectedItem()?.getValue() as KeyNamePair;
        if (keyNamePair is null)
        {
            return;
        }

        data.C_AcctSchema_ID = keyNamePair.Key;
        var schema = MAcctSchema.Get(Env.GetCtx(), data.C_AcctSchema_ID);
        data.ASchema = schema;

        log.Info(schema.ToString());

        // Sort Options

        sortBy1.removeAllItems();
        sortBy1.clearSelection();
        sortBy2.removeAllItems();
        sortBy2.clearSelection();
        sortBy3.removeAllItems();
        sortBy3.clearSelection();
        sortBy4.removeAllItems();
        sortBy4.clearSelection();

        sortAddItem(new ValueNamePair("", ""));
        sortAddItem(new ValueNamePair("DateAcct", Msg.Translate(Env.GetCtx(), "DateAcct")));
        sortAddItem(new ValueNamePair("DateTrx", Msg.Translate(Env.GetCtx(), "DateTrx")));
        sortAddItem(new ValueNamePair("C_Period_ID", Msg.Translate(Env.GetCtx(), "C_Period_ID")));

        var labels = new[]
        {
            lsel1, lsel2, lsel3, lsel4, lsel5, lsel6, lsel7, lsel8, lsel9, lsel10, lsel11, lsel12, lsel13,
        };
        var buttons = new[]
        {
            sel1, sel2, sel3, sel4, sel5, sel6, sel7, sel8, sel9, sel10, sel11, sel12, sel13,
        };

        var selectionIndex = 0;

        var elements = schema.GetAcctSchemaElements();
        for (var i = 0; i < elements.Length && selectionIndex < labels.Length; i++)
        {
            var acctSchemaElement = elements[i];
            var columnName = acctSchemaElement.GetColumnName();
            string? displayColumnName;
            if (columnName is "User1_ID" or "User2_ID" or "User3_ID" or "User4_ID")
            {
                displayColumnName = acctSchemaElement.Name;
            }
            else
            {
                displayColumnName = acctSchemaElement.GetDisplayColumnName();
            }

            // Add Sort Option

            sortAddItem(new ValueNamePair(columnName, Msg.Translate(Env.GetCtx(), displayColumnName)));

            // Additional Elements

            if (!acctSchemaElement.IsElementType(MAcctSchemaElement.ELEMENTTYPE_Organization)
                && !acctSchemaElement.IsElementType(MAcctSchemaElement.ELEMENTTYPE_Account))
            {
                labels[selectionIndex].setValue(Msg.Translate(Env.GetCtx(), displayColumnName));
                labels[selectionIndex].setVisible(true);
                buttons[selectionIndex].setName(columnName); // actionCommand
                buttons[selectionIndex].addEventListener(Events.ON_CLICK, this);
                buttons[selectionIndex].setImage("/images/Find16.png");
                buttons[selectionIndex].setLabel("");
                buttons[selectionIndex].setVisible(true);
                selectionIndex++;
            }
        }

        // don't show remaining

        while (selectionIndex < labels.Length)
        {
            labels[selectionIndex].setVisible(false);
            buttons[selectionIndex].setVisible(false);
            selectionIndex++;
        }
    }

    /// <summary>Java <c>sortAddItem(ValueNamePair)</c>: append the pair to all four sort boxes; the ported
    /// <c>Listbox.appendItem</c> does not run ZK's select-mold <c>afterInsert</c>, so it is invoked explicitly here to
    /// auto-select the first entry exactly as Java's appendChild/afterInsert chain does.</summary>
    /// <param name="valueNamePair">the pair to add.</param>
    private void sortAddItem(ValueNamePair valueNamePair)
    {
        var item = sortBy1.appendItem(valueNamePair.Name, valueNamePair);
        sortBy1.afterInsert(item);
        item = sortBy2.appendItem(valueNamePair.Name, valueNamePair);
        sortBy2.afterInsert(item);
        item = sortBy3.appendItem(valueNamePair.Name, valueNamePair);
        sortBy3.afterInsert(item);
        item = sortBy4.appendItem(valueNamePair.Name, valueNamePair);
        sortBy4.afterInsert(item);
    }

    /// <summary>Java <c>actionQuery()</c>: collect the selected schema, posting type, document/date/organisation filters,
    /// schema-element where fragments, display choices and sort/group choices; switch to the result tab; run
    /// <see cref="WAcctViewerData.query"/>; keep all rows in <see cref="queryData"/>; page the first 1000 rows into the
    /// list model (creating/replacing the list head with the translated user-element column names); render the table and
    /// restore the status/query button.</summary>
    private void actionQuery()
    {
        var data = accountViewerData!;

        // Parameter Info

        var para = new StringBuilder();

        // Reset Selection Data

        data.C_AcctSchema_ID = 0;
        data.AD_Org_ID = 0;

        // Save Selection Choices

        if (selAcctSchema.getSelectedItem()?.getValue() is KeyNamePair schemaPair)
        {
            data.C_AcctSchema_ID = schemaPair.Key;
        }

        para.Append("C_AcctSchema_ID=").Append(data.C_AcctSchema_ID);

        if (selPostingType.getSelectedItem()?.getValue() is not ValueNamePair postingTypePair)
        {
            return;
        }

        data.PostingType = postingTypePair.Value;
        para.Append(", PostingType=").Append(data.PostingType);

        // Document

        data.documentQuery = selDocument.isChecked();
        para.Append(", DocumentQuery=").Append(data.documentQuery);

        if (selDocument.isChecked())
        {
            if (data.AD_Table_ID == 0 || data.Record_ID == 0)
            {
                return;
            }

            para.Append(", AD_Table_ID=").Append(data.AD_Table_ID)
                .Append(", Record_ID=").Append(data.Record_ID);
        }
        else
        {
            data.DateFrom = selDateFrom.getValue() is DateTime dateFrom ? dateFrom : (DateTime?)null;
            para.Append(", DateFrom=").Append(data.DateFrom);
            data.DateTo = selDateTo.getValue() is DateTime dateTo ? dateTo : (DateTime?)null;
            para.Append(", DateTo=").Append(data.DateTo);

            if (selOrg.getSelectedItem()?.getValue() is KeyNamePair orgPair)
            {
                data.AD_Org_ID = orgPair.Key;
            }

            para.Append(", AD_Org_ID=").Append(data.AD_Org_ID);
            //
            foreach (var where in data.whereInfo.Values)
            {
                para.Append(", ").Append(where);
            }
        }

        // Save Display Choices

        data.displayQty = displayQty.isChecked();
        para.Append(" - Display Qty=").Append(data.displayQty);
        data.displaySourceAmt = displaySourceAmt.isChecked();
        para.Append(", Source=").Append(data.displaySourceAmt);
        data.displayDocumentInfo = displayDocumentInfo.isChecked();
        para.Append(", Doc=").Append(data.displayDocumentInfo);

        var listitem = sortBy1.getSelectedItem();
        if (listitem?.getValue() is ValueNamePair valueNamePair && valueNamePair.Name.Trim().Length > 0)
        {
            data.sortBy1 = valueNamePair.Value;
            data.group1 = group1.isChecked();
            para.Append(" - Sorting: ").Append(data.sortBy1).Append('/').Append(data.group1);
        }

        listitem = sortBy2.getSelectedItem();
        if (listitem?.getValue() is ValueNamePair valueNamePair2 && valueNamePair2.Name.Trim().Length > 0)
        {
            data.sortBy2 = valueNamePair2.Value;
            data.group2 = group2.isChecked();
            para.Append(", ").Append(data.sortBy2).Append('/').Append(data.group2);
        }

        listitem = sortBy3.getSelectedItem();
        if (listitem?.getValue() is ValueNamePair valueNamePair3 && valueNamePair3.Name.Trim().Length > 0)
        {
            data.sortBy3 = valueNamePair3.Value;
            data.group3 = group3.isChecked();
            para.Append(", ").Append(data.sortBy3).Append('/').Append(data.group3);
        }

        listitem = sortBy4.getSelectedItem();
        if (listitem?.getValue() is ValueNamePair valueNamePair4 && valueNamePair4.Name.Trim().Length > 0)
        {
            data.sortBy4 = valueNamePair4.Value;
            data.group4 = group4.isChecked();
            para.Append(", ").Append(data.sortBy4).Append('/').Append(data.group4);
        }

        bQuery.setEnabled(false);
        statusLine.setValue(" " + Msg.GetMsg(Env.GetCtx(), "Processing"));

        log.Config(para.ToString());

        // Switch to Result pane

        tabbedPane.setSelectedIndex(1);

        // Set TableModel with Query

        var model = data.query();
        var rows = model.GetRows();
        queryData = new List<List<object?>>(rows.Count);
        foreach (var row in rows)
        {
            queryData.Add(row ?? []);
        }

        paging.setPageSize(PAGE_SIZE);
        List<List<object?>> list;
        if (queryData.Count > PAGE_SIZE)
        {
            list = queryData.GetRange(0, PAGE_SIZE);
            paging.setTotalSize(queryData.Count);
            pagingPanel.setVisible(true);
        }
        else
        {
            list = queryData;
            paging.setTotalSize(queryData.Count);
            pagingPanel.setVisible(false);
        }

        paging.setActivePage(0);

        var listmodeltable = newListModelTable(list);

        if (table.getListHead() is null)
        {
            var listhead = new Component.ListHead();
            listhead.setSizable(true);

            for (var i = 0; i < model.GetColumnCount(); i++)
            {
                // Replace user columns with the user selected names
                var displayColumnName = model.GetColumnName(i) ?? string.Empty;
                var col = model.GetColumn(i);
                var columnName = col.GetColumnName();
                var schema = MAcctSchema.Get(Env.GetCtx(), data.C_AcctSchema_ID);
                if (string.Equals(columnName, "User1_ID", StringComparison.Ordinal))
                {
                    var ase = schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList1);
                    if (ase is not null)
                    {
                        displayColumnName = Msg.Translate(Env.GetCtx(), ase.Name);
                    }
                }
                else if (string.Equals(columnName, "User2_ID", StringComparison.Ordinal))
                {
                    var ase = schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList2);
                    if (ase is not null)
                    {
                        displayColumnName = Msg.Translate(Env.GetCtx(), ase.Name);
                    }
                }
                else if (string.Equals(columnName, "User3_ID", StringComparison.Ordinal))
                {
                    var ase = schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList3);
                    if (ase is not null)
                    {
                        displayColumnName = Msg.Translate(Env.GetCtx(), ase.Name);
                    }
                }
                else if (string.Equals(columnName, "User4_ID", StringComparison.Ordinal))
                {
                    var ase = schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList4);
                    if (ase is not null)
                    {
                        displayColumnName = Msg.Translate(Env.GetCtx(), ase.Name);
                    }
                }

                var listheader = new Component.ListHeader(displayColumnName);
                listheader.setTooltiptext(model.GetColumnName(i));
                listhead.appendChild(listheader);
            }

            table.appendChild(listhead);
        }
        // Elaine 2008/07/28
        else
        {
            var listHead = table.getListHead()!;

            // remove existing column header
            listHead.getChildren().Clear();

            // add in new column header
            for (var i = 0; i < model.GetColumnCount(); i++)
            {
                var listheader = new Component.ListHeader(model.GetColumnName(i));
                listHead.appendChild(listheader);
            }
        }
        //

        table.getItems().Clear();

        table.setItemRenderer(new Component.WListItemRenderer());
        table.setModel(listmodeltable);
        table.renderAll();

        resultPanel.invalidate();

        bQuery.setEnabled(true);
        statusLine.setValue(" " + Msg.GetMsg(Env.GetCtx(), "ViewerOptions"));
    }

    /// <summary>Java <c>actionDocument()</c>: enable the table/record pickers and disable the date range, organisation,
    /// account and the first eight schema-element buttons when a document query is selected (and the reverse otherwise).
    /// The remaining five schema-element buttons are intentionally left untouched, as in Java.</summary>
    private void actionDocument()
    {
        var isDocumentSelected = selDocument.isChecked();
        selTable.setEnabled(isDocumentSelected);
        selRecord.setEnabled(isDocumentSelected);
        //
        selDateFrom.setEnabled(!isDocumentSelected);
        selDateTo.setEnabled(!isDocumentSelected);
        selOrg.setEnabled(!isDocumentSelected);
        selAcct.setEnabled(!isDocumentSelected);
        sel1.setEnabled(!isDocumentSelected);
        sel2.setEnabled(!isDocumentSelected);
        sel3.setEnabled(!isDocumentSelected);
        sel4.setEnabled(!isDocumentSelected);
        sel5.setEnabled(!isDocumentSelected);
        sel6.setEnabled(!isDocumentSelected);
        sel7.setEnabled(!isDocumentSelected);
        sel8.setEnabled(!isDocumentSelected);
    }

    /// <summary>Java <c>actionTable()</c>: save the selected table's AD_Table_ID and reset the record selection, its
    /// label and its key-column name (<c>&lt;TableName&gt;_ID</c>).</summary>
    private void actionTable()
    {
        var data = accountViewerData!;
        if (selTable.getSelectedItem()?.getValue() is not ValueNamePair valueNamePair)
        {
            return;
        }

        data.AD_Table_ID = data.tableInfo.TryGetValue(valueNamePair.Value, out var tableId) ? tableId : 0;
        log.Config(valueNamePair.Value + " = " + data.AD_Table_ID);

        // Reset Record

        data.Record_ID = 0;
        selRecord.setLabel("");
        selRecord.setName(valueNamePair.Value + "_ID");
    }

    /// <summary>Java <c>actionButton(Button button)</c>: choose the lookup table/column and where clause for the pressed
    /// record or schema-element button, open the modal <see cref="InfoPanel"/>, and store the selection on OK (query
    /// fragment, record id, button label), clear it on cancel, or leave it alone on close/error. Returns the selected
    /// key. <c>Account_ID</c>/<c>User1..4_ID</c> become <c>C_ElementValue_ID</c> restricted to the element's
    /// <c>C_Element_ID</c>; <c>UserElement1/2_ID</c> resolve the user element's real table/column; account segment
    /// lookups skip the summary restriction and document-mode lookups have no where clause.</summary>
    private int actionButton(Component.Button button)
    {
        var data = accountViewerData!;
        var keyColumn = button.getName() ?? string.Empty;
        log.Info(keyColumn);
        // String whereClause = ""; // Elaine 2008/07/28
        var whereClause = "(IsSummary='N' OR IsSummary IS NULL)";
        var lookupColumn = keyColumn;
        var recordId = data.getButtonRecordID(keyColumn);
        if (string.Equals(keyColumn, "Account_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema is MAcctSchema accountSchema
                ? accountSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Account)
                : null;
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (string.Equals(keyColumn, "User1_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema is MAcctSchema user1Schema
                ? user1Schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList1)
                : null;
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (string.Equals(keyColumn, "User2_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema is MAcctSchema user2Schema
                ? user2Schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList2)
                : null;
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (string.Equals(keyColumn, "User3_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema is MAcctSchema user3Schema
                ? user3Schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList3)
                : null;
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (string.Equals(keyColumn, "User4_ID", StringComparison.Ordinal))
        {
            lookupColumn = "C_ElementValue_ID";
            var ase = data.ASchema is MAcctSchema user4Schema
                ? user4Schema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_UserList4)
                : null;
            if (ase is not null)
            {
                whereClause += " AND C_Element_ID=" + ase.C_Element_ID;
            }
        }
        else if (string.Equals(keyColumn, "UserElement1_ID", StringComparison.Ordinal))
        {
            var et = new Query(Env.GetCtx(), MAcctSchemaElement.Table_Name,
                    "elementtype = 'X1' ",
                    null)
                .SetClient_ID()
                .First<MAcctSchemaElement>();
            if (et is not null)
            {
                var tableName = getAD_ColumnTableName(et.AD_Column_ID);
                var lookupcolumnname = (tableName ?? string.Empty) + "_ID";
                lookupColumn = lookupcolumnname;
                whereClause = "";
            }
        }
        else if (string.Equals(keyColumn, "UserElement2_ID", StringComparison.Ordinal))
        {
            var et = new Query(Env.GetCtx(), MAcctSchemaElement.Table_Name,
                    "elementtype = 'X2' ",
                    null)
                .SetClient_ID()
                .First<MAcctSchemaElement>();
            if (et is not null)
            {
                var tableName = getAD_ColumnTableName(et.AD_Column_ID);
                var lookupcolumnname = (tableName ?? string.Empty) + "_ID";
                lookupColumn = lookupcolumnname;
                whereClause = "";
            }
        }
        else if (string.Equals(keyColumn, "M_Product_ID", StringComparison.Ordinal))
        {
            whereClause = "";
        }
        else if (selDocument.isChecked())
        {
            whereClause = "";
        }

        if (ReferenceEquals(button, selRecord))
        {
            recordId = data.Record_ID;
        }
        else
        {
            recordId = data.getButtonRecordID(keyColumn);
        }

        var tableNameForInfo = lookupColumn.Substring(0, lookupColumn.Length - 3);

        // Open modal
        var info = InfoPanel.create(data.windowNo, tableNameForInfo, lookupColumn, recordId, "", false, whereClause);

        if (info is null || !info.loadedOK())
        {
            info?.dispose();
            button.setLabel("");
            data.whereInfo[keyColumn] = "";
            data.buttonRecordID.Remove(keyColumn);
            return 0;
        }

        info.setVisible(true);
        AEnv.showWindow(info);

        var isCancelled = info.isCancelled();
        var isOK = info.isOk();
        var key = 0;

        if (isCancelled && !isOK) // Delete the saved info
        {
            key = 0;
            if (ReferenceEquals(button, selRecord))
            {
                data.Record_ID = key;
            }
            else
            {
                data.whereInfo[keyColumn] = "";    // no query
                data.buttonRecordID[keyColumn] = key;
            }

            button.setLabel("");
        }
        else if (!isCancelled && isOK)
        {
            // Save for query
            var selectSQL = info.getSelectedSQL();       // C_Project_ID=100 or ""
            key = info.getSelectedKey() is int selectedKey ? selectedKey : 0;
            log.Config(keyColumn + " - " + key);
            if (ReferenceEquals(button, selRecord))
            {
                data.Record_ID = key;
            }
            else
            {
                data.whereInfo[keyColumn] = keyColumn + "=" + key;  // Add to query
                data.buttonRecordID[keyColumn] = key;
            }

            // Display Selection and resize
            button.setLabel(data.getButtonText(tableNameForInfo, lookupColumn, selectSQL));
        }
        else if (!(isCancelled ^ isOK)) // xor: window closed or error - no change
        {
            // accountViewerData not changed (upstream quirk: key is still 0, so selRecord gets Record_ID = 0 here)
            if (ReferenceEquals(button, selRecord))
            {
                key = data.Record_ID = key;
            }
            else
            {
                key = data.getButtonRecordID(keyColumn);
            }
        }

        return key;
    }

    /// <summary>Java <c>actionZoom()</c>: when document info is displayed and a result row is selected, read the row's
    /// AD_Table_ID (KeyNamePair) and Record_ID cells using the report model's column indexes and zoom to that record.</summary>
    private void actionZoom()
    {
        var data = accountViewerData!;
        if (displayDocumentInfo.isChecked() && table.getSelectedRow() >= 0)
        {
            var model = data.getRModel();
            var columnTableId = model.GetColumnIndex("AD_Table_ID");
            var columnRecordId = model.GetColumnIndex("Record_ID");
            if (columnTableId >= 0 && columnRecordId >= 0)
            {
                var tableKeyPair = table.getValueAt(table.getSelectedRow(), columnTableId) as KeyNamePair;
                var recordValue = table.getValueAt(table.getSelectedRow(), columnRecordId);
                if (tableKeyPair is not null && recordValue is int zoomRecordId)
                {
                    AEnv.zoom(tableKeyPair.Key, zoomRecordId);
                }
            }
        }
    }

    /// <summary>Java <c>actionRePost()</c>: for a document query with a selected table/record, ask
    /// "PostImmediate?", call <c>AEnv.postImmediate</c> with the optional <c>forcePost</c> flag, report the error
    /// (<c>PostingError-N</c>) when one is returned, and re-run the query.</summary>
    private void actionRePost()
    {
        var data = accountViewerData!;
        if (data.documentQuery
            && data.AD_Table_ID != 0 && data.Record_ID != 0
            && FDialog.ask(data.windowNo, this, "PostImmediate?"))
        {
            var force = forcePost.isChecked();
            var error = AEnv.postImmediate(data.windowNo, data.AD_Client_ID,
                data.AD_Table_ID, data.Record_ID, force);
            if (error is not null)
            {
                FDialog.error(0, this, "PostingError-N", error);
            }

            actionQuery();
        }
    }

    /// <summary>Java <c>isLookup()</c>: true when the window was opened as a modal lookup.</summary>
    /// <returns>the modal lookup flag.</returns>
    public bool isLookup() => m_isLookup;

    // FR[3435028]
    /// <summary>Java <c>actionExportExcel()</c>: re-run the query, write the report model to a temporary <c>.xls</c>
    /// file through the exporter (xlsx content; see the class remarks) and expose it to the download layer. An error is
    /// shown with <c>LoadError</c> and logged at FINEST.</summary>
    private void actionExportExcel()
    {
        var data = accountViewerData!;
        var model = data.query();
        if (model is null)
        {
            return;
        }

        try
        {
            var path = Path.GetTempPath();
            var prefix = makePrefix(getTitle());  // getTitle will be null for embedded windows.
            if (prefix.Length == 0)
            {
                prefix = makePrefix(Msg.GetMsg(Env.GetCtx(), "InfoAccount"));
            }

            if (CLogMgt.IsEnabled(LogLevel.Fine))
            {
                log.Log(LogLevel.Fine, "Path=" + path + " Prefix=" + prefix);
            }

            var file = Path.Combine(path, prefix + Guid.NewGuid().ToString("N") + ".xls");

            var exporter = new RModelExcelExporter(model);
            exporter.Export(new FileInfo(file), null, false);

            var fileName = Path.GetFileName(file) ?? string.Empty;
            LastDownload = new FileInfo(file);
            ExportFile = file;
            ExportFileName = fileName;
            exportReady?.Invoke(file, fileName);

            //  Java: Filedownload.save(file, "application/msexcel"); - no ZK download channel: exposed above instead.
        }
        catch (Exception e)
        {
            FDialog.error(0, this, "LoadError", e.Message);
            if (CLogMgt.IsLevelFinest())
            {
                log.Log(LogLevel.Severe, "", e);
            }
        }
    }

    // FR[3435028]
    /// <summary>Java <c>makePrefix(String name)</c>: keep letters/digits and replace every other character with '_'
    /// (the Java temp-file prefix used for the export file).</summary>
    /// <param name="name">the window title (may be null in the port; Java would throw).</param>
    /// <returns>the sanitised prefix.</returns>
    private static string makePrefix(string? name)
    {
        var prefix = new StringBuilder();
        if (name is null)
        {
            return prefix.ToString();
        }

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

    /// <summary>Builds the port's <c>ListModelTable&lt;object?&gt;</c> from the report rows (Java
    /// <c>new ListModelTable(rows)</c>): the column count is the widest row; each row is copied cell by cell.</summary>
    /// <param name="rows">the row lists.</param>
    /// <returns>the list model.</returns>
    private static Component.ListModelTable<object?> newListModelTable(List<List<object?>> rows)
    {
        var columns = 0;
        foreach (var row in rows)
        {
            columns = Math.Max(columns, row.Count);
        }

        var model = new Component.ListModelTable<object?>();
        model.setNoColumns(columns);
        model.setNoRows(rows.Count);
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            for (var columnIndex = 0; columnIndex < row.Count; columnIndex++)
            {
                model.setDataAt(row[columnIndex], rowIndex, columnIndex);
            }
        }

        return model;
    }

    /// <summary>Substitute for <c>et.getAD_Column().getAD_Table().getTableName()</c> (the ported
    /// <see cref="MAcctSchemaElement"/> has no <c>GetAD_Column()</c>): reads the column's AD_Table_ID and then the
    /// table's TableName through the ported model classes.</summary>
    /// <param name="adColumnId">the AD_Column_ID of the user element.</param>
    /// <returns>the table name, or null when the column/table is missing.</returns>
    private static string? getAD_ColumnTableName(int adColumnId)
    {
        var column = MColumn.Get(Env.GetCtx(), adColumnId);
        if (column is null)
        {
            return null;
        }

        var table = MTable.Get(Env.GetCtx(), column.GetAD_Table_ID());
        return table?.Get_ValueAsString(MTable.COLUMNNAME_TableName);
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Iframe</c>: Java only calls <c>iframe.setContent(null)</c> to clear the
    /// content; the stand-in records the content.</summary>
    private sealed class Iframe
    {
        /// <summary>The content (Java <c>getContent()</c>).</summary>
        public object? Content { get; private set; }

        /// <summary>Java ZK <c>setContent(Object content)</c>.</summary>
        public void setContent(object? content) => Content = content;

        /// <summary>Java ZK <c>getContent()</c>.</summary>
        public object? getContent() => Content;
    }

    /// <summary>Local adapter for <c>org.compiere.report.core.RModelExcelExporter</c>: the ported exporter lives in the
    /// WinForms client assembly (<c>ADempiere.Client.WinForms</c>), which the Server project does not reference, so this
    /// nested subclass implements the same <see cref="AbstractExcelExporter"/> mapping over an <see cref="RModel"/>
    /// (column/row counts, display type, header, null format pattern, value, all columns printed, function rows from
    /// <c>isGroupRow</c>, no page breaks and the current-row tracking).</summary>
    private sealed class RModelExcelExporter : AbstractExcelExporter
    {
        /// <summary>The report model (Java <c>m_model</c>).</summary>
        private readonly RModel m_model;

        /// <summary>The row currently being exported (Java <c>m_currentRow</c>).</summary>
        private int m_currentRow;

        /// <summary>Java <c>RModelExcelExporter(RModel)</c>.</summary>
        /// <param name="model">the report model.</param>
        public RModelExcelExporter(RModel model)
        {
            m_model = model;
        }

        /// <summary>Java <c>getColumnCount()</c>.</summary>
        public override int GetColumnCount() => m_model.GetColumnCount();

        /// <summary>Java <c>getDisplayType(int, int)</c>; the row is ignored, as in Java.</summary>
        /// <param name="row">ignored.</param>
        /// <param name="col">the column.</param>
        public override int GetDisplayType(int row, int col)
        {
            _ = row;
            return m_model.GetRColumn(col).GetDisplayType();
        }

        /// <summary>Java <c>getHeaderName(int)</c>.</summary>
        /// <param name="col">the column.</param>
        public override string? GetHeaderName(int col) => m_model.GetRColumn(col).GetColHeader();

        /// <summary>Java <c>getFormatPattern(int)</c>: always null (the display type's default format).</summary>
        /// <param name="col">ignored.</param>
        public override string? GetFormatPattern(int col)
        {
            _ = col;
            return null;
        }

        /// <summary>Java <c>getRowCount()</c>.</summary>
        public override int GetRowCount() => m_model.GetRowCount();

        /// <summary>Java <c>getValueAt(int, int)</c>.</summary>
        /// <param name="row">the row.</param>
        /// <param name="col">the column.</param>
        public override object? GetValueAt(int row, int col) => m_model.GetValueAt(row, col);

        /// <summary>Java <c>isColumnPrinted(int)</c>: every column is printed.</summary>
        /// <param name="col">ignored.</param>
        public override bool IsColumnPrinted(int col)
        {
            _ = col;
            return true;
        }

        /// <summary>Java <c>isFunctionRow()</c>: true for a group/total row.</summary>
        public override bool IsFunctionRow() => m_model.IsGroupRow(m_currentRow);

        /// <summary>Java <c>isPageBreak(int, int)</c>: the Java class never breaks pages.</summary>
        /// <param name="row">ignored.</param>
        /// <param name="col">ignored.</param>
        public override bool IsPageBreak(int row, int col)
        {
            _ = row;
            _ = col;
            return false;
        }

        /// <summary>Java <c>setCurrentRow(int)</c> (protected).</summary>
        /// <param name="row">the row.</param>
        protected override void SetCurrentRow(int row) => m_currentRow = row;
    }
}
