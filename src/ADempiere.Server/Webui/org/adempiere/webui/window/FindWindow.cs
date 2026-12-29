using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.part;
using org.zkoss.zk.ui.@event;
using org.zkoss.zk.ui.util;
using AuFocus = org.zkoss.zk.au.@out.AuFocus;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.FindWindow</c> (Java 2234 lines): the Find/Search dialog of the web client.
/// The constructor builds the two-tab dialog (simple tab with the selection-column editors plus its New/OK/Cancel
/// buttons; advanced tab with the user-query toolbar, the query-name combo and the seven-column advanced-query list
/// whose rows hold the and/or, bracket, column, operator and value/value-to editors), counts the records of the table
/// with the role's access SQL, and shows the window. It also ports the user-query lifecycle (load, parse into rows,
/// code rows back to the persisted <c>&lt;^&gt;</c>/<c>&lt;~&gt;</c> format, save/delete named and "Last"/"New" queries),
/// the simple-tab and advanced-tab query composition (LIKE / EQUAL / BETWEEN / range lookups / encrypted columns /
/// product-category subtree expansion), the <see cref="parseValue"/> and <see cref="parseString"/> type conversions, the
/// editor factory use (<see cref="WebEditorFactory"/>), the selection-column / range-lookup editor pairs in
/// <see cref="addSelectionColumn"/>, the operator lists per column kind, the add/remove row actions, the editor
/// <see cref="valueChange"/> cell-value tracking, the focus handling and the <see cref="onEvent"/> dispatch for the
/// simple and advanced toolbar/confirm buttons and the query-name combo.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / port notes:</b></para>
/// <list type="bullet">
/// <item>The ZK widget stand-ins (<see cref="Window"/>, <see cref="Listbox"/>, <see cref="ListItem"/>,
/// <see cref="ListCell"/>, <see cref="Grid"/>, <see cref="Row"/>, <see cref="Rows"/>, <see cref="MultiTabPart"/>,
/// <see cref="Combobox"/>, <see cref="Borderlayout"/>, ...) keep the state, not the browser DOM. Listener registration
/// only records the listener on the stand-in (the ZK event dispatch is not ported); the dialog logic is entered through
/// <see cref="onEvent"/>, which accepts a ported ZK <see cref="Event"/>, an ADempiere <see cref="ZkEvent"/>, or the raw
/// target component. For a raw target the event name is inferred (Listbox/Combobox -> onSelect, Button/ToolBarButton ->
/// onClick, anything else -> onOK), so focus/blur handling needs an explicit event.</item>
/// <item>ZK auto-generates the component ids the Java code composes with <c>row.getId()</c> and reads back with
/// <c>row.getFellow("listColumn"+row.getId())</c>. The port gives every advanced row an instance-unique id
/// (<c>z_1</c>, <c>z_2</c>, ...) and implements the same lookups in the private <see cref="getFellow"/> helper (cell and
/// list-box ids are assigned exactly as Java names them: <c>listColumn{rowId}</c>, <c>cellQueryFrom{rowId}</c>, ...).</item>
/// <item><c>advancedPanel.getChildren()</c> (ListHead plus the rows) is mapped to <c>advancedPanel.getItems()</c>; the
/// row indexes are shifted by the head row accordingly (<c>rowList.size()-1</c> becomes the row count,
/// <c>rowIndex &gt; 1</c> becomes <c>i &gt; 0</c>). <c>advancedPanel.invalidate()</c> and <c>invoice</c> have no ported
/// Listbox counterpart and are omitted. <c>advancedPanel.getSelectedItem().detach()</c> removes the row from
/// <c>advancedPanel.getItems()</c>.</item>
/// <item><c>Env.WINDOW_FIND</c> is not declared by the ported <see cref="Env"/>; the local constant
/// <see cref="WINDOW_FIND"/> carries the Java value 1110 (the same value as the ported <c>Info.WINDOW_FIND</c>).</item>
/// <item><c>MColumn.isSuggestSelectionColumn(String, boolean)</c> is not declared by the ported <see cref="MColumn"/>;
/// <see cref="isSuggestSelectionColumn"/> is a local copy of the Java logic (the same approach as the ported Swing
/// Find). <c>MProduct.COLUMNNAME_M_Product_Category_ID</c> is the local constant
/// <see cref="COLUMNNAME_M_Product_Category_ID"/>.</item>
/// <item><c>DisplayType.getNumberFormat(dt).parse(text)</c> / <c>getDateFormat*().parse(text)</c>: the ported
/// <see cref="DecimalFormat"/> only formats, so <see cref="parseNumber"/> parses with the format's culture and a
/// fallback that strips the grouping separator; dates are parsed with <see cref="SimpleDateFormat.Parse"/> and Java's
/// <c>Timestamp</c> becomes <see cref="DateTime"/>.</item>
/// <item><c>field.addPropertyChangeListener(editor)</c> becomes a lambda forwarding to
/// <see cref="WEditor.propertyChange"/>; <c>evt.getSource() instanceof WEditor</c> is a C# pattern match. The list cell
/// of an editor component is its <c>Parent</c> (read reflectively, since the widget stand-ins have no common base for
/// <c>getParent()</c>). Editor components added to a cell/box get their parent recorded through
/// <see cref="setComponentParent"/> and their listeners through <see cref="addComponentEventListener"/>.</item>
/// <item><c>Clients.response(new AuFocus(...))</c> records the request on the ported <see cref="Clients"/>;
/// <c>Events.echoEvent("OnPostVisible", ...)</c> records the echo request. The Java override <c>setVisible</c> returns
/// the result of <c>super.setVisible</c>, which is <c>void</c> in the ported <see cref="Window"/>; the port's
/// <c>new bool setVisible</c> updates the base state, records the echo and returns the visible flag.</item>
/// <item><c>FDialog.info/warn/error</c> use the ported <see cref="FDialog"/> (which records the message-box request in
/// <see cref="Messagebox"/>). <c>onClose</c> sets the cancel flag and disposes the window (the ported
/// <see cref="Window"/> has no <c>onClose</c>).</item>
/// <item>The Java private <see cref="parseValue"/> and <see cref="getNoOfRecords"/> are public in the port (existing
/// callers <c>ADWindowPanel</c> use them); <see cref="isCancel"/> and <c>m_createNew</c> are properties for the same
/// reason. The 2-argument constructor and the <see cref="setTableName"/>/<see cref="setWhereExtended"/>/
/// <see cref="setQuery"/> setters are port-only compatibility used by <c>ADWindowPanel</c> and <c>ZkReportViewer</c>;
/// that constructor only records the window number and title (no dialog/widgets are built).</item>
/// <item><b>Upstream quirks kept:</b> (1) the Java field-detection block that would set <c>hasValue</c>/<c>hasDocNo</c>/
/// <c>hasName</c>/<c>hasDescription</c> is commented out in Java, so those flags stay false and the simple Value/Name/
/// DocumentNo/Description rows are hidden and the query is built from the selection-column editors only; (2) in
/// <see cref="codeUserQuery"/> Java compares <c>MQuery.OPERATORS[...]</c> (a ValueNamePair) with the operator
/// <see cref="Listbox"/> itself in the "no value" and "product category" checks, which is always false - kept
/// verbatim with comments; (3) the QueryTo cell stores the QueryFrom value in its "value" attribute
/// (<c>cellQueryTo.setAttribute("value", value)</c>) - kept; (4) <c>cmd_delete</c> indexes <c>userQueries</c> with the
/// combo index when no row is selected - kept, with bounds guards instead of a Java
/// NullPointerException/ArrayIndexOutOfBoundsException; (5) parse errors that Java would turn into a null component
/// appended to a cell are skipped (<c>if (component != null)</c>) rather than throwing.</item>
/// </list>
/// </remarks>
public class FindWindow : Window, ValueChangeListener
{
    /// <summary>Logger (Java <c>private static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(FindWindow));

    /// <summary>The Java <c>Env.WINDOW_FIND</c> context window number (1110); the ported <see cref="Env"/> does not
    /// declare it.</summary>
    private const int WINDOW_FIND = 1110;

    /// <summary>The Java <c>MProduct.COLUMNNAME_M_Product_Category_ID</c> name (not on the ported <c>MProduct</c>).
    /// </summary>
    private const string COLUMNNAME_M_Product_Category_ID = "M_Product_Category_ID";

    /// <summary>Field separator of the coded user query (Java <c>FIELD_SEPARATOR</c>).</summary>
    private const string FIELD_SEPARATOR = "<^>";

    /// <summary>Segment separator of the coded user query (Java <c>SEGMENT_SEPARATOR</c>).</summary>
    private const string SEGMENT_SEPARATOR = "<~>";

    /// <summary>TABNO (Java <c>TABNO</c>): the find tab number used in the context.</summary>
    public const int TABNO = 99;

    /// <summary>FIELDLENGTH (Java <c>FIELDLENGTH</c>): the maximum display length of the simple-tab fields.</summary>
    public const int FIELDLENGTH = 20;

    /// <summary>AD_REFERENCE_ID_YESNO (Java <c>AD_REFERENCE_ID_YESNO</c>): the Yes/No list reference.</summary>
    public const int AD_REFERENCE_ID_YESNO = 319;

    /// <summary>INDEX_COLUMNNAME (Java <c>INDEX_COLUMNNAME</c>): column-name index of the user-query fields.</summary>
    public const int INDEX_COLUMNNAME = 0;

    /// <summary>INDEX_OPERATOR (Java <c>INDEX_OPERATOR</c>): operator index of the user-query fields.</summary>
    public const int INDEX_OPERATOR = 1;

    /// <summary>INDEX_VALUE (Java <c>INDEX_VALUE</c>): value index of the user-query fields.</summary>
    public const int INDEX_VALUE = 2;

    /// <summary>INDEX_VALUE2 (Java <c>INDEX_VALUE2</c>): value-to index of the user-query fields.</summary>
    public const int INDEX_VALUE2 = 3;

    /// <summary>INDEX_ANDOR (Java <c>INDEX_ANDOR</c>): and/or index of the user-query fields.</summary>
    public const int INDEX_ANDOR = 4;

    /// <summary>INDEX_LEFTBRACKET (Java <c>INDEX_LEFTBRACKET</c>): left-bracket index of the user-query fields.</summary>
    public const int INDEX_LEFTBRACKET = 5;

    /// <summary>INDEX_RIGHTBRACKET (Java <c>INDEX_RIGHTBRACKET</c>): right-bracket index of the user-query fields.</summary>
    public const int INDEX_RIGHTBRACKET = 6;

    /// <summary>Main window for the lookup panel (Java <c>winMain</c>, a MultiTabPart).</summary>
    private MultiTabPart? winMain;

    /// <summary>The simple lookup-record tab (Java <c>winLookupRecord</c>).</summary>
    private Window winLookupRecord = null!;

    /// <summary>The advanced tab (Java <c>winAdvanced</c>).</summary>
    private Window winAdvanced = null!;

    private Label lblDocumentNo = null!;
    private Label lblDescription = null!;
    private Label lblName = null!;
    private Label lblValue = null!;

    private Textbox fieldDocumentNo = null!;
    private Textbox fieldDescription = null!;
    private Textbox fieldName = null!;
    private Textbox fieldValue = null!;

    /// <summary>The user-query name combo (Java <c>fQueryName</c>).</summary>
    private Combobox fQueryName = null!;

    /// <summary>The advanced-query list (Java <c>advancedPanel</c>).</summary>
    private Listbox advancedPanel = null!;

    /// <summary>Container of the simple-window contents (Java <c>contentSimple</c>).</summary>
    private Grid contentSimple = null!;

    /// <summary>Target window number (Java <c>targetWindowNo</c>).</summary>
    public int targetWindowNo { get; }

    /// <summary>Table ID (Java <c>m_AD_Table_ID</c>).</summary>
    private int m_AD_Table_ID;

    /// <summary>Table name (Java <c>m_tableName</c>).</summary>
    private string? m_tableName;

    /// <summary>Extended where clause (Java <c>m_whereExtended</c>).</summary>
    private string? m_whereExtended;

    /// <summary>Search fields (Java <c>m_findFields</c>).</summary>
    private GridField[] m_findFields = [];

    /// <summary>The resulting query (Java <c>m_query</c>).</summary>
    private MQuery? m_query;

    /// <summary>Cancel flag backing <see cref="isCancel"/> (Java <c>m_isCancel</c>).</summary>
    private bool m_isCancel;

    /// <summary>Number of records (Java <c>m_total</c>).</summary>
    private int m_total;

    /// <summary>Prepared statement handle (Java <c>m_pstmt</c>; the port never assigns one, dispose closes it if set).
    /// </summary>
    private SqlStatement? m_pstmt;

    private bool hasValue = false;
    private bool hasDocNo = false;
    private bool hasName = false;
    private bool hasDescription = false;

