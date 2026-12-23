using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Find/search records: builds an <see cref="MQuery"/> from a simple field list or from an advanced query grid and returns
/// it to the caller. Port of <c>org.compiere.apps.search.Find</c>.
/// </summary>
/// <remarks>
/// <para>Java is a modal <c>CDialog</c> with two tabs: a "simple" tab (the Value/DocumentNo/Name/Description fields plus one
/// editor per selection column of the target tab) and an "advanced" tab (a grid of And/Or, brackets, column, operator and
/// value cells, plus the user-query toolbar). The port keeps both tabs, the query coding/parsing
/// (<see cref="CodeUserQuery"/>/<see cref="ParseUserQuery"/>) and the user-query persistence.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>). Java's self-show at the end
/// of the constructor (<c>AEnv.showCenterWindow(owner, this)</c>) becomes <see cref="AEnv.PositionCenterScreen"/> plus
/// <see cref="Form.ShowDialog()"/> for a modal dialog or <see cref="AEnv.ShowWindow"/> for a non-modal one, because the
/// ported <see cref="Form.Visible"/> property does not block as Swing's <c>setVisible(true)</c> does.</item>
/// <item><c>BorderLayout</c>/<c>GridBagLayout</c> → the ported <see cref="Control.Dock"/> arrangement (NORTH/CENTER/SOUTH)
/// and the ported <see cref="Compiere.Swing.Layout.GridBagLayout"/> for the simple tab's grid (the Java <c>GridBagConstraints</c> map to
/// the cell coordinates, the <c>Insets</c> to <see cref="Control.Margin"/>, the anchor to
/// <see cref="Control.Anchor"/>). <c>Box.createHorizontalStrut</c>/<c>createVerticalStrut</c> →
/// <see cref="Panel"/> spacers, <c>Box.createHorizontalBox</c> → a <see cref="Panel"/> holding the two range editors.
/// <c>Insets</c> → <see cref="Padding"/>, <c>Dimension</c> → <see cref="Size"/>.</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>JToolBar</c> → <see cref="ToolStrip"/> hosting the same
/// <see cref="CButton"/> instances through <see cref="ToolStripControlHost"/>; <c>JScrollPane</c> →
/// <see cref="CScrollPane"/>; <c>JTabbedPane</c> → <see cref="CTabbedPane"/>; <c>JComboBox</c> →
/// <see cref="CComboBox"/>/<see cref="CComboBoxEditable"/>; <c>JTextField</c> → <see cref="CTextField"/>; <c>JLabel</c> →
/// <see cref="CLabel"/>; <c>JTable</c> → the ported <see cref="CTable"/> (the adaptive subclass below); <c>Icon</c> →
/// <see cref="Image"/>.</item>
/// <item><c>TableModel</c>/<c>DefaultTableModel</c> → the grid's own rows and cells; <c>getValueAt</c>/<c>setValueAt</c> →
/// <see cref="DataGridViewRow"/> cells; <c>getRowCount</c> → <see cref="DataGridView.Rows"/>. The seven advanced-table
/// columns are built once with <see cref="DataGridViewComboBoxColumn"/> (And/Or, brackets, column, operator) and
/// <see cref="DataGridViewTextBoxColumn"/> (the two value columns), which is the port's expression of Java's
/// <c>JComboBox</c> cell editors; Java's <c>FindCellEditor</c>, <c>FindValueEditor</c> and <c>FindValueRenderer</c> are
/// <b>ported in another wave</b> and are therefore not referenced here (the native grid editors replace them — see the
/// gaps).</item>
/// <item><c>TableCellRenderer</c>/<c>ProxyRenderer</c>: a <see cref="DataGridView"/> cannot host an arbitrary renderer, so
/// the nested <see cref="ProxyRenderer"/> keeps the Java contract on the port's renderer marker interface and starts the
/// edit from the cell-entered handler (its Java purpose); the visual rendering is the column's own cell style.</item>
/// <item><c>ListSelectionModel.SINGLE_SELECTION</c> → <see cref="DataGridView.MultiSelect"/> off;
/// <c>AUTO_RESIZE_ALL_COLUMNS</c> → explicit column widths (the port's <see cref="CTable"/> does not resize by mode);
/// <c>putClientProperty("terminateEditOnFocusLost")</c> has no WinForms counterpart and is a documented no-op.</item>
/// <item><c>InputMap</c>/<c>ActionMap</c>/<c>KeyStroke</c>/<c>AbstractAction</c> → <see cref="Keys"/> handling: the Java TAB /
/// SHIFT+TAB wrappers that kept the focus in the table are not needed, because a WinForms
/// <see cref="DataGridView"/> already keeps the focus on <c>Tab</c> navigation (documented gap); the action-map entries have
/// no counterpart.</item>
/// <item><c>ChangeListener</c> (<c>stateChanged</c>) → <see cref="StateChanged"/> called from the tab pane's
/// <see cref="TabControl.SelectedIndexChanged"/> event; <c>ActionListener</c> → <see cref="ActionPerformed"/>(command,
/// source) wired through <see cref="AppsAction.ActionListenerHandler"/> and .NET events; <c>WindowListener.windowClosing</c>
/// → <see cref="Form.FormClosing"/> calling <see cref="CmdCancel"/>; <c>DataStatusListener</c> →
/// <see cref="DataStatusChanged"/> with the ported <see cref="DataStatusEvent"/>; <c>CellEditorListener</c>
/// (<c>editingStopped</c>) → the grid's <see cref="DataGridView.CellValueChanged"/> event, which clears the value cells when
/// the column cell changes (the Java behaviour).</item>
/// <item><c>VEditor</c>/<c>VEditorFactory</c>/<c>VLookup</c>: <see cref="VLookup"/> is ported (same namespace) and is used
/// as the normal type; <b><see cref="VEditorFactory"/> is still being ported in the same editor wave</b> — it is named as a
/// normal type (no stubs) for <c>getEditor</c>/<c>getLabel</c>, and the simple tab's editors are exactly Java's.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c> →
/// <see cref="int"/>; <c>Boolean</c> → <see cref="bool"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>Hashtable&lt;Integer,GridField&gt;</c> → <see cref="Dictionary{TKey,TValue}"/>; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>Vector</c> → <see cref="List{T}"/>; <c>Arrays.sort</c> → <see cref="Array.Sort(Array)"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>Statement</c> → the ported prepared statement plus a
/// <see cref="DbDataReader"/>: <c>DB.createStatement()</c> has no counterpart, so the simple queries use
/// <c>DB.PrepareStatement(sql)</c> and <see cref="JdbcRead"/> for the 0-based ordinals; <c>DB.close(rs, stmt)</c> collapses
/// into <c>using</c> declarations. <c>PreparedStatement.cancel</c> is not used here (the field is only disposed).</item>
/// <item><c>Pattern.quote(SEGMENT_SEPARATOR)</c>/<c>String.split</c> → <see cref="Regex.Split(string,string)"/> with
/// <see cref="Regex.Escape(string)"/>; <c>Compiere.Util.Util.IsEmpty(name, true)</c> → <see cref="Compiere.Util.Util.IsEmpty(string?,bool)"/>;
/// <c>String.toUpperCase</c> → <see cref="string.ToUpperInvariant"/>.</item>
/// <item><c>ADialog.info/warn/error(WindowNo, parent, AD_Message, msg)</c> exists in the port only as the
/// <c>(WindowNo, parent, message)</c> overloads, so the Java "message plus detail" text is composed with
/// <see cref="WithDetail"/> before the call — the same user-visible text Java built.</item>
/// <item><c>Env.parseContext</c> is not ported; <see cref="ParseContext"/> is the behaviour-verbatim private copy the other
/// ported classes use (delete it once <c>Env</c> gains the member). <c>Env.WINDOW_FIND</c> becomes
/// <see cref="Info.WINDOW_FIND"/> (public in the ported <see cref="Info"/>).</item>
/// </list>
/// <para><b>Port gaps (documented, nothing faked):</b></para>
/// <list type="bullet">
/// <item><b><see cref="VEditorFactory"/> is not ported yet</b> (editor wave; <see cref="VLookup"/> already landed in this
/// namespace). The simple tab's editors are built through <see cref="VEditorFactory"/> exactly as in Java, so this file
/// compiles only together with that port.</item>
/// <item><c>FindCellEditor</c>/<c>FindValueEditor</c>/<c>FindValueRenderer</c> (same package, other wave) are replaced by
/// native <see cref="DataGridView"/> combo/text columns: the column, operator and bracket cells offer the same item lists
/// through <see cref="DataGridViewComboBoxColumn"/>, and the value cells are text cells whose value is parsed by
/// <see cref="ParseValue"/>/<see cref="ParseString"/> (Java's editors also parsed the entered text).</item>
/// <item><c>MiniTable</c>/<c>CTable</c> are not used for the advanced grid, as in Java (a plain <c>CTable</c> is): the
/// ported <see cref="CTable"/> is derived by the nested <see cref="AdvancedTable"/> only to reproduce the Java
/// <c>isCellEditable</c>, <c>columnMoved</c> and <c>columnMarginChanged</c> overrides.</item>
/// <item>The toolbar buttons use text instead of the Java GIF icons: the port's icon set (<see cref="AIcon"/>) has no
/// <c>Ignore24</c>/<c>Save24</c>/<c>New24</c>/<c>Delete24</c> glyphs, so images stay <see langword="null"/> (the same
/// visible outcome as a missing image file in Java) and the tooltips are set — documented, not faked.</item>
/// <item><c>fQueryName.getSelectedItem()</c> on the editable combo: Java's <c>JComboBox</c> can carry a non-item "tip"
/// object as its selected item, a WinForms <see cref="ComboBox"/> cannot, so <see cref="QueryNameValue"/> falls back to the
/// edited text (the same value Java's <c>toString()</c> produced) and the tip is kept in the control's text.</item>
/// <item>The <c>VEditor</c> action listeners Java removes in <c>dispose</c> were installed here as
/// <see cref="Control.KeyDown"/> lambdas that cannot be removed; nothing else is left registered after the dispose.</item>
/// </list>
/// </remarks>
public sealed class Find : CDialog, DataStatusListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -5064336990363669996L;

    /// <summary>Window/tab number used for the grid controller (Java <c>TABNO</c>).</summary>
    public const int TABNO = 99;

    /// <summary>Length of the fields on the first tab (Java <c>FIELDLENGTH</c>).</summary>
    public const int FIELDLENGTH = 20;

    /// <summary>Reference id for Yes/No (Java <c>AD_REFERENCE_ID_YESNO</c>).</summary>
    public const int AD_REFERENCE_ID_YESNO = 319;

    /// <summary>Index AndOr = 0 (Java <c>INDEX_ANDOR</c>).</summary>
    public const int INDEX_ANDOR = 0;

    /// <summary>Index LeftBracket = 1 (Java <c>INDEX_LEFTBRACKET</c>).</summary>
    public const int INDEX_LEFTBRACKET = 1;

    /// <summary>Index ColumnName = 2 (Java <c>INDEX_COLUMNNAME</c>).</summary>
    public const int INDEX_COLUMNNAME = 2;

    /// <summary>Index Operator = 3 (Java <c>INDEX_OPERATOR</c>).</summary>
    public const int INDEX_OPERATOR = 3;

    /// <summary>Index Value = 4 (Java <c>INDEX_VALUE</c>).</summary>
    public const int INDEX_VALUE = 4;

    /// <summary>Index Value2 = 5 (Java <c>INDEX_VALUE2</c>).</summary>
    public const int INDEX_VALUE2 = 5;

    /// <summary>Index RightBracket = 6 (Java <c>INDEX_RIGHTBRACKET</c>).</summary>
    public const int INDEX_RIGHTBRACKET = 6;

    /// <summary>Field separator of the stored user-query code (Java <c>FIELD_SEPARATOR</c>).</summary>
    private const string FIELD_SEPARATOR = "<^>";

    /// <summary>Segment separator of the stored user-query code (Java <c>SEGMENT_SEPARATOR</c>).</summary>
    private const string SEGMENT_SEPARATOR = "<~>";

    /// <summary>
    /// "M_Product_Category_ID" column name (Java <c>MProduct.COLUMNNAME_M_Product_Category_ID</c>; the ported
    /// <see cref="MProduct"/> does not carry the generated column constants, so the value is repeated here — reported gap).
    /// </summary>
    private const string COLUMNNAME_M_Product_Category_ID = "M_Product_Category_ID";

    /// <summary>Logger (Java <c>log = CLogger.getCLogger(Find.class)</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(Find));

    /// <summary>Target window number (Java <c>m_targetWindowNo</c>).</summary>
    private int m_targetWindowNo;

    /// <summary>Tab id used for the user queries (Java <c>m_AD_Tab_ID</c>; red1's new field for UserQuery [ 1798539 ]).</summary>
    private int m_AD_Tab_ID;

    /// <summary>Table id (Java <c>m_AD_Table_ID</c>).</summary>
    private int m_AD_Table_ID;

    /// <summary>Table name (Java <c>m_tableName</c>).</summary>
    private readonly string m_tableName;

    /// <summary>Extended where clause (Java <c>m_whereExtended</c>).</summary>
    private readonly string m_whereExtended;

    /// <summary>Search fields (Java <c>m_findFields</c>).</summary>
    private readonly GridField[] m_findFields;

    /// <summary>Resulting query (Java <c>m_query</c>).</summary>
    private MQuery? m_query;

    /// <summary>Whether the dialog was cancelled (Java <c>m_isCancel</c>; teo_sarca [ 1708717 ]).</summary>
    private bool m_isCancel;

    /// <summary>Number of records (Java <c>m_total</c>).</summary>
    private int m_total;

    /// <summary>The statement of the record count (Java <c>m_pstmt</c>).</summary>
    private SqlStatement? m_pstmt;

    /// <summary>Whether the target has a Value column (Java <c>hasValue</c>).</summary>
    private bool hasValue;

    /// <summary>Whether the target has a DocumentNo column (Java <c>hasDocNo</c>).</summary>
    private bool hasDocNo;

    /// <summary>Whether the target has a Name column (Java <c>hasName</c>).</summary>
    private bool hasName;

    /// <summary>Whether the target has a Description column (Java <c>hasDescription</c>).</summary>
    private bool hasDescription;

    /// <summary>Line of the simple content grid (Java <c>m_sLine</c>, initialised to 6).</summary>
    private int m_sLine = 6;

    /// <summary>List of the simple-tab editors (Java <c>m_sEditors</c>).</summary>
    private readonly List<VEditor?> m_sEditors = new();

    /// <summary>List of the second range editors (Java <c>m_sEditors2</c>; #221).</summary>
    private readonly List<VEditor?> m_sEditors2 = new();

    /// <summary>Target fields keyed by <c>AD_Column_ID</c> (Java <c>m_targetFields</c>).</summary>
    private Dictionary<int, GridField>? m_targetFields = new();

    /// <summary>Search messages using translation: "last query" (Java <c>m_sLast</c>).</summary>
    private readonly string m_sLast;

    /// <summary>Search messages using translation: "new query" (Java <c>m_sNew</c>).</summary>
    private readonly string m_sNew;

    /// <summary>Text to display in the query-name combo box (Java <c>m_sTipText</c>).</summary>
    private readonly string m_sTipText;

    /// <summary>Tool-tip text of the query-name combo box (Java <c>m_sToolTipText</c>).</summary>
    private readonly string m_sToolTipText;

    /// <summary>Whether the simple fields are laid out as pairs (Java <c>isPair</c>).</summary>
    private bool isPair;

    /// <summary>Whether the simple fields use two columns (Java <c>isTwoColumns</c>).</summary>
    private bool isTwoColumns;

    /// <summary>Whether the dispose clean-up already ran.</summary>
    private bool m_disposed;

    /// <summary>The south panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar statusBar = new();

    /// <summary>The tabbed pane (Java <c>tabbedPane</c>).</summary>
    private readonly CTabbedPane tabbedPane = new();

    /// <summary>The advanced panel (Java <c>advancedPanel</c>).</summary>
    private readonly CPanel advancedPanel = new();

    /// <summary>The advanced confirm panel (Java <c>confirmPanelA</c>).</summary>
    private readonly ConfirmPanel confirmPanelA = new(true, true, false, false, false, false, true);

    /// <summary>The "ignore" button (Java <c>bIgnore</c>).</summary>
    private CButton bIgnore = new();

    /// <summary>The toolbar of the advanced tab (Java <c>toolBar</c>, a <c>JToolBar</c>).</summary>
    private readonly ToolStrip toolBar = new();

    /// <summary>The editable query-name combo box (Java <c>fQueryName</c>).</summary>
    private readonly CComboBoxEditable fQueryName = new();

    /// <summary>The save button (Java <c>bSave</c>).</summary>
    private CButton bSave = new();

    /// <summary>The new button (Java <c>bNew</c>).</summary>
    private CButton bNew = new();

    /// <summary>The delete button (Java <c>bDelete</c>).</summary>
    private CButton bDelete = new();

    /// <summary>The simple confirm panel (Java <c>confirmPanelS</c>).</summary>
    private readonly ConfirmPanel confirmPanelS = new(true);

    /// <summary>The simple panel (Java <c>simplePanel</c>).</summary>
    private readonly CPanel simplePanel = new();

    /// <summary>The simple content grid (Java <c>scontentPanel</c>, laid out with <c>GridBagLayout</c>; the port uses a
    /// <see cref="Compiere.Swing.Layout.GridBagLayout"/>).</summary>
    private readonly CPanel scontentPanel = new();

    /// <summary>The GridBagLayout of the simple tab (Java <c>scontentLayout</c>).</summary>
    private Compiere.Swing.Layout.GridBagLayout scontentLayout = new();

    /// <summary>The value label (Java <c>valueLabel</c>).</summary>
    private readonly CLabel valueLabel = new();

    /// <summary>The name label (Java <c>nameLabel</c>).</summary>
    private readonly CLabel nameLabel = new();

    /// <summary>The description label (Java <c>descriptionLabel</c>).</summary>
    private readonly CLabel descriptionLabel = new();

    /// <summary>The value field (Java <c>valueField</c>).</summary>
    private readonly CTextField valueField = new();

    /// <summary>The name field (Java <c>nameField</c>).</summary>
    private readonly CTextField nameField = new();

    /// <summary>The description field (Java <c>descriptionField</c>).</summary>
    private readonly CTextField descriptionField = new();

    /// <summary>The document-number label (Java <c>docNoLabel</c>).</summary>
    private readonly CLabel docNoLabel = new();

    /// <summary>The document-number field (Java <c>docNoField</c>).</summary>
    private readonly CTextField docNoField = new();

    /// <summary>The east spacer (Java <c>spaceE</c>).</summary>
    private Control spaceE = new Panel { Size = new Size(8, 8) };

    /// <summary>The north spacer (Java <c>spaceN</c>).</summary>
    private Control spaceN = new Panel { Size = new Size(8, 8) };

    /// <summary>The west spacer (Java <c>spaceW</c>).</summary>
    private Control spaceW = new Panel { Size = new Size(8, 8) };

    /// <summary>The south spacer (Java <c>spaceS</c>).</summary>
    private Control spaceS = new Panel { Size = new Size(8, 8) };

    /// <summary>The scroll pane around the advanced grid (Java <c>advancedScrollPane</c>).</summary>
    private readonly CScrollPane advancedScrollPane = new();

    /// <summary>The advanced grid (Java <c>advancedTable</c>, an anonymous <c>CTable</c> subclass).</summary>
    private readonly AdvancedTable advancedTable;

    /// <summary>The advanced-search columns (Java <c>columns</c>, public).</summary>
    public CComboBox? columns;

    /// <summary>The advanced-search operators (Java <c>operators</c>, public).</summary>
    public CComboBox? operators;

    /// <summary>The user queries of the tab (Java <c>userQueries</c>).</summary>
    private MUserQuery[]? userQueries;

    /// <summary>The column value/name pairs (Java <c>columnValueNamePairs</c>).</summary>
    private ValueNamePair[]? columnValueNamePairs;

    /// <summary>The left-bracket combo box (Java <c>leftBrackets</c>).</summary>
    private CComboBox? leftBrackets;

    /// <summary>The right-bracket combo box (Java <c>rightBrackets</c>).</summary>
    private CComboBox? rightBrackets;

    /// <summary>The and/or combo box (Java <c>andOr</c>).</summary>
    private CComboBox? andOr;

    /// <summary>The tooltip provider of the query-name combo box (a WinForms control has no tooltip property of its own).</summary>
    private readonly ToolTip m_queryNameToolTip = new();

    /// <summary>The tooltip provider of the simple-tab grid (a WinForms panel has no tooltip property of its own).</summary>
    private readonly ToolTip m_scontentToolTip = new();

    /// <summary>The renderer that starts the edit when a cell gets the focus (Java <c>ProxyRenderer</c>).</summary>
    private readonly ProxyRenderer proxyRenderer;

    /// <summary>
    /// Find constructor (Java <c>Find(Frame, int, String, int, int, String, String, GridField[], int)</c>).
    /// </summary>
    /// <param name="owner">dialog owner.</param>
    /// <param name="targetWindowNo">window number of the target window.</param>
    /// <param name="title">window title.</param>
    /// <param name="AD_Tab_ID">target tab id (used by the user queries).</param>
    /// <param name="AD_Table_ID">target table id.</param>
    /// <param name="tableName">target table name.</param>
    /// <param name="whereExtended">extended where clause.</param>
    /// <param name="findFields">the fields to search.</param>
    /// <param name="minRecords">minimum number of records.</param>
    public Find(Form? owner, int targetWindowNo, string? title, int AD_Tab_ID,
        int AD_Table_ID, string tableName, string whereExtended,
        GridField[] findFields, int minRecords)
        : base(owner, Msg.GetMsg(Env.GetCtx(), "Find") + ": " + title, true)
    {
        log.Info(title ?? string.Empty);
        //
        m_targetWindowNo = targetWindowNo;
        m_AD_Tab_ID = AD_Tab_ID;    //  red1's new field for UserQuery [ 1798539 ]
        m_AD_Table_ID = AD_Table_ID;
        m_tableName = tableName;
        m_whereExtended = whereExtended;
        m_findFields = findFields;
        m_sLast = "** " + Msg.GetMsg(Env.GetCtx(), "Last Query") + " **";
        m_sNew = "** " + Msg.GetMsg(Env.GetCtx(), "New Query") + " **";
        m_sTipText = "<" + Msg.GetMsg(Env.GetCtx(), "SelectOrEnterQueryName") + ">";
        m_sToolTipText = Msg.GetMsg(Env.GetCtx(), "SelectOrEnterQueryNameToolTip");
        //
        advancedTable = new AdvancedTable(this);
        proxyRenderer = new ProxyRenderer(this);
        //
        m_query = new MQuery(tableName);
        m_query.AddRestriction(ParseContext(Env.GetCtx(), m_targetWindowNo, whereExtended, false));
        //  Required for column validation
        Env.SetContext(Env.GetCtx(), m_targetWindowNo, "Find_Table_ID", m_AD_Table_ID);
        //  Context for the Advanced Search Grid is WINDOW_FIND
        Env.SetContext(Env.GetCtx(), Info.WINDOW_FIND, "Find_Table_ID", m_AD_Table_ID);
        //
        try
        {
            JbInit();
            InitFind();
            if (m_total < minRecords)
            {
                Dispose();
                return;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "Find", e);
        }

        //
        AcceptButton = confirmPanelS.GetOKButton();
        //  Java: AEnv.showCenterWindow(owner, this)
        AEnv.PositionCenterScreen(this);
        if (ModalMode)
        {
            _ = ShowDialog(owner);
        }
        else
        {
            AEnv.ShowWindow(this);
        }
    }   //  Find

    /// <summary>
    /// Static initialisation of the dialog controls (Java <c>jbInit</c>).
    /// </summary>
    /// <remarks>The Java body throws <see cref="Exception"/>; the ported constructors do not, so the method has no
    /// <c>throws</c> clause and the caller keeps its <c>try/catch</c>, as Java did.</remarks>
    private void JbInit()
    {
        //  Java: Box.createHorizontalStrut(8)/createVerticalStrut(8)
        spaceE = new Panel { Size = new Size(8, 8) };
        spaceN = new Panel { Size = new Size(8, 8) };
        spaceW = new Panel { Size = new Size(8, 8) };
        spaceS = new Panel { Size = new Size(8, 8) };
        //
        bIgnore = new CButton();
        bIgnore.Size = new Size(24, 24);
        bIgnore.Margin = new Padding(2, 2, 2, 2);
        bIgnore.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Ignore");
        bIgnore.Click += (_, _) => ActionPerformed(string.Empty, bIgnore);
        //
        m_queryNameToolTip.SetToolTip(fQueryName, m_sToolTipText);
        fQueryName.DropDownStyle = ComboBoxStyle.DropDown;   //  Java: setEditable(true)
        fQueryName.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, fQueryName);
        fQueryName.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                ActionPerformed(string.Empty, fQueryName);
            }
        };
        fQueryName.GotFocus += (_, _) =>
        {
            //  fQueryName received the focus - delete the tip text so the user can type without having to delete the tip.
            if (fQueryName.SelectedIndex < 0)
            {
                if (fQueryName.SelectedItem is null || QueryNameValue.Equals(m_sTipText, StringComparison.Ordinal))
                {
                    fQueryName.SelectedIndex = -1;
                    fQueryName.Text = string.Empty;
                }
            }
        };
        fQueryName.LostFocus += (_, _) =>
        {
            //  fQueryName lost the focus. If the field is blank, replace the tip text.
            if (string.IsNullOrEmpty(fQueryName.Text))
            {
                fQueryName.Text = m_sTipText;
            }
        };
        //
        bSave = new CButton();
        bSave.Size = new Size(24, 24);
        bSave.Margin = new Padding(2, 2, 2, 2);
        bSave.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Save");
        bSave.Click += (_, _) => ActionPerformed(string.Empty, bSave);
        //
        bNew = new CButton();
        bNew.Size = new Size(24, 24);
        bNew.Margin = new Padding(2, 2, 2, 2);
        bNew.ToolTipText = Msg.GetMsg(Env.GetCtx(), "New");
        bNew.Click += (_, _) => ActionPerformed(string.Empty, bNew);
        //
        bDelete = new CButton();
        bDelete.Size = new Size(24, 24);
        bDelete.Margin = new Padding(2, 2, 2, 2);
        bDelete.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Delete");
        bDelete.Click += (_, _) => ActionPerformed(string.Empty, bDelete);
        //
        valueLabel.SetLabelFor(valueField);
        valueLabel.Text = Msg.Translate(Env.GetCtx(), "Value");
        nameLabel.SetLabelFor(nameField);
        nameLabel.Text = Msg.Translate(Env.GetCtx(), "Name");
        descriptionLabel.SetLabelFor(descriptionField);
        descriptionLabel.Text = Msg.Translate(Env.GetCtx(), "Description");
        valueField.Text = "%";
        valueField.SetColumns(FIELDLENGTH);
        nameField.Text = "%";
        nameField.SetColumns(FIELDLENGTH);
        descriptionField.Text = "%";
        descriptionField.SetColumns(FIELDLENGTH);
        m_scontentToolTip.SetToolTip(scontentPanel, Msg.GetMsg(Env.GetCtx(), "FindTip"));
        docNoLabel.SetLabelFor(docNoField);
        docNoLabel.Text = Msg.Translate(Env.GetCtx(), "DocumentNo");
        docNoField.Text = "%";
        docNoField.SetColumns(FIELDLENGTH);
        advancedScrollPane.MinimumSize = new Size(540, 410);	//	A WinForms control's PreferredSize is read-only.
        //
        //	Java: southPanel with the status bar at BorderLayout.SOUTH.
        var southLayout = new Compiere.Swing.Layout.BorderLayout();
        southPanel.SetLayout(southLayout);
        southLayout.Add(southPanel, statusBar, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //
        //  scontentPanel: Java's GridBagLayout grid (gridx/gridy/insets/anchor) — see the AddSimple calls below.
        //	scontentPanel: Java's GridBagLayout grid (Find.java:443-471) — labels NORTHEAST/NONE, editors WEST/HORIZONTAL, spacers
        //	CENTER/NONE with the Java coordinates and insets (see the AddSimple calls below).
        scontentLayout = new Compiere.Swing.Layout.GridBagLayout();
        scontentPanel.SetLayout(scontentLayout);
        //
        //	Java (Find.java:444-445): simplePanel BorderLayout — scontentPanel CENTER, confirmPanelS SOUTH.
        var simpleLayout = new Compiere.Swing.Layout.BorderLayout();
        simplePanel.SetLayout(simpleLayout);
        simpleLayout.Add(simplePanel, scontentPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        simpleLayout.Add(simplePanel, confirmPanelS, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //
        //	Java (Find.java:490 + southLayout): the content pane is a BorderLayout — tabbedPane CENTER, southPanel SOUTH.
        var rootLayout = new Compiere.Swing.Layout.BorderLayout();
        var rootPanel = new CPanel { Dock = DockStyle.Fill };
        rootPanel.SetLayout(rootLayout);
        Controls.Add(rootPanel);
        rootLayout.Add(rootPanel, tabbedPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        rootLayout.Add(rootPanel, southPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);

        //	Java pack()s the dialog from its preferred sizes (advanced pane 540x410 + confirm panel + status bar). The port sets the
        //	same resulting client size explicitly; without it WinForms used its 300x300 default and the panels were squeezed.
        ClientSize = new Size(640, 520);
        MinimumSize = new Size(560, 460);
        StartPosition = FormStartPosition.CenterParent;

        //  tabbedPane: simple and advanced tabs.
        tabbedPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Find"), null, simplePanel, null, 0);
        tabbedPane.SelectedIndexChanged += (_, _) => StateChanged(EventArgs.Empty);
        //
        //  toolBar: Java hosts the buttons and the query-name combo box in a JToolBar.
        toolBar.GripStyle = ToolStripGripStyle.Hidden;
        toolBar.Items.Add(new ToolStripControlHost(bIgnore));
        toolBar.Items.Add(new ToolStripSeparator());
        toolBar.Items.Add(new ToolStripControlHost(bNew));
        toolBar.Items.Add(new ToolStripControlHost(bDelete));
        toolBar.Items.Add(new ToolStripControlHost(fQueryName));
        toolBar.Items.Add(new ToolStripControlHost(bSave));
        //
        //	Java (Find.java:482-484): advancedPanel BorderLayout — toolBar NORTH, the advanced table CENTER, confirmPanelA SOUTH.
        var advancedLayout = new Compiere.Swing.Layout.BorderLayout();
        advancedPanel.SetLayout(advancedLayout);
        advancedLayout.Add(advancedPanel, toolBar, Compiere.Swing.Layout.BorderLayout.NORTH);
        advancedLayout.Add(advancedPanel, advancedScrollPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        advancedLayout.Add(advancedPanel, confirmPanelA, Compiere.Swing.Layout.BorderLayout.SOUTH);
        advancedScrollPane.GetViewport().Controls.Add(advancedTable);
        advancedTable.Dock = DockStyle.Fill;
        //
        tabbedPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Advanced"), null, advancedPanel, null, 1);
        //
        //
        confirmPanelA.AddActionListener(ActionPerformed);
        confirmPanelS.AddActionListener(ActionPerformed);
        //
        var b = ConfirmPanel.CreateNewButton(true);
        confirmPanelS.AddComponent(b);
        b.Click += (_, _) => ActionPerformed(ConfirmPanel.A_NEW, b);
        //  teo_sarca [ 1670847 ] Find dialog: closing and cancelling need the same functionality.
        //	Java's windowClosing (Find.java:499-502) called cmd_cancel only for a user-initiated close; the OK path called dispose(),
        //	which left the query alone. A WinForms FormClosing also runs when the OK path disposes the dialog, and cancelling there threw
        //	away the query the user had just built — the window then re-opened the Find dialog instead of showing records.
        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                CmdCancel();
            }
        };
    }   //  jbInit

    /// <summary>
    /// Adds a control to the simple-tab grid at a Java <c>GridBagConstraints</c> position (gridx/gridy) with the Java insets
    /// as margin.
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="x">the gridx coordinate.</param>
    /// <param name="y">the gridy coordinate.</param>
    /// <param name="margin">the insets as a margin.</param>
    /// <param name="fill">whether the control stretches horizontally (Java's <c>HORIZONTAL</c> fill).</param>
    private void AddSimple(Control control, int x, int y, Padding insets, bool fill)
    {
        //	Java Find.java: labels NORTHEAST/NONE, editors WEST/HORIZONTAL; the spacers are added with CENTER/NONE.
        var constraints = new Compiere.Swing.Layout.GridBagConstraints(x, y, 1, 1, 0.0, 0.0,
            fill ? Compiere.Swing.Layout.GridBagConstraints.WEST : Compiere.Swing.Layout.GridBagConstraints.NORTHEAST,
            fill ? Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL : Compiere.Swing.Layout.GridBagConstraints.NONE,
            insets, 0, 0);
        scontentLayout.Add(scontentPanel, control, constraints);
    }

    /// <summary>Whether the target has a Value/DocumentNo/Name/Description column: the Java meta flags are not used and the
    /// columns are discovered from the find fields instead (the commented-out Java code did the same).</summary>
    /// <param name="columnName">the column name.</param>
    private void NoteSimpleColumn(string? columnName)
    {
        if (string.Equals(columnName, "Value", StringComparison.Ordinal))
        {
            hasValue = true;
        }
        else if (string.Equals(columnName, "Name", StringComparison.Ordinal))
        {
            hasName = true;
        }
        else if (string.Equals(columnName, "DocumentNo", StringComparison.Ordinal))
        {
            hasDocNo = true;
        }
        else if (string.Equals(columnName, "Description", StringComparison.Ordinal))
        {
            hasDescription = true;
        }
    }

    /// <summary>
    /// Dynamic init: sets up the grid controller from the target tab's fields (Java <c>initFind</c>).
    /// </summary>
    private void InitFind()
    {
        log.Config("");

        //  Get info from the target tab
        var parameterNo = 0;
        for (var i = 0; i < m_findFields.Length; i++)
        {
            var field = m_findFields[i];
            if (field.IsSelectionColumn())
            {
                parameterNo++;
            }
        }

        if (parameterNo >= 7)
        {
            isTwoColumns = true;
        }

        //  Get info from the target tab
        for (var i = 0; i < m_findFields.Length; i++)
        {
            var mField = m_findFields[i];

            //  Make Yes-No searchable as a list
            if (mField.GetVO().displayType == DisplayType.YesNo)
            {
                var vo = mField.GetVO();
                var ynvo = vo.Clone(vo.ctx, vo.WindowNo, vo.TabNo, vo.AD_Window_ID, vo.AD_Tab_ID, vo.tabReadOnly);
                ynvo.IsDisplayed = true;
                ynvo.displayType = DisplayType.List;
                ynvo.AD_Reference_Value_ID = AD_REFERENCE_ID_YESNO;

                ynvo.lookupInfo = MLookupFactory.GetLookupInfo(ynvo.ctx, ynvo.WindowNo, ynvo.AD_Column_ID,
                    ynvo.displayType, Env.GetLanguage(ynvo.ctx), ynvo.ColumnName, ynvo.AD_Reference_Value_ID,
                    ynvo.IsParent, ynvo.ValidationCode);
                if (ynvo.lookupInfo is not null)
                {
                    ynvo.lookupInfo.InfoFactoryClass = ynvo.InfoFactoryClass;
                }

                var ynfield = new GridField(ynvo);

                //  Replace the original field by the YN List field
                m_findFields[i] = ynfield;
                mField = ynfield;
            }

            //  Make buttons searchable
            if (mField.GetVO().displayType == DisplayType.Button)
            {
                var vo = mField.GetVO();
                if (vo.AD_Reference_Value_ID > 0)
                {
                    var postedvo = vo.Clone(vo.ctx, vo.WindowNo, vo.TabNo, vo.AD_Window_ID, vo.AD_Tab_ID,
                        vo.tabReadOnly);
                    postedvo.IsDisplayed = true;
                    postedvo.displayType = DisplayType.List;

                    postedvo.lookupInfo = MLookupFactory.GetLookupInfo(postedvo.ctx, postedvo.WindowNo,
                        postedvo.AD_Column_ID, postedvo.displayType, Env.GetLanguage(postedvo.ctx),
                        postedvo.ColumnName, postedvo.AD_Reference_Value_ID, postedvo.IsParent,
                        postedvo.ValidationCode);
                    if (postedvo.lookupInfo is not null)
                    {
                        postedvo.lookupInfo.InfoFactoryClass = postedvo.InfoFactoryClass;
                    }

                    var postedfield = new GridField(postedvo);

                    //  Replace the original field by the Posted List field
                    m_findFields[i] = postedfield;
                    mField = postedfield;
                }
            }

            NoteSimpleColumn(mField.GetColumnName());

            if (mField.IsSelectionColumn())
            {
                AddSelectionColumn(mField);
                isPair = !isPair;
            }

            //  Target fields
            if (m_targetFields is not null)
            {
                m_targetFields[mField.GetAD_Column_ID()] = mField;
            }
        }   //  for all target tab fields

        //  Disable simple query fields
        valueLabel.Visible = hasValue;
        valueField.Visible = hasValue;
        if (hasValue)
        {
            AddEnterAction(valueField);
        }

        docNoLabel.Visible = hasDocNo;
        docNoField.Visible = hasDocNo;
        if (hasDocNo)
        {
            AddEnterAction(docNoField);
        }

        nameLabel.Visible = hasName;
        nameField.Visible = hasName;
        if (hasName)
        {
            AddEnterAction(nameField);
        }

        descriptionLabel.Visible = hasDescription;
        descriptionField.Visible = hasDescription;
        if (hasDescription)
        {
            AddEnterAction(descriptionField);
        }

        //  Get total
        m_total = GetNoOfRecords(null, false);
        SetStatusDB(m_total);
        statusBar.SetStatusLine("");

        //  Better labels for OK/Cancel
        confirmPanelA.GetOKButton().ToolTipText = Msg.GetMsg(Env.GetCtx(), "QueryEnter");
        confirmPanelA.GetCancelButton().ToolTipText = Msg.GetMsg(Env.GetCtx(), "QueryCancel");
        confirmPanelS.GetOKButton().ToolTipText = Msg.GetMsg(Env.GetCtx(), "QueryEnter");
        confirmPanelS.GetCancelButton().ToolTipText = Msg.GetMsg(Env.GetCtx(), "QueryCancel");
    }   //  initFind

    /// <summary>Installs the ENTER action on a text field (Java's <c>addActionListener</c> on a <c>JTextField</c>).</summary>
    /// <param name="field">the field.</param>
    private void AddEnterAction(CTextField field)
    {
        field.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActionPerformed(string.Empty, field);
            }
        };
    }

    /// <summary>
    /// Adds a selection column to the first tab (Java <c>addSelectionColumn</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    private void AddSelectionColumn(GridField mField)
    {
        log.Config(mField.GetHeader());
        var displayLength = mField.GetDisplayLength();
        if (displayLength > FIELDLENGTH)
        {
            mField.SetDisplayLength(FIELDLENGTH);
        }
        else
        {
            displayLength = 0;
        }

        //  Editor
        VEditor? editor;
        VEditor? editor2 = null;    //  #221
        CLabel? label;
        if (mField.IsLookup())
        {
            var lookup = mField.GetLookup();
            var vl = new VLookup(mField.GetColumnName(), false, false, true, lookup);
            //  Setting mField to avoid the NPE
            vl.SetField(mField);

            vl.SetName(mField.GetColumnName());
            editor = vl;

            //
            if (displayLength > 0)      //  set it back
            {
                mField.SetDisplayLength(displayLength);
            }

            //
            label = VEditorFactory.GetLabel(mField);
            //  m_sLine++;
            int lpos = 1;
            int fpos = 2;

            if (isTwoColumns)
            {
                if (!isPair)
                {
                    lpos = 1;
                    fpos = 2;
                    m_sLine++;
                }
                else
                {
                    lpos = 3;
                    fpos = 4;
                }
            }
            else
            {
                lpos = 1;
                fpos = 2;
                m_sLine++;
            }

            if (label is not null)  //  may be null for Y/N
            {
                AddSimple(label, lpos, m_sLine, new Padding(5, 7, 5, 5), false);
            }

            AddSimple((Control)editor!, fpos, m_sLine, new Padding(0, 5, 5, 5), true);
        }
        else
        {
            if (mField.IsRangeLookup())
            {
                var box = new Panel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
                editor = VEditorFactory.GetEditor(mField, false);
                label = VEditorFactory.GetLabel(mField);
                if (editor is not null)
                {
                    editor.SetMandatory(false);
                    editor.SetReadWrite(true);
                }

                if (editor is not null)
                {
                    box.Controls.Add((Control)editor);
                }

                editor2 = VEditorFactory.GetEditor(mField, false);  //  #221
                if (editor2 is not null)
                {
                    editor2.SetMandatory(false);
                    editor2.SetReadWrite(true);
                }

                if (editor2 is CTextField textField2)
                {
                    AddEnterAction(textField2);
                }

                var separator = new CLabel(" - ");
                box.Controls.Add(separator);
                if (editor2 is not null)
                {
                    box.Controls.Add((Control)editor2);
                }
                //  Layout the three controls horizontally, as the Java Box did.
                var x = 0;
                foreach (Control boxed in box.Controls)
                {
                    boxed.Location = new Point(x, 0);
                    x += boxed.PreferredSize.Width;
                }

                box.Size = new Size(x, ((Control)editor!).PreferredSize.Height);
                if (displayLength > 0)      //  set it back
                {
                    mField.SetDisplayLength(displayLength);
                }

                int lpos = 1;
                int fpos = 2;
                if (isTwoColumns)
                {
                    if (!isPair)
                    {
                        lpos = 1;
                        fpos = 2;
                        m_sLine++;
                    }
                    else
                    {
                        lpos = 3;
                        fpos = 4;
                    }
                }
                else
                {
                    lpos = 1;
                    fpos = 2;
                    m_sLine++;
                }

                if (label is not null)  //  may be null for Y/N
                {
                    AddSimple(label, lpos, m_sLine, new Padding(5, 7, 5, 5), false);
                }

                AddSimple(box, fpos, m_sLine, new Padding(0, 5, 5, 5), true);
            }
            else
            {
                editor = VEditorFactory.GetEditor(mField, false);
                if (editor is not null)
                {
                    editor.SetMandatory(false);
                    editor.SetReadWrite(true);
                }

                label = VEditorFactory.GetLabel(mField);
                //
                if (displayLength > 0)      //  set it back
                {
                    mField.SetDisplayLength(displayLength);
                }

                int lpos = 1;
                int fpos = 2;
                if (isTwoColumns)
                {
                    if (!isPair)
                    {
                        lpos = 1;
                        fpos = 2;
                        m_sLine++;
                    }
                    else
                    {
                        lpos = 3;
                        fpos = 4;
                    }
                }
                else
                {
                    lpos = 1;
                    fpos = 2;
                    m_sLine++;
                }

                //
                label = VEditorFactory.GetLabel(mField);

                //  m_sLine++;
                if (label is not null)  //  may be null for Y/N
                {
                    AddSimple(label, lpos, m_sLine, new Padding(5, 7, 5, 5), false);
                }

                AddSimple((Control)editor!, fpos, m_sLine, new Padding(0, 5, 5, 5), true);
            }
        }

        //  Add the action listener to custom text fields - teo_sarca [ 1709292 ]
        if (editor is CTextField textField)
        {
            AddEnterAction(textField);
        }

        m_sEditors.Add(editor);
        m_sEditors2.Add(editor2);   //  #221
    }   //  addSelectionColumn

    /// <summary>
    /// Initialises the advanced find grid (Java <c>initFindAdvanced</c>).
    /// </summary>
    private void InitFindAdvanced()
    {
        log.Config("");
        //  Java: setModel(new DefaultTableModel(0, 7)) — the port keeps the seven columns and clears the rows.
        advancedTable.Rows.Clear();
        advancedTable.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        advancedTable.MultiSelect = false;  //  Java: SINGLE_SELECTION
        advancedTable.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        //  Java: putClientProperty("terminateEditOnFocusLost", TRUE) — no WinForms counterpart (documented gap).

        BuildAdvancedColumns();

        //  0 = Columns
        var items = new List<ValueNamePair>();
        for (var c = 0; c < m_findFields.Length; c++)
        {
            var field = m_findFields[c];
            var columnName = field.GetColumnName();
            var header = field.GetHeader();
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

            var pp = new ValueNamePair(columnName, header);
            items.Add(pp);
        }

        columnValueNamePairs = items.ToArray();
        Array.Sort(columnValueNamePairs);       //  sort alpha
        var pairs = columnValueNamePairs;
        var columnCombo = new CComboBox(pairs);
        columns = columnCombo;
        columnCombo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, columnCombo);
        SetComboItems(INDEX_COLUMNNAME, pairs);

        advancedTable.Columns[INDEX_COLUMNNAME].Width = 120;
        advancedTable.Columns[INDEX_COLUMNNAME].HeaderText = Msg.Translate(Env.GetCtx(), "AD_Column_ID");

        //  0 = And/Or
        andOr = new CComboBox(new object?[]
        {
            "", Msg.GetMsg(Env.GetCtx(), "AND"), Msg.GetMsg(Env.GetCtx(), "OR"),
        });
        var andOrCombo = andOr;
        andOrCombo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, andOrCombo);
        advancedTable.Columns[INDEX_ANDOR].Width = 45;
        advancedTable.Columns[INDEX_ANDOR].HeaderText = Msg.GetMsg(Env.GetCtx(), "And/Or");
        SetComboItems(INDEX_ANDOR, ComboItems(andOrCombo));

        //  1 = Left Bracket
        leftBrackets = new CComboBox(new object?[] { "", "(", "((", "(((" });
        var leftBracketCombo = leftBrackets;
        advancedTable.Columns[INDEX_LEFTBRACKET].Width = 25;
        advancedTable.Columns[INDEX_LEFTBRACKET].HeaderText = "(";
        SetComboItems(INDEX_LEFTBRACKET, ComboItems(leftBracketCombo));

        //  3 = Operators
        var operatorCombo = new CComboBox(MQuery.OPERATORS);
        operators = operatorCombo;
        operatorCombo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, operatorCombo);
        advancedTable.Columns[INDEX_OPERATOR].Width = 55;
        advancedTable.Columns[INDEX_OPERATOR].HeaderText = Msg.GetMsg(Env.GetCtx(), "Operator");
        SetComboItems(INDEX_OPERATOR, ComboItems(operatorCombo));

        //  4 = QueryValue
        advancedTable.Columns[INDEX_VALUE].Width = 120;
        advancedTable.Columns[INDEX_VALUE].HeaderText = Msg.GetMsg(Env.GetCtx(), "QueryValue");

        //  5 = QueryValue2
        advancedTable.Columns[INDEX_VALUE2].Width = 120;
        advancedTable.Columns[INDEX_VALUE2].HeaderText = Msg.GetMsg(Env.GetCtx(), "QueryValue2");

        //  6 = Right Bracket
        rightBrackets = new CComboBox(new object?[] { "", ")", "))", ")))" });
        var rightBracketCombo = rightBrackets;
        advancedTable.Columns[INDEX_RIGHTBRACKET].Width = 25;
        advancedTable.Columns[INDEX_RIGHTBRACKET].HeaderText = ")";
        SetComboItems(INDEX_RIGHTBRACKET, ComboItems(rightBracketCombo));

        //  Java: AutoCompletion.enable(columns)/enable(operators) were disabled (phib) because the auto-completion
        //  forced date fields to be entered twice — the port has no auto-completion on these combos either.

        //  user query
        RefreshUserQueries();
    }   //  initFindAdvanced

    /// <summary>Returns the items of a ported combo box as an object array (the port's <see cref="CComboBox"/> has no
    /// <c>getModel</c>).</summary>
    /// <param name="combo">the combo box.</param>
    /// <returns>the items.</returns>
    private static object?[] ComboItems(CComboBox combo)
    {
        var items = new object?[combo.GetItemCount()];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = combo.GetItemAt(i);
        }

        return items;
    }

    /// <summary>Fills a combo column's item list from the ported combo box the Java cell editor wrapped.</summary>
    /// <param name="index">the column index.</param>
    /// <param name="items">the items.</param>
    private void SetComboItems(int index, object?[]? items)
    {
        if (index < 0 || index >= advancedTable.Columns.Count || items is null)
        {
            return;
        }

        if (advancedTable.Columns[index] is DataGridViewComboBoxColumn comboColumn)
        {
            comboColumn.Items.Clear();
            foreach (var item in items)
            {
                if (item is not null)
                {
                    _ = comboColumn.Items.Add(item);
                }
            }
        }
    }

    /// <summary>
    /// Builds the seven advanced-search columns once (the port's equivalent of the Java
    /// <c>DefaultTableModel(0, 7)</c> plus its column model).
    /// </summary>
    private void BuildAdvancedColumns()
    {
        if (advancedTable.Columns.Count == 7)
        {
            return;
        }

        advancedTable.Columns.Clear();
        _ = advancedTable.Columns.Add(NewComboColumn());
        _ = advancedTable.Columns.Add(NewComboColumn());
        _ = advancedTable.Columns.Add(NewComboColumn());
        _ = advancedTable.Columns.Add(NewComboColumn());
        _ = advancedTable.Columns.Add(new DataGridViewTextBoxColumn());
        _ = advancedTable.Columns.Add(new DataGridViewTextBoxColumn());
        _ = advancedTable.Columns.Add(NewComboColumn());

        advancedTable.CellValueChanged += (_, e) =>
        {
            //  Java's CellEditorListener.editingStopped: a changed column name clears the two value cells of the row.
            if (e.ColumnIndex == INDEX_COLUMNNAME && e.RowIndex >= 0)
            {
                SetValueAt(null, e.RowIndex, INDEX_VALUE);
                SetValueAt(null, e.RowIndex, INDEX_VALUE2);
            }
        };
        //  The combo cells may hold values that are not in the item list after the items are refreshed; a DataGridView
        //  would otherwise show a modal error dialog for each one (Java's editors accepted those model values).
        advancedTable.DataError += (_, e) => e.ThrowException = false;

        //  Java: ProxyRenderer installed as the default renderer of the two value columns (setDefaultRenderer/setCellRenderer);
        //  the port registers it on the cell-entered notification of those columns instead (see ProxyRenderer).
        proxyRenderer.Register(advancedTable, INDEX_VALUE);
        proxyRenderer.Register(advancedTable, INDEX_VALUE2);
    }

    /// <summary>Creates one of the advanced grid's combo columns.</summary>
    /// <returns>the column.</returns>
    private static DataGridViewComboBoxColumn NewComboColumn()
        => new() { FlatStyle = FlatStyle.Flat, DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing };

    /// <summary>
    /// Disposes the dialog (Java's <c>dispose()</c> override): closes the count statement, clears the target fields and
    /// removes the controls.
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !m_disposed)
        {
            m_disposed = true;
            log.Config("");

            //  Find SQL
            m_pstmt?.Dispose();
            m_pstmt = null;

            //  Java removes the action listeners it added to custom text fields - teo_sarca [ 1709292 ]. The port installed
            //  KeyDown lambdas which cannot be removed; nothing else stays registered.
            m_sEditors.Clear();
            m_sEditors2.Clear();
            //  Target fields
            m_targetFields?.Clear();
            m_targetFields = null;
            //
            Controls.Clear();
        }

        base.Dispose(disposing);
    }   //  dispose

    /// <summary>
    /// Action listener of the dialog (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        log.Info(actionCommand);

        //
        if (actionCommand.Equals(ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            CmdCancel();
        }
        else if (actionCommand.Equals(ConfirmPanel.A_REFRESH, StringComparison.Ordinal))
        {
            CmdRefresh();
        }
        else if (actionCommand.Equals(ConfirmPanel.A_NEW, StringComparison.Ordinal))
        {
            m_query = MQuery.GetNoRecordQuery(m_tableName, true);
            m_total = 0;
            Dispose();
        }
        //
        else if (ReferenceEquals(source, bIgnore))
        {
            CmdIgnore();
        }
        else if (ReferenceEquals(source, bNew))
        {
            CmdNew();
        }
        else if (ReferenceEquals(source, bSave))
        {
            CmdSave(true);
        }
        else if (ReferenceEquals(source, bDelete))
        {
            CmdDelete();
        }
        //
        else if (ReferenceEquals(source, columns))
        {
            string? columnName = null;
            var selected = columns?.SelectedItem;
            if (selected is not null)
            {
                if (selected is ValueNamePair column)
                {
                    columnName = column.Value;
                }
                else
                {
                    columnName = selected.ToString();
                }
            }

            if (columnName is not null)
            {
                log.Config("Column: " + columnName);
                var operatorCombo = operators;
                if (operatorCombo is not null)
                {
                    if (columnName.EndsWith("_ID", StringComparison.Ordinal)
                        || columnName.EndsWith("_Acct", StringComparison.Ordinal))
                    {
                        operatorCombo.SetModel(MQuery.OPERATORS_ID);
                    }
                    else if (columnName.StartsWith("Is", StringComparison.Ordinal))
                    {
                        operatorCombo.SetModel(MQuery.OPERATORS_YN);
                    }
                    else
                    {
                        operatorCombo.SetModel(MQuery.OPERATORS);
                    }

                    SetComboItems(INDEX_OPERATOR, ComboItems(operatorCombo));
                }
            }
        }
        else if (ReferenceEquals(source, fQueryName))
        {
            //  fQueryName has changed.
            var index = fQueryName.SelectedIndex;
            if (index < 0)
            {
                if (fQueryName.SelectedItem is null || QueryNameValue.Equals(m_sTipText, StringComparison.Ordinal))
                {
                    return;
                }
            }
            else if (index == 0)
            {
                //  No query - wipe and start over.
                advancedTable.StopEditor(false);
                var cnt = advancedTable.Rows.Count;
                if (cnt > 0)
                {
                    advancedTable.Rows.Clear();
                    CmdNew();   //  No row - create one.
                }

                fQueryName.SelectedIndex = -1;
                fQueryName.Text = m_sTipText;
                _ = advancedTable.Focus();
            }
            else if (userQueries is not null && index - 1 >= 0 && index - 1 < userQueries.Length)
            {
                ParseUserQuery(userQueries[index - 1]);
            }
        }
        else    //  ConfirmPanel.A_OK and enter in the fields
        {
            if (ReferenceEquals(source, confirmPanelA.GetOKButton()))
            {
                CmdOkAdvanced();
            }
            else if (ReferenceEquals(source, confirmPanelS.GetOKButton()))
            {
                CmdOkSimple();
            }
            else if (source is CTextField && tabbedPane.SelectedIndex == 0)
            {
                CmdOkSimple();
            }
        }
    }   //  actionPerformed

    /// <summary>The currently selected/entered query name of the editable combo box (see the type remarks).</summary>
    private string QueryNameValue
    {
        get
        {
            var selected = fQueryName.SelectedItem?.ToString();
            return string.IsNullOrEmpty(selected) ? fQueryName.Text ?? string.Empty : selected;
        }
    }

    /// <summary>
    /// Codes the query parameters entered in the table into a string that can be saved in the database; the counterpart of
    /// <see cref="ParseUserQuery"/> (Java <c>codeUserQuery</c>).
    /// </summary>
    /// <returns>the coded query information.</returns>
    private StringBuilder CodeUserQuery()
    {
        advancedTable.StopEditor(true);

        m_query = new MQuery(m_tableName);
        m_query.AddRestriction(ParseContext(Env.GetCtx(), m_targetWindowNo, m_whereExtended, false));
        var code = new StringBuilder();
        var openBrackets = 0;
        for (var row = 0; row < advancedTable.Rows.Count; row++)
        {
            //  Column
            var column = GetValueAt(row, INDEX_COLUMNNAME);
            if (column is null)
            {
                continue;
            }

            var columnName = column is ValueNamePair pair ? pair.Value : column.ToString();
            if (columnName is null)
            {
                continue;
            }

            var infoName = column.ToString() ?? columnName;
            //
            var field = GetTargetMField(columnName);
            if (field is null)
            {
                continue;
            }

            var isProductCategoryField = IsProductCategoryField(field.GetAD_Column_ID());
            var columnSql = field.GetColumnSQL(false);

            var lBrackets = GetValueAt(row, INDEX_LEFTBRACKET) as string;
            if (lBrackets is not null)
            {
                openBrackets += lBrackets.Length;
            }

            var rBrackets = GetValueAt(row, INDEX_RIGHTBRACKET) as string;
            if (rBrackets is not null)
            {
                openBrackets -= rBrackets.Length;
            }

            var and = true;
            if (row > 0)
            {
                and = !string.Equals(GetValueAt(row, INDEX_ANDOR) as string, "OR", StringComparison.Ordinal);
            }

            //  Op
            var op = GetValueAt(row, INDEX_OPERATOR);
            if (op is null)
            {
                continue;
            }

            var opPair = op as ValueNamePair;
            var operatorValue = opPair?.Value ?? op.ToString() ?? string.Empty;

            //  Value  ******
            var value = GetValueAt(row, INDEX_VALUE);
            if (value is null)
            {
                if (MQuery.OPERATORS[MQuery.EQUAL_INDEX].Equals(op)
                    || MQuery.OPERATORS[MQuery.NOT_EQUAL_INDEX].Equals(op))
                {
                    m_query.AddRestriction(columnSql, operatorValue, null, infoName, null, and, openBrackets);

                    if (code.Length > 0)
                    {
                        _ = code.Append(SEGMENT_SEPARATOR);
                    }

                    _ = code.Append(columnName)
                        .Append(FIELD_SEPARATOR)
                        .Append(operatorValue)
                        .Append(FIELD_SEPARATOR)
                        .Append("")
                        .Append(FIELD_SEPARATOR)
                        .Append("")
                        .Append(FIELD_SEPARATOR)
                        .Append(and ? "AND" : "OR")
                        .Append(FIELD_SEPARATOR)
                        .Append(lBrackets ?? "")
                        .Append(FIELD_SEPARATOR)
                        .Append(rBrackets ?? "");
                }
                else
                {
                    continue;
                }
            }
            else
            {
                var parsedValue = ParseValue(field, value);
                if (parsedValue is null)
                {
                    continue;
                }

                var infoDisplay = value.ToString() ?? string.Empty;
                if (field.IsLookup())
                {
                    infoDisplay = field.GetLookup()?.GetDisplay(value) ?? infoDisplay;
                }
                else if (field.GetDisplayType() == DisplayType.YesNo)
                {
                    infoDisplay = Msg.GetMsg(Env.GetCtx(), infoDisplay);
                }

                //  Value2  ******
                object? value2 = null;
                if (MQuery.OPERATORS[MQuery.BETWEEN_INDEX].Equals(op))
                {
                    value2 = GetValueAt(row, INDEX_VALUE2);
                    if (value2 is null)
                    {
                        continue;
                    }

                    var parsedValue2 = ParseValue(field, value2);
                    var infoDisplay_to = value2.ToString() ?? string.Empty;
                    if (parsedValue2 is null)
                    {
                        continue;
                    }

                    m_query.AddRangeRestriction(columnSql, parsedValue, parsedValue2,
                        infoName, infoDisplay, infoDisplay_to, and, openBrackets);
                }
                else if (isProductCategoryField && MQuery.OPERATORS[MQuery.EQUAL_INDEX].Equals(op))
                {
                    if (parsedValue is not int categoryId)
                    {
                        continue;
                    }

                    m_query.AddRestriction(GetSubCategoryWhereClause(categoryId), and, openBrackets);
                }
                else
                {
                    m_query.AddRestriction(columnSql, operatorValue, parsedValue,
                        infoName, infoDisplay, and, openBrackets);
                }

                if (code.Length > 0)
                {
                    _ = code.Append(SEGMENT_SEPARATOR);
                }

                _ = code.Append(columnName)
                    .Append(FIELD_SEPARATOR)
                    .Append(operatorValue)
                    .Append(FIELD_SEPARATOR)
                    .Append(value.ToString() ?? string.Empty)
                    .Append(FIELD_SEPARATOR)
                    .Append(value2?.ToString() ?? string.Empty)
                    .Append(FIELD_SEPARATOR)
                    .Append(and ? "AND" : "OR")
                    .Append(FIELD_SEPARATOR)
                    .Append(lBrackets ?? "")
                    .Append(FIELD_SEPARATOR)
                    .Append(rBrackets ?? "");
            }
        }

        return code;
    }

    /// <summary>
    /// Parses a delimited string into a user query (Java <c>parseUserQuery</c>).
    /// </summary>
    /// <param name="userQuery">the user query to parse.</param>
    private void ParseUserQuery(MUserQuery userQuery)
    {
        var code = userQuery.Code ?? "";
        log.Fine("Parse user query: " + code);
        var segments = Regex.Split(code, Regex.Escape(SEGMENT_SEPARATOR));
        advancedTable.StopEditor(true);
        if (advancedTable.Rows.Count > 0)
        {
            advancedTable.Rows.Clear();
        }

        for (var i = 0; i < segments.Length; i++)
        {
            if (segments[i].Length == 0)
            {
                continue;
            }

            var fields = Regex.Split(segments[i], Regex.Escape(FIELD_SEPARATOR));
            AddRow(new object?[] { "", "", null, MQuery.OPERATORS[MQuery.EQUAL_INDEX], null, null, "" });
            string? columnName = null;
            var row = advancedTable.Rows.Count - 1;
            for (var j = 0; j < fields.Length; j++)
            {
                //  column
                if (j == 0)
                {
                    if (columnValueNamePairs is not null)
                    {
                        foreach (var vnp in columnValueNamePairs)
                        {
                            if (string.Equals(vnp.Value, fields[j], StringComparison.Ordinal))
                            {
                                SetValueAt(vnp, row, INDEX_COLUMNNAME);
                                columnName = fields[j];
                                break;
                            }
                        }
                    }
                }
                //  operator
                else if (j == 1)
                {
                    foreach (var vnp in MQuery.OPERATORS)
                    {
                        if (string.Equals(vnp.Value, fields[j], StringComparison.Ordinal))
                        {
                            SetValueAt(vnp, row, INDEX_OPERATOR);
                            break;
                        }
                    }
                }
                //  value
                else if (j == 2 && fields[j].Length > 0)
                {
                    var field = GetTargetMField(columnName);
                    if (field is not null)
                    {
                        var value = ParseString(field, fields[j]);
                        SetValueAt(value, row, INDEX_VALUE);
                    }
                }
                //  value 2
                else if (j == 3 && fields[j].Length > 0)
                {
                    var field = GetTargetMField(columnName);
                    if (field is not null)
                    {
                        var value = ParseString(field, fields[j]);
                        SetValueAt(value, row, INDEX_VALUE2);
                    }
                }
                //  and/or
                else if (j == 4 && fields[j].Length > 0)
                {
                    if (i != 0)
                    {
                        SetValueAt(fields[j], row, INDEX_ANDOR);
                    }
                }
                else if (j == 5 && fields[j].Length > 0)
                {
                    SetValueAt(fields[j], row, INDEX_LEFTBRACKET);
                }
                else if (j == 6 && fields[j].Length > 0)
                {
                    SetValueAt(fields[j], row, INDEX_RIGHTBRACKET);
                }
            }
        }

        advancedTable.Invalidate();
    }

    /// <summary>Appends one advanced-grid row (Java's <c>model.addRow(new Object[] {...})</c>).</summary>
    /// <param name="values">the seven cell values.</param>
    private void AddRow(object?[] values)
    {
        var index = advancedTable.Rows.Add();
        for (var c = 0; c < values.Length && c < advancedTable.Columns.Count; c++)
        {
            SetValueAt(values[c], index, c);
        }
    }

    /// <summary>Reads an advanced-grid cell (Java's <c>getValueAt</c>).</summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the value.</returns>
    private object? GetValueAt(int row, int column)
    {
        if (row < 0 || row >= advancedTable.Rows.Count || column < 0 || column >= advancedTable.Columns.Count)
        {
            return null;
        }

        return advancedTable.Rows[row].Cells[column].Value;
    }

    /// <summary>Writes an advanced-grid cell (Java's <c>setValueAt</c>), ignoring values the combo column does not know.
    /// </summary>
    /// <param name="value">the value.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    private void SetValueAt(object? value, int row, int column)
    {
        if (row < 0 || row >= advancedTable.Rows.Count || column < 0 || column >= advancedTable.Columns.Count)
        {
            return;
        }

        try
        {
            advancedTable.Rows[row].Cells[column].Value = value;
        }
        catch (ArgumentException)
        {
            //  The value is not in the combo column's item list — Java's cell editor accepted the model value anyway.
            advancedTable.Rows[row].Cells[column].Value = null;
        }
    }

    /// <summary>
    /// Tab-change listener (Java <c>stateChanged</c>).
    /// </summary>
    /// <param name="e">the event (unused, as in Java).</param>
    public void StateChanged(EventArgs e)
    {
        _ = e;
        //  log.info("Find.stateChanged");
        if (tabbedPane.SelectedIndex == 0)
        {
            AcceptButton = confirmPanelS.GetOKButton();
        }
        else
        {
            InitFindAdvanced();
            AcceptButton = confirmPanelA.GetOKButton();
            _ = advancedTable.Focus();
        }
    }   //  stateChanged

    /// <summary>
    /// Simple OK button pressed (Java <c>cmd_ok_Simple</c>).
    /// </summary>
    private void CmdOkSimple()
    {
        //  Create the query string
        m_query = new MQuery(m_tableName);
        m_query.AddRestriction(ParseContext(Env.GetCtx(), m_targetWindowNo, m_whereExtended, false));
        if (hasValue && !valueField.Text.Equals("%", StringComparison.Ordinal) && valueField.Text.Length != 0)
        {
            var value = valueField.Text.ToUpperInvariant();

            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            m_query.AddRestriction("UPPER(Value)", MQuery.LIKE, value, valueLabel.Text, value);
        }

        //
        if (hasDocNo && !docNoField.Text.Equals("%", StringComparison.Ordinal) && docNoField.Text.Length != 0)
        {
            var value = docNoField.Text.ToUpperInvariant();

            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            m_query.AddRestriction("UPPER(DocumentNo)", MQuery.LIKE, value, docNoLabel.Text, value);
        }

        //
        if (hasName && !nameField.Text.Equals("%", StringComparison.Ordinal) && nameField.Text.Length != 0)
        {
            var value = nameField.Text.ToUpperInvariant();

            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            m_query.AddRestriction("UPPER(Name)", MQuery.LIKE, value, nameLabel.Text, value);
        }

        //
        if (hasDescription && !descriptionField.Text.Equals("%", StringComparison.Ordinal)
            && descriptionField.Text.Length != 0)
        {
            var value = descriptionField.Text.ToUpperInvariant();
            if (!value.EndsWith('%'))
            {
                value += "%";
            }

            m_query.AddRestriction("UPPER(Description)", MQuery.LIKE, value, descriptionLabel.Text, value);
        }

        //  Special editors
        for (var i = 0; i < m_sEditors.Count; i++)
        {
            var ved = m_sEditors[i];
            if (ved is not Control vedControl)
            {
                continue;
            }

            var value = ved.GetValue();
            string? columnSql = null;
            var columnName = ved.GetName();
            var field = GetTargetMField(columnName);
            if (field is null)
            {
                continue;
            }

            if (value is not null && value.ToString()?.Length > 0)
            {
                columnName = ved.GetName();
                log.Fine(columnName + "=" + value);

                //  globalqss - Carlos Ruiz - 20060711: fix a bug with virtualColumn + isSelectionColumn not yielding results
                field = GetTargetMField(columnName);
                if (field is null)
                {
                    continue;
                }

                var isProductCategoryField = IsProductCategoryField(field.GetAD_Column_ID());
                columnSql = field.GetColumnSQL(false);
                //
                //  Be more permissive for String columns
                object? modifiedvalue;
                if (IsSearchLike(field))
                {
                    var valueStr = value.ToString()?.ToUpperInvariant() ?? string.Empty;
                    if (!valueStr.EndsWith('%'))
                    {
                        valueStr += "%";
                    }

                    //
                    columnSql = "UPPER(" + columnSql + ")";
                    modifiedvalue = valueStr;
                }
                else
                {
                    modifiedvalue = value;
                }

                //
                var modifiedText = modifiedvalue?.ToString() ?? string.Empty;
                if (modifiedText.IndexOf('%') != -1 && !field.IsRangeLookup())
                {
                    m_query.AddRestriction(columnSql, MQuery.LIKE, modifiedvalue, columnName, ved.GetDisplay());
                }
                else if (isProductCategoryField && value is int categoryId)
                {
                    m_query.AddRestriction(GetSubCategoryWhereClause(categoryId));
                }
                else if (!field.IsRangeLookup())
                {
                    m_query.AddRestriction(columnSql, MQuery.EQUAL, value, columnName, ved.GetDisplay());
                }
            }

            if (field.IsRangeLookup())
            {
                columnSql ??= field.GetColumnSQL(false);
                var editor2 = i < m_sEditors2.Count ? m_sEditors2[i] : null;
                object? value2 = null;
                object? parsedValue;
                object? parsedValue2;
                string? infoDisplay_to;
                string? infoDisplay;
                if (editor2 is not null)
                {
                    value2 = editor2.GetValue();
                }

                //  GridField field = null;
                var valueText = value?.ToString() ?? string.Empty;
                var value2Text = value2?.ToString() ?? string.Empty;
                if (valueText.Length > 0 && value2Text.Length > 0)
                {
                    columnName = ved.GetName();
                    log.Fine(columnName + "=" + value2);
                    field = GetTargetMField(columnName);
                    if (field is null)
                    {
                        continue;
                    }

                    infoDisplay = value!.ToString();
                    parsedValue = ParseValue(field, value);
                    parsedValue2 = ParseValue(field, value2);
                    infoDisplay_to = value2!.ToString();
                    if (parsedValue2 is null)
                    {
                        continue;
                    }

                    m_query.AddRangeRestriction(columnSql, parsedValue, parsedValue2, columnSql,
                        infoDisplay, infoDisplay_to);
                }
                //  Case 2: the first range value is given and the second one is null -> all records after the first
                else if (valueText.Length > 0 && value2Text.Length == 0)
                {
                    columnName = ved.GetName();
                    m_query.AddRestriction(columnSql, MQuery.GREATER_EQUAL, value, columnName, ved.GetDisplay());
                }
                //  Case 3: the first range value is null and the second one is given -> all records before the second
                else if (valueText.Length == 0 && value2Text.Length > 0 && editor2 is not null)
                {
                    columnName = ved.GetName();
                    field = GetTargetMField(columnName);
                    if (field is null)
                    {
                        continue;
                    }

                    columnSql = field.GetColumnSQL(false);
                    m_query.AddRestriction(columnSql, MQuery.LESS_EQUAL, value2, columnName, editor2.GetDisplay());
                }
            }

            _ = vedControl;
        }   //  editors

        m_isCancel = false;     //  teo_sarca [ 1708717 ]
        //  Test for no records
        if (GetNoOfRecords(m_query, true) != 0)
        {
            Dispose();
        }
    }   //  cmd_ok_Simple

    /// <summary>
    /// Advanced OK button pressed (Java <c>cmd_ok_Advanced</c>).
    /// </summary>
    private void CmdOkAdvanced()
    {
        m_isCancel = false;     //  teo_sarca [ 1708717 ]

        //  Always save the query
        CmdSave(true);

        if (GetNoOfRecords(m_query, true) != 0)
        {
            Dispose();
        }
    }   //  cmd_ok_Advanced

    /// <summary>
    /// Cancel button pressed (Java <c>cmd_cancel</c>).
    /// </summary>
    private void CmdCancel()
    {
        if (m_isCancel)
        {
            //  The FormClosing handler runs once for the dialog's own Dispose; Java's windowClosing and the Cancel button
            //  both reached this method, so the guard keeps the second call from re-entering the dispose.
            return;
        }

        advancedTable.StopEditor(false);
        log.Info("");
        m_query = null;
        m_total = 999999;
        m_isCancel = true;      //  teo_sarca [ 1708717 ]
        Dispose();
    }   //  cmd_cancel

    /// <summary>
    /// Ignore: refreshes the user queries (Java <c>cmd_ignore</c>).
    /// </summary>
    private void CmdIgnore()
    {
        log.Info("");
        RefreshUserQueries();
    }   //  cmd_ignore

    /// <summary>
    /// New record: appends an advanced-grid row (Java <c>cmd_new</c>).
    /// </summary>
    private void CmdNew()
    {
        advancedTable.StopEditor(true);
        var rows = advancedTable.Rows.Count;
        AddRow(new object?[]
        {
            rows == 0 ? "" : "AND", "", null, MQuery.OPERATORS[MQuery.EQUAL_INDEX], null, null, "",
        });
        _ = advancedTable.Focus();
    }   //  cmd_new

    /// <summary>
    /// Saves the advanced query in the database using the query name; if the query name is set, the query is updated or a new
    /// one is saved (Java <c>cmd_save</c>).
    /// </summary>
    /// <param name="saveQuery">whether to save the query as the "last query" (true when running it); false to only save
    /// using the query name.</param>
    private void CmdSave(bool saveQuery)
    {
        //  Update or save the query if there is a valid name.
        var selected = fQueryName.SelectedItem;
        var hasSelection = selected is not null;
        if (!hasSelection && string.IsNullOrEmpty(fQueryName.Text))
        {
            return;
        }

        //  Generate the query code
        var code = CodeUserQuery();

        var name = hasSelection ? selected!.ToString() ?? "" : fQueryName.Text ?? string.Empty;

        if (name.Equals(m_sNew, StringComparison.Ordinal) || name.Equals(m_sLast, StringComparison.Ordinal)
            || name.Equals(m_sTipText, StringComparison.Ordinal) || Compiere.Util.Util.IsEmpty(name, true))
        {
            //  No name to save to. Just run the query.
        }
        else
        {
            var uq = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID, name);
            if (code.Length > 0)
            {
                //  New or updated
                if (uq is null)
                {
                    //  Create a new record
                    uq = new MUserQuery(Env.GetCtx(), 0, null);
                    uq.Name = name;
                    uq.AD_Table_ID = m_AD_Table_ID;
                    uq.AD_Tab_ID = m_AD_Tab_ID; //  red1's UserQuery [ 1798539 ]
                    uq.AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());    //  red1 - [ 1798539 ]
                }

                uq.Code = code.ToString();  //  Update the query code
            }
            else if (code.Length <= 0)
            {
                //  Delete the query
                if (uq is not null && uq.Delete(true))
                {
                    ADialog.Info(m_targetWindowNo, this, WithDetail("Deleted", name));
                    RefreshUserQueries();
                }
                else
                {
                    ADialog.Warn(m_targetWindowNo, this, WithDetail("DeleteError", name));
                }

                return;
            }

            //
            if (uq is not null)
            {
                if (uq.Save())
                {
                    //  ADialog.info (m_targetWindowNo, this, "Saved", name);
                    RefreshUserQueries();
                }
                else
                {
                    ADialog.Warn(m_targetWindowNo, this, WithDetail("SaveError", name));
                }
            }
        }

        //  Save the query as the last query run.
        if (saveQuery)
        {
            var last = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID, m_sLast);
            if (code.Length > 0)
            {
                //  New or update
                if (last is null)
                {
                    //  Create a new record
                    last = new MUserQuery(Env.GetCtx(), 0, null);
                    last.Name = m_sLast;
                    last.AD_Table_ID = m_AD_Table_ID;
                    last.AD_Tab_ID = m_AD_Tab_ID;
                    last.AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());
                }

                last.Code = code.ToString();    //  Update the query code
            }
            else if (code.Length <= 0)
            {
                //  Delete the query
                if (last is not null && !last.Delete(true))
                {
                    ADialog.Warn(m_targetWindowNo, this, WithDetail("DeleteError", name));
                }

                return;
            }

            if (last is not null && !last.Save())
            {
                ADialog.Warn(m_targetWindowNo, this, WithDetail("SaveError", name));
            }
        }
    }   //  cmd_save

    /// <summary>
    /// Refreshes the query-name combo box from the tab's user queries (Java <c>refreshUserQueries</c>).
    /// </summary>
    private void RefreshUserQueries()
    {
        var value = m_sLast;
        if (fQueryName.Items.Count > 0)     //  The list is initialised
        {
            value = QueryNameValue;
        }

        userQueries = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID);
        fQueryName.Items.Clear();
        var selected = false;
        fQueryName.Items.Add(m_sNew);   //  "** New **"
        for (var i = 0; i < userQueries.Length; i++)
        {
            var queryName = userQueries[i].Name ?? "";
            fQueryName.Items.Add(queryName);
            if (value.Equals(queryName, StringComparison.Ordinal))
            {
                fQueryName.SelectedItem = queryName;
                ParseUserQuery(userQueries[i]);
                selected = true;
            }
        }

        if (!selected)
        {
            fQueryName.SelectedIndex = -1;
            fQueryName.Text = m_sTipText;
        }
    }

    /// <summary>
    /// Checks whether the given column is a product-category column (Java <c>isProductCategoryField</c>).
    /// </summary>
    /// <param name="columnId">the <c>AD_Column_ID</c>.</param>
    /// <returns><see langword="true"/> for the product-category column.</returns>
    private bool IsProductCategoryField(int columnId)
    {
        var col = new X_AD_Column(Env.GetCtx(), columnId, null);
        if (col.GetID() == 0)
        {
            return false;   //  column not found
        }

        return string.Equals(col.ColumnName, COLUMNNAME_M_Product_Category_ID, StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns a SQL where string with the given category id and all of its subcategory ids; used as a restriction in
    /// <see cref="MQuery"/> (Java <c>getSubCategoryWhereClause</c>).
    /// </summary>
    /// <param name="productCategoryId">the product category id.</param>
    /// <returns>the where clause, or <c>""</c> on error.</returns>
    private string GetSubCategoryWhereClause(int productCategoryId)
    {
        //  If a node with this id is found later in the search there is a loop in the tree
        var subTreeRootParentId = 0;
        var retString = " M_Product_Category_ID IN (";
        const string sql = " SELECT M_Product_Category_ID, M_Product_Category_Parent_ID FROM M_Product_Category";
        var categories = new List<SimpleTreeNode>(100);
        try
        {
            using var stmt = DB.PrepareStatement(sql);
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                if (JdbcRead.GetInt(rs, 0) == productCategoryId)
                {
                    subTreeRootParentId = JdbcRead.GetInt(rs, 1);
                }

                categories.Add(new SimpleTreeNode(JdbcRead.GetInt(rs, 0), JdbcRead.GetInt(rs, 1)));
            }

            retString += GetSubCategoriesString(productCategoryId, categories, subTreeRootParentId);
            retString += ") ";
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            retString = "";
        }

        return retString;
    }

    /// <summary>
    /// Recursive search for subcategories with loop detection (Java <c>getSubCategoriesString</c>).
    /// </summary>
    /// <param name="productCategoryId">the category id.</param>
    /// <param name="categories">all category nodes.</param>
    /// <param name="loopIndicatorId">the id that indicates a loop.</param>
    /// <returns>a comma-separated list of category ids.</returns>
    /// <exception cref="AdempiereSystemError">when a loop is detected.</exception>
    private string GetSubCategoriesString(int productCategoryId, List<SimpleTreeNode> categories, int loopIndicatorId)
    {
        var ret = "";
        foreach (var node in categories)
        {
            if (node.GetParentId() == productCategoryId)
            {
                if (node.GetNodeId() == loopIndicatorId)
                {
                    throw new AdempiereSystemError(
                        "The product category tree contains a loop on categoryId: " + loopIndicatorId);
                }

                ret = ret + GetSubCategoriesString(node.GetNodeId(), categories, loopIndicatorId) + ",";
            }
        }

        log.Fine(ret);
        return ret + productCategoryId;
    }

    /// <summary>
    /// Simple tree node for the product-category tree search (Java inner class <c>SimpleTreeNode</c>, by Karsten
    /// Thiemann).
    /// </summary>
    private sealed class SimpleTreeNode
    {
        /// <summary>The node id.</summary>
        private readonly int nodeId;

        /// <summary>The parent id.</summary>
        private readonly int parentId;

        /// <summary>Creates the node (Java <c>SimpleTreeNode(int, int)</c>).</summary>
        /// <param name="nodeId">the node id.</param>
        /// <param name="parentId">the parent id.</param>
        public SimpleTreeNode(int nodeId, int parentId)
        {
            this.nodeId = nodeId;
            this.parentId = parentId;
        }

        /// <summary>Returns the node id (Java <c>getNodeId</c>).</summary>
        /// <returns>the node id.</returns>
        public int GetNodeId() => nodeId;

        /// <summary>Returns the parent id (Java <c>getParentId</c>).</summary>
        /// <returns>the parent id.</returns>
        public int GetParentId() => parentId;
    }

    /// <summary>
    /// Parses a value to the field's data type (Java <c>parseValue</c>).
    /// </summary>
    /// <param name="field">the column.</param>
    /// <param name="in">the entered value.</param>
    /// <returns>the data-type-corrected value, or <see langword="null"/> on error.</returns>
    private object? ParseValue(GridField field, object? @in)
    {
        if (@in is null)
        {
            return null;
        }

        var dt = field.GetDisplayType();
        try
        {
            //  Return Integer
            if (dt == DisplayType.Integer
                || (DisplayType.IsID(dt) && (field.GetColumnName() ?? "").EndsWith("_ID", StringComparison.Ordinal)))
            {
                if (@in is int)
                {
                    return @in;
                }

                var i = int.Parse(@in.ToString() ?? "", NumberStyles.Integer, CultureInfo.InvariantCulture);
                return i;
            }
            //  Return BigDecimal
            else if (DisplayType.IsNumeric(dt))
            {
                if (@in is decimal)
                {
                    return @in;
                }

                return ParseNumber(dt, @in.ToString() ?? "");
            }
            //  Return Timestamp
            else if (DisplayType.IsDate(dt))
            {
                if (@in is DateTime)
                {
                    return @in;
                }

                DateTime time;
                try
                {
                    time = DisplayType.GetDateFormat_Jdbc().Parse(@in.ToString() ?? "");
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, @in + "(" + @in.GetType() + ")" + e.Message, e);
                    time = DisplayType.GetDateFormat(dt).Parse(@in.ToString() ?? "");
                }

                return time;
            }
            //  Return Y/N for Boolean
            else if (@in is bool flag)
            {
                return flag ? "Y" : "N";
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "Object=" + @in, ex);
            var error = ex.Message;
            if (string.IsNullOrEmpty(error))
            {
                error = ex.ToString();
            }

            var errMsg = new StringBuilder();
            _ = errMsg.Append(field.GetColumnName()).Append(" = ").Append(@in).Append(" - ").Append(error);
            //
            ADialog.Error(0, this, WithDetail("ValidationError", errMsg.ToString()));
            return null;
        }

        return @in;
    }   //  parseValue

    /// <summary>
    /// Parses a string to the field's data type (Java <c>parseString</c>).
    /// </summary>
    /// <param name="field">the column.</param>
    /// <param name="in">the entered string.</param>
    /// <returns>the data-type-corrected value, or <see langword="null"/> on error.</returns>
    private object? ParseString(GridField field, string? @in)
    {
        log.Log(LogLevel.Fine, "Parse: " + field + ":" + @in, null);
        if (@in is null)
        {
            return null;
        }

        var dt = field.GetDisplayType();
        try
        {
            //  Return Integer
            if (dt == DisplayType.Integer
                || (DisplayType.IsID(dt) && (field.GetColumnName() ?? "").EndsWith("_ID", StringComparison.Ordinal)))
            {
                var i = int.Parse(@in, NumberStyles.Integer, CultureInfo.InvariantCulture);
                return i;
            }
            //  Return BigDecimal
            else if (DisplayType.IsNumeric(dt))
            {
                return ParseNumber(dt, @in);
            }
            //  Return Timestamp
            else if (DisplayType.IsDate(dt))
            {
                DateTime time;
                try
                {
                    time = DisplayType.GetDateFormat_Jdbc().Parse(@in);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, @in + "(" + @in.GetType() + ")" + e.Message, e);
                    time = DisplayType.GetDateFormat(dt).Parse(@in);
                }

                return time;
            }
            else if (dt == DisplayType.YesNo)
            {
                return bool.TryParse(@in, out var parsed) && parsed;
            }

            return @in;
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "Object=" + @in, ex);
            return null;
        }
    }   //  parseString

    /// <summary>
    /// Parses a number with a display type's number format.
    /// </summary>
    /// <param name="displayType">the display type.</param>
    /// <param name="text">the text.</param>
    /// <returns>the parsed value.</returns>
    /// <remarks>
    /// Substitute for <c>DisplayType.getNumberFormat(dt).parse(text)</c>: the ported <see cref="DecimalFormat"/> only
    /// formats (it exposes no <c>parse</c>), so the text is parsed with the format's own culture, after removing the grouping
    /// separator — reported gap.
    /// </remarks>
    private static decimal ParseNumber(int displayType, string text)
    {
        var format = DisplayType.GetNumberFormat(displayType);
        if (decimal.TryParse(text, NumberStyles.Any, format.Culture, out var value))
        {
            return value;
        }

        var digits = text.Replace(format.Culture.NumberFormat.NumberGroupSeparator, string.Empty,
            StringComparison.Ordinal);
        return decimal.Parse(digits, NumberStyles.Any, format.Culture);
    }

    /// <summary>
    /// Deletes the selected advanced-grid row, or the whole user query when no row is selected (Java <c>cmd_delete</c>).
    /// </summary>
    private void CmdDelete()
    {
        advancedTable.StopEditor(false);
        var row = advancedTable.CurrentRow?.Index ?? -1;
        if (row >= 0)
        {
            advancedTable.Rows.RemoveAt(row);
        }
        else
        {
            //  delete the whole thing
            MUserQuery? uq = null;
            var selected = QueryNameValue;
            if (userQueries is not null)
            {
                foreach (var query in userQueries)
                {
                    if (string.Equals(query.Name, selected, StringComparison.Ordinal))
                    {
                        uq = query;
                        break;
                    }
                }
            }

            if (uq is not null)
            {
                _ = uq.Delete(true);
                userQueries = MUserQuery.Get(Env.GetCtx(), m_AD_Tab_ID);
                var queries = new string[userQueries.Length];
                for (var i = 0; i < userQueries.Length; i++)
                {
                    queries[i] = userQueries[i].Name ?? "";
                }

                fQueryName.Items.Clear();
                fQueryName.Items.AddRange(queries);
                fQueryName.Text = "";

                advancedTable.Rows.Clear();

                advancedTable.Invalidate();
            }
        }

        CmdRefresh();
        _ = advancedTable.Focus();
    }   //  cmd_delete

    /// <summary>
    /// Refresh: recounts the records (Java <c>cmd_refresh</c>).
    /// </summary>
    private void CmdRefresh()
    {
        advancedTable.StopEditor(false);
        var records = GetNoOfRecords(m_query, true);
        SetStatusDB(records);
        statusBar.SetStatusLine("");
    }   //  cmd_refresh

    /// <summary>
    /// Returns the query — the result of the dialog (Java <c>getQuery</c>).
    /// </summary>
    /// <returns>the query, or <see langword="null"/> when the dialog was cancelled.</returns>
    public MQuery? GetQuery()
    {
        var role = MRole.GetDefault();
        if (role.IsQueryMax(GetTotalRecords()) && !m_isCancel)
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
    }   //  getQuery

    /// <summary>Returns the number of records (Java <c>getTotalRecords</c>).</summary>
    /// <returns>the count.</returns>
    public int GetTotalRecords() => m_total;

    /// <summary>
    /// Counts the records of the target tab for a query (Java <c>getNoOfRecords</c>).
    /// </summary>
    /// <param name="query">the where clause for the target tab, or <see langword="null"/> for the extended clause only.</param>
    /// <param name="alertZeroRecords">whether to show a dialog when there are no records.</param>
    /// <returns>the number of selected records; 0 when the results exceed the maximum.</returns>
    private int GetNoOfRecords(MQuery? query, bool alertZeroRecords)
    {
        log.Config("" + query);
        var sql = new StringBuilder("SELECT COUNT(*) FROM ");
        _ = sql.Append(m_tableName);
        var hasWhere = false;
        if (!string.IsNullOrEmpty(m_whereExtended))
        {
            _ = sql.Append(" WHERE ").Append(m_whereExtended);
            hasWhere = true;
        }

        if (query is not null && query.IsActive())
        {
            _ = sql.Append(hasWhere ? " AND " : " WHERE ");
            _ = sql.Append(query.GetWhereClause());
        }

        //  Add access
        var finalSql = MRole.GetDefault().AddAccessSQL(sql.ToString(),
            m_tableName, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        finalSql = ParseContext(Env.GetCtx(), m_targetWindowNo, finalSql, false);
        Env.SetContext(Env.GetCtx(), m_targetWindowNo, TABNO, GridTab.CTX_FindSQL, finalSql);

        //  Execute the query
        var countStarted = Environment.TickCount64;
        log.Info("GetNoOfRecords: start [" + finalSql + "]");
        m_total = 999999;
        try
        {
            m_pstmt?.Dispose();
            using var stmt = DB.PrepareStatement(finalSql);
            m_pstmt = stmt;
            using var rs = stmt.ExecuteReader();
            if (rs.Read())
            {
                m_total = JdbcRead.GetInt(rs, 0);
            }
        log.Info("GetNoOfRecords: done total=" + m_total + " in " + (Environment.TickCount64 - countStarted) + "ms");
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, finalSql, e);
        }
        finally
        {
            m_pstmt?.Dispose();
            m_pstmt = null;
        }

        var role = MRole.GetDefault();
        //  No records
        if (m_total == 0 && alertZeroRecords)
        {
            ADialog.Info(m_targetWindowNo, this, "FindZeroRecords");
        }
        //  More than allowed
        else if (query is not null && role.IsQueryMax(m_total))
        {
            ADialog.Error(m_targetWindowNo, this,
                WithDetail("FindOverMax", m_total + " > " + role.MaxQueryRecords));
            m_total = 0;    //  return 0 if more than allowed - teo_sarca [ 1708717 ]
        }
        else
        {
            log.Config("#" + m_total);
        }

        //
        if (query is not null)
        {
            statusBar.SetStatusToolTip(query.GetWhereClause());
        }

        return m_total;
    }   //  getNoOfRecords

    /// <summary>
    /// Displays the current/total count (Java <c>setStatusDB(int)</c>).
    /// </summary>
    /// <param name="currentCount">the current count.</param>
    private void SetStatusDB(int currentCount)
    {
        var text = " " + currentCount + " / " + m_total + " ";
        statusBar.SetStatusDB(text);
    }   //  setStatusDB

    /// <summary>
    /// Grid status changed (Java <c>dataStatusChanged</c>): enables the user-query toolbar buttons.
    /// </summary>
    /// <param name="e">the data status event.</param>
    public void DataStatusChanged(DataStatusEvent e)
    {
        log.Config(e.GetMessage() ?? "");
        //  Action control
        var changed = e.IsChanged();
        bIgnore.Enabled = changed;
        bNew.Enabled = !changed;
        bSave.Enabled = changed;
        bDelete.Enabled = !changed;
    }   //  statusChanged

    /// <summary>
    /// Returns the target <see cref="GridField"/> of a column name (Java <c>getTargetMField</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetTargetMField(string? columnName)
    {
        if (columnName is null)
        {
            return null;
        }

        for (var c = 0; c < m_findFields.Length; c++)
        {
            var field = m_findFields[c];
            if (string.Equals(columnName, field.GetColumnName(), StringComparison.Ordinal))
            {
                return field;
            }
        }

        return null;
    }   //  getTargetMField

    /// <summary>
    /// Whether a text column should be searched with LIKE (Java <c>isSearchLike</c>).
    /// </summary>
    /// <param name="field">the field.</param>
    /// <returns>the flag.</returns>
    private bool IsSearchLike(GridField field)
        => DisplayType.IsText(field.GetDisplayType())
           && IsSuggestSelectionColumn(field.GetColumnName(), true);

    /// <summary>
    /// Whether a column name is a "suggest selection" column (a local copy of Java's
    /// <c>MColumn.isSuggestSelectionColumn(String, boolean)</c>, which the ported <see cref="MColumn"/> does not declare —
    /// reported gap).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="caseSensitive">whether the comparison is case sensitive.</param>
    /// <returns><see langword="true"/> for the Value/Name/DocumentNo/Description/"*Name*" columns.</returns>
    private static bool IsSuggestSelectionColumn(string? columnName, bool caseSensitive)
    {
        if (Compiere.Util.Util.IsEmpty(columnName, true))
        {
            return false;
        }

        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        //
        if (columnName!.Equals("Value", comparison))
        {
            return true;
        }

        if (columnName.Equals("Name", comparison))
        {
            return true;
        }

        if (columnName.Equals("DocumentNo", comparison))
        {
            return true;
        }

        if (columnName.Equals("Description", comparison))
        {
            return true;
        }

        return columnName.IndexOf("Name", comparison) != -1;
    }

    /// <summary>
    /// A <see cref="CTable"/> that reproduces Java's anonymous advanced-table subclass: it decides whether a cell is editable
    /// and stops the editor when the columns are moved or resized.
    /// </summary>
    private sealed class AdvancedTable : CTable
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c> of the anonymous class).</summary>
        public new const long SerialVersionUid = -6201749159307529032L;

        /// <summary>The owning dialog.</summary>
        private readonly Find m_owner;

        /// <summary>Creates the table for the dialog.</summary>
        /// <param name="owner">the owning dialog.</param>
        public AdvancedTable(Find owner)
        {
            m_owner = owner;
            //  Java: columnMoved/columnMarginChanged stop the cell editor when editing.
            ColumnDisplayIndexChanged += (_, _) => StopEditorIfEditing();
            ColumnWidthChanged += (_, _) => StopEditorIfEditing();
        }

        /// <summary>Stops the cell editor when the grid is editing (Java's columnMoved/columnMarginChanged overrides).</summary>
        private void StopEditorIfEditing()
        {
            if (IsCurrentCellInEditMode)
            {
                StopEditor(false);
            }
        }

        /// <summary>Whether a cell is editable (Java's <c>isCellEditable</c> override).</summary>
        /// <param name="row">the row.</param>
        /// <param name="column">the column.</param>
        /// <returns><see langword="true"/> when the cell may be edited.</returns>
        public override bool IsCellEditable(int row, int column)
        {
            var editable = column == INDEX_COLUMNNAME
                || column == INDEX_OPERATOR
                || column == INDEX_ANDOR
                || column == INDEX_LEFTBRACKET
                || column == INDEX_RIGHTBRACKET;
            if (!editable && row >= 0)
            {
                string? columnName = null;
                var value = Rows[row].Cells[INDEX_COLUMNNAME].Value;
                if (value is not null)
                {
                    if (value is ValueNamePair pair)
                    {
                        columnName = pair.Value;
                    }
                    else
                    {
                        columnName = value.ToString();
                    }
                }

                //  Create the editor
                editable = m_owner.GetTargetMField(columnName) is not null;
            }

            if (column == INDEX_ANDOR && row == 0)
            {
                editable = false;
            }

            return editable;
        }

        /// <summary>Cancels the edit of a non-editable cell (Java's <c>isCellEditable</c> applied by the table).</summary>
        /// <param name="e">the cell event.</param>
        protected override void OnCellBeginEdit(DataGridViewCellCancelEventArgs e)
        {
            if (!IsCellEditable(e.RowIndex, e.ColumnIndex))
            {
                e.Cancel = true;
                return;
            }

            base.OnCellBeginEdit(e);
        }
    }   //  AdvancedTable

    /// <summary>
    /// Renderer that starts editing the focused, editable cell — the port of Java's <c>Find.ProxyRenderer</c>.
    /// </summary>
    /// <remarks>
    /// Java wraps the table's default renderer and calls <c>table.editCellAt(row, col)</c> when the cell has the focus and is
    /// editable. A WinForms <see cref="DataGridView"/> paints through the cell style and edits through the cell's editor, so
    /// the class implements the port's renderer marker (<see cref="IDataGridViewCellRenderer"/>) and its
    /// <see cref="GetTableCellRendererComponent"/> keeps that behaviour by starting the edit from the cell-entered event
    /// (registered by <see cref="Register"/>). The test renderer of Java becomes the second constructor argument.
    /// </remarks>
    private sealed class ProxyRenderer : IDataGridViewCellRenderer
    {
        /// <summary>The owning dialog.</summary>
        private readonly Find m_owner;

        /// <summary>The wrapped renderer, or <see langword="null"/> (Java's default renderer was passed in).</summary>
        private readonly IDataGridViewCellRenderer? m_renderer;

        /// <summary>Creates a pass-through renderer (Java <c>ProxyRenderer(TableCellRenderer)</c>).</summary>
        /// <param name="owner">the owning dialog.</param>
        public ProxyRenderer(Find owner)
            : this(owner, null)
        {
        }

        /// <summary>Creates a renderer that wraps another one.</summary>
        /// <param name="owner">the owning dialog.</param>
        /// <param name="renderer">the wrapped renderer, or <see langword="null"/>.</param>
        public ProxyRenderer(Find owner, IDataGridViewCellRenderer? renderer)
        {
            m_owner = owner;
            m_renderer = renderer;
        }

        /// <summary>The wrapped renderer (Java's <c>m_renderer</c>).</summary>
        public IDataGridViewCellRenderer? Renderer => m_renderer;

        /// <summary>
        /// Java <c>getTableCellRendererComponent</c>: when the cell has the focus and is editable, the edit is started. In the
        /// port the grid supplies the value itself, so only the editing side effect is reproduced.
        /// </summary>
        /// <param name="table">the table.</param>
        /// <param name="hasFocus">whether the cell has the focus.</param>
        /// <param name="row">the row.</param>
        /// <param name="column">the column.</param>
        public void GetTableCellRendererComponent(DataGridView table, bool hasFocus, int row, int column)
        {
            if (hasFocus && ReferenceEquals(table, m_owner.advancedTable) && table is AdvancedTable advanced
                && advanced.IsCellEditable(row, column))
            {
                _ = table.BeginEdit(true);
            }
        }

        /// <summary>Wires the renderer to a column's cell-entered event (Java's <c>setDefaultRenderer</c>).</summary>
        /// <param name="table">the table.</param>
        /// <param name="column">the column index.</param>
        public void Register(AdvancedTable table, int column)
        {
            table.CellEnter += (_, e) =>
            {
                if (e.ColumnIndex == column)
                {
                    GetTableCellRendererComponent(table, true, e.RowIndex, e.ColumnIndex);
                }
            };
        }
    }   //  ProxyRenderer

    /// <summary>
    /// Composes the "message plus detail" text Java's <c>ADialog</c> overloads built (the ported
    /// <see cref="ADialog"/> only takes the message text).
    /// </summary>
    /// <param name="adMessage">the message token.</param>
    /// <param name="detail">the detail text, or <see langword="null"/>.</param>
    /// <returns>the composed message.</returns>
    private static string WithDetail(string adMessage, string? detail)
    {
        var message = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            message += "\n" + detail;
        }

        return message;
    }

    /// <summary>
    /// Parses the <c>@variable@</c> tokens of a string against the context (temporary substitute for the unported
    /// <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="value">the string to parse.</param>
    /// <param name="onlyWindow">when <see langword="true"/>, no defaults are used.</param>
    /// <returns>the parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    /// <remarks>
    /// A behaviour-verbatim copy of Java's overload with <c>ignoreUnparsable = false</c> (the only variant this class uses),
    /// built on the ported <see cref="Env.GetContext"/> overloads — the same temporary substitute the other ported classes
    /// carry. Delete it once <see cref="Env"/> gains <c>ParseContext</c>.
    /// </remarks>
    private static string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //  jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            //  odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            _ = outStr.Append(inStr[..i]);  //  up to @
            inStr = inStr[(i + 1)..];       //  from first @

            var j = inStr.IndexOf('@');     //  next @
            if (j < 0)
            {
                log.Severe("No second tag: " + inStr);
                return "";  //  no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); //  get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token);   //  get global context
            }

            if (ctxInfo.Length == 0)
            {
                log.Config("No Context Win=" + windowNo + " for: " + token);
                return "";  //  token not found (Java's ignoreUnparsable = false)
            }

            _ = outStr.Append(ctxInfo);     //  replace context with Context
            inStr = inStr[(j + 1)..];       //  from second @
            i = inStr.IndexOf('@');
        }

        _ = outStr.Append(inStr);   //  add the rest of the string

        return outStr.ToString();
    }   //  parseContext
}   //  Find