    /// <summary>Simple-tab editors (Java <c>m_sEditors</c>).</summary>
    private readonly List<WEditor> m_sEditors = [];

    /// <summary>Simple-tab "to" range editors, null for non-range fields (Java <c>m_sEditors2</c>).</summary>
    private readonly List<WEditor?> m_sEditors2 = [];

    /// <summary>Target fields keyed by AD_Column_ID (Java <c>m_targetFields</c>; null after <see cref="dispose"/>).
    /// </summary>
    private Dictionary<int, GridField>? m_targetFields = [];

    /// <summary>Column names of the range-lookup first editors (Java <c>rangeFirstEditor</c>; written only, as in Java).
    /// </summary>
    private readonly List<string> rangeFirstEditor = [];

    /// <summary>The AD_Tab_ID of the user queries (Java <c>m_AD_Tab_ID</c>).</summary>
    private int m_AD_Tab_ID;

    /// <summary>The tab's user queries (Java <c>userQueries</c>).</summary>
    private MUserQuery[] userQueries = [];

    /// <summary>The simple-tab rows container (Java <c>contentSimpleRows</c>).</summary>
    private Rows contentSimpleRows = null!;

    private Row pnlDocument = null!;
    private Row pnlDescription = null!;
    private Row pnlValue = null!;
    private Row pnlName = null!;

    /// <summary>"Last/New Query" label prefix values (Java <c>m_sLast</c> / <c>m_sNew</c>).</summary>
    private string? m_sLast;
    private string? m_sNew;

    /// <summary>The combo tip text and its tooltip (Java <c>m_sTipText</c> / <c>m_sToolTipText</c>).</summary>
    private string? m_sTipText;
    private string? m_sToolTipText;

    /// <summary>Simple-tab pair state (Java package-private <c>isPair</c> / <c>isTwoColumns</c> / <c>panel</c>).</summary>
    private bool isPair;
    private bool isTwoColumns;
    private Row panel = null!;

    /// <summary>Instance counter used for the port-generated row ids (Java relies on ZK auto ids).</summary>
    private int m_rowSequence;

    /// <summary>Java <c>m_createNew</c>: whether the user pressed the New button.</summary>
    public bool m_createNew { get; set; }

    /// <summary>Java <c>m_isCancel</c>/<c>isCancel()</c>: kept as a property for the existing callers
    /// (<c>ZkReportViewer</c> reads <c>find.isCancel</c>).</summary>
    public bool isCancel
    {
        get => m_isCancel;
        set => m_isCancel = value;
    }

    /// <summary>The last <see cref="parseValue"/> validation error (port-only recorder; the Java
    /// <c>FDialog.error(0, this, "ValidationError", ...)</c> is also raised).</summary>
    public string? validationError { get; private set; }

    /// <summary>
    /// Java constructor <c>FindWindow(int targetWindowNo, String title, int AD_Table_ID, String tableName,
    /// String whereExtended, GridField[] findFields, int minRecords, int adTabId)</c>: stores the target information,
    /// builds the context entries and the panel/find/user-query state, counts the records, aborts when the count is
    /// below <paramref name="minRecords"/>, otherwise configures and shows the modal window.
    /// </summary>
    /// <param name="targetWindowNo">the target window number.</param>
    /// <param name="title">the target tab title appended to the dialog title.</param>
    /// <param name="AD_Table_ID">the target table id.</param>
    /// <param name="tableName">the target table name.</param>
    /// <param name="whereExtended">the extended where clause of the target tab.</param>
    /// <param name="findFields">the target tab's grid fields.</param>
    /// <param name="minRecords">the minimum record count needed to show the dialog.</param>
    /// <param name="adTabId">the target tab id (for the user queries).</param>
    public FindWindow(int targetWindowNo, string? title,
        int AD_Table_ID, string? tableName, string? whereExtended,
        GridField[] findFields, int minRecords, int adTabId)
    {
        this.targetWindowNo = targetWindowNo;
        m_AD_Table_ID = AD_Table_ID;
        m_tableName = tableName;
        m_whereExtended = whereExtended;
        m_findFields = findFields ?? [];
        m_sLast = "** " + Msg.GetMsg(Env.GetCtx(), "Last Query") + " **";
        m_sNew = "** " + Msg.GetMsg(Env.GetCtx(), "New Query") + " **";
        m_AD_Tab_ID = adTabId;
        //
        m_query = new MQuery(m_tableName);
        m_query.AddRestriction(m_whereExtended);
        //  Required for Column Validation
        Env.SetContext(Env.GetCtx(), targetWindowNo, "Find_Table_ID", m_AD_Table_ID);
        //  Context for Advanced Search Grid is WINDOW_FIND
        Env.SetContext(Env.GetCtx(), WINDOW_FIND, "Find_Table_ID", m_AD_Table_ID);
        //
        initPanel();
        initFind();
        initFindAdvanced();

        if (m_total < minRecords)
        {
            dispose();
            return;
        }

        setBorder("normal");
        setWidth("750px");
        setHeight("350px");
        setTitle(Msg.GetMsg(Env.GetCtx(), "Find").Replace("&", "") + ": " + title);
        setAttribute(Window.MODE_KEY, Window.MODE_MODAL);
        setClosable(true);
        setSizable(true);
        setMaximizable(true);

        setVisible(true);
        AEnv.showWindow(this);
    }

    /// <summary>
    /// Port-only compatibility constructor used by <c>ADWindowPanel</c> and <c>ZkReportViewer</c>: records the window
    /// number and title without building the dialog. The table/where values can be supplied through
    /// <see cref="setTableName"/>/<see cref="setWhereExtended"/>; <see cref="getNoOfRecords"/> and
    /// <see cref="parseValue"/> work on this instance.
    /// </summary>
    /// <param name="targetWindowNo">the target window number.</param>
    /// <param name="title">the dialog title.</param>
    public FindWindow(int targetWindowNo, string? title)
    {
        this.targetWindowNo = targetWindowNo;
        Title = title;
    }

    /// <summary>Java <c>setTableName</c> helper of the compatibility path (table name of the target tab).</summary>
    public void setTableName(string? tableName) => m_tableName = tableName;

    /// <summary>Java <c>m_whereExtended</c> setter of the compatibility path.</summary>
    public void setWhereExtended(string? whereExtended) => m_whereExtended = whereExtended;

    /// <summary>Java <c>m_query</c> setter of the compatibility path.</summary>
    public void setQuery(MQuery? query) => m_query = query;

    /// <summary>Java <c>initPanel()</c>: builds the MultiTabPart with the simple tab (lookup record) and the advanced
    /// tab, sets the combo tip texts and runs <see cref="initSimple"/> / <see cref="initAdvanced"/>.</summary>
    private void initPanel()
    {
        winMain = new MultiTabPart();
        winMain.createPart(this);
        (winMain.getComponent() as MultiTabPart)?.setStyle("height: 100%; width: 100%; position: relative;");
        winAdvanced = new Window();
        winLookupRecord = new Window();
        var tabPanel = new Tabpanel();
        tabPanel.setStyle("height: 100%; width: 100%");
        tabPanel.appendChild(winLookupRecord);
        winMain.addTab(tabPanel, Msg.GetMsg(Env.GetCtx(), "Find").Replace("&", ""), false, true);
        tabPanel = new Tabpanel();
        tabPanel.setStyle("height: 100%; width: 100%");
        tabPanel.appendChild(winAdvanced);
        winMain.addTab(tabPanel, Msg.GetMsg(Env.GetCtx(), "Advanced").Replace("&", ""), false, false);
        m_sTipText = "<" + Msg.GetMsg(Env.GetCtx(), "SelectOrEnterQueryName") + ">";
        m_sToolTipText = Msg.GetMsg(Env.GetCtx(), "SelectOrEnterQueryNameToolTip");

        try
        {
            initSimple();
            initAdvanced();
        }
        catch (Exception e)
        {
            log.Warning("Init failed " + e.Message);
        }
    }

    /// <summary>Java <c>initSimple()</c>: builds the simple lookup-record tab (the DocumentNo/Description/Name/Value
    /// labels and text boxes, the New/OK/Cancel buttons, the grid of selection-column editors and the border layout).
    /// </summary>
    private void initSimple()
    {
        lblDocumentNo = new Label();
        lblDocumentNo.setValue(Msg.Translate(Env.GetCtx(), "DocumentNo").Replace("&", ""));

        lblDescription = new Label();
        lblDescription.setValue(Msg.Translate(Env.GetCtx(), "Description").Replace("&", ""));

        lblName = new Label();
        lblName.setValue(Msg.Translate(Env.GetCtx(), "Name").Replace("&", ""));

        lblValue = new Label();
        lblValue.setValue(Msg.Translate(Env.GetCtx(), "Value").Replace("&", ""));

        fieldDocumentNo = new Textbox();
        fieldDocumentNo.setId("fieldDocumentNo");
        fieldDocumentNo.setMaxlength(40);

        fieldDescription = new Textbox();
        fieldDescription.setId("fieldDescription");
        fieldDescription.setMaxlength(40);

        fieldName = new Textbox();
        fieldName.setMaxlength(40);

        fieldValue = new Textbox();
        fieldValue.setMaxlength(40);

        //  Get button from Action
        var action = new WAppsAction(ConfirmPanel.A_NEW, null, ConfirmPanel.A_NEW);
        Button btnNew = action.getButton()!;
        btnNew.setName("btnNew");
        btnNew.addEventListener(Events.ON_CLICK, this);

        //  Get button from Action
        action = new WAppsAction(ConfirmPanel.A_OK, null, ConfirmPanel.A_OK);
        Button btnOk = action.getButton()!;
        btnOk.setName("btnOkSimple");
        btnOk.addEventListener(Events.ON_CLICK, this);

        //  Get from action
        action = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL);
        Button btnCancel = action.getButton()!;
        btnCancel.setName("btnCancel");
        btnCancel.addEventListener(Events.ON_CLICK, this);

        var pnlButtonRight = new Panel();
        //  Change to Standard button order
        pnlButtonRight.appendChild(btnCancel);
        pnlButtonRight.appendChild(btnOk);
        pnlButtonRight.setAlign("right");
        pnlButtonRight.setWidth("100%");

        var pnlButtonLeft = new Panel();
        pnlButtonLeft.appendChild(btnNew);

        var hboxButton = new Hbox();
        hboxButton.appendChild(pnlButtonLeft);
        hboxButton.appendChild(pnlButtonRight);
        hboxButton.setWidth("100%");

        pnlDocument = new Row();
        pnlDocument.setId("pnlDocument");
        pnlDocument.appendChild(LayoutUtils.makeRightAlign(lblDocumentNo));
        pnlDocument.appendChild(fieldDocumentNo);

        pnlDescription = new Row();
        pnlDescription.appendChild(LayoutUtils.makeRightAlign(lblDescription));
        pnlDescription.appendChild(fieldDescription);

        pnlValue = new Row();
        pnlValue.appendChild(LayoutUtils.makeRightAlign(lblValue));
        pnlValue.appendChild(fieldValue);

        pnlName = new Row();
        pnlName.appendChild(LayoutUtils.makeRightAlign(lblName));
        pnlName.appendChild(fieldName);

        contentSimple = new Grid();
        contentSimple.setId("contentSimple");
        contentSimple.setWidth("100%");
        contentSimple.makeNoStrip();

        contentSimpleRows = new Rows();
        contentSimple.appendChild(contentSimpleRows);

        contentSimpleRows.appendChild(pnlValue);
        contentSimpleRows.appendChild(pnlName);
        contentSimpleRows.appendChild(pnlDocument);
        contentSimpleRows.appendChild(pnlDescription);
        contentSimple.setVflex(true);

        var layout = new Borderlayout();
        layout.setStyle("height: 100%; width: 99%; position: relative");
        winLookupRecord.appendChild(layout);

        var center = new Center();
        layout.appendChild(center);
        center.appendChild(contentSimple);
        center.setFlex(true);

        var south = new South();
        layout.appendChild(south);
        south.appendChild(hboxButton);

        winLookupRecord.setWidth("100%");
        winLookupRecord.setHeight("100%");
        winLookupRecord.addEventListener(Events.ON_OK, this);
    }

    /// <summary>Java <c>onClose()</c>: marks the dialog as cancelled and closes it.</summary>
    public void onClose()
    {
        m_isCancel = true;
        dispose();
    }

    /// <summary>Java <c>initAdvanced()</c>: builds the advanced tab (the New/Delete/Save toolbar buttons, the
    /// query-name combo, the seven-column query list with its headers, the OK/Cancel buttons and the border layout).
    /// </summary>
    private void initAdvanced()
    {
        var btnNew = new ToolBarButton();
        btnNew.setImage("/images/dark/New24.png");
        btnNew.setAttribute("name", "btnNewAdv");
        btnNew.addEventListener(Events.ON_CLICK, this);

        var btnDelete = new ToolBarButton();
        btnDelete.setAttribute("name", "btnDeleteAdv");
        btnDelete.setImage("/images/dark/Delete24.png");
        btnDelete.addEventListener(Events.ON_CLICK, this);

        var btnSave = new ToolBarButton();
        btnSave.setAttribute("name", "btnSaveAdv");
        btnSave.setImage("/images/dark/Save24.png");
        btnSave.addEventListener(Events.ON_CLICK, this);

        fQueryName = new Combobox();
        fQueryName.setTooltiptext(m_sToolTipText);
        fQueryName.setReadonly(false);
        fQueryName.addEventListener(Events.ON_FOCUS, this);
        fQueryName.addEventListener(Events.ON_BLUR, this);
        fQueryName.addEventListener(Events.ON_SELECT, this);

        //  Get from Action
        var action = new WAppsAction(ConfirmPanel.A_OK, null, ConfirmPanel.A_OK);
        Button btnOk = action.getButton()!;
        btnOk.setName("btnOkAdv");
        btnOk.addEventListener(Events.ON_CLICK, this);

        //
        action = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL);
        Button btnCancel = action.getButton()!;
        btnCancel.setName("btnCancel");
        btnCancel.addEventListener(Events.ON_CLICK, this);

        var pnlButtonRight = new Panel();
        //  Change to Standard button order
        pnlButtonRight.appendChild(btnCancel);
        pnlButtonRight.appendChild(btnOk);
        pnlButtonRight.setAlign("right");

        var toolBar = new ToolBar();
        toolBar.appendChild(btnNew);
        toolBar.appendChild(btnDelete);
        toolBar.appendChild(fQueryName);
        toolBar.appendChild(btnSave);
        toolBar.setWidth("100%");
        fQueryName.setStyle("margin-left: 3px; margin-right: 3px; position: relative; top: 5px;");

        btnSave.setDisabled(m_AD_Tab_ID <= 0);

        var confirmPanel = new Hbox();
        confirmPanel.appendChild(pnlButtonRight);
        confirmPanel.setWidth("100%");

        advancedPanel = new Listbox();
        var listhead = new ListHead();
        listhead.setSizable(true);

        var lstHAndOr = new ListHeader();
        lstHAndOr.setLabel(Msg.GetMsg(Env.GetCtx(), "And/Or"));
        lstHAndOr.setWidth("40px");

        var lstHLeftBracket = new ListHeader();
        lstHLeftBracket.setLabel("(");
        lstHLeftBracket.setWidth("20px");

        var lstHColumn = new ListHeader();
        lstHColumn.setLabel(Msg.Translate(Env.GetCtx(), "AD_Column_ID"));
        lstHColumn.setWidth("100px");

        var lstHOperator = new ListHeader();
        lstHOperator.setLabel(Msg.GetMsg(Env.GetCtx(), "Operator"));

        var lstHQueryValue = new ListHeader();
        lstHQueryValue.setLabel(Msg.GetMsg(Env.GetCtx(), "QueryValue"));
        lstHQueryValue.setWidth("170px");

        var lstHQueryTo = new ListHeader();
        lstHQueryTo.setLabel(Msg.GetMsg(Env.GetCtx(), "QueryValue2"));
        lstHQueryTo.setWidth("170px");

        var lstHRightBracket = new ListHeader();
        lstHRightBracket.setLabel(")");
        lstHRightBracket.setWidth("20px");

        listhead.appendChild(lstHAndOr);
        listhead.appendChild(lstHLeftBracket);
        listhead.appendChild(lstHColumn);
        listhead.appendChild(lstHOperator);
        listhead.appendChild(lstHQueryValue);
        listhead.appendChild(lstHQueryTo);
        listhead.appendChild(lstHRightBracket);
        advancedPanel.appendChild(listhead);
        advancedPanel.setVflex(true);

        var layout = new Borderlayout();
        layout.setStyle("height: 100%; width: 99%; position: relative;");
        winAdvanced.appendChild(layout);

        var north = new North();
        layout.appendChild(north);
        north.appendChild(toolBar);

        var center = new Center();
        layout.appendChild(center);
        center.appendChild(advancedPanel);
        center.setFlex(true);

        var south = new South();
        layout.appendChild(south);
        south.appendChild(confirmPanel);

        winAdvanced.setHeight("100%");
        winAdvanced.setWidth("100%");
        winAdvanced.addEventListener(Events.ON_OK, this);
    }

    /// <summary>Java <c>initFind()</c>: replaces the Yes/No and (with a reference value) Button find fields by List
    /// lookups, adds the selection columns to the simple tab, records the target fields by column id and counts the
    /// records.</summary>
    private void initFind()
    {
        log.Config("");

        //  Get Info from target Tab
        int parameterNo = 0;
        for (int i = 0; i < m_findFields.Length; i++)
        {
            GridField mField = m_findFields[i];
            if (mField.IsSelectionColumn())
            {
                parameterNo++;
            }
        }

        if (parameterNo >= 7)
        {
            isTwoColumns = true;
        }

        for (int i = 0; i < m_findFields.Length; i++)
        {
            GridField mField = m_findFields[i];
            //  Make Yes-No searchable as list
            if (mField.GetVO().displayType == DisplayType.YesNo)
            {
                GridFieldVO vo = mField.GetVO();
                GridFieldVO ynvo = vo.Clone(vo.ctx, vo.WindowNo, vo.TabNo, vo.AD_Window_ID, vo.AD_Tab_ID, vo.tabReadOnly);
                ynvo.IsDisplayed = true;
                ynvo.displayType = DisplayType.List;
                ynvo.AD_Reference_Value_ID = AD_REFERENCE_ID_YESNO;

                ynvo.lookupInfo = MLookupFactory.GetLookupInfo(ynvo.ctx, ynvo.WindowNo, ynvo.AD_Column_ID, ynvo.displayType,
                    Env.GetLanguage(ynvo.ctx), ynvo.ColumnName, ynvo.AD_Reference_Value_ID,
                    ynvo.IsParent, ynvo.ValidationCode);
                if (ynvo.lookupInfo != null)
                {
                    ynvo.lookupInfo.InfoFactoryClass = ynvo.InfoFactoryClass;
                }

                var ynfield = new GridField(ynvo);

                //  replace the original field by the YN List field
                m_findFields[i] = ynfield;
                mField = ynfield;
            }

            //  Make Buttons searchable
            if (mField.GetVO().displayType == DisplayType.Button)
            {
                GridFieldVO vo = mField.GetVO();
                if (vo.AD_Reference_Value_ID > 0)
                {
                    GridFieldVO postedvo = vo.Clone(vo.ctx, vo.WindowNo, vo.TabNo, vo.AD_Window_ID, vo.AD_Tab_ID, vo.tabReadOnly);
                    postedvo.IsDisplayed = true;
                    postedvo.displayType = DisplayType.List;

                    postedvo.lookupInfo = MLookupFactory.GetLookupInfo(postedvo.ctx, postedvo.WindowNo, postedvo.AD_Column_ID, postedvo.displayType,
                        Env.GetLanguage(postedvo.ctx), postedvo.ColumnName, postedvo.AD_Reference_Value_ID,
                        postedvo.IsParent, postedvo.ValidationCode);
                    if (postedvo.lookupInfo != null)
                    {
                        postedvo.lookupInfo.InfoFactoryClass = postedvo.InfoFactoryClass;
                    }

                    var postedfield = new GridField(postedvo);

                    //  replace the original field by the Posted List field
                    m_findFields[i] = postedfield;
                    mField = postedfield;
                }
            }

            //  Java keeps the "metas: teo_sarca: Specify exactly which are the search fields" block commented out,
            //  so hasValue/hasDocNo/hasName/hasDescription stay false and only selection columns are added here.
            if (mField.IsSelectionColumn())
            {
                addSelectionColumn(mField);
                isPair = !isPair;
            }

            //  TargetFields
            m_targetFields![mField.GetAD_Column_ID()] = mField;
        }

        //  Disable simple query fields
        pnlValue.setVisible(hasValue);
        if (hasValue)
        {
            fieldValue.addEventListener(Events.ON_CHANGE, this);
        }

        pnlDocument.setVisible(hasDocNo);
        if (hasDocNo)
        {
            fieldDocumentNo.addEventListener(Events.ON_CHANGE, this);
        }

        pnlName.setVisible(hasName);
        if (hasName)
        {
            fieldName.addEventListener(Events.ON_CHANGE, this);
        }

        pnlDescription.setVisible(hasDescription);
        if (hasDescription)
        {
            fieldDescription.addEventListener(Events.ON_CHANGE, this);
        }

        m_total = getNoOfRecords(null, false);
    }

    /// <summary>Java <c>initFindAdvanced()</c>: loads the user queries into the combo and the advanced rows.</summary>
    private void initFindAdvanced()
    {
        log.Config("");
        //  user query
        refreshUserQueries();   //  Initializes and sets fQueryName
    }

    /// <summary>Java <c>createFields()</c>: adds an empty advanced-query row (the row number is the current row count,
    /// as Java uses children.size()-1 with the list head at index 0).</summary>
    private void createFields()
    {
        int row = advancedPanel.getItems().Count;
        createFields(null, row);
    }

    /// <summary>
    /// Java <c>createFields(String[] fields, int row)</c>: builds one advanced-query row (the five single-select
    /// list boxes for column/operator/and-or/left bracket/right bracket, the two value cells and their list cells),
    /// fills the lists, restores the row from <paramref name="fields"/> when given (selecting the column/operator and
    /// parsing the value/value-to through <see cref="parseString"/>), appends it to the list and selects it.
    /// </summary>
    /// <param name="fields">the seven user-query fields, or null for an empty row.</param>
    /// <param name="row">the zero-based row index (0 hides the and/or list, as in Java).</param>
    private void createFields(string[]? fields, int row)
    {
        var listItem = new ListItem();
        listItem.setWidth("100%");
        listItem.setId(nextRowId());
        string rowId = listItem.getId()!;

        var listColumn = new Listbox();
        listColumn.setId("listColumn" + rowId);
        listColumn.setName("listColumn");
        listColumn.setMold("select");
        listColumn.setRows(0);
        listColumn.addEventListener(Events.ON_SELECT, this);

        var listOperator = new Listbox();
        listOperator.setId("listOperator" + rowId);
        listOperator.setName("listOperator");
        listOperator.setMold("select");
        listOperator.setRows(0);
        listOperator.addEventListener(Events.ON_SELECT, this);

        var listAndOr = new Listbox();
        listAndOr.setId("listAndOr" + rowId);
        listAndOr.setName("listAndOr");
        listAndOr.setMold("select");
        listAndOr.setRows(0);
        listAndOr.addEventListener(Events.ON_SELECT, this);

        var listLeftBracket = new Listbox();
        listLeftBracket.setId("listLeftBracket" + rowId);
        listLeftBracket.setName("listLeftBracket");
        listLeftBracket.setMold("select");
        listLeftBracket.setRows(0);
        listLeftBracket.addEventListener(Events.ON_SELECT, this);

        var listRightBracket = new Listbox();
        listRightBracket.setId("listRightBracket" + rowId);
        listRightBracket.setName("listRightBracket");
        listRightBracket.setMold("select");
        listRightBracket.setRows(0);
        listRightBracket.addEventListener(Events.ON_SELECT, this);

        setValues(listColumn, listOperator, fields);

        //  And Or
        ValueNamePair[] andOr =
        [
            new("", ""),
            new("AND", Msg.GetMsg(Env.GetCtx(), "AND")),
            new("OR", Msg.GetMsg(Env.GetCtx(), "OR")),
        ];

        foreach (var item in andOr)
        {
            listAndOr.appendItem(item.Name, item.Value);
        }

        if (row <= 0)
        {
            //  don't show item on the first row
            listAndOr.setSelectedIndex(0);
            listAndOr.setVisible(false);
        }
        else
        {
            listAndOr.setSelectedIndex(1);  //  And - default
            listAndOr.setVisible(true);
        }

        //  Left Bracket
        ValueNamePair[] leftBracket =
        [
            new("", ""),
            new("(", "("),
            new("((", "(("),
            new("(((", "((("),
        ];

        foreach (var item in leftBracket)
        {
            listLeftBracket.appendItem(item.Name, item.Value);
        }

        listLeftBracket.setSelectedIndex(0);

        //  Right Bracket
        ValueNamePair[] rightBracket =
        [
            new("", ""),
            new(")", ")"),
            new("))", "))"),
            new(")))", ")))"),
        ];

        foreach (var item in rightBracket)
        {
            listRightBracket.appendItem(item.Name, item.Value);
        }

        listRightBracket.setSelectedIndex(0);

        var cellColumn = new ListCell();
        cellColumn.appendChild(listColumn);
        listColumn.setParent(cellColumn);
        cellColumn.setId("cellColumn" + rowId);

        var cellOperator = new ListCell();
        cellOperator.appendChild(listOperator);
        listOperator.setParent(cellOperator);
        cellOperator.setId("cellOperator" + rowId);

        var cellQueryFrom = new ListCell();
        cellQueryFrom.setId("cellQueryFrom" + rowId);

        var cellQueryTo = new ListCell();
        cellQueryTo.setId("cellQueryTo" + rowId);

        var cellAndOr = new ListCell();
        cellAndOr.appendChild(listAndOr);
        listAndOr.setParent(cellAndOr);
        cellAndOr.setId("cellAndOr" + rowId);

        var cellLeftBracket = new ListCell();
        cellLeftBracket.appendChild(listLeftBracket);
        listLeftBracket.setParent(cellLeftBracket);
        cellLeftBracket.setId("cellLeftBracket" + rowId);

        var cellRightBracket = new ListCell();
        cellRightBracket.appendChild(listRightBracket);
        listRightBracket.setParent(cellRightBracket);
        cellRightBracket.setId("cellRightBracket" + rowId);

        listItem.appendChild(cellAndOr);
        listItem.appendChild(cellLeftBracket);
        listItem.appendChild(cellColumn);
        listItem.appendChild(cellOperator);
        listItem.appendChild(cellQueryFrom);
        listItem.appendChild(cellQueryTo);
        listItem.appendChild(cellRightBracket);
        cellAndOr.setParent(listItem);
        cellLeftBracket.setParent(listItem);
        cellColumn.setParent(listItem);
        cellOperator.setParent(listItem);
        cellQueryFrom.setParent(listItem);
        cellQueryTo.setParent(listItem);
        cellRightBracket.setParent(listItem);

        openRow(listItem);
        advancedPanel.setSelectedItem(listItem);

        if (fields != null)
        {
            //  QueryFrom
            string? columnName = listColumn.getSelectedItem()?.getValue()?.ToString();
            if (string.IsNullOrEmpty(columnName))
            {
                return;
            }

            string value = fields.Length > INDEX_VALUE ? fields[INDEX_VALUE] : "";
            if (value.Length > 0)
            {
                cellQueryFrom.setAttribute("value", value); //  Elaine 2009/03/16 - set attribute value
                object? component = parseString(getTargetMField(columnName), value, listItem, false);
                if (component != null)
                {
                    cellQueryFrom.appendChild(component);
                    setComponentParent(component, cellQueryFrom);
                }
            }

            //  QueryTo
            string value2 = fields.Length > INDEX_VALUE2 ? fields[INDEX_VALUE2] : "";
            if (value2.Length > 0)
            {
                //  Java sets the QueryFrom value here (not value2); kept verbatim.
                cellQueryTo.setAttribute("value", value);
                object? component = parseString(getTargetMField(columnName), value2, listItem, true);
                if (component != null)
                {
                    cellQueryTo.appendChild(component);
                    setComponentParent(component, cellQueryTo);
                }
            }

            //  AndOr
            string sandOr = fields.Length > INDEX_ANDOR ? fields[INDEX_ANDOR] : "";
            if (sandOr.Length > 0)
            {
                for (int i = 0; i < listAndOr.getItems().Count; i++)
                {
                    if (string.Equals(listAndOr.getItemAtIndex(i)?.getValue()?.ToString(), sandOr, StringComparison.Ordinal))
                    {
                        listAndOr.setSelectedIndex(i);
                        break;
                    }
                }
            }

            //  Left Bracket
            string sLeftBracket = fields.Length > INDEX_LEFTBRACKET ? fields[INDEX_LEFTBRACKET] : "";
            if (sLeftBracket.Length > 0)
            {
                for (int i = 0; i < listLeftBracket.getItems().Count; i++)
                {
                    if (string.Equals(listLeftBracket.getItemAtIndex(i)?.getValue()?.ToString(), sLeftBracket, StringComparison.Ordinal))
                    {
                        listLeftBracket.setSelectedIndex(i);
                        break;
                    }
                }
            }

            //  Right Bracket
            string sRightBracket = fields.Length > INDEX_RIGHTBRACKET ? fields[INDEX_RIGHTBRACKET] : "";
            if (sRightBracket.Length > 0)
            {
                for (int i = 0; i < listRightBracket.getItems().Count; i++)
                {
                    if (string.Equals(listRightBracket.getItemAtIndex(i)?.getValue()?.ToString(), sRightBracket, StringComparison.Ordinal))
                    {
                        listRightBracket.setSelectedIndex(i);
                        break;
                    }
                }
            }
        }
    }

    /// <summary>Port helper replacing <c>advancedPanel.appendChild(listItem)</c> + the ZK parent link: appends the
    /// row to the list's items and records it as the list box and parent of the row (used by the event dispatch).</summary>
    /// <param name="listItem">the row.</param>
    private void openRow(ListItem listItem)
    {
        advancedPanel.getItems().Add(listItem);
        listItem.setParent(advancedPanel);
        listItem.setListbox(advancedPanel);
    }

    /// <summary>
    /// Java <c>setValues(Listbox listColumn, Listbox listOperator, String[] fields)</c>: fills the column list with
    /// the find fields' column names / headers (sorted by header; "(ID)" appended for key columns) and the operator
    /// list with <see cref="MQuery.OPERATORS"/>, selecting the column/operator of <paramref name="fields"/> when given.
    /// </summary>
    /// <param name="listColumn">the column list.</param>
    /// <param name="listOperator">the operator list.</param>
    /// <param name="fields">the row fields, or null for an empty row.</param>
    private void setValues(Listbox listColumn, Listbox listOperator, string[]? fields)
    {
        //  0 = Columns
        var items = new List<ValueNamePair>();
        for (int c = 0; c < m_findFields.Length; c++)
        {
            GridField field = m_findFields[c];
            string columnName = field.GetColumnName();
            string header = field.GetHeader();
            if (string.IsNullOrEmpty(header))
            {
                header = Msg.Translate(Env.GetCtx(), columnName);

                if (string.IsNullOrEmpty(header))
                {
                    continue;
                }
            }

            if (field.IsKey())
            {
                header += " (ID)";
            }

            items.Add(new ValueNamePair(columnName, header));
        }

        ValueNamePair[] cols = items.ToArray();
        Array.Sort(cols);   //  sort alpha

        ValueNamePair[] op = MQuery.OPERATORS;

        if (fields == null)
        {
            listColumn.appendItem("", "");
            foreach (var item in cols)
            {
                listColumn.appendItem(item.Name, item.Value);
            }

            listColumn.setSelectedIndex(0);

            foreach (var item in op)
            {
                listOperator.appendItem(item.Name, item.Value);
            }

            listOperator.setSelectedIndex(0);
        }
        else
        {
            //  0 - column
            string columnName = fields.Length > 0 ? fields[0] : "";
            //  1 - operator
            string @operator = fields.Length > 1 ? fields[1] : "";

            bool selected = false;
            listColumn.appendItem("", "");
            for (int i = 0; i < cols.Length; i++)
            {
                ValueNamePair item = cols[i];
                ListItem li = listColumn.appendItem(item.Name, item.Value);
                if (item.Value.Equals(columnName, StringComparison.Ordinal))
                {
                    listColumn.setSelectedItem(li);
                    selected = true;
                }
            }

            if (!selected)
            {
                listColumn.setSelectedIndex(0);
            }

            selected = false;
            for (int i = 0; i < op.Length; i++)
            {
                ValueNamePair item = op[i];
                ListItem li = listOperator.appendItem(item.Name, item.Value);
                if (item.Value.Equals(@operator, StringComparison.Ordinal))
                {
                    listOperator.setSelectedItem(li);
                    selected = true;
                }
            }

            if (!selected)
            {
                listOperator.setSelectedIndex(0);
            }
        }
    }

    /// <summary>
    /// Java <c>addSelectionColumn(GridField)</c>: creates the simple-tab editor for a selection column, appends its
    /// label/editor row (or the range pair of editors in an Hbox with a " - " separator when the field is a range
    /// lookup), registers the editors and sets the field's display length. When there are seven or more selection
    /// columns the fields are laid out two per row.
    /// </summary>
    /// <param name="mField">the selection column field.</param>
    public void addSelectionColumn(GridField? mField)
    {
        if (mField == null)
        {
            return;
        }

        log.Config(mField.GetHeader());
        int displayLength = mField.GetDisplayLength();
        if (displayLength <= 0 || displayLength > FIELDLENGTH)
        {
            mField.SetDisplayLength(FIELDLENGTH);
        }
        else
        {
            displayLength = 0;
        }

        //  Editor
        WEditor editor;
        Label? label;

        if (mField.IsRangeLookup())
        {
            var box = new Hbox();
            editor = WebEditorFactory.getEditor(mField, false);
            label = editor.getLabel();
            editor.setMandatory(false);
            editor.setReadWrite(true);
            editor.dynamicDisplay();
            object? fieldLabel = editor.getComponent();
            box.appendChild(fieldLabel);
            rangeFirstEditor.Add(mField.GetColumnName());
            //  The Editor
            WEditor toRangeEditor = WebEditorFactory.getEditor(mField, false);
            //  New Field value to be updated to editor
            toRangeEditor.setMandatory(false);
            toRangeEditor.setReadWrite(true);
            toRangeEditor.dynamicDisplay();
            //
            m_sEditors2.Add(toRangeEditor);
            var separator = new Label(" - ");
            box.appendChild(separator);
            object? fieldLabel1 = toRangeEditor.getComponent();
            box.appendChild(fieldLabel1);
            if (displayLength > 0)      //  set it back
            {
                mField.SetDisplayLength(displayLength);
            }

            //
            if (isTwoColumns)
            {
                if (!isPair)
                {
                    panel = new Row();
                }
            }
            else
            {
                panel = new Row();
            }

            panel.appendChild(LayoutUtils.makeRightAlign(label));
            panel.appendChild(box);

            contentSimpleRows.appendChild(panel);

            addComponentEventListener(fieldLabel, Events.ON_OK, this);
            addComponentEventListener(fieldLabel1, Events.ON_OK, this);
        }
        else
        {
            editor = WebEditorFactory.getEditor(mField, false);
            label = editor.getLabel();
            editor.setMandatory(false);
            editor.setReadWrite(true);
            editor.dynamicDisplay();
            object? fieldLabel = editor.getComponent();

            if (displayLength > 0)      //  set it back
            {
                mField.SetDisplayLength(displayLength);
            }

            //
            if (isTwoColumns)
            {
                if (!isPair)
                {
                    panel = new Row();
                }
            }
            else
            {
                panel = new Row();
            }

            panel.appendChild(LayoutUtils.makeRightAlign(label));
            panel.appendChild(fieldLabel);
            contentSimpleRows.appendChild(panel);

            addComponentEventListener(fieldLabel, Events.ON_OK, this);

            m_sEditors2.Add(null);
        }

        m_sEditors.Add(editor);
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: dispatches the ZK events. onSelect of a column/operator list box re-fills the
    /// operator list and the two value editors of that row; onSelect of the query-name combo loads the chosen user
    /// query (index 0 clears the rows back to an empty one); onClick runs the toolbar New/Delete/Save buttons and the
    /// confirm New/OK/Cancel buttons; onOK runs the simple/advanced OK actions for the tab windows and the simple
    /// editors; onFocus/onBlur clear/restore the query-name tip text.
    /// </summary>
    /// <param name="eventArg">a ported ZK <see cref="Event"/>, an ADempiere <see cref="ZkEvent"/>, or the target
    /// component (event name inferred).</param>
    public void onEvent(object? eventArg)
    {
        string? eventName = eventArg switch
        {
            Event zkEvent => zkEvent.getName(),
            ZkEvent adempiereEvent => adempiereEvent.getName(),
            _ => null,
        };
        object? target = eventArg switch
        {
            Event zkEvent => zkEvent.getTarget(),
            ZkEvent adempiereEvent => adempiereEvent.getTarget(),
            _ => eventArg,
        };

        //  Port adaptation: a raw target carries no event name; infer the event from the component kind.
        eventName ??= target switch
        {
            Listbox => Events.ON_SELECT,
            Combobox => Events.ON_SELECT,
            Button => Events.ON_CLICK,
            ToolBarButton => Events.ON_CLICK,
            _ => Events.ON_OK,
        };

        if (Events.ON_SELECT.Equals(eventName))
        {
            if (target is Listbox listbox)
            {
                //  row = target.getParent().getParent() (ListCell -> ListItem)
                ListItem? row = listbox.getParent() is ListCell parentCell ? parentCell.getParent() as ListItem : null;
                if (row == null)
                {
                    return;
                }

                advancedPanel.setSelectedItem(row);
                var listColumn = getFellow(row, "listColumn" + row.getId()) as Listbox;
                var listOperator = getFellow(row, "listOperator" + row.getId()) as Listbox;
                string? listboxId = listbox.getId();

                if (listboxId != null
                    && (listboxId == listColumn?.getId() || listboxId == listOperator?.getId()))
                {
                    if (listboxId == listColumn?.getId())
                    {
                        ListItem? column = listColumn?.getSelectedItem();
                        if (column != null && listOperator != null)
                        {
                            addOperators(column, listOperator);
                        }
                    }

                    object? componentFrom = getEditorCompQueryFrom(row);
                    object? componentTo = getEditorCompQueryTo(row);

                    if (getFellow(row, "cellQueryFrom" + row.getId()) is ListCell cellFrom)
                    {
                        addRowEditor(componentFrom, cellFrom);
                    }

                    if (getFellow(row, "cellQueryTo" + row.getId()) is ListCell cellTo)
                    {
                        addRowEditor(componentTo, cellTo);
                    }
                }
            }
            else if (ReferenceEquals(target, fQueryName))
            {
                int index = fQueryName.getSelectedIndex();
                if (index < 0)
                {
                    if (fQueryName.getSelectedItem() == null || fQueryName.getSelectedItem()!.Equals(m_sTipText))
                    {
                        return;
                    }
                }
                else if (index == 0)
                {
                    //  no query - wipe and start over.
                    advancedPanel.getItems().Clear();
                    createFields();
                    fQueryName.setSelectedIndex(-1);
                    fQueryName.setText(m_sTipText);
                }
                else if (index - 1 < userQueries.Length)
                {
                    parseUserQuery(userQueries[index - 1]);
                }
            }
        }
        else if (Events.ON_CLICK.Equals(eventName))
        {
            //  Toolbar Buttons actions
            if (target is ToolBarButton button)
            {
                string? name = button.getAttribute("name")?.ToString();

                if ("btnNewAdv".Equals(name))
                {
                    createFields();
                }
                else if ("btnDeleteAdv".Equals(name))
                {
                    int index = advancedPanel.getSelectedIndex();
                    if (index >= 0)
                    {
                        cmd_delete();
                    }
                }
                else if ("btnSaveAdv".Equals(name))
                {
                    //  Save the query but don't overwrite the Last query
                    cmd_save(false);
                }
            }
            //  Confirm panel actions
            else if (target is Button btn)
            {
                string? name = btn.getName();

                if ("btnOkSimple".Equals(name))
                {
                    cmd_ok_Simple();
                    dispose();
                }
                else if ("btnOkAdv".Equals(name))
                {
                    cmd_ok_Advanced();
                    dispose();
                }
                else if ("btnCancel".Equals(name))
                {
                    m_isCancel = true;
                    dispose();
                }
                else if ("btnNew".Equals(name))
                {
                    m_query = MQuery.GetNoRecordQuery(m_tableName, true);
                    m_total = 0;
                    m_createNew = true;
                    dispose();
                }
            }
        }
        else if (Events.ON_OK.Equals(eventName))
        {
            if (ReferenceEquals(target, winLookupRecord))
            {
                cmd_ok_Simple();
                dispose();
            }
            else if (ReferenceEquals(target, winAdvanced))
            {
                cmd_ok_Advanced();
                dispose();
            }

            //  Check simple panel fields
            foreach (var editor in m_sEditors)
            {
                if (ReferenceEquals(editor.getComponent(), target))
                {
                    cmd_ok_Simple();
                    dispose();
                }
            }

            //  Check simple panel fields (range "to" editors)
            foreach (var editor in m_sEditors2)
            {
                if (editor != null && ReferenceEquals(editor.getComponent(), target))
                {
                    cmd_ok_Simple();
                    dispose();
                }
            }
        }
        else if (Events.ON_FOCUS.Equals(eventName))
        {
            if (ReferenceEquals(target, fQueryName))
            {
                //  fQueryName received the focus - delete the tip text so the user can type without
                //  having to delete the tip.
                int index = fQueryName.getSelectedIndex();
                if (index < 0)
                {
                    if (fQueryName.getSelectedItem() == null || fQueryName.getSelectedItem()!.Equals(m_sTipText))
                    {
                        fQueryName.setSelectedIndex(-1);
                        fQueryName.setText("");
                    }
                }
            }
        }
        else if (Events.ON_BLUR.Equals(eventName))
        {
            if (ReferenceEquals(target, fQueryName))
            {
                //  fQueryName lost the focus. If the field is blank, replace the tip text.
                if (fQueryName.getSelectedItem() != null && fQueryName.getSelectedItem()!.Equals(""))
                {
                    fQueryName.setText(m_sTipText);
                }
            }
        }
    }

    /// <summary>
    /// Java <c>cmd_delete()</c>: removes the selected advanced row (selecting the previous one), or with no row
    /// selected deletes the user query selected in the combo, reloads the queries into the combo and clears its value.
    /// </summary>
    private void cmd_delete()
    {
        int index = advancedPanel.getSelectedIndex();
        if (index < 0)
        {
            int index0 = fQueryName.getSelectedIndex();
            if (index0 < 0)
            {
                return;
            }

            //  Java indexes userQueries with the combo index (combo 0 is ** New **); kept, with a bounds guard.
            if (index0 >= userQueries.Length)
            {
                return;
            }

            MUserQuery uq = userQueries[index0];
            uq.Delete(true);
            userQueries = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID);
            for (int i = 0; i < userQueries.Length; i++)
            {
                fQueryName.appendItem(userQueries[i].Name ?? "");
            }

            fQueryName.setValue("");
        }
        else
        {
            ListItem? selectedItem = advancedPanel.getSelectedItem();
            if (selectedItem != null)
            {
                //  Java: advancedPanel.getSelectedItem().detach()
                advancedPanel.getItems().Remove(selectedItem);
            }

            advancedPanel.setSelectedIndex(index - 1);
            //  refreshUserQueries();
        }
    }

    /// <summary>
    /// Java <c>parseUserQuery(MUserQuery)</c>: splits the coded query on the segment separator, removes all current
    /// rows and creates one row per segment (the fields split on the field separator).
    /// </summary>
    /// <param name="userQuery">the user query.</param>
    private void parseUserQuery(MUserQuery userQuery)
    {
        string code = userQuery.Code ?? "";
        string[] segments = javaSplit(code, SEGMENT_SEPARATOR);

        advancedPanel.getItems().Clear();

        for (int i = 0; i < segments.Length; i++)
        {
            string[] fields = javaSplit(segments[i], FIELD_SEPARATOR);
            createFields(fields, i);
        }

        //  Java advancedPanel.invalidate(): the ported Listbox has no invalidate().
    }

    /// <summary>
    /// Java <c>parseString(GridField, String, ListItem, boolean)</c>: creates the editor for a value loaded from a
    /// user query, converts the string to the field's type, disables/hides the "to" editor unless the operator is
    /// BETWEEN and returns the editor component.
    /// </summary>
    /// <param name="field">the column field.</param>
    /// <param name="input">the stored string value.</param>
    /// <param name="listItem">the row (its operator list decides the "to" editor state).</param>
    /// <param name="to">whether this is the value-to editor.</param>
    /// <returns>the component, or null on a conversion error.</returns>
    private object? parseString(GridField? field, string? input, ListItem listItem, bool to)
    {
        if (input == null || field == null)
        {
            return null;
        }

        int dt = field.GetDisplayType();
        try
        {
            WEditor? editor = field.IsKey() ? new WNumberEditor(field) : WebEditorFactory.getEditor(field, true);
            editor ??= new WStringEditor(field);

            //  Return Integer
            if (dt == DisplayType.Integer
                || (DisplayType.IsID(dt) && (field.GetColumnName() ?? "").EndsWith("_ID", StringComparison.Ordinal)))
            {
                int i = int.Parse(input, NumberStyles.Integer, CultureInfo.InvariantCulture);
                editor.setValue(i);
            }
            //  Return BigDecimal
            else if (DisplayType.IsNumeric(dt))
            {
                editor.setValue(parseNumber(dt, input));
            }
            //  Return Timestamp
            else if (DisplayType.IsDate(dt))
            {
                try
                {
                    DateTime time = DisplayType.GetDateFormat_Jdbc().Parse(input);
                    editor.setValue(time);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, input + "(" + input.GetType() + ")" + e.Message, e);
                    editor.setValue(DisplayType.GetDateFormat(dt).Parse(input));
                }
            }
            else if (dt == DisplayType.YesNo)
            {
                editor.setValue(bool.TryParse(input, out var parsed) && parsed);
            }
            else
            {
                editor.setValue(input);
            }

            editor.addValueChangeListener(this);

            bool between = false;
            var listOp = getFellow(listItem, "listOperator" + listItem.getId()) as Listbox;
            string? betweenValue = listOp?.getSelectedItem()?.getValue()?.ToString();
            string opValue = MQuery.OPERATORS[MQuery.BETWEEN_INDEX].Value;
            if (to && betweenValue != null && betweenValue.Equals(opValue, StringComparison.Ordinal))
            {
                between = true;
            }

            bool enabled = !to || (to && between);

            editor.setReadWrite(enabled);
            editor.setVisible(enabled);
            editor.dynamicDisplay();

            return editor.getComponent();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "Object=" + input, ex);
            return null;
        }
    }

    /// <summary>
    /// Java <c>cmd_save(boolean saveQuery)</c>: codes the advanced rows, saves/updates (or deletes) the named user
    /// query, and when <paramref name="saveQuery"/> also saves the code as the "Last Query" (or deletes it when the
    /// code is empty). Queries with the New/Last/tip name and unnamed queries are only run.
    /// </summary>
    /// <param name="saveQuery">true when running the query (also save the Last query).</param>
    private void cmd_save(bool saveQuery)
    {
        //
        StringBuilder code = codeUserQuery();
        //  Save the query
        //  Every query is saved automatically as ** Last Query ** when run.
        //  Queries run without a name will not be saved.

        string? name = fQueryName.getValue();
        if (name == null)
        {
            return;
        }

        if (string.Equals(name, m_sNew, StringComparison.Ordinal)
            || string.Equals(name, m_sLast, StringComparison.Ordinal)
            || string.Equals(name, m_sTipText, StringComparison.Ordinal)
            || Util.IsEmpty(name, true))
        {
            //  No name to save to. Just run the query.
        }
        else  //  Save the query in the database.
        {
            MUserQuery? uq = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID, name);
            if (code.Length > 0)
            {
                //  New or updated
                if (uq == null) //  Create a new record
                {
                    uq = new MUserQuery(Env.GetCtx(), 0, null);
                    uq.Name = name;
                    uq.AD_Table_ID = m_AD_Table_ID;
                    uq.AD_Tab_ID = m_AD_Tab_ID; //  red1 UserQuery [ 1798539 ] taking in new field from Compiere
                    uq.AD_User_ID = Env.GetAD_User_ID(Env.GetCtx()); //  red1 - [ 1798539 ] missing in Compiere delayed source :-)
                }

                uq.Code = code.ToString();  //  Update the query code
            }
            else if (code.Length <= 0) //  Delete the query
            {
                if (uq != null && uq.Delete(true))
                {
                    FDialog.info(targetWindowNo, this, "Deleted", name);
                    refreshUserQueries();
                }
                else
                {
                    FDialog.warn(targetWindowNo, this, "DeleteError", name);
                }

                return;
            }

            //
            if (uq != null && uq.Save())
            {
                //  FDialog.info (targetWindowNo, this, "Saved", name);
                refreshUserQueries();
            }
            else
            {
                FDialog.warn(targetWindowNo, this, "SaveError", name);
            }
        }

        //  Save the query as the Last Query.
        if (saveQuery)
        {
            MUserQuery? last = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID, m_sLast);
            if (code.Length > 0)
            {
                //  New or update
                if (last == null) //  Create a new record
                {
                    last = new MUserQuery(Env.GetCtx(), 0, null);
                    last.Name = m_sLast;
                    last.AD_Table_ID = m_AD_Table_ID;
                    last.AD_Tab_ID = m_AD_Tab_ID;
                    last.AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());
                }

                last.Code = code.ToString();  //  Update the query code
            }
            else if (code.Length <= 0)  //  Delete the query
            {
                if (last != null && !last.Delete(true))
                {
                    FDialog.warn(targetWindowNo, this, "DeleteError", name);
                }

                return;
            }

            if (last != null && !last.Save())
            {
                FDialog.warn(targetWindowNo, this, "SaveError", name);
            }
        }
    }

    /// <summary>
    /// Java <c>codeUserQuery()</c>: rebuilds <see cref="m_query"/> from the advanced rows and returns the coded
    /// query string (column/operator/value/value-to/and-or/left-bracket/right-bracket separated by
    /// <see cref="FIELD_SEPARATOR"/> and rows by <see cref="SEGMENT_SEPARATOR"/>). Handles BETWEEN ranges, encrypted
    /// columns, lookup/YesNo display text and product-category subtrees.
    /// </summary>
    /// <returns>the coded query.</returns>
    private StringBuilder codeUserQuery()
    {
        var query = new MQuery(m_tableName);
        m_query = query;
        var code = new StringBuilder();

        int openBrackets = 0;

        List<ListItem> rows = advancedPanel.getItems();
        for (int i = 0; i < rows.Count; i++)
        {
            //  Column
            ListItem row = rows[i];
            var column = getFellow(row, "listColumn" + row.getId()) as Listbox;
            if (column == null)
            {
                continue;
            }

            string ColumnName = column.getSelectedItem()?.getValue()?.ToString() ?? "";
            string infoName = column.ToString() ?? "";
            //
            GridField? field = getTargetMField(ColumnName);
            if (field == null)
            {
                continue;   //  Elaine 2008/07/29
            }

            bool productCategoryField = isProductCategoryField(field.GetAD_Column_ID());
            string ColumnSQL = field.GetColumnSQL(false);
            //  Left brackets
            var listLeftBracket = getFellow(row, "listLeftBracket" + row.getId()) as Listbox;
            string lBrackets = listLeftBracket?.getSelectedItem()?.getValue()?.ToString() ?? "";
            openBrackets += lBrackets.Length;
            //  Right brackets
            var listRightBracket = getFellow(row, "listRightBracket" + row.getId()) as Listbox;
            string rBrackets = listRightBracket?.getSelectedItem()?.getValue()?.ToString() ?? "";
            openBrackets -= rBrackets.Length;
            //  And Or
            var listAndOr = getFellow(row, "listAndOr" + row.getId()) as Listbox;
            string andOr = listAndOr?.getSelectedItem()?.getValue()?.ToString() ?? "";
            bool and = true;
            if (i > 0)
            {
                and = !"OR".Equals(andOr, StringComparison.Ordinal);
            }

            //  Op
            var op = getFellow(row, "listOperator" + row.getId()) as Listbox;
            if (op == null)
            {
                continue;
            }

            string Operator = op.getSelectedItem()?.getValue()?.ToString() ?? "";

            //  Value   ******
            var cellQueryFrom = getFellow(row, "cellQueryFrom" + row.getId()) as ListCell;
            object? value = cellQueryFrom?.getAttribute("value");
            var cellQueryTo = getFellow(row, "cellQueryTo" + row.getId()) as ListCell;
            object? value2 = cellQueryTo?.getAttribute("value");
            if (value == null)
            {
                //  Capture the case "is null" ?
                //  Java: MQuery.OPERATORS[EQUAL_INDEX].equals(op) compares the operator pair with the operator
                //  Listbox itself (always false). Kept verbatim, so (as in Java) rows without a value are skipped.
                if (MQuery.OPERATORS[MQuery.EQUAL_INDEX].Equals(op)
                    || MQuery.OPERATORS[MQuery.NOT_EQUAL_INDEX].Equals(op))
                {
                    value2 = null; //  The value2 needs to be null too
                    query.AddRestriction(ColumnSQL, Operator, null, infoName, null, and, openBrackets);
                }
                else
                {
                    continue;
                }
            }
            else  //  Value has a value - check for range too.
            {
                object? parsedValue = parseValue(field, value);
                if (parsedValue == null)
                {
                    continue;
                }

                //  encrypt the value if we are searching an encrypted column.
                //  TODO - verify compatibility with find.java
                if (field.IsEncryptedColumn())
                {
                    value = SecureEngine.Encrypt(value);
                }

                string infoDisplay = value?.ToString() ?? "";
                if (field.IsLookup())
                {
                    infoDisplay = field.GetLookup()?.GetDisplay(value) ?? infoDisplay;
                }
                else if (field.GetDisplayType() == DisplayType.YesNo)
                {
                    infoDisplay = Msg.GetMsg(Env.GetCtx(), infoDisplay);
                }

                //  Value2  ******
                if (MQuery.OPERATORS[MQuery.BETWEEN_INDEX].Equals(op.getSelectedItem()?.toValueNamePair()))
                {
                    if (value2 == null)
                    {
                        continue;
                    }

                    object? parsedValue2 = parseValue(field, value2);
                    string infoDisplay_to = value2.ToString() ?? "";
                    if (parsedValue2 == null)
                    {
                        continue;
                    }

                    //  encrypt the value if we are searching an encrypted column.
                    if (field.IsEncryptedColumn())
                    {
                        value2 = SecureEngine.Encrypt(value2);
                    }

                    query.AddRangeRestriction(ColumnSQL, parsedValue, parsedValue2,
                        infoName, infoDisplay, infoDisplay_to, and, openBrackets);
                }
                //  Java: MQuery.OPERATORS[EQUAL_INDEX].equals(op) compares the operator pair with the Listbox
                //  itself (always false). Kept verbatim.
                else if (productCategoryField && MQuery.OPERATORS[MQuery.EQUAL_INDEX].Equals(op))
                {
                    value2 = null;
                    if (parsedValue is not int categoryId)
                    {
                        continue;
                    }

                    query.AddRestriction(getSubCategoryWhereClause(categoryId), and, openBrackets);
                }
                else
                {
                    value2 = null;
                    query.AddRestriction(ColumnSQL, Operator, parsedValue,
                        infoName, infoDisplay, and, openBrackets);
                }
            }

            if (code.Length > 0)
            {
                code.Append(SEGMENT_SEPARATOR);
            }

            code.Append(ColumnName)
                .Append(FIELD_SEPARATOR)
                .Append(Operator)
                .Append(FIELD_SEPARATOR)
                .Append(value?.ToString() ?? "")
                .Append(FIELD_SEPARATOR)
                .Append(value2 != null ? value2.ToString() : "")
                .Append(FIELD_SEPARATOR)
                .Append(andOr)
                .Append(FIELD_SEPARATOR)
                .Append(lBrackets)
                .Append(FIELD_SEPARATOR)
                .Append(rBrackets);
        }

        return code;
    }

    /// <summary>
    /// Java <c>refreshUserQueries()</c>: reloads the tab's user queries, refills the query-name combo (** New ** plus
    /// the names), selects the previous (or Last) query and parses it, or creates an empty row and shows the tip text
    /// when nothing is selected.
    /// </summary>
    private void refreshUserQueries()
    {
        string? value = m_sLast;
        if (fQueryName.getItemCount() > 0)  //  The list is initialized
        {
            value = fQueryName.getValue();
        }

        userQueries = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID);
        fQueryName.getItems().Clear();
        bool selected = false;
        fQueryName.appendItem(m_sNew ?? string.Empty);
        for (int i = 0; i < userQueries.Length; i++)
        {
            ComboItem ci = fQueryName.appendItem(userQueries[i].Name ?? "");
            if (value != null && value.Equals(userQueries[i].Name, StringComparison.Ordinal))
            {
                fQueryName.setSelectedItem(ci);
                parseUserQuery(userQueries[i]);
                selected = true;
            }
        }

        if (!selected)
        {
            fQueryName.setSelectedIndex(-1);
            fQueryName.setText(m_sTipText);
            createFields();
        }
    }

    /// <summary>Java <c>getColumnName(ListItem row)</c>: the column name selected in the row's column list.</summary>
    /// <param name="row">the row.</param>
    /// <returns>the selected column name (null when not found).</returns>
    private string? getColumnName(ListItem row)
    {
        var listColumn = getFellow(row, "listColumn" + row.getId()) as Listbox;
        return listColumn?.getSelectedItem()?.getValue()?.ToString();
    }

    /// <summary>Java <c>getEditorCompQueryFrom(ListItem row)</c>: the "query from" editor component.</summary>
    /// <param name="row">the row.</param>
    /// <returns>the editor component.</returns>
    private object? getEditorCompQueryFrom(ListItem row) => getEditorComponent(row, false);

    /// <summary>Java <c>getEditorCompQueryTo(ListItem row)</c>: the "query to" editor component.</summary>
    /// <param name="row">the row.</param>
    /// <returns>the editor component.</returns>
    private object? getEditorCompQueryTo(ListItem row) => getEditorComponent(row, true);

    /// <summary>Java <c>addRowEditor(Component, ListCell)</c>: clears the cell and puts the editor component into it.
    /// </summary>
    /// <param name="component">the editor component.</param>
    /// <param name="listcell">the target cell.</param>
    private void addRowEditor(object? component, ListCell listcell)
    {
        listcell.setLabel("");
        listcell.getChildren().Clear();
        if (component != null)
        {
            listcell.appendChild(component);
            setComponentParent(component, listcell);
        }
    }

    /// <summary>Java <c>addOperators(ListItem column, Listbox listOperator)</c>: picks the operator list by the column
    /// name suffix <c>_ID</c>/<c>_Acct</c> (id operators), prefix <c>Is</c> (Yes/No operators) or the full list.</summary>
    /// <param name="column">the selected column item.</param>
    /// <param name="listOperator">the operator list to fill.</param>
    private void addOperators(ListItem column, Listbox listOperator)
    {
        string columnName = column.getValue()?.ToString() ?? "";
        log.Config("Column: " + columnName);

        if (columnName.EndsWith("_ID", StringComparison.Ordinal) || columnName.EndsWith("_Acct", StringComparison.Ordinal))
        {
            addOperators(MQuery.OPERATORS_ID, listOperator);
        }
        else if (columnName.StartsWith("Is", StringComparison.Ordinal))
        {
            addOperators(MQuery.OPERATORS_YN, listOperator);
        }
        else
        {
            addOperators(MQuery.OPERATORS, listOperator);
        }
    }

    /// <summary>Java <c>addOperators(ValueNamePair[] op, Listbox listOperator)</c>: replaces the operator list.</summary>
    /// <param name="op">the operator pairs.</param>
    /// <param name="listOperator">the operator list.</param>
    private void addOperators(ValueNamePair[] op, Listbox listOperator)
    {
        listOperator.getItems().Clear();
        foreach (var item in op)
        {
            listOperator.appendItem(item.Name, item.Value);
        }

        listOperator.setSelectedIndex(0);
    }

    /// <summary>
    /// Java <c>getEditorComponent(ListItem row, boolean to)</c>: creates the editor for the row's selected column and
    /// the "from" or "to" value. The "to" editor is enabled only when the selected operator is BETWEEN. A null target
    /// field yields an empty label. Key fields use <see cref="WNumberEditor"/>, the rest go through
    /// <see cref="WebEditorFactory"/> with a <see cref="WStringEditor"/> fallback; a (read-enabled) table-direct editor
    /// is refreshed after its read-write state is set.
    /// </summary>
    /// <param name="row">the row (a <see cref="ListItem"/>).</param>
    /// <param name="to">whether this is the "query to" editor.</param>
    /// <returns>the editor component (or an empty <see cref="Label"/> when the column has no target field).</returns>
    public object? getEditorComponent(ListItem? row, bool to)
    {
        if (row == null)
        {
            return null;
        }

        string? columnName = getColumnName(row);
        bool between = false;
        var listOp = getFellow(row, "listOperator" + row.getId()) as Listbox;
        string? betweenValue = listOp?.getSelectedItem()?.getValue()?.ToString();
        string opValue = MQuery.OPERATORS[MQuery.BETWEEN_INDEX].Value;
        if (to && betweenValue != null && betweenValue.Equals(opValue, StringComparison.Ordinal))
        {
            between = true;
        }

        bool enabled = !to || (to && between);

        //  Create Editor
        GridField? field = getTargetMField(columnName);
        if (field == null)
        {
            return new Label("");
        }

        WEditor? editor = field.IsKey() ? new WNumberEditor(field) : WebEditorFactory.getEditor(field, true);
        editor ??= new WStringEditor(field);
        WEditor createdEditor = editor;

        field.AddPropertyChangeListener((_, e) => createdEditor.propertyChange(e));
        createdEditor.addValueChangeListener(this);
        createdEditor.setValue(null);
        createdEditor.setReadWrite(enabled);
        createdEditor.setVisible(enabled);
        createdEditor.dynamicDisplay();
        //  Table Direct Editors don't update the lookups if not read enabled
        //  So we have to do this after setting the ReadWrite
        if (enabled && createdEditor is WTableDirEditor tableDirEditor)
        {
            tableDirEditor.actionRefresh();
        }

        //
        return createdEditor.getComponent();
    }

    /// <summary>
    /// Java <c>getTargetMField(String columnName)</c>: the find field with the given column name, or null.
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the field, or null.</returns>
    public GridField? getTargetMField(string? columnName)
    {
        if (columnName == null)
        {
            return null;
        }

        for (int c = 0; c < m_findFields.Length; c++)
        {
            GridField field = m_findFields[c];
            if (columnName.Equals(field.GetColumnName(), StringComparison.Ordinal))
            {
                return field;
            }
        }

        return null;
    }

    /// <summary>
    /// Java <c>cmd_ok_Simple()</c>: builds the query from the simple tab (the commented-out Value/Name/DocumentNo/
    /// Description fields when their flags are set, the selection-column editors with LIKE for search-like text
    /// columns, EQUAL otherwise, the product-category subtree restriction, and the range lookups: both values ->
    /// BETWEEN range, only from -> &gt;=, only to -> &lt;=), clears the cancel flag and counts the records; a
    /// non-zero count disposes the dialog.
    /// </summary>
    private void cmd_ok_Simple()
    {
        //  Create Query String
        var query = new MQuery(m_tableName);
        m_query = query;
        if (hasValue && (fieldValue.getText() ?? "") != "%" && (fieldValue.getText() ?? "").Length != 0)
        {
            string value = (fieldValue.getText() ?? "").ToUpperInvariant();

            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            query.AddRestriction("UPPER(Value)", MQuery.LIKE, value, lblValue.getValue(), value);
        }

        //
        if (hasDocNo && (fieldDocumentNo.getText() ?? "") != "%" && (fieldDocumentNo.getText() ?? "").Length != 0)
        {
            string value = (fieldDocumentNo.getText() ?? "").ToUpperInvariant();

            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            query.AddRestriction("UPPER(DocumentNo)", MQuery.LIKE, value, lblDocumentNo.getValue(), value);
        }

        //
        if (hasName && (fieldName.getText() ?? "") != "%" && (fieldName.getText() ?? "").Length != 0)
        {
            string value = (fieldName.getText() ?? "").ToUpperInvariant();

            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            query.AddRestriction("UPPER(Name)", MQuery.LIKE, value, lblName.getValue(), value);
        }

        //
        if (hasDescription && (fieldDescription.getText() ?? "") != "%" && (fieldDescription.getText() ?? "").Length != 0)
        {
            string value = (fieldDescription.getText() ?? "").ToUpperInvariant();
            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            query.AddRestriction("UPPER(Description)", MQuery.LIKE, value, lblDescription.getValue(), value);
        }

        //  Special Editors
        for (int i = 0; i < m_sEditors.Count; i++)
        {
            WEditor wed = m_sEditors[i];
            object? value = wed.getValue();
            object? modifiedvalue = null;
            string? ColumnSQL = null;
            string? ColumnName = wed.getColumnName();
            GridField? field = getTargetMField(ColumnName);
            if (field == null)
            {
                continue;   //  Java would throw a NullPointerException here.
            }

            if (value != null && value.ToString()!.Length > 0)
            {
                log.Fine(ColumnName + "=" + value);

                //  globalqss - Carlos Ruiz - 20060711
                //  fix a bug with virtualColumn + isSelectionColumn not yielding results
                field = getTargetMField(ColumnName);
                if (field == null)
                {
                    continue;
                }

                //  add encryption here if the field is encrypted.
                if (field.IsEncryptedColumn())
                {
                    value = SecureEngine.Encrypt(value);
                }

                bool productCategoryField = isProductCategoryField(field.GetAD_Column_ID());
                ColumnSQL = field.GetColumnSQL(false);
                //
                //  Be more permissive for String columns
                if (isSearchLike(field))
                {
                    string valueStr = value!.ToString()!.ToUpperInvariant();
                    if (!valueStr.EndsWith('%'))
                    {
                        valueStr += "%";
                    }

                    //
                    ColumnSQL = "UPPER(" + ColumnSQL + ")";
                    modifiedvalue = valueStr;
                }
                else
                {
                    modifiedvalue = value;
                }

                //
                if (modifiedvalue!.ToString()!.IndexOf('%') != -1 && !field.IsRangeLookup())
                {
                    query.AddRestriction(ColumnSQL, MQuery.LIKE, modifiedvalue, ColumnName, wed.getDisplay());
                }
                else if (productCategoryField && value is int categoryId)
                {
                    query.AddRestriction(getSubCategoryWhereClause(categoryId));
                }
                else if (!field.IsRangeLookup())    //  20121115
                {
                    query.AddRestriction(ColumnSQL, MQuery.EQUAL, value, ColumnName, wed.getDisplay());
                }
            }

            if (field.IsRangeLookup())
            {
                WEditor? toRangeEditor = m_sEditors2[i];
                object? value2 = null;
                object? parsedValue = null;
                object? parsedValue2 = null;
                string? infoDisplay_to = null;
                string? infoDisplay = null;
                if (toRangeEditor != null)
                {
                    value2 = toRangeEditor.getValue();
                }

                if ((value != null && value.ToString()!.Length > 0)
                    && (value2 != null && value2.ToString()!.Length > 0))
                {
                    ColumnName = toRangeEditor!.getColumnName();
                    log.Fine(ColumnName + "=" + value2);
                    field = getTargetMField(ColumnName);
                    if (field == null)
                    {
                        continue;
                    }

                    infoDisplay = value.ToString();
                    parsedValue = parseValue(field, value);
                    parsedValue2 = parseValue(field, value2);
                    infoDisplay_to = value2.ToString();
                    if (parsedValue2 == null)
                    {
                        continue;
                    }

                    query.AddRangeRestriction(ColumnSQL ?? "", parsedValue, parsedValue2,
                        ColumnSQL ?? "", infoDisplay, infoDisplay_to);
                }
                //  Case2 : If in given range field First value as given and 2nd value is null
                //          then get all the records after the First value
                else if (value != null && value.ToString()!.Length > 0
                         && (value2 == null || value2.ToString()!.Length == 0))
                {
                    ColumnName = wed.getColumnName();
                    query.AddRestriction(ColumnSQL ?? "", MQuery.GREATER_EQUAL, value, ColumnName, wed.getDisplay());
                }
                //  Case3 : If in given range field First value is given as null and 2nd value is given
                //          then get all the records before the second value
                else if ((value == null || value.ToString()!.Length == 0)
                         && value2 != null && value2.ToString()!.Length > 0)
                {
                    ColumnName = toRangeEditor!.getColumnName();
                    field = getTargetMField(ColumnName);
                    if (field == null)
                    {
                        continue;
                    }

                    ColumnSQL = field.GetColumnSQL(false);
                    query.AddRestriction(ColumnSQL, MQuery.LESS_EQUAL, value2, ColumnName, toRangeEditor.getDisplay());
                }
            }
        }

        m_isCancel = false; //  teo_sarca [ 1708717 ]
        //  Test for no records
        if (getNoOfRecords(query, true) != 0)
        {
            dispose();
        }
    }

    /// <summary>Java <c>dispose()</c>: closes the statement hande, clears the target fields and disposes the window.
    /// </summary>
    public new void dispose()
    {
        log.Config("");

        //  Find SQL
        if (m_pstmt != null)
        {
            try
            {
                m_pstmt.Dispose();
            }
            catch (Exception)
            {
                //  Java: catch (SQLException e) {}
            }
        }

        m_pstmt = null;

        //  TargetFields
        if (m_targetFields != null)
        {
            m_targetFields.Clear();
        }

        m_targetFields = null;
        //
        base.dispose();
    }

    /// <summary>Java <c>cmd_ok_Advanced()</c>: clears the cancel flag, saves the query and the Last query, counts the
    /// records and disposes the dialog when the count is non-zero.</summary>
    private void cmd_ok_Advanced()
    {
        m_isCancel = false; //  teo_sarca [ 1708717 ]
        //  save pending
        cmd_save(true); //  Always save and update the last query run
        if (getNoOfRecords(m_query, true) != 0)
        {
            dispose();
        }
    }

    /// <summary>
    /// Java <c>getNoOfRecords(MQuery, boolean)</c>: counts the records of the target table for the query (extended
    /// where clause and query where clause) with the role's access SQL and the context parsed, stores the final SQL in
    /// the window context (<c>_TabInfo_FindSQL</c>), updates <see cref="m_total"/> (999999 when the SQL fails) and
    /// returns 0 (with the FindOverMax error) when the role's query maximum is exceeded.
    /// </summary>
    /// <param name="query">the query, or null.</param>
    /// <param name="alertZeroRecords">Java parameter (the FindZeroRecords warning is commented out in Java).</param>
    /// <returns>the number of records, or 0 when over the maximum.</returns>
    public int getNoOfRecords(MQuery? query, bool alertZeroRecords)
    {
        _ = alertZeroRecords;   //  Java has the zero-records warning commented out.
        log.Config("" + query);
        var sql = new StringBuilder("SELECT COUNT(*) FROM ");
        sql.Append(m_tableName);
        bool hasWhere = false;
        if (!string.IsNullOrEmpty(m_whereExtended))
        {
            sql.Append(" WHERE ").Append(m_whereExtended);
            hasWhere = true;
        }

        if (query != null && query.IsActive())
        {
            if (hasWhere)
            {
                sql.Append(" AND ");
            }
            else
            {
                sql.Append(" WHERE ");
            }

            sql.Append(query.GetWhereClause());
        }

        //  Add Access
        string finalSQL = MRole.GetDefault().AddAccessSQL(sql.ToString(),
            m_tableName ?? string.Empty, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        finalSQL = Env.ParseContext(Env.GetCtx(), targetWindowNo, finalSQL, false);
        Env.SetContext(Env.GetCtx(), targetWindowNo, TABNO, GridTab.CTX_FindSQL, finalSQL);

        //  Execute Query
        m_total = 999999;
        try
        {
            using var stmt = DB.PrepareStatement(finalSQL);
            using var rs = stmt.ExecuteReader();
            if (rs.Read())
            {
                m_total = rs.IsDBNull(0) ? 0 : Convert.ToInt32(rs.GetValue(0), CultureInfo.InvariantCulture);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, finalSQL, e);
        }

        MRole role = MRole.GetDefault();
        //  No Records
        //  if (m_total == 0 && alertZeroRecords)
        //      FDialog.warn(targetWindowNo, this, "FindZeroRecords");
        //  More then allowed
        if (query != null && role.IsQueryMax(m_total))
        {
            FDialog.error(targetWindowNo, this, "FindOverMax",
                m_total + " > " + role.MaxQueryRecords);
            m_total = 0; //  return 0 if more then allowed - teo_sarca [ 1708717 ]
        }
        else
        {
            log.Config("#" + m_total);
        }

        return m_total;
    }

    /// <summary>Java <c>isProductCategoryField(int columnId)</c>: whether the AD_Column is the
    /// M_Product_Category_ID column.</summary>
    /// <param name="columnId">the AD_Column_ID.</param>
    /// <returns>true for the product-category column.</returns>
    private bool isProductCategoryField(int columnId)
    {
        var col = new X_AD_Column(Env.GetCtx(), columnId, null);
        if (col.GetID() == 0)
        {
            return false;   //  column not found...
        }

        return COLUMNNAME_M_Product_Category_ID.Equals(col.ColumnName, StringComparison.Ordinal);
    }

    /// <summary>Java <c>getSubCategoryWhereClause(int)</c>: returns " M_Product_Category_ID IN (...)" with the given
    /// category id and all of its subcategory ids, or an empty string when the tree cannot be read.</summary>
    /// <param name="productCategoryId">the product category id.</param>
    /// <returns>the SQL where fragment.</returns>
    private string getSubCategoryWhereClause(int productCategoryId)
    {
        //  if a node with this id is found later in the search we have a loop in the tree
        int subTreeRootParentId = 0;
        string retString = " M_Product_Category_ID IN (";
        string sql = " SELECT M_Product_Category_ID, M_Product_Category_Parent_ID FROM M_Product_Category";
        var categories = new List<SimpleTreeNode>(100);
        try
        {
            using var stmt = DB.PrepareStatement(sql);
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                int nodeId = rs.IsDBNull(0) ? 0 : rs.GetInt32(0);
                int parentId = rs.IsDBNull(1) ? 0 : rs.GetInt32(1);
                if (nodeId == productCategoryId)
                {
                    subTreeRootParentId = parentId;
                }

                categories.Add(new SimpleTreeNode(nodeId, parentId));
            }

            retString += getSubCategoriesString(productCategoryId, categories, subTreeRootParentId);
            retString += ") ";
        }
        catch (AdempiereSystemError e)
        {
            log.Log(LogLevel.Severe, sql, e);
            retString = "";
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            retString = "";
        }

        return retString;
    }

    /// <summary>Java <c>getSubCategoriesString(int, Vector, int)</c>: recursive search for subcategories with loop
    /// detection; returns the comma-separated category ids ending with the given id.</summary>
    /// <param name="productCategoryId">the category id.</param>
    /// <param name="categories">all product categories.</param>
    /// <param name="loopIndicatorId">the root's parent id used for loop detection.</param>
    /// <returns>the comma-separated category ids.</returns>
    /// <exception cref="AdempiereSystemError">when the product-category tree contains a loop.</exception>
    private string getSubCategoriesString(int productCategoryId, List<SimpleTreeNode> categories, int loopIndicatorId)
    {
        string ret = "";
        foreach (var node in categories)
        {
            if (node.getParentId() == productCategoryId)
            {
                if (node.getNodeId() == loopIndicatorId)
                {
                    throw new AdempiereSystemError("The product category tree contains a loop on categoryId: " + loopIndicatorId);
                }

                ret = ret + getSubCategoriesString(node.getNodeId(), categories, loopIndicatorId) + ",";
            }
        }

        log.Fine(ret);
        return ret + productCategoryId;
    }

    /// <summary>
    /// Java <c>parseValue(GridField, Object)</c>: converts the entered value by the field's display type (Integer /
    /// ID ending in <c>_ID</c> -> int, numeric -> decimal, date -> DateTime, Boolean -> "Y"/"N", else unchanged). On a
    /// conversion error it logs, records <see cref="validationError"/> and raises the Java
    /// <c>FDialog.error(0, this, "ValidationError", ...)</c>, returning null.
    /// </summary>
    /// <param name="field">the target field (null returns the input unchanged, as the previous partial port did).</param>
    /// <param name="input">the value to convert.</param>
    /// <returns>the converted value, or null on error.</returns>
    public object? parseValue(GridField? field, object? input)
    {
        validationError = null;
        if (input == null || field == null)
        {
            return input;
        }

        var dt = field.GetDisplayType();
        try
        {
            //  Return Integer
            if (dt == DisplayType.Integer
                || (DisplayType.IsID(dt) && (field.GetColumnName() ?? "").EndsWith("_ID", StringComparison.Ordinal)))
            {
                if (input is int)
                {
                    return input;
                }

                return int.Parse(input.ToString() ?? "", NumberStyles.Integer, CultureInfo.InvariantCulture);
            }
            //  Return BigDecimal
            else if (DisplayType.IsNumeric(dt))
            {
                if (input is decimal)
                {
                    return input;
                }

                return parseNumber(dt, input.ToString() ?? "");
            }
            //  Return Timestamp
            else if (DisplayType.IsDate(dt))
            {
                if (input is DateTime)
                {
                    return input;
                }

                DateTime time;
                try
                {
                    time = DisplayType.GetDateFormat_Jdbc().Parse(input.ToString() ?? "");
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, input + "(" + input.GetType() + ")" + e.Message, e);
                    time = DisplayType.GetDateFormat(dt).Parse(input.ToString() ?? "");
                }

                return time;
            }
            //  Return Y/N for Boolean
            else if (input is bool flag)
            {
                return flag ? "Y" : "N";
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "Object=" + input, ex);
            var error = ex.Message;
            if (string.IsNullOrEmpty(error))
            {
                error = ex.ToString();
            }

            var errMsg = new StringBuilder();
            errMsg.Append(field.GetColumnName()).Append(" = ").Append(input).Append(" - ").Append(error);
            validationError = errMsg.ToString();
            FDialog.error(0, this, "ValidationError", validationError);
            return null;
        }

        return input;
    }

    /// <summary>Java <c>getQuery()</c>: the query; when the record count exceeds the role's query maximum it becomes
    /// the Java "no record" query (<see cref="MQuery.GetNoRecordQuery"/>) and the total is reset to 0.</summary>
    /// <returns>the query.</returns>
    public MQuery? getQuery()
    {
        MRole role = MRole.GetDefault();
        if (role.IsQueryMax(getTotalRecords()) && !m_isCancel)
        {
            m_query = MQuery.GetNoRecordQuery(m_tableName, false);
            m_total = 0;
            log.Warning("Query - over max");
        }
        else
        {
            log.Info("Query=" + m_query);
        }

        return m_query;
    }

    /// <summary>Java <c>getTotalRecords()</c>: the number of records of the last count.</summary>
    /// <returns>the record count.</returns>
    public int getTotalRecords() => m_total;

    /// <summary>
    /// Java <c>valueChange(ValueChangeEvent evt)</c>: when the source is a <see cref="WEditor"/>, stores the new value
    /// on the editor component's parent list cell (the "value" attribute the advanced query reads).
    /// </summary>
    /// <param name="evt">the value-change event.</param>
    public void valueChange(ValueChangeEvent evt)
    {
        if (evt != null && evt.getSource() is WEditor editor)
        {
            //  Editor component
            object? component = editor.getComponent();
            object? parent = component?.GetType().GetProperty("Parent")?.GetValue(component);
            if (parent is ListCell listcell)
            {
                listcell.setAttribute("value", evt.getNewValue());
            }
        }
    }

    /// <summary>Java <c>OnPostVisible()</c>: requests the focus on the first simple-tab field (DocumentNo, Value,
    /// Name in that order, or the first selection-column editor).</summary>
    public void OnPostVisible()
    {
        if (hasDocNo)
        {
            Clients.response(new AuFocus(fieldDocumentNo));
        }
        else if (hasValue)
        {
            Clients.response(new AuFocus(fieldValue));
        }
        else if (hasName)
        {
            Clients.response(new AuFocus(fieldName));
        }
        else if (m_sEditors.Count > 0 && m_sEditors[0] != null)
        {
            Clients.response(new AuFocus(m_sEditors[0].getComponent()));
        }
    }

    /// <summary>Java <c>isCreateNew()</c>: true when the user pressed the New button.</summary>
    /// <returns>the create-new flag.</returns>
    public bool isCreateNew() => m_createNew;

    /// <summary>Java <c>setVisible(boolean)</c>: shows/hides the window and, when shown, echoes the
    /// <c>OnPostVisible</c> event (recorded by the ported <see cref="Events"/>).</summary>
    /// <param name="visible">the visibility.</param>
    /// <returns>the visibility (Java returns the result of <c>super.setVisible</c>).</returns>
    public new bool setVisible(bool visible)
    {
        base.setVisible(visible);
        bool ret = visible;
        if (ret && visible)
        {
            Events.echoEvent("OnPostVisible", this, null);
        }

        return ret;
    }

    /// <summary>Java <c>isSearchLike(GridField)</c>: text fields whose column is a suggest-selection column are
    /// searched with a LIKE.</summary>
    /// <param name="field">the field.</param>
    /// <returns>true for search-like text fields.</returns>
    private bool isSearchLike(GridField field)
        => DisplayType.IsText(field.GetDisplayType())
           && isSuggestSelectionColumn(field.GetColumnName(), true);

    /// <summary>Local copy of Java <c>MColumn.isSuggestSelectionColumn(String, boolean)</c> (not on the ported
    /// <see cref="MColumn"/>): Value, Name, DocumentNo, Description or any name containing "Name".</summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="caseSensitive">whether the comparison is case sensitive.</param>
    /// <returns>true for a suggest-selection column.</returns>
    private static bool isSuggestSelectionColumn(string? columnName, bool caseSensitive)
    {
        if (Util.IsEmpty(columnName, true))
        {
            return false;
        }

        StringComparison comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        if (columnName!.Equals("Value", comparison)
            || columnName.Equals("Name", comparison)
            || columnName.Equals("DocumentNo", comparison)
            || columnName.Equals("Description", comparison))
        {
            return true;
        }

        return columnName.IndexOf("Name", comparison) != -1;
    }

    /// <summary>Substitute for <c>DisplayType.getNumberFormat(dt).parse(text)</c>: the ported
    /// <see cref="DecimalFormat"/> only formats, so the text is parsed with the format's culture, retrying without the
    /// grouping separator.</summary>
    /// <param name="displayType">the display type.</param>
    /// <param name="text">the text.</param>
    /// <returns>the parsed decimal.</returns>
    private static decimal parseNumber(int displayType, string text)
    {
        DecimalFormat format = DisplayType.GetNumberFormat(displayType);
        if (decimal.TryParse(text, NumberStyles.Any, format.Culture, out var value))
        {
            return value;
        }

        string digits = text.Replace(format.Culture.NumberFormat.NumberGroupSeparator, string.Empty,
            StringComparison.Ordinal);
        return decimal.Parse(digits, NumberStyles.Any, format.Culture);
    }

    /// <summary>Java <c>String.split(Pattern.quote(separator))</c>: splits on the literal separator and drops the
    /// trailing empty parts (Java's limit-0 behaviour keeps a single empty part for an empty input).</summary>
    /// <param name="value">the text.</param>
    /// <param name="separator">the literal separator.</param>
    /// <returns>the parts.</returns>
    private static string[] javaSplit(string value, string separator)
    {
        string[] parts = Regex.Split(value, Regex.Escape(separator));
        int length = parts.Length;
        while (length > 1 && parts[length - 1].Length == 0)
        {
            length--;
        }

        if (length != parts.Length)
        {
            Array.Resize(ref parts, length);
        }

        return parts;
    }

    /// <summary>Replacement for <c>row.getFellow("id"+row.getId())</c>: finds a ported cell or list box with the given
    /// id among the row's children.</summary>
    /// <param name="row">the advanced row.</param>
    /// <param name="id">the component id.</param>
    /// <returns>the component, or null.</returns>
    private static object? getFellow(ListItem row, string id)
    {
        foreach (var child in row.Children)
        {
            if (child is ListCell cell)
            {
                if (cell.getId() == id)
                {
                    return cell;
                }

                foreach (var grandchild in cell.Children)
                {
                    if (grandchild is Listbox listbox && listbox.getId() == id)
                    {
                        return listbox;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>Port helper: registers a listener on a widget stand-in that supports <c>addEventListener</c> (the
    /// ported widget types are unrelated classes, so the component is matched by type).</summary>
    /// <param name="component">the component.</param>
    /// <param name="evt">the event name.</param>
    /// <param name="listener">the listener.</param>
    private static void addComponentEventListener(object? component, string evt, object? listener)
    {
        switch (component)
        {
            case Textbox textbox:
                textbox.addEventListener(evt, listener);
                break;
            case Checkbox checkbox:
                checkbox.addEventListener(evt, listener);
                break;
            case Datebox datebox:
                datebox.addEventListener(evt, listener);
                break;
            case Decimalbox decimalbox:
                decimalbox.addEventListener(evt, listener);
                break;
            case StringBox stringBox:
                stringBox.addEventListener(evt, listener);
                break;
            case HtmlBasedComponent html:
                html.addEventListener(evt, listener);
                break;
            case Listbox listbox:
                listbox.addEventListener(evt, listener);
                break;
            case Combobox combobox:
                combobox.addEventListener(evt, listener);
                break;
            case Button button:
                button.addEventListener(evt, listener);
                break;
            case Label label:
                label.addEventListener(evt, listener);
                break;
        }
    }

    /// <summary>Port helper: records the parent of an editor/component placed in a cell or box (the widget stand-ins'
    /// <c>appendChild</c> does not set the parent; Java's ZK does), which <see cref="valueChange"/> and the event
    /// dispatch rely on.</summary>
    /// <param name="component">the component.</param>
    /// <param name="parent">the parent.</param>
    private static void setComponentParent(object? component, object? parent)
    {
        switch (component)
        {
            case Textbox textbox:
                textbox.setParent(parent);
                break;
            case Checkbox checkbox:
                checkbox.setParent(parent);
                break;
            case Datebox datebox:
                datebox.setParent(parent);
                break;
            case HtmlBasedComponent html:
                html.setParent(parent);
                break;
            case Listbox listbox:
                listbox.setParent(parent);
                break;
            case Combobox combobox:
                combobox.setParent(parent);
                break;
            case Button button:
                button.setParent(parent);
                break;
            case Label label:
                label.setParent(parent);
                break;
        }
    }

    /// <summary>The port-generated id of an advanced row (Java uses the ZK auto id): <c>z_1</c>, <c>z_2</c>, ...</summary>
    /// <returns>the row id.</returns>
    private string nextRowId() => "z_" + (++m_rowSequence).ToString(CultureInfo.InvariantCulture);

    /// <summary>Java private inner class <c>SimpleTreeNode</c>: simple tree node for the product-category tree search
    /// (node id + parent id).</summary>
    private class SimpleTreeNode
    {
        private readonly int nodeId;

        private readonly int parentId;

        /// <summary>Java ctor <c>SimpleTreeNode(int nodeId, int parentId)</c>.</summary>
        /// <param name="nodeId">the category id.</param>
        /// <param name="parentId">the parent category id.</param>
        public SimpleTreeNode(int nodeId, int parentId)
        {
            this.nodeId = nodeId;
            this.parentId = parentId;
        }

        /// <summary>Java <c>getNodeId()</c>: the category id.</summary>
        /// <returns>the category id.</returns>
        public int getNodeId() => nodeId;

        /// <summary>Java <c>getParentId()</c>: the parent category id.</summary>
        /// <returns>the parent category id.</returns>
        public int getParentId() => parentId;
    }
}
