using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Search information and return selection — the base class of every info window. Port of
/// <c>org.compiere.apps.search.Info</c>.
/// </summary>
/// <remarks>
/// <para>Java's structure is a <c>CDialog</c> with</para>
/// <pre>
///      parameterPanel  (JPanel) - for subclasses to add parameter fields
///      scrollPane      (JScrollPane)
///          p_table     (MiniTable)
///      southPanel      (JPanel)
///          confirmPanel
///          statusPanel
/// </pre>
/// <para>The port keeps that structure on the ported controls: the dialog surface is the ported
/// <see cref="CDialog"/>, the table is the ported <see cref="MiniTable"/>, the confirm buttons are the ported
/// <see cref="ConfirmPanel"/>, the status line is the ported <see cref="StatusBar"/>, and the detail group is the ported
/// <see cref="CollapsiblePanel"/> (the SwingX <c>JXTaskPane</c> has no WinForms counterpart).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); <c>getContentPane()</c>
/// work disappears because a WinForms form <i>is</i> its content pane. Java's <c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c>
/// has no WinForms counterpart — a closed form is only hidden, even when it was shown with
/// <see cref="Form.ShowDialog()"/> — so the dispose is forced from <see cref="OnFormClosed"/> (see its remarks). Java's
/// <c>AEnv.positionCenterWindow(frame, this)</c> is the ported <see cref="AEnv.PositionCenterWindow"/> (the constructors
/// centre the dialog over its owner, falling back to the screen when there is no owner).</item>
/// <item><c>BorderLayout</c>/<c>ALayout</c>/<c>GridBagLayout</c> have no WinForms value counterpart; the layout manager
/// fields Java keeps (<c>southLayout</c>, and the <c>ALayout</c> on <c>p_criteriaGrid</c>) are therefore not carried as
/// objects: the same arrangement is expressed with <see cref="Control.Dock"/> (NORTH → <see cref="DockStyle.Top"/>,
/// CENTER → <see cref="DockStyle.Fill"/>, SOUTH → <see cref="DockStyle.Bottom"/>) and the criteria grid keeps the default
/// layout for the filling subclass (documented gap — nothing is faked). <c>Dimension</c> → <see cref="Size"/>,
/// <c>Insets</c> → <see cref="Padding"/>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JButton</c> →
/// <see cref="CButton"/>; <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>JMenuItem</c>/<c>CMenuItem</c> →
/// <see cref="CMenuItem"/>; <c>JCheckBox</c> editor → the ported <see cref="VCheckBox"/>; <c>JComboBox</c> →
/// <see cref="CComboBox"/>; <c>JLabel</c> → <see cref="CLabel"/>. <c>Icon</c> → <see cref="Image"/>.</item>
/// <item><c>JXTaskPane</c> → <see cref="CollapsiblePanel"/>, the port's collapsible group; Java's
/// <c>setCollapsed</c>/<c>getContentPane</c> become <see cref="CollapsiblePanel.SetCollapsed"/>/
/// <see cref="CollapsiblePanel.GetCollapsiblePane"/>, and the SwingX UI delegate
/// (<c>AdempiereTaskPaneUI</c>) is handed the control through <c>AdempiereTaskPaneUI.CreateUI</c> exactly as the ported
/// class documents. <c>ColorUIResource(r,g,b)</c> → <see cref="Color.FromArgb(int,int,int)"/>.</item>
/// <item><c>ListSelectionListener</c>/<c>PropertyChangeListener</c>/<c>MouseListener</c> → .NET: the selection event is the
/// ported <see cref="MiniTable.RowSelectionEvent"/> raised by <see cref="DataGridView.SelectionChanged"/>, the property
/// change is the ported <see cref="PropertyChangeEvent"/> delivered by <see cref="PropertyChange"/> (Java's
/// <c>addPropertyChangeListener("p_table_update", this)</c> has no WinForms counterpart, so the worker calls the method
/// directly), and the three mouse callbacks are the grid's <see cref="Control.MouseDown"/>/
/// <see cref="Control.MouseUp"/>/<see cref="Control.MouseDoubleClick"/> events calling the same-named methods.</item>
/// <item><c>KeyStroke</c>/<c>InputMap</c>/<c>AbstractAction</c>/<c>ActionMap</c> → the port's <see cref="Keys"/> handling:
/// ENTER on the table is handled in <see cref="Info"/>'s table key handler and either disposes the dialog (when results are
/// saved) or does nothing — the same two action-map entries Java installed (<c>doDispose</c>/<c>doNothing</c>). The
/// <c>doDispose</c> inner <c>AbstractAction</c> is kept as the private method <see cref="DoDispose"/>.</item>
/// <item><c>ActionListener</c> → <see cref="AppsAction.ActionListenerHandler"/> for the <see cref="ConfirmPanel"/> and the
/// .NET <see cref="EventHandler"/> for controls; the command string is carried explicitly. Java's
/// <c>actionPerformed(ActionEvent)</c> becomes <see cref="ActionPerformed"/>(command, source).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c> →
/// <see cref="int"/>; <c>Boolean</c> → <see cref="bool"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>ArrayList&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/>; <c>Class&lt;?&gt;</c> →
/// <see cref="Type"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → the ported prepared statement plus a
/// <see cref="DbDataReader"/>; the Java abstract <c>setParameters(PreparedStatement, boolean)</c> bound the statement in
/// place, and the ported statement is constructed <i>with</i> its positional parameter list, so the abstract method becomes
/// <see cref="SetParameters"/>(<c>bool forCount</c>) returning that list — the same adaptation the ported
/// <c>CreateFromStatement</c> records. Java's 1-based JDBC ordinals become 0-based reader ordinals through
/// <see cref="JdbcRead"/>, and <c>DB.close(rs, pstmt)</c> collapses into <c>using</c> declarations. <c>Exception</c> in
/// Java's <c>SQLException</c> catches → <see cref="Exception"/>.</item>
/// <item><c>Worker extends Thread</c> → the nested <see cref="Worker"/> class owning a <see cref="Thread"/>;
/// <c>isAlive</c>/<c>start</c>/<c>interrupt</c> → <see cref="IsAlive"/>/<see cref="Start"/>/<see cref="Interrupt"/>, and
/// <c>PreparedStatement.cancel</c> → <see cref="SqlStatement.Command"/>'s <c>Cancel</c> (see <see cref="Interrupt"/>).</item>
/// <item><c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c> is not ported; <see cref="ParseContext"/> is the
/// behaviour-verbatim private copy the other ported classes use, to be deleted once <c>Env</c> gains the member.
/// <c>Env.getContextAsInt(ctx, WindowNo, name)</c> and <c>Env.WINDOW_FIND</c> are likewise unported: the former is the
/// private <see cref="GetContextAsInt"/> copy, the latter the documented <see cref="WINDOW_FIND"/> constant
/// (Java's value 1110).</item>
/// <item><c>ADialog.ask/error/info/warn(WindowNo, parent, AD_Message, msg)</c> exists in the port only as the
/// <c>(WindowNo, parent, message)</c> overloads, so the Java "message plus detail" text is composed with
/// <see cref="WithDetail"/> before the call — the same user-visible text Java built.</item>
/// <item><c>MRole.SQL_FULLYQUALIFIED</c>/<c>SQL_RO</c> are booleans in the port (as Java declares them), and
/// <c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>, so a big-decimal zero is written as <c>0m</c>.</item>
/// <item><c>MiniTable</c>'s own <c>changeSelection</c> is private in the port, so the two call sites use the private
/// <see cref="ChangeSelection"/> copy (identical logic); <c>getSelectionModel().setSelectionInterval</c>/
/// <c>setLeadSelectionIndex</c> become <see cref="SelectRow"/> plus the current-cell assignment.</item>
/// </list>
/// <para><b>Parallel-wave and port gaps (nothing faked, nothing stubbed):</b></para>
/// <list type="bullet">
/// <item><b><see cref="VLookup"/> is ported</b> (it landed in this same namespace while this wave ran) and is referenced as
/// the normal type in the focus-restore and <see cref="IsValidVObject"/> code, exactly as Java did.
/// <b><see cref="VPAttribute"/> is still being ported in the same editor wave</b>: it is named as a normal type in
/// <see cref="IsValidVObject"/> and no placeholder is created for it.</item>
/// <item><b>The concrete info windows</b> (<c>InfoBPartner</c>, <c>InfoProduct</c>, <c>InfoInvoice</c>, <c>InfoAsset</c>,
/// <c>InfoOrder</c>, <c>InfoInOut</c>, <c>InfoPayment</c>, <c>InfoCashLine</c>, <c>InfoAssignment</c>,
/// <c>InfoGeneral</c>) are <b>not ported in this wave</b>: the static <c>create</c>/<c>showXxx</c> factories name them as
/// normal types (they land with the Info-subclass wave), so this file compiles only together with that wave.</item>
/// <item><c>APanel.getCurrentTab()</c> is the ported <see cref="APanel.GetCurrentTab"/> and <c>GridTab.getTabNo()</c> the
/// ported <see cref="GridTab.GetTabNo"/>, so the Java "activated from an <see cref="AWindow"/>" branch is ported: the tab
/// number of the current tab limits the context and drives the Enter-on-unchanged-criterion close.</item>
/// <item><c>MiniTable</c> exposes no <c>addPropertyChangeListener</c> and no public <c>changeSelection</c>/
/// <c>setAutoCreateColumnsFromModel</c>/<c>getAutoCreateColumnsFromModel</c>; the property-change listener is the direct
/// <see cref="PropertyChange"/> call, the column reset clears the ported grid's columns, and the auto-create flag has no
/// counterpart (the ported grid is never model-driven).</item>
/// <item><c>JPopupMenu</c> item icons: Java loads <c>images/Zoom16.gif</c> and <c>images/Calculator16.gif</c> from the
/// application resources; the port's icon set (<see cref="AIcon"/>) has no such glyphs, so the native
/// <see cref="ToolStripMenuItem"/> images are left <see langword="null"/> (the same visible outcome as a missing image file
/// in Java) and only the text is set — documented, not faked.</item>
/// <item><c>ConfirmPanel.getComponent(1)</c> (the left-button panel) → the ported panels' <see cref="Control.Controls"/>
/// index, as Java relied on the same ordering.</item>
/// </list>
/// </remarks>
public abstract class Info : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -5606614040914295869L;

    /// <summary>
    /// Factory constructor (deprecated in Java): delegates to the <c>record_id</c> overload with record 0 and
    /// <c>saveResult</c> true (Java <c>create(Frame, boolean, int, String, String, String, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the new window is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="tableName">table name of the search.</param>
    /// <param name="keyColumn">key column of the search.</param>
    /// <param name="value">query value to find.</param>
    /// <param name="multiSelection">whether more than one row may be selected.</param>
    /// <param name="whereClause">fully qualified where clause for the search.</param>
    /// <returns>the special or general info window.</returns>
    [Obsolete("Deprecated in Java (ADEMPIERE-72): use the overload that takes record_id and saveResult.")]
    public static Info Create(Form? frame, bool modal, int windowNo,
        string tableName, string keyColumn, string? value,
        bool multiSelection, string? whereClause)
        => Create(frame, modal, windowNo, tableName, keyColumn, 0, value, multiSelection, true, whereClause);

    /// <summary>
    /// Factory constructor: builds the specialised info window for the table, or the general one (Java
    /// <c>create(Frame, boolean, int, String, String, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the new window is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="tableName">table name of the search.</param>
    /// <param name="keyColumn">key column of the search.</param>
    /// <param name="record_id">the record id to find (0 for none).</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether more than one row may be selected.</param>
    /// <param name="saveResult">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">fully qualified where clause for the search.</param>
    /// <returns>the special or general info window.</returns>
    public static Info Create(Form? frame, bool modal, int windowNo,
        string tableName, string keyColumn, int record_id, string? value,
        bool multiSelection, bool saveResult, string? whereClause)
    {
        Info? info = null;
        if (tableName.Equals("C_BPartner", StringComparison.Ordinal))
        {
            info = new InfoBPartner(frame, modal, windowNo, record_id, value,
                !Env.GetContext(Env.GetCtx(), "IsSOTrx").Equals("N", StringComparison.Ordinal),
                false, multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("M_Product", StringComparison.Ordinal))
        {
            info = new InfoProduct(frame, modal, windowNo, 0, 0, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("C_Invoice", StringComparison.Ordinal))
        {
            info = new InfoInvoice(frame, modal, windowNo, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("A_Asset", StringComparison.Ordinal))
        {
            info = new InfoAsset(frame, modal, windowNo, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("C_Order", StringComparison.Ordinal))
        {
            info = new InfoOrder(frame, modal, windowNo, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("M_InOut", StringComparison.Ordinal))
        {
            info = new InfoInOut(frame, modal, windowNo, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("C_Payment", StringComparison.Ordinal))
        {
            info = new InfoPayment(frame, modal, windowNo, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("C_CashLine", StringComparison.Ordinal))
        {
            info = new InfoCashLine(frame, modal, windowNo, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else if (tableName.Equals("S_ResourceAssigment", StringComparison.Ordinal))
        {
            info = new InfoAssignment(frame, modal, windowNo, record_id, value,
                multiSelection, saveResult, whereClause);
        }
        else
        {
            info = new InfoGeneral(frame, modal, windowNo, record_id, value,
                tableName, keyColumn, multiSelection, saveResult, whereClause);
        }

        //
        if (info is null)
        {
            CLogger.GetCLogger(typeof(Info)).Warning("Info window not ported yet for " + tableName);
            return null!;	//	documented gap: the caller already handles a null result
        }

        AEnv.PositionCenterWindow(frame, info);
        return info;
    }   //  create

    /// <summary>Shows the business-partner info, non-modal (Java <c>showBPartner</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    public static void ShowBPartner(Form? frame, int windowNo)
    {
        var info = new InfoBPartner(frame, false, windowNo, 0, "",
            !Env.GetContext(Env.GetCtx(), "IsSOTrx").Equals("N", StringComparison.Ordinal), false, false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showBPartner

    /// <summary>Shows the asset info, non-modal (Java <c>showAsset</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    public static void ShowAsset(Form? frame, int windowNo)
    {
        var info = new InfoAsset(frame, false, windowNo, 0, "", false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showAsset

    /// <summary>Shows the product info, non-modal (Java <c>showProduct</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    public static void ShowProduct(Form? frame, int windowNo)
    {
        var info = new InfoProduct(frame, false, windowNo,
            GetContextAsInt(Env.GetCtx(), windowNo, "M_Warehouse_ID"),
            GetContextAsInt(Env.GetCtx(), windowNo, "M_PriceList_ID"),
            0,      //  Record ID
            "",     //  value
            false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showProduct

    /// <summary>Shows the order info, non-modal (Java <c>showOrder</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value.</param>
    public static void ShowOrder(Form? frame, int windowNo, string? value)
    {
        var info = new InfoOrder(frame, false, windowNo, 0, value, false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showOrder

    /// <summary>Shows the invoice info, non-modal (Java <c>showInvoice</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value.</param>
    public static void ShowInvoice(Form? frame, int windowNo, string? value)
    {
        var info = new InfoInvoice(frame, false, windowNo, 0, value, false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showInvoice

    /// <summary>Shows the shipment info, non-modal (Java <c>showInOut</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value.</param>
    public static void ShowInOut(Form? frame, int windowNo, string? value)
    {
        var info = new InfoInOut(frame, false, windowNo, 0, value, false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showInOut

    /// <summary>Shows the payment info, non-modal (Java <c>showPayment</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value.</param>
    public static void ShowPayment(Form? frame, int windowNo, string? value)
    {
        var info = new InfoPayment(frame, false, windowNo, 0, value, false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showPayment

    /// <summary>Shows the cash-line info, non-modal (Java <c>showCashLine</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value.</param>
    public static void ShowCashLine(Form? frame, int windowNo, string? value)
    {
        var info = new InfoCashLine(frame, false, windowNo, 0, value, false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showCashLine

    /// <summary>Shows the assignment info, non-modal (Java <c>showAssignment</c>).</summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value.</param>
    public static void ShowAssignment(Form? frame, int windowNo, string? value)
    {
        var info = new InfoAssignment(frame, false, windowNo, 0, value, false, false, "");
        AEnv.ShowCenterScreen(info);
    }   //  showAssignment

    /// <summary>The <c>Env.WINDOW_FIND</c> context window number, which the ported <see cref="Env"/> does not declare
    /// (Java value 1110).</summary>
    public const int WINDOW_FIND = 1110;

    /// <summary>Window width (Java <c>INFO_WIDTH</c>): 1500 when the screen is wider, else the screen width minus 100.</summary>
    protected readonly int INFO_WIDTH;

    /// <summary>Screen height (Java <c>SCREEN_HEIGHT</c>).</summary>
    protected readonly int SCREEN_HEIGHT;

    /// <summary>SysConfig name of the auto-wildcard pattern (Java <c>SYSCONFIG_INFO_AUTO_WILDCARD</c>).</summary>
    private const string SYSCONFIG_INFO_AUTO_WILDCARD = "INFO_AUTO_WILDCARD";

    /// <summary>SysConfig name of the auto-query default (Java <c>SYSCONFIG_INFO_AUTO_QUERY</c>).</summary>
    private const string SYSCONFIG_INFO_AUTO_QUERY = "INFO_AUTO_QUERY";

    /// <summary>Master (owning) window number (Java <c>p_WindowNo</c>).</summary>
    protected int p_WindowNo;

    /// <summary>Tab number that limits the context (Java <c>p_TabNo</c>).</summary>
    protected int p_TabNo;

    /// <summary>Table name (Java <c>p_tableName</c>).</summary>
    protected string p_tableName;

    /// <summary>Key column name (Java <c>p_keyColumn</c>).</summary>
    protected string p_keyColumn;

    /// <summary>Initial WHERE clause (Java <c>p_whereClause</c>, initialised to <c>""</c>).</summary>
    protected string p_whereClause = "";

    /// <summary>Whether the results of the search are saved (Java <c>p_saveResults</c>, default true).</summary>
    protected bool p_saveResults = true;

    /// <summary>Whether the layout must be rebuilt; true by default and after any dynamic change (Java
    /// <c>p_resetColumns</c>).</summary>
    protected bool p_resetColumns = true;

    /// <summary>Whether a refresh is pending (Java <c>p_triggerRefresh</c>).</summary>
    private bool p_triggerRefresh;

    /// <summary>Whether the refresh must happen immediately (Java <c>p_refreshNow</c>).</summary>
    private bool p_refreshNow;

    /// <summary>Table (Java <c>p_table</c>); set to <see langword="null"/> when the dialog is disposed.</summary>
    protected MiniTable? p_table = new();

    /// <summary>Tracking for a previously selected record (Java <c>p_selectedRecordKey</c>).</summary>
    protected int p_selectedRecordKey;

    /// <summary>OK pressed (Java <c>m_ok</c>).</summary>
    private bool m_ok;

    /// <summary>Cancel pressed — differentiates OK, Cancel and Exit (Java <c>m_cancel</c>).</summary>
    private bool m_cancel;

    /// <summary>Reset the record id: false on load, reset by any action that re-runs the query (Java
    /// <c>m_resetRecordID</c>).</summary>
    protected bool m_resetRecordID;

    /// <summary>Result ids (Java <c>m_results</c>).</summary>
    private readonly List<int> m_results = new(3);

    /// <summary>Layout of the grid (Java <c>p_layout</c>); <see langword="null"/> until the first query.</summary>
    protected Info_Column[]? p_layout;

    /// <summary>SQL FROM clause (Java <c>p_sqlFrom</c>).</summary>
    protected string? p_sqlFrom;

    /// <summary>SQL WHERE clause (Java <c>p_sqlWhere</c>).</summary>
    protected string? p_sqlWhere;

    /// <summary>SQL ORDER BY clause (Java <c>p_sqlOrder</c>).</summary>
    protected string? p_sqlOrder;

    /// <summary>Main SQL statement (Java <c>m_sqlMain</c>).</summary>
    private string? m_sqlMain;

    /// <summary>Count SQL statement (Java <c>m_sqlCount</c>).</summary>
    private string? m_sqlCount;

    /// <summary>Order-by clause (Java <c>m_sqlOrder</c>).</summary>
    private string? m_sqlOrder;

    /// <summary>
    /// Tracking of the last list-selection event (Java <c>m_lse</c>, a <c>ListSelectionEvent</c>). The port has no
    /// <c>ListSelectionEvent</c>; the ported <see cref="MiniTable.RowSelectionEvent"/> is the selection event type it does
    /// have.
    /// </summary>
    private MiniTable.RowSelectionEvent? m_lse;

    /// <summary>Loading success indicator (Java <c>p_loadedOK</c>).</summary>
    protected bool p_loadedOK;

    /// <summary>Sales-order zoom window id, or -1 (Java <c>m_SO_Window_ID</c>).</summary>
    private int m_SO_Window_ID = -1;

    /// <summary>Purchase-order zoom window id, or -1 (Java <c>m_PO_Window_ID</c>).</summary>
    private int m_PO_Window_ID = -1;

    /// <summary>Worker that loads the table (Java <c>m_worker</c>).</summary>
    private Worker? m_worker;

    /// <summary>Ignore selection events while the table is being filled (Java <c>m_ignoreEvents</c>).</summary>
    protected bool m_ignoreEvents;

    /// <summary>Logger (Java <c>log = CLogger.getCLogger(getClass())</c>).</summary>
    protected readonly CLogger log = CLogger.GetCLogger(typeof(Info));

    /// <summary>The reset button (Java <c>bReset</c>).</summary>
    private CButton bReset = new();

    /// <summary>The "auto refresh" check box (Java <c>checkAutoQuery</c>).</summary>
    private VCheckBox checkAutoQuery = new();

    /// <summary>The tooltip provider of the auto-refresh check box (a WinForms control has no tooltip property of its own;
    /// the ported <see cref="VCheckBox"/> keeps the Java tooltip text, which is shown through this provider).</summary>
    private readonly ToolTip m_checkAutoQueryToolTip = new();

    /// <summary>The south panel (Java <c>southPanel</c>).</summary>
    private CPanel southPanel = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private ConfirmPanel confirmPanel = new(true, true, true, true, true, true, true);

    /// <summary>The panel that holds the reset button (Java <c>buttonPanel</c>).</summary>
    private CPanel buttonPanel = new();

    /// <summary>The criteria grid, filled by the subordinate class (Java <c>p_criteriaGrid</c>).</summary>
    protected CPanel p_criteriaGrid = new();

    /// <summary>The detail task pane (Java <c>p_detailTaskPane</c>, a SwingX <c>JXTaskPane</c>); the port's collapsible
    /// group.</summary>
    protected CollapsiblePanel p_detailTaskPane = new(string.Empty);

    /// <summary>The add-on panel that hosts the detail pane (Java <c>addonPanel</c>).</summary>
    protected CPanel addonPanel = new();

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    protected StatusBar statusBar = new();

    /// <summary>The parameter panel (Java <c>parameterPanel</c>).</summary>
    protected CPanel parameterPanel = new();

    /// <summary>The scroll pane around the table (Java <c>scrollPane</c>).</summary>
    private CScrollPane scrollPane = new();

    /// <summary>The popup menu (Java <c>popup</c>, a <c>JPopupMenu</c>).</summary>
    private ContextMenuStrip popup = new();

    /// <summary>The calculator menu entry (Java <c>calcMenu</c>).</summary>
    private CMenuItem calcMenu = new();

    /// <summary>The zoom menu entry (Java <c>zoomMenu</c>).</summary>
    private CMenuItem zoomMenu = new();

    /// <summary>The focus owner before the table updated (Java <c>m_heldLastFocus</c>).</summary>
    protected object? m_heldLastFocus;

    /// <summary>The lead selection index (Java <c>m_leadSelection</c>).</summary>
    protected int m_leadSelection;

    /// <summary>Row of the last popup trigger, or -1 (Java <c>m_popupRow</c>).</summary>
    private int m_popupRow = -1;

    /// <summary>Column of the last popup trigger, or -1 (Java <c>m_popupColumn</c>).</summary>
    private int m_popupColumn = -1;

    /// <summary>The popup entry that raised the current action, or <see langword="null"/> (Java compared
    /// <c>e.getSource()</c> against the two <c>JMenuItem</c>s; a WinForms <see cref="ToolStripMenuItem"/> is not a
    /// <see cref="Control"/>, so the entry cannot travel through <see cref="ActionPerformed(string, Control?)"/>).</summary>
    private CMenuItem? m_popupSource;

    /// <summary>Panel that receives the focus after a table update (Java <c>m_parentPanel</c>).</summary>
    protected Control? m_parentPanel;

    /// <summary>Whether the totals row is shown (Java <c>m_showTotals</c>).</summary>
    private bool m_showTotals;

    /// <summary>Whether the Java <c>dispose</c> clean-up already ran (the port cannot override <see cref="Form.Dispose()"/>,
    /// so the clean-up is shared by <see cref="Dispose(bool)"/> and <see cref="DisposeDialog"/>).</summary>
    private bool m_cleanupDone;

    /// <summary>
    /// Detail constructor (Java <c>Info(Frame, boolean, int, String, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="tableName">table name.</param>
    /// <param name="keyColumn">key column name.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved in the context.</param>
    /// <param name="whereClause">where clause.</param>
    protected Info(Form? frame, bool modal, int windowNo,
        string tableName, string keyColumn,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal)
    {
        var screen = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1500, 900);
        INFO_WIDTH = screen.Width > 1500 ? 1500 : screen.Width - 100;

        //	Java sized the Info dialog from its content (INFO_WIDTH and a ~300 px table plus the parameter and confirm rows). The
        //	ported CDialog kept WinForms' 300x300 default, so the table and the buttons overflowed a tiny window.
        MinimumSize = new Size(INFO_WIDTH, 600);
        Size = new Size(INFO_WIDTH, Math.Max(600, screen.Height - 120));
        SCREEN_HEIGHT = screen.Height;

        log.Info("WinNo=" + p_WindowNo + " " + whereClause);
        p_saveResults = saveResults;
        p_tableName = tableName;
        p_keyColumn = keyColumn;
        p_table?.SetMultiSelection(multiSelection);
        p_WindowNo = windowNo;
        p_TabNo = 0;
        //
        //  Java: frameClass == AWindow.class -> get the active tab to limit the context (the APanel may not have a panel
        //  yet, which is the null the Java code guards against).
        if (frame is AWindow window && window.GetAPanel() is { } panel && panel.GetCurrentTab() is { } tab)
        {
            p_TabNo = tab.GetTabNo();
        }

        //
        if (whereClause is null || whereClause.IndexOf('@') == -1)
        {
            SetWhereClause(whereClause);
        }
        else
        {
            var tempClause = ParseContext(Env.GetCtx(), p_WindowNo, whereClause, false);
            if (tempClause.Length == 0)
            {
                log.Log(LogLevel.Severe, "Cannot parse context= " + whereClause, null);
            }

            SetWhereClause(tempClause);
        }

        try
        {
            JbInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "Info", ex);
        }
    }   //  Info

    /// <summary>
    /// Static initialisation of the dialog controls (Java <c>jbInit</c>).
    /// </summary>
    /// <remarks>
    /// The Java body adds the panels with <c>BorderLayout</c> constraints; the port expresses the same NORTH/CENTER/SOUTH
    /// arrangement with docking (see the type remarks). The method no longer throws in the port (the ported constructors do
    /// not), so Java's <c>throws Exception</c> disappears; the constructor keeps its <c>try/catch</c>, as Java did.
    /// </remarks>
    protected void JbInit()
    {
        var table = p_table!;

        //	Java (Info.java:482-484): the content pane is a BorderLayout — parameterPanel NORTH, scrollPane CENTER,
        //	southPanel SOUTH. The port hosts it in a root CPanel with the ported BorderLayout, so the three bands come from the
        //	layout manager and CENTER always takes the remaining space.
        var rootPanel = new CPanel { Dock = DockStyle.Fill };
        var rootLayout = new Compiere.Swing.Layout.BorderLayout();
        rootPanel.SetLayout(rootLayout);
        Controls.Add(rootPanel);
        rootLayout.Add(rootPanel, parameterPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        rootLayout.Add(rootPanel, scrollPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        rootLayout.Add(rootPanel, southPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //]
        var aa = new AppsAction(ConfirmPanel.A_RESET, null, "reset");
        bReset = (CButton)aa.GetButton()!;
        bReset.Margin = ConfirmPanel.s_insets;
        bReset.Size = new Size(bReset.Height, bReset.Height);
        var bSize = bReset.Size;
        bSize.Height = bReset.Height;
        bSize.Width = bReset.Height;
        bReset.MaximumSize = bSize;     //  Make it square
        bReset.Click += (_, _) => ActionPerformed(ConfirmPanel.A_RESET, bReset);
        //]
        buttonPanel = new CPanel();
        buttonPanel.SetLayout(new Compiere.Swing.Layout.FlowLayout(Compiere.Swing.Layout.FlowLayout.LEFT));	//	Java: FlowLayout(LEFT)
        buttonPanel.Controls.Add(bReset);
        //]
        //	p_criteriaGrid is filled by the subordinate class. Java (Info.java:503-505): parameterPanel BorderLayout with the reset
        //	button panel WEST and the criteria grid CENTER.
        var criteriaLayout = new Compiere.Swing.Layout.BorderLayout();
        parameterPanel.SetLayout(criteriaLayout);
        criteriaLayout.Add(parameterPanel, buttonPanel, Compiere.Swing.Layout.BorderLayout.WEST);
        criteriaLayout.Add(parameterPanel, p_criteriaGrid, Compiere.Swing.Layout.BorderLayout.CENTER);
        //]
        //  Setup the detail panel if used. Java: JXTaskPane → the ported CollapsiblePanel.
        p_detailTaskPane.Visible = false;
        p_detailTaskPane.SetCollapsed(true);
        var taskPaneUi = AdempiereTaskPaneUI.CreateUI(p_detailTaskPane);
        _ = taskPaneUi;
        p_detailTaskPane.GetCollapsiblePane().BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground();
        p_detailTaskPane.GetCollapsiblePane().ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Issue();
        addonPanel.Controls.Add(p_detailTaskPane);
        p_detailTaskPane.Dock = DockStyle.Fill;   //  Allow auto resizing of the panel
        addonPanel.AutoSize = true;
        addonPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        addonPanel.MinimumSize = new Size(0, 0);
        //]
        //  Java (Info.java:517-520): southPanel BorderLayout — addonPanel NORTH, confirmPanel CENTER, statusBar SOUTH.
        var southLayout = new Compiere.Swing.Layout.BorderLayout();
        southPanel.SetLayout(southLayout);
        southLayout.Add(southPanel, addonPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        southLayout.Add(southPanel, confirmPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        southLayout.Add(southPanel, statusBar, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //]
        scrollPane.GetViewport().Controls.Add(table);
        table.Dock = DockStyle.Fill;
        //]
        //
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.GetResetButton()!.Visible = HasReset();
        confirmPanel.GetCustomizeButton()!.Visible = HasCustomize();
        confirmPanel.GetHistoryButton()!.Visible = HasHistory();
        confirmPanel.GetZoomButton()!.Visible = HasZoom();
        confirmPanel.SetOKVisible(p_saveResults);   //  Only show the OK button if we intend to save
        //
        var print = ConfirmPanel.CreatePrintButton(true);
        print.Click += (_, _) => ActionPerformed(ConfirmPanel.A_PRINT, print);
        confirmPanel.AddComponent(print);
        //
        checkAutoQuery.Text = Msg.GetMsg(Env.GetCtx(), "AutoRefresh");
        m_checkAutoQueryToolTip.SetToolTip(checkAutoQuery, Msg.GetMsg(Env.GetCtx(), "AutoRefresh"));
        checkAutoQuery.Name = "AutoQuery";
        checkAutoQuery.Checked = string.Equals(
            MSysConfig.GetValue(SYSCONFIG_INFO_AUTO_QUERY, "Y", Env.GetAD_Client_ID(Env.GetCtx())), "Y",
            StringComparison.Ordinal);
        checkAutoQuery.Click += (_, _) => ActionPerformed(string.Empty, checkAutoQuery);
        //	Java: CPanel leftButtons = (CPanel)confirmPanel.getComponent(1) — the second component of the confirm panel. The port's
        //	ConfirmPanel builds that slot with a FlowLayoutPanel, so the cast to CPanel threw an InvalidCastException in every Info window
        //	(the Java type is an implementation detail here); the Control surface is all this code needs.
        Control leftButtons = confirmPanel.Controls[1];	//	Index 0 is OK-Cancel on the right
        leftButtons.Controls.Add(checkAutoQuery);
        leftButtons.Controls.SetChildIndex(checkAutoQuery, 0); //  Add the check box on the very left before the refresh icon
        //
        popup.Items.Add(zoomMenu);
        zoomMenu.SetText(Msg.GetMsg(Env.GetCtx(), "Zoom"));
        //  Java: new ImageIcon(getResource("images/Zoom16.gif")) — no such glyph in the port's icon set (documented gap).
        zoomMenu.Click += (_, _) => PopupActionPerformed("Zoom", zoomMenu);
        //
        popup.Items.Add(calcMenu);
        calcMenu.SetText(Msg.GetMsg(Env.GetCtx(), "Calculator"));
        //  Java: new ImageIcon(getResource("images/Calculator16.gif")) — see above.
        calcMenu.Click += (_, _) => PopupActionPerformed("Calculator", calcMenu);
        //
        //  Table Selection (invoked before setting the column class so that row selection is enabled).
        table.SetKeyColumnIndex(-1);
        //  Java: setCellSelectionEnabled(false)/setColumnSelectionAllowed(false)/setRowSelectionAllowed(true) — a
        //  DataGridView cannot combine cell and row selection; MiniTable is row based (its own remarks).
        table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        //  Override the Enter key (Java's InputMap/ActionMap pairs) — see the type remarks.
        table.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.SuppressKeyPress = true;
            if (p_saveResults)
            {
                DoDispose();
            }
            //  else: Java mapped ENTER to "doNothing".
        };
        table.SelectionChanged += (_, _) =>
            ValueChanged(new MiniTable.RowSelectionEvent(table, 0)); //  To enable buttons
        table.MouseDoubleClick += (_, e) => MouseClicked(e);
        table.MouseDown += (_, e) => MousePressed(e);
        table.MouseUp += (_, e) => MouseReleased(e);
        //  Java: addPropertyChangeListener("p_table_update", this) — no WinForms counterpart; see the type remarks.
        //
        m_parentPanel = p_criteriaGrid;   //  Default location for the focus after a table update
        //
        EnableButtons();
    }   //  jbInit

    /// <summary>Whether the data loaded correctly (Java <c>loadedOK</c>).</summary>
    /// <returns>the flag.</returns>
    public bool LoadedOK() => p_loadedOK;

    /// <summary>Sets the status line and yields the thread (Java <c>setStatusLine</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="error">whether the text reports an error.</param>
    public void SetStatusLine(string? text, bool error)
    {
        statusBar.SetStatusLine(text, error);
        _ = Thread.Yield();
    }   //  setStatusLine

    /// <summary>Sets the status-bar database text (Java <c>setStatusDB</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetStatusDB(string? text)
    {
        statusBar.SetStatusDB(text);
    }   //  setStatusDB

    /// <summary>
    /// Prepares the table and builds the SQL (<c>m_sqlMain</c>, <c>m_sqlCount</c>, <c>m_sqlOrder</c>) and sizes the window
    /// (Java <c>prepareTable</c>).
    /// </summary>
    /// <param name="layout">the layout array.</param>
    /// <param name="from">the from clause.</param>
    /// <param name="staticWhere">the static where clause.</param>
    /// <param name="orderBy">the order-by clause, or <see langword="null"/>.</param>
    protected void PrepareTable(Info_Column[] layout, string? from, string? staticWhere, string? orderBy)
    {
        var table = p_table;
        if (table is null)
        {
            return;
        }

        p_layout = layout;

        //  For dynamic columns the table is wiped.
        if (p_resetColumns)
        {
            //  Java also toggles the auto-create-columns flag; an unbound ported grid is never model-driven (documented gap).
            table.SetRowCount(0);
            //  Wipe the columns and the table data.
            table.Columns.Clear();
            //  Zero out the index.
            table.SetColorColumn(-1);

            //  Prevent repeats
            p_resetColumns = false;
        }

        var sql = new StringBuilder("SELECT ");
        //  add columns & sql
        for (var i = 0; i < layout.Length; i++)
        {
            if (i > 0)
            {
                _ = sql.Append(", ");
            }

            _ = sql.Append(layout[i].GetColSQL());
            //  adding ID column
            if (layout[i].IsIDcol())
            {
                _ = sql.Append(',').Append(layout[i].GetIDcolSQL());
            }

            //  add to model
            table.AddColumn(layout[i].GetColHeader() ?? string.Empty);
            if (layout[i].IsColorColumn())
            {
                table.SetColorColumn(i);
            }

            if (layout[i].GetColClass() == typeof(IDColumn))
            {
                table.SetKeyColumnIndex(i);
            }
        }

        //  set editors (two steps)
        for (var i = 0; i < layout.Length; i++)
        {
            table.SetColumnClass(i, layout[i].GetColClass(), layout[i].IsReadOnly(),
                layout[i].GetColHeader());
        }

        _ = sql.Append(" FROM ").Append(from);
        //
        _ = sql.Append(" WHERE ").Append(staticWhere);
        m_sqlMain = sql.ToString();
        m_sqlCount = "SELECT COUNT(*) FROM " + from + " WHERE " + staticWhere;
        //
        m_sqlOrder = "";
        if (!string.IsNullOrEmpty(orderBy))
        {
            m_sqlOrder = " ORDER BY " + orderBy;
        }

        if (table.GetKeyColumnIndex() == -1)
        {
            log.Log(LogLevel.Severe, "No KeyColumn - " + sql, null);
        }

        //  Window Sizing
        parameterPanel.MinimumSize = new Size(INFO_WIDTH, parameterPanel.PreferredSize.Height);	//	PreferredSize is read-only in WinForms.
        //  [FR 1823612] Product Info Screen Improvements
        scrollPane.MinimumSize = new Size(INFO_WIDTH, 300);	//	PreferredSize is read-only in WinForms.
    }   //  prepareTable

    /// <summary>Executes the query in the worker (Java <c>executeQuery</c>).</summary>
    protected void ExecuteQuery()
    {
        //  ignore when running
        if (m_worker is not null && m_worker.IsAlive())
        {
            return;
        }

        //  ignore if we are about to be closed
        if (m_ok)
        {
            return;
        }

        //  Get ready
        PrepForRequery();
        //
        if (!TestCount())
        {
            return;
        }

        Cursor = Cursors.WaitCursor;
        SetStatusLine(Msg.GetMsg(Env.GetCtx(), "StartSearch"), false);
        log.Info("executeQuery: starting worker, sqlMain=" + (m_sqlMain is null ? "<null>" : m_sqlMain.Length + " chars"));
        m_worker = new Worker(this);
        m_worker.Start();
    }   //  executeQuery

    /// <summary>
    /// Tests the row count against the role's query limit (Java <c>testCount</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the result may be displayed.</returns>
    private bool TestCount()
    {
        var start = Environment.TickCount64;
        var dynWhere = GetSQLWhere();
        var sql = new StringBuilder(m_sqlCount ?? string.Empty);
        if (dynWhere.Length > 0)
        {
            _ = sql.Append(dynWhere);   //  includes first AND
        }

        var countSql = Msg.ParseTranslation(Env.GetCtx(), sql.ToString());  //  Variables
        countSql = MRole.GetDefault().AddAccessSQL(countSql, GetTableName(),
            MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        log.Finer(countSql);
        var no = -1;
        try
        {
            using var pstmt = DB.PrepareStatement(countSql, SetParameters(true), null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                no = JdbcRead.GetInt(rs, 0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, countSql, e);
            no = -2;
        }

        log.Fine("#" + no + " - " + (Environment.TickCount64 - start) + "ms");	//	Java: log.fine(...)
        //  Armen: add role checking (Patch #1694788)
        var role = MRole.GetDefault();
        if (role.IsQueryMax(no))
        {
            return ADialog.Ask(p_WindowNo, this, WithDetail("InfoHighRecordCount", no.ToString(CultureInfo.InvariantCulture)));
        }

        return true;
    }   //  testCount

    /// <summary>
    /// Saves the selection — called by the dispose path (Java <c>saveSelection</c>).
    /// </summary>
    protected void SaveSelection()
    {
        //  Already disposed
        var table = p_table;
        if (table is null)
        {
            return;
        }

        log.Config("OK=" + m_ok);
        if (!m_ok)      //  did not press OK
        {
            m_results.Clear();
            ClearTable();
            p_table = null;
            return;
        }

        //  Multi Selection
        if (table.IsMultiSelection())
        {
            m_results.AddRange(GetSelectedRowKeys());
        }
        else    //  singleSelection
        {
            var data = GetSelectedRowKey();
            if (data is not null)
            {
                m_results.Add(data.Value);
            }
        }

        log.Config(GetSelectedSQL());

        //  Save the settings of the detail info screens
        SaveSelectionDetail();
        //  Clean-up
        ClearTable();
        p_table = null;
    }   //  saveSelection

    /// <summary>
    /// Removes the table's rows and columns (Java's <c>JTable.removeAll()</c> in the dispose path). The ported grid keeps its
    /// data in its own rows/columns, so both are cleared.
    /// </summary>
    private void ClearTable()
    {
        var table = p_table;
        if (table is null)
        {
            return;
        }

        table.SetRowCount(0);
        table.Columns.Clear();
    }

    /// <summary>Returns the key of the currently selected row, or <see langword="null"/> (Java
    /// <c>getSelectedRowKey</c>).</summary>
    /// <returns>the selected key.</returns>
    protected int? GetSelectedRowKey()
    {
        var selectedDataList = GetSelectedRowKeys();
        if (selectedDataList.Count == 0)
        {
            return null;
        }

        return selectedDataList[0];
    }   //  getSelectedRowKey

    /// <summary>
    /// Returns the keys of the selected row(s) based on the layout defined in <see cref="PrepareTable"/> (Java
    /// <c>getSelectedRowKeys</c>, by ashley).
    /// </summary>
    /// <returns>the ids when a selection is present.</returns>
    protected List<int> GetSelectedRowKeys()
    {
        var selectedDataList = new List<int>();
        var table = p_table;
        if (table is null)
        {
            return selectedDataList;
        }

        if (table.GetKeyColumnIndex() == -1)
        {
            return selectedDataList;
        }

        if (table.IsMultiSelection())
        {
            var rows = table.GetRowCount();
            for (var row = 0; row < rows; row++)
            {
                //  If this is the Totals row (last row), skip it — teo_sarca [ 2860556 ]
                if (table.GetShowTotals() && row == rows - 1)
                {
                    continue;
                }

                var data = table.GetValueAt(row, table.ConvertColumnIndexToView(table.GetKeyColumnIndex()));
                if (data is IDColumn dataColumn)
                {
                    if (dataColumn.IsSelected() && dataColumn.GetRecord_ID() is int recordId)
                    {
                        selectedDataList.Add(recordId);
                    }
                }
                else
                {
                    log.Severe("For multiple selection, IDColumn should be key column for selection");
                }
            }
        }

        if (selectedDataList.Count == 0)
        {
            int row;
            if (table.GetRowCount() <= 0)   //  Trap NPE
            {
                row = -1;
            }
            else
            {
                row = table.GetSelectedRow();
            }

            if (row != -1 && table.GetKeyColumnIndex() != -1)
            {
                var data = table.GetValueAt(row, table.ConvertColumnIndexToView(table.GetKeyColumnIndex()));
                if (data is IDColumn idColumn && idColumn.GetRecord_ID() is int selectedId)
                {
                    selectedDataList.Add(selectedId);
                }

                if (data is int integerValue)
                {
                    selectedDataList.Add(integerValue);
                }
            }
        }

        return selectedDataList;
    }   //  getSelectedRowKeys

    /// <summary>Returns the selected keys as boxed integers (Java <c>getSelectedKeys</c>).</summary>
    /// <returns>the keys, or <see langword="null"/> when nothing was selected with OK.</returns>
    public object[]? GetSelectedKeys()
    {
        if (!m_ok || m_results.Count == 0)
        {
            return null;
        }

        var values = new object[m_results.Count];
        for (var i = 0; i < m_results.Count; i++)
        {
            values[i] = m_results[i];
        }

        return values;
    }   //  getSelectedKeys;

    /// <summary>Returns the (first) selected key (Java <c>getSelectedKey</c>).</summary>
    /// <returns>the key, or <see langword="null"/>.</returns>
    public object? GetSelectedKey()
    {
        if (!m_ok || m_results.Count == 0)
        {
            return null;
        }

        return m_results[0];
    }   //  getSelectedKey

    /// <summary>
    /// Selects the row of a particular record id when it is found in the table (Java <c>setSelectedRow</c>).
    /// </summary>
    /// <param name="record_id">the record id; 0 selects the first row.</param>
    /// <returns><see langword="true"/> when successful.</returns>
    protected bool SetSelectedRow(int record_id)
    {
        var table = p_table;
        //  Is there a key column?
        if (table is null || table.GetKeyColumnIndex() == -1)
        {
            return false;
        }

        //  If the query is empty, return
        if (table.GetRowCount() == 0)
        {
            return false;
        }

        if (table.IsMultiSelection() && table.IsDefaultSelected())  //  Select all by default
        {
            return false;   //  All rows will be selected by default
        }

        if (record_id <= 0)
        {
            //  Select the first record
            ChangeSelection(table, 0, table.GetKeyColumnIndex(), false, false);
            log.Fine("Selected the first record shown");
            return true;
        }

        //  Is the record already selected?
        var selectedKey = GetSelectedKey();
        if (selectedKey is int key && key == record_id)  //  We're already there
        {
            return true;
        }

        //  Nothing or the wrong row selected - try to find the record in the table
        var rows = table.GetRowCount();

        //  Ignore the total row
        if (table.GetShowTotals())
        {
            rows -= 1;
        }

        for (var row = 0; row < rows; row++)
        {
            var data = table.GetValueAt(row, table.ConvertColumnIndexToView(table.GetKeyColumnIndex()));
            if (data is IDColumn dataColumn && dataColumn.GetRecord_ID() == record_id)
            {
                ChangeSelection(table, row, table.GetKeyColumnIndex(), false, false);
                log.Fine("Record_ID = " + record_id + " found at row " + row);
                return true;
            }
        }

        //  record_id not found in the current list. Select the first shown.
        ChangeSelection(table, 0, table.GetKeyColumnIndex(), false, false);
        log.Fine("Record_ID = " + record_id + " not found in the current table. Selecting the first record.");
        return true;
    }   //  setSelectedRow

    /// <summary>Whether the next search is triggered automatically (Java <c>autoQuery</c>).</summary>
    /// <returns><see langword="true"/> when the auto-refresh check box is selected.</returns>
    public bool AutoQuery() => checkAutoQuery.Checked;

    /// <summary>Whether the dialog was cancelled (Java <c>isCancelled</c>).</summary>
    /// <returns><see langword="true"/> when Cancel was pressed.</returns>
    public bool IsCancelled() => m_cancel;

    /// <summary>Returns the where clause for the (first) selected key (Java <c>getSelectedSQL</c>).</summary>
    /// <returns>the WHERE clause, or <c>""</c> when there is no result.</returns>
    public string GetSelectedSQL()
    {
        //  No results
        var keys = GetSelectedKeys();
        if (keys is null || keys.Length == 0)
        {
            log.Config("No Results - OK=" + m_ok + ", Cancel=" + m_cancel);
            return "";
        }

        //
        var sb = new StringBuilder(GetKeyColumn());
        if (keys.Length > 1)
        {
            _ = sb.Append(" IN (");
        }
        else
        {
            _ = sb.Append('=');
        }

        //  Add elements
        for (var i = 0; i < keys.Length; i++)
        {
            if (GetKeyColumn().EndsWith("_ID", StringComparison.Ordinal))
            {
                _ = sb.Append(keys[i].ToString()).Append(',');
            }
            else
            {
                _ = sb.Append('\'').Append(keys[i].ToString()).Append("',");
            }
        }

        _ = sb.Remove(sb.Length - 1, 1);
        if (keys.Length > 1)
        {
            _ = sb.Append(')');
        }

        return sb.ToString();
    }   //  getSelectedSQL;

    /// <summary>Tests a text field's WHERE parameter for validity (Java <c>isValidSQLText(CTextField)</c>).</summary>
    /// <param name="f">the text field.</param>
    /// <returns><see langword="true"/> when the text is usable.</returns>
    public static bool IsValidSQLText(CTextField? f)
        => f?.Text is { Length: > 0 } text && IsValidSQLText(text);

    /// <summary>Tests a WHERE parameter for validity (Java <c>isValidSQLText(String)</c>).</summary>
    /// <param name="s">the string.</param>
    /// <returns><see langword="true"/> when the string is not empty.</returns>
    /// <remarks>Java does not trap a single "%": it is a valid search for all non-null values.</remarks>
    public static bool IsValidSQLText(string s) => s.Length > 0;

    /// <summary>Returns the SQL WHERE parameter of a text field (Java <c>getSQLText(CTextField)</c>).</summary>
    /// <param name="f">the text field.</param>
    /// <returns>upper-case text with the configured wild cards.</returns>
    public static string GetSQLText(CTextField f) => GetSQLText(f.Text ?? string.Empty);

    /// <summary>Returns the SQL WHERE parameter, upper-cased and with the configured wild cards (Java
    /// <c>getSQLText(String)</c>).</summary>
    /// <param name="s">the string.</param>
    /// <returns>upper-case text with the configured wild cards.</returns>
    public static string GetSQLText(string s)
    {
        var text = s.ToUpperInvariant();

        //  Check the configuration for the wild card pattern to apply:
        //  "%*" for first-only, "*%" for last-only, "%*%" for both or "*" for none.
        //  The default is last-only; "%" or "%%" are valid and are interpreted as both.
        var wildCardPattern = MSysConfig.GetValue(SYSCONFIG_INFO_AUTO_WILDCARD, "*%", Env.GetAD_Client_ID(Env.GetCtx()));
        wildCardPattern ??= "*%";

        if (wildCardPattern.StartsWith('%') && !text.StartsWith('%'))
        {
            text = "%" + text;
        }

        if (wildCardPattern.EndsWith('%') && !text.EndsWith('%'))
        {
            text += "%";
        }

        //  Need static logger
        var mlog = CLogger.Get();
        mlog.Fine("String with wild cards: " + text);

        return text;
    }   //  getSQLText

    /// <summary>
    /// Property-change listener for the table update (Java <c>propertyChange</c>). The ported <see cref="MiniTable"/> has
    /// no property-change registration, so the <see cref="Worker"/> calls this method directly at the end of a load.
    /// </summary>
    /// <param name="e">the event.</param>
    public void PropertyChange(PropertyChangeEvent e)
    {
        //  Respond to updates to the table
        if (e.PropertyName == "p_table_update")
        {
            //  One query has been performed. From now on ignore the record_id and use the search criteria.
            m_resetRecordID = true;     //  A new record ID will be selected

            var table = p_table;
            //  Try to reselect the record
            if (table is null || !SetSelectedRow(p_selectedRecordKey))
            {
                //  Nothing was selected, or the query is empty
                NoRecordSelected();
            }
            else    //  Found and selected the same record or selected the first record
            {
                RecordSelected(table.GetLeadRowKey());
            }

            p_selectedRecordKey = 0;

            //  Return the focus to where it is expected to be
            m_parentPanel?.Focus();
            switch (m_heldLastFocus)
            {
                case CTextField textField:
                    _ = textField.Focus();
                    break;
                case VLookup lookup:
                    _ = lookup.Focus();
                    break;
                case VCheckBox checkBox:
                    _ = checkBox.Focus();
                    break;
            }

            EnableButtons();
        }
    }

    /// <summary>A record was selected — synchronise the subordinate tables (Java <c>recordSelected</c>).</summary>
    /// <param name="key">the key of the selected record.</param>
    protected virtual void RecordSelected(int key)
    {
        return;
    }

    /// <summary>No record was selected — synchronise the subordinate tables (Java <c>noRecordSelected</c>).</summary>
    protected virtual void NoRecordSelected()
    {
        return;
    }

    /// <summary>
    /// Dispatches a popup entry through the action listener. Java's <c>JMenuItem</c>s were the <c>ActionEvent</c> source
    /// themselves; a WinForms <see cref="ToolStripMenuItem"/> is not a <see cref="Control"/>, so the entry is recorded for
    /// the source tests in <see cref="ActionPerformed"/> and the dialog is handed over as the source control (none of the
    /// control-type branches matches it, as none matched a menu item in Java).
    /// </summary>
    /// <param name="actionCommand">the action command of the entry.</param>
    /// <param name="source">the popup entry.</param>
    private void PopupActionPerformed(string actionCommand, CMenuItem source)
    {
        m_popupSource = source;
        try
        {
            ActionPerformed(actionCommand, this);
        }
        finally
        {
            m_popupSource = null;
        }
    }

    /// <summary>
    /// Button action listener and popup-menu handler (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (!p_loadedOK)
        {
            return;
        }

        var cmd = actionCommand;
        if (cmd.Equals("CausedFocusEvent", StringComparison.Ordinal))
        {
            return;
        }

        if (source is not null)
        {
            //  Keep the focus on the source field if the table updates
            m_heldLastFocus = ActiveControl;

            //  Popup => Calculator
            if (ReferenceEquals(source, calcMenu) || ReferenceEquals(m_popupSource, calcMenu))
            {
                if (m_popupRow >= 0 && m_popupColumn >= 0)
                {
                    var data = p_table?.GetValueAt(m_popupRow, m_popupColumn);
                    decimal? number = null;
                    try
                    {
                        if (data is not null)
                        {
                            if (data is decimal amount)
                            {
                                number = amount;
                            }
                            else if (decimal.TryParse(Convert.ToString(data, CultureInfo.InvariantCulture),
                                         NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                            {
                                number = parsed;
                            }
                        }
                    }
                    catch (Exception)
                    {
                        //  Java swallows the formatting exception too.
                    }

                    //  Java: new Calculator(null, number); c.setVisible(true) — a modal dialog that disposes itself on close
                    //  (Calculator's own DISPOSE_ON_CLOSE). WinForms needs ShowDialog for the modal show, and an explicit
                    //  dispose because a closed form is only hidden.
                    using var calculator = new Calculator(null, number);
                    calculator.ShowDialog();
                }

                return;
            }
            //  Popup => zoom
            else if (ReferenceEquals(source, zoomMenu) || ReferenceEquals(m_popupSource, zoomMenu))
            {
                if (m_popupRow >= 0 && m_popupColumn >= 0 && p_table is not null)
                {
                    Zoom(p_table.GetRowKey(m_popupRow));
                }

                return;
            }   //  zoom
            else if (cmd.Equals(ConfirmPanel.A_OK, StringComparison.Ordinal))
            {
                //  The enter key is mapped to the OK button, which closes the dialog. Do not let this happen if there
                //  are outstanding changes to any of the VLookup fields in the criteria.
                if (HasOutstandingChanges())
                {
                    return;
                }

                //  We might close
                p_triggerRefresh = false;
            }
            else if (source is VComboBox comboBox)
            {
                if (comboBox.Parent is VLookup vlookup)
                {
                    m_heldLastFocus = vlookup;

                    //  Discard changes from mouse movements and keyboard entries; respond only to the Enter key, which
                    //  causes "comboBoxEdited". VLookups trigger multiple events in search mode, so events that carry no
                    //  change from the last action are rejected.
                    if (cmd.Equals("comboBoxChanged", StringComparison.Ordinal))
                    {
                        if (!vlookup.HasChanged())
                        {
                            return;
                        }

                        p_triggerRefresh = true;
                    }
                    else if (cmd.Equals("comboBoxEdited", StringComparison.Ordinal))
                    {
                        if (!vlookup.HasChanged() && !HasOutstandingChanges())
                        {
                            _ = vlookup.Focus();
                            return;
                        }

                        p_triggerRefresh = true;
                    }
                }
            }
            else if (source is CTextField tf)
            {
                if (tf.Parent is VLookup)
                {
                    //  Ignore it: the user typed into the VLookup text field. Look for events from the VLookup
                    //  VComboBox component instead.
                    return;
                }
                else if (tf.HasChanged() || HasOutstandingChanges())    //  The change may have come from another field
                {
                    p_triggerRefresh = true;
                }
                else
                {
                    //  Special case where text fields do not change but cause an event: interpret this as a click of the
                    //  OK button and close, EXCEPT if the dialog was opened from a menu.
                    if (p_TabNo == 0)
                    {
                        return;
                    }

                    DisposeDialog(true);    //  Save the selection and close
                }
            }
            else if (source is VCheckBox cb)
            {
                //  Check-box changes generally always cause a refresh; capture the changes that do not.
                p_triggerRefresh = true;

                if (cb.Name.Equals("AutoQuery", StringComparison.Ordinal))
                {
                    //  Only trigger a refresh if the check box is selected
                    if (!cb.Checked)
                    {
                        return;
                    }
                }
            }

            //  Check if the table needs a reset. The flag is reset when the table is reset; the first change triggers
            //  the reset.
            p_resetColumns = p_resetColumns || ColumnIsDynamic(source);
        }   //  source is not null

        if (cmd.Equals(ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            DisposeDialog(p_saveResults);
        }
        else if (cmd.Equals(ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            m_cancel = true;
            DisposeDialog(false);
        }
        else if (cmd.Equals(ConfirmPanel.A_REFRESH, StringComparison.Ordinal))
        {
            //  Refresh always causes a requery in case the underlying tables changed, even if the criteria did not.
            p_resetColumns = true;
            p_triggerRefresh = true;
            p_refreshNow = true;
        }
        else if (cmd.Equals(ConfirmPanel.A_HISTORY, StringComparison.Ordinal))
        {
            ShowHistory(p_table?.GetLeadRowKey() ?? 0);
        }
        else if (cmd.Equals(ConfirmPanel.A_CUSTOMIZE, StringComparison.Ordinal))
        {
            Customize();
        }
        else if (cmd.Equals(ConfirmPanel.A_ZOOM, StringComparison.Ordinal))
        {
            //	Diagnostic: the smoke run logged two Info zooms without any click, so the caller is recorded for this command.
            log.Config("A_ZOOM from: " + Environment.StackTrace);
            Zoom(p_table?.GetLeadRowKey() ?? 0);
        }
        else if (cmd.Equals(ConfirmPanel.A_RESET, StringComparison.Ordinal))
        {
            //  Go back to the defaults
            p_loadedOK = false;     //  Prevent other actions
            InitInfo();
            p_loadedOK = true;
            //
            p_resetColumns = true;
            p_triggerRefresh = true;
        }
        else if (cmd.Equals(ConfirmPanel.A_PRINT, StringComparison.Ordinal))
        {
            PrintScreenPainter.PrintScreen(this);
        }

        //  Refresh if the auto-query feature is selected or the refresh button was clicked.
        if (p_triggerRefresh && (p_refreshNow || AutoQuery()))
        {
            //  Something changed, so save the state and prepare for the query
            ExecuteQuery();
        }

        //  Reset the flags
        p_triggerRefresh = false;
        p_refreshNow = false;
    }   //  actionPerformed

    /// <summary>
    /// Prepares for a re-query: captures the state and, when dynamic changes are pending, rebuilds the table (Java
    /// <c>prepForRequery</c>).
    /// </summary>
    protected virtual void PrepForRequery()
    {
        //  Capture the state
        SetFieldOldValues();
        //  Find what is currently selected; the re-selection happens in the property-change handler.
        var selectedKey = GetSelectedRowKey();
        if (selectedKey is not null && selectedKey.Value != 0)
        {
            p_selectedRecordKey = selectedKey.Value;
        }

        //
        if (p_resetColumns)     //  Reset the table
        {
            PrepareTable(GetTableLayout() ?? [], GetFromClause(), GetWhereClause(), GetOrderClause());
            p_table?.SetShowTotals(GetShowTotals());
            p_resetColumns = false;
        }
    }

    /// <summary>
    /// Table selection changed (Java <c>valueChanged(ListSelectionEvent)</c>).
    /// </summary>
    /// <param name="lse">the selection event (the port's <see cref="MiniTable.RowSelectionEvent"/>).</param>
    public void ValueChanged(MiniTable.RowSelectionEvent lse)
    {
        var table = p_table;
        //  ValueChanged triggered by the count can be ignored; the event is fired in the worker's run() when the table
        //  is cleared.
        if (m_ignoreEvents || table is null || table.GetRowCount() == 0)
        {
            return;
        }

        //  Mouse events cause duplicate firings of the valueChanged event; trap the duplicate.
        if (ReferenceEquals(m_lse, lse))
        {
            return;
        }

        m_lse = lse;
        //
        RecordSelected(table.GetLeadRowKey());
        EnableButtons();
    }   //  ValueChanged

    /// <summary>
    /// Zooms to a window with a query (Java <c>zoom(int, MQuery)</c>).
    /// </summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="zoomQuery">the query.</param>
    protected void Zoom(int AD_Window_ID, MQuery zoomQuery)
    {
        Cursor = Cursors.WaitCursor;
        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, zoomQuery))
        {
            return;
        }

        AEnv.AddToWindowManager(frame);
        //  A modal window causes a UI lock.
        if (ModalMode)
        {
            //  Java: setModal(false) — a WinForms form's modality cannot be removed; the dialog is disposed as Java did.
            DisposeDialog(false);   //  VLookup.actionButton - Result = null (not cancelled)
        }
        else
        {
            Cursor = Cursors.Default;
        }

        //  VLookup gets the info after the method finishes
        var thread = new Thread(() =>
        {
            try
            {
                Thread.Sleep(50);
            }
            catch (Exception)
            {
                //  Java swallows the interruption too.
            }

            AEnv.ShowCenterScreen(frame);
        })
        {
            IsBackground = true,
        };
        thread.Start();
    }   //  zoom

    /// <summary>
    /// Disposes the dialog (Java's parameterless <c>dispose()</c>, which called <c>dispose(false)</c>).
    /// </summary>
    /// <remarks>
    /// The Java <c>dispose()</c> override cannot keep its name in the port: <see cref="Form.Dispose()"/> is not virtual, so
    /// the clean-up is the <see cref="Dispose(bool)"/> override, which runs with <c>ok = false</c> exactly like Java's
    /// <c>dispose(false)</c>.
    /// </remarks>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !m_cleanupDone)
        {
            DisposeInternal(false);
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Disposes the dialog when the user closes it (Java <c>CDialog</c>'s <c>DISPOSE_ON_CLOSE</c> close operation).
    /// </summary>
    /// <remarks>
    /// Java's close operation disposes the dialog, and the whole clean-up of this class hangs off that dispose. A WinForms
    /// form is only <i>hidden</i> when it is closed — even when it was shown with <see cref="Form.ShowDialog()"/> — so
    /// closing an Info window would leave the worker, the result grid and the native handles alive. The dispose is
    /// therefore forced once the close has completed; the re-entry guard keeps the explicit dispose of the callers
    /// (the OK/Cancel buttons call <see cref="DisposeDialog"/>) from running the clean-up twice.
    /// </remarks>
    /// <param name="e">the close event arguments.</param>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        if (!m_cleanupDone)
        {
            Dispose();      //  Java's dispose() → dispose(false): the selection is not saved
        }
    }

    /// <summary>
    /// Disposes the dialog and saves the selection when OK was pressed (Java <c>dispose(boolean ok)</c>).
    /// </summary>
    /// <param name="ok">whether OK was pressed.</param>
    /// <remarks>Named <see cref="DisposeDialog"/> because <c>Dispose(bool)</c> is the WinForms dispose override; see the type
    /// remarks.</remarks>
    public void DisposeDialog(bool ok)
    {
        if (!m_cleanupDone)
        {
            DisposeInternal(ok);
        }

        Dispose();
    }   //  dispose

    /// <summary>Shared dispose clean-up of <see cref="DisposeDialog"/> and <see cref="Dispose(bool)"/> (Java
    /// <c>dispose(boolean)</c> body).</summary>
    /// <param name="ok">whether OK was pressed.</param>
    private void DisposeInternal(bool ok)
    {
        log.Config("OK=" + ok);
        m_ok = ok;

        //  End the worker
        if (m_worker is not null)
        {
            //  The worker continues, but it does not block the UI.
            if (m_worker.IsAlive())
            {
                m_worker.Interrupt();
            }

            log.Config("Worker alive=" + m_worker.IsAlive());
        }

        m_worker = null;
        //
        p_loadedOK = false;     //  In case there are other events in the queue
        SaveSelection();
        DisposeContent();
        m_cleanupDone = true;
    }

    /// <summary>
    /// Detaches and disposes the content of the dialog and the components the port created outside the control tree (Java's
    /// <c>removeAll()</c> plus the <c>JDialog.dispose()</c> that follows it).
    /// </summary>
    /// <remarks>
    /// Java's <c>removeAll()</c> detaches the content and the dialog's own dispose then releases the peers. In WinForms a
    /// detached control is <i>not</i> disposed by the form, so detaching alone would leak the grid, the confirm panel, the
    /// status bar and their native handles; the content is therefore disposed explicitly. The
    /// <see cref="ContextMenuStrip"/> and the tooltip providers are not children of the form (a Java
    /// <c>JPopupMenu</c>/<c>setToolTipText</c> needs no such provider), so they are disposed here as well, as is whatever
    /// component a subclass created (<see cref="DisposePortComponents"/>).
    /// </remarks>
    private void DisposeContent()
    {
        var content = new List<Control>();
        foreach (Control control in Controls)
        {
            content.Add(control);
        }

        Controls.Clear();
        foreach (var control in content)
        {
            control.Dispose();
        }

        popup.Dispose();
        m_checkAutoQueryToolTip.Dispose();
        DisposePortComponents();
    }

    /// <summary>
    /// Disposes the components a subclass created outside the control tree (port-only hook for the tooltip providers the
    /// port needs where Java set the tooltip text on a Swing component). The base implementation does nothing.
    /// </summary>
    protected virtual void DisposePortComponents()
    {
    }

    /// <summary>Returns the table name (Java <c>getTableName</c>).</summary>
    /// <returns>the table name.</returns>
    protected string GetTableName() => p_tableName;

    /// <summary>Returns the key column name (Java <c>getKeyColumn</c>).</summary>
    /// <returns>the key column name.</returns>
    protected string GetKeyColumn() => p_keyColumn;

    /// <summary>
    /// Enables OK, History and Zoom when a row is selected (Java <c>enableButtons</c>; changed by ashley to support
    /// multiple selection).
    /// </summary>
    protected void EnableButtons()
    {
        var enable = false;
        var table = p_table;
        try
        {
            enable = table is not null && table.GetLeadRowKey() > 0;
        }
        catch (Exception)
        {
            //  Java swallows the exception too (the key column may be unset).
        }

        if (table is not null)
        {
            confirmPanel.GetOKButton().Enabled = p_saveResults && table.SelectedRows.Count > 0;
        }

        if (HasHistory())
        {
            var history = confirmPanel.GetHistoryButton();
            if (history is not null)
            {
                history.Enabled = enable;
            }
        }

        if (HasZoom())
        {
            var zoom = confirmPanel.GetZoomButton();
            if (zoom is not null)
            {
                zoom.Enabled = enable;
            }

            zoomMenu.Enabled = enable;
        }
    }   //  enableButtons

    /// <summary>
    /// Returns the dynamic WHERE part of the SQL (Java abstract <c>getSQLWhere</c>, to be overwritten by the concrete
    /// classes).
    /// </summary>
    /// <returns>the WHERE clause.</returns>
    protected abstract string GetSQLWhere();

    /// <summary>
    /// Returns the positional values that bind the placeholders of the query, for the count or the data statement (Java
    /// abstract <c>setParameters(PreparedStatement, boolean)</c>; see the type remarks for the mapping).
    /// </summary>
    /// <param name="forCount">whether the values are for the count statement.</param>
    /// <returns>the positional parameter list.</returns>
    protected abstract IReadOnlyList<object?> SetParameters(bool forCount);

    /// <summary>Resets the parameters (Java <c>doReset</c>, overwritten by the concrete classes).</summary>
    protected virtual void DoReset()
    {
    }

    /// <summary>Whether the dialog has a reset (Java <c>hasReset</c>, default false).</summary>
    /// <returns>the flag.</returns>
    protected virtual bool HasReset() => false;

    /// <summary>Shows the history dialog (Java <c>showHistory</c>, overwritten by the concrete classes).</summary>
    /// <param name="record_id">the record to show.</param>
    protected virtual void ShowHistory(int record_id)
    {
    }

    /// <summary>Whether the dialog has a history (Java <c>hasHistory</c>, default false).</summary>
    /// <returns>the flag.</returns>
    protected virtual bool HasHistory() => false;

    /// <summary>Shows the customize dialog (Java <c>customize</c>, overwritten by the concrete classes).</summary>
    protected virtual void Customize()
    {
    }

    /// <summary>Whether the dialog has a customize (Java <c>hasCustomize</c>, default false).</summary>
    /// <returns>the flag.</returns>
    protected virtual bool HasCustomize() => false;

    /// <summary>Zooms to a record (Java <c>zoom(int)</c>, overwritten by the concrete classes).</summary>
    /// <param name="record_id">the record id to zoom to.</param>
    protected virtual void Zoom(int record_id)
    {
    }

    /// <summary>Whether the dialog has a zoom (Java <c>hasZoom</c>, default false).</summary>
    /// <returns>the flag.</returns>
    protected virtual bool HasZoom() => false;

    /// <summary>Saves the selection details (Java <c>saveSelectionDetail</c>, overwritten by the concrete classes).</summary>
    protected virtual void SaveSelectionDetail()
    {
    }

    /// <summary>
    /// Returns the zoom window id of a table (Java <c>getAD_Window_ID</c>).
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="isSOTrx">whether the transaction is a sales one.</param>
    /// <returns>the <c>AD_Window_ID</c>.</returns>
    protected int GetAD_Window_ID(string tableName, bool isSOTrx)
    {
        if (!isSOTrx && m_PO_Window_ID > 0)
        {
            return m_PO_Window_ID;
        }

        if (m_SO_Window_ID > 0)
        {
            return m_SO_Window_ID;
        }

        //
        const string sql = "SELECT AD_Window_ID, PO_Window_ID FROM AD_Table WHERE TableName=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [tableName], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                m_SO_Window_ID = JdbcRead.GetInt(rs, 0);
                m_PO_Window_ID = JdbcRead.GetInt(rs, 1);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //
        if (!isSOTrx && m_PO_Window_ID > 0)
        {
            return m_PO_Window_ID;
        }

        return m_SO_Window_ID;
    }   //  getAD_Window_ID

    /// <summary>Whether the OK button was pressed (Java <c>isOk</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOk() => m_ok;

    /// <summary>Whether the record id was reset (Java <c>isResetRecordID</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsResetRecordID() => m_resetRecordID;

    /// <summary>
    /// Tests an object for existence and valid data (Java <c>isValidVObject</c>, called with one of a <see cref="VLookup"/>
    /// or <see cref="VPAttribute"/>).
    /// </summary>
    /// <param name="o">the object to test.</param>
    /// <returns><see langword="true"/> when it holds a non-zero value.</returns>
    public bool IsValidVObject(object? o)
    {
        if (o is not null)
        {
            try
            {
                if (o is VLookup lookup)
                {
                    return lookup.GetValue() is int lookupValue && lookupValue != 0;
                }

                if (o is VPAttribute attribute)
                {
                    return attribute.GetValue() is int attributeValue && attributeValue != 0;
                }
            }
            catch (InvalidCastException)
            {
                //  Java's ClassCastException branch.
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Mouse clicked: a double click on a row saves and exits when results are saved (Java <c>mouseClicked</c>).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    public new void MouseClicked(MouseEventArgs e)
    {
        //  If results are to be saved, a double click in a row causes save and exit. The mini table traps double clicks
        //  when multi-selection is enabled and the configuration toggles the selection on double clicks.
        if (p_saveResults && e.Clicks > 1 && p_table?.GetSelectedRow() != -1)
        {
            DisposeDialog(p_saveResults);
        }
    }   //  mouseClicked

    /// <summary>
    /// Mouse pressed: shows the popup menu on the popup trigger (Java <c>mousePressed</c>).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    public new void MousePressed(MouseEventArgs e)
    {
        //  Has a popup trigger occurred? Java tests both pressed and released for cross-platform compatibility; Windows uses
        //  the right button.
        if (e.Button == MouseButtons.Right && p_table is not null)
        {
            ShowPopup(e);
        }
    }

    /// <summary>
    /// Mouse released: shows the popup menu on the popup trigger (Java <c>mouseReleased</c>).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    public new void MouseReleased(MouseEventArgs e)
    {
        //  Has a popup trigger occurred?
        if (e.Button == MouseButtons.Right && p_table is not null)
        {
            ShowPopup(e);
        }
    }

    /// <summary>Positions and shows the popup menu at the mouse point (Java's <c>popup.show(...)</c>).</summary>
    /// <param name="e">the mouse event that carried the point.</param>
    private void ShowPopup(MouseEventArgs e)
    {
        var hit = p_table!.HitTest(e.X, e.Y);
        m_popupRow = hit.RowIndex;
        m_popupColumn = hit.ColumnIndex;
        popup.Show(p_table, new Point(e.X, e.Y));
    }

    /// <summary>
    /// The action that disposes the dialog with the current save flag (Java's <c>doDispose</c> <c>AbstractAction</c>).
    /// </summary>
    private void DoDispose()
    {
        DisposeDialog(p_saveResults);
    }

    /// <summary>
    /// Worker that loads the table (Java inner class <c>Worker extends Thread</c>).
    /// </summary>
    /// <remarks>
    /// Java's inner class extends <c>Thread</c>; the port owns a <see cref="Thread"/> and keeps the same methods
    /// (<see cref="Start"/>, <see cref="IsAlive"/>, <see cref="Interrupt"/>, <see cref="Run"/>, plus the private
    /// <see cref="Close"/>). The inner class is given its owning <see cref="Info"/> explicitly because C# nested classes do
    /// not capture their outer instance.
    /// </remarks>
    /// <summary>
    /// Runs an action on the UI thread. Java updated the Swing table from the worker thread (Swing tolerated it); a WinForms
    /// <see cref="DataGridView"/> throws when it is laid out off the UI thread, which aborted the query worker before any row was
    /// applied — the reason the info windows showed no data.
    /// </summary>
    /// <param name="action">the action to run.</param>
    private void Ui(Action action)
    {
        //	The query worker starts in the constructor (Java started it on the EDT, where the components are realized).
        //	Two rules make the marshalling safe in every construction order:
        //	1. never create the handle here — `Handle` on the worker thread creates the window on the wrong thread (the crash in
        //	   crashes.log was a marshaled invoke waiting on a handle owned by another thread);
        //	2. post to the UI thread captured at construction when we are not on it (Java's SwingUtilities.invokeLater); if the form
        //	   has no handle yet the posted action runs as soon as the message loop starts.
        if (IsDisposed || Disposing)
        {
            return;
        }

        var context = m_uiContext;
        if (context is not null && !ReferenceEquals(SynchronizationContext.Current, context))
        {
            context.Post(_ =>
            {
                if (!IsDisposed && !Disposing)
                {
                    action();
                }
            }, null);
            return;
        }

        if (IsHandleCreated && InvokeRequired)
        {
            Invoke(action);
        }
        else
        {
            action();
        }
    }

    /// <summary>The UI synchronization context captured when the window was constructed (port-only: Java's EDT).</summary>
    private readonly SynchronizationContext? m_uiContext = SynchronizationContext.Current;

    private sealed class Worker
    {
        /// <summary>The owning info window (Java's implicit outer instance).</summary>
        private readonly Info m_owner;

        /// <summary>The statement of the running query (Java <c>m_pstmt</c>).</summary>
        private SqlStatement? m_pstmt;

        /// <summary>The reader of the running query (Java <c>m_rs</c>).</summary>
        private DbDataReader? m_rs;

        /// <summary>The underlying thread.</summary>
        private readonly Thread m_thread;

        /// <summary>Whether an interrupt was requested (Java's <c>Thread.isInterrupted</c>).</summary>
        private volatile bool m_interrupted;

        /// <summary>Creates the worker (Java <c>Worker()</c>).</summary>
        /// <param name="owner">the owning info window.</param>
        public Worker(Info owner)
        {
            m_owner = owner;
            m_thread = new Thread(Run) { IsBackground = true };
        }

        /// <summary>Starts the worker (Java <c>Thread.start</c>).</summary>
        public void Start() => m_thread.Start();

        /// <summary>Whether the worker is still running (Java <c>Thread.isAlive</c>).</summary>
        /// <returns>the flag.</returns>
        public bool IsAlive() => m_thread.IsAlive;

        /// <summary>
        /// Does the work: loads the data (Java <c>run</c>).
        /// </summary>
        public void Run()
        {
            var table = m_owner.p_table;
            if (table is null)
            {
                return;
            }

            var start = Environment.TickCount64;

            //  Try to prevent unnecessary activity.
            m_owner.m_ignoreEvents = true;
            //  Clear the table
            table.SetRowCount(0);
            //
            var dynWhere = m_owner.GetSQLWhere();
            var sql = new StringBuilder(m_owner.m_sqlMain ?? string.Empty);
            if (dynWhere.Length > 0)
            {
                _ = sql.Append(dynWhere);   //  includes first AND
            }

            _ = sql.Append(m_owner.m_sqlOrder);
            var dataSql = Msg.ParseTranslation(Env.GetCtx(), sql.ToString());   //  Variables
            dataSql = MRole.GetDefault().AddAccessSQL(dataSql, m_owner.GetTableName(),
                MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
            m_owner.log.Finer(dataSql);

            var layout = m_owner.p_layout;
            try
            {
                m_pstmt = DB.PrepareStatement(dataSql, m_owner.SetParameters(false), null);  //  no count
                m_owner.log.Info("worker: start query - " + (Environment.TickCount64 - start) + "ms");
                m_rs = m_pstmt.ExecuteReader();
                m_owner.log.Info("worker: end query - " + (Environment.TickCount64 - start) + "ms");
                m_owner.log.Info("worker: table rows=" + table.GetRowCount() + " cols=" + table.ColumnCount
                                 + " parent=" + (table.Parent?.GetType().Name ?? "<none>"));
                while (m_rs.Read())
                {
                    if (m_interrupted)
                    {
                        m_owner.log.Finer("Interrupted");
                        Close();
                        return;
                    }

                    var row = table.GetRowCount();
                    table.SetRowCount(row + 1);
                    var colOffset = 1;  //  columns start with 1 (JDBC); the reader ordinal is colIndex - 1
                    if (layout is not null)
                    {
                        for (var col = 0; col < layout.Length; col++)
                        {
                            object? data = null;
                            var c = layout[col].GetColClass();
                            var colIndex = col + colOffset;
                            var ordinal = colIndex - 1;
                            if (c == typeof(IDColumn))
                            {
                                data = new IDColumn(JdbcRead.GetInt(m_rs, ordinal));

                                //  Selection
                                ((IDColumn)data).SetSelected(false);    //  Default
                                if (table.IsMultiSelection())           //  Multiple rows can be selected
                                {
                                    if (table.IsDefaultSelected())      //  Select all by default
                                    {
                                        //  Anchor at the first row, extend to all others
                                        ChangeSelection(table, row, 0, false, row != 0);
                                    }
                                    else
                                    {
                                        //  Default to no selection
                                        table.ClearSelection();
                                    }
                                }
                            }
                            else if (c == typeof(bool))
                            {
                                data = string.Equals(JdbcRead.GetString(m_rs, ordinal), "Y", StringComparison.Ordinal);
                            }
                            else if (c == typeof(DateTime))
                            {
                                data = JdbcRead.GetTimestamp(m_rs, ordinal);
                            }
                            else if (c == typeof(decimal))
                            {
                                data = JdbcRead.GetDecimal(m_rs, ordinal);
                            }
                            else if (c == typeof(double))
                            {
                                data = m_rs.IsDBNull(ordinal) ? 0d : m_rs.GetDouble(ordinal);
                            }
                            else if (c == typeof(int))
                            {
                                data = JdbcRead.GetInt(m_rs, ordinal);
                            }
                            else if (c == typeof(KeyNamePair))
                            {
                                var display = JdbcRead.GetString(m_rs, ordinal);
                                var key = JdbcRead.GetInt(m_rs, ordinal + 1);
                                data = new KeyNamePair(key, display);
                                colOffset++;
                            }
                            else
                            {
                                data = JdbcRead.GetString(m_rs, ordinal);
                            }

                            //  store
                            //  Java: setValueAt(data, convertRowIndexToView(row), convertColumnIndexToView(col)); the ported
                            //  grid has no view-row conversion (its sorting rebuilds the rows), so the row itself is used.
                            table.SetValueAt(data, row, table.ConvertColumnIndexToView(col));
                        }
                    }
                }
            }
            catch (Exception e)
            {
                m_owner.log.Log(LogLevel.Severe, dataSql, e);
            }

            Close();
            //
            //	Everything below touches WinForms controls, so it runs on the UI thread: a DataGridView laid out from a worker thread
            //	throws inside ComputeVisibleColumns and aborts the load (Java updated the Swing table off the EDT without failing).
            //	The row count is read there as well: when the dialog was disposed while the query ran, Java's worker read the
            //	nulled p_table off the EDT and died harmlessly, whereas an exception escaping a .NET thread ends the process.
            m_owner.Ui(() =>
            {
                var no = table.GetRowCount();
                m_owner.log.Fine("#" + no + " - " + (Environment.TickCount64 - start) + "ms");

                if (table.GetShowTotals() && layout is not null)
                {
                    table.AddTotals(layout);
                }

                table.AutoSize();
                m_owner.Cursor = Cursors.Default;
                m_owner.SetStatusLine(no + " " + Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
                m_owner.SetStatusDB(no.ToString(CultureInfo.InvariantCulture));
                if (no == 0)
                {
                    m_owner.log.Fine(dataSql);
                }
                else
                {
                    if (!table.IsMultiSelection())
                    {
                        SelectRow(table, 0);	//	Select the first row only
                    }

                    _ = table.Focus();
                }

                table.MatchCheckWithSelectedRows();
                table.ClearSelection();
                if (no > 0)
                {
                    SelectRow(table, 0);
                    if (table.Rows.Count > 0 && table.Columns.Count > 0)
                    {
                        table.CurrentCell = table.Rows[0].Cells[0];
                    }
                }

                m_owner.m_ignoreEvents = false;
                m_owner.log.Info("worker(ui): rows on screen=" + table.GetRowCount() + " visible=" + table.Visible
                                 + " size=" + table.Width + "x" + table.Height);
                //	Inform the subclass (Java: p_table.firePropertyChange("p_table_update", 0, 1)).
                m_owner.PropertyChange(new PropertyChangeEvent(table, "p_table_update", 0, 1));
            });
        }   //  run

        /// <summary>Closes the result set and the statement (Java <c>close</c>).</summary>
        private void Close()
        {
            m_rs?.Dispose();
            m_pstmt?.Dispose();
            m_rs = null;
            m_pstmt = null;
        }

        /// <summary>
        /// Interrupts the worker — cancels the query while it is executing (Java <c>interrupt</c>; Carlos Ruiz -
        /// globalqss - [2826660] Info product performance BIG problem).
        /// </summary>
        public void Interrupt()
        {
            m_interrupted = true;
            if (m_pstmt is not null)
            {
                try
                {
                    m_pstmt.Command.Cancel();
                    Close();
                }
                catch (Exception e)
                {
                    m_owner.log.Log(LogLevel.Severe, "Cannot cancel SQL statement", e);
                }
            }

            if (m_thread.IsAlive)
            {
                m_thread.Interrupt();
            }
        }
    }   //  Worker

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected virtual void SetFieldOldValues()
    {
        //  fieldValue.set_oldValue();
        return;
    }

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>, overridden with specific tests).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected virtual bool HasOutstandingChanges() => false;

    /// <summary>Clears all fields and sets the default values in the check boxes (Java <c>clearParameters</c>).</summary>
    protected virtual void ClearParameters()
    {
        return;
    }

    /// <summary>
    /// Generic init called by the event handler to reset the criteria panel (Java <c>initInfo()</c>): clears the
    /// parameters, then calls <see cref="InitInfo(int,string)"/> with reset values.
    /// </summary>
    protected void InitInfo()
    {
        ClearParameters();
        InitInfo(0, "");
    }

    /// <summary>Dynamic init (Java <c>initInfo(int, String)</c>).</summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the value.</param>
    protected virtual void InitInfo(int record_id, string? value)
    {
        return;
    }

    /// <summary>
    /// Determines whether the column causes dynamic changes in the table layout (Java <c>columnIsDynamic</c>).
    /// </summary>
    /// <param name="o">the control that changed.</param>
    /// <returns><see langword="true"/> when changes result.</returns>
    protected virtual bool ColumnIsDynamic(object? o) => false;

    /// <summary>Sets whether the totals row is shown (Java <c>setShowTotals</c>).</summary>
    /// <param name="showTotals">the flag.</param>
    protected void SetShowTotals(bool showTotals) => m_showTotals = showTotals;

    /// <summary>Whether the totals row is shown (Java <c>getShowTotals</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool GetShowTotals() => m_showTotals;

    /// <summary>Returns the table layout (Java <c>getTableLayout</c>).</summary>
    /// <returns>the layout.</returns>
    protected Info_Column[]? GetTableLayout() => p_layout;

    /// <summary>Sets the table layout (Java <c>setTableLayout</c>).</summary>
    /// <param name="layout">the layout.</param>
    protected void SetTableLayout(Info_Column[]? layout) => p_layout = layout;

    /// <summary>Returns the from clause (Java <c>getFromClause</c>).</summary>
    /// <returns>the from clause.</returns>
    protected string? GetFromClause() => p_sqlFrom;

    /// <summary>Sets the from clause (Java <c>setFromClause</c>).</summary>
    /// <param name="from">the from clause.</param>
    protected void SetFromClause(string? from) => p_sqlFrom = from;

    /// <summary>Returns the where clause (Java <c>getWhereClause</c>).</summary>
    /// <returns>the where clause.</returns>
    protected string? GetWhereClause() => p_whereClause;

    /// <summary>Sets the where clause (Java <c>setWhereClause</c>).</summary>
    /// <param name="where">the where clause.</param>
    protected void SetWhereClause(string? where) => p_whereClause = where ?? "";

    /// <summary>Returns the order clause (Java <c>getOrderClause</c>).</summary>
    /// <returns>the order clause.</returns>
    protected string? GetOrderClause() => p_sqlOrder;

    /// <summary>Sets the order clause (Java <c>setOrderClause</c>).</summary>
    /// <param name="order">the order clause.</param>
    protected void SetOrderClause(string? order) => p_sqlOrder = order;

    /// <summary>Whether more than one result is selected (Java <c>isMultipleResults</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsMultipleResults() => m_results.Count > 1;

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
    /// Reads an integer context value of a window (substitute for the unported
    /// <c>Env.getContextAsInt(ctx, WindowNo, name)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="name">the context key.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?>? ctx, int windowNo, string name)
    {
        var value = Env.GetContext(ctx, windowNo, name, false);
        if (value.Length == 0)
        {
            value = Env.GetContext(ctx, windowNo, name);
        }

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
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
    private string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value, bool onlyWindow)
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

    /// <summary>
    /// Selects a row (the port's replacement for <c>ListSelectionModel.addSelectionInterval</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="row">the view row.</param>
    private static void SelectRow(MiniTable table, int row)
    {
        if (row >= 0 && row < table.Rows.Count)
        {
            table.Rows[row].Selected = true;
        }
    }

    /// <summary>
    /// Selects a range the way Java's <c>JTable.changeSelection(row, column, toggle, extend)</c> did (the ported
    /// <see cref="MiniTable"/> keeps its own copy private).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    /// <param name="toggle">whether the row's selection is toggled.</param>
    /// <param name="extend">whether the selection is extended from the lead row.</param>
    private static void ChangeSelection(MiniTable table, int row, int column, bool toggle, bool extend)
    {
        if (row < 0 || row >= table.Rows.Count || table.Columns.Count == 0)
        {
            return;
        }

        var viewColumn = Math.Max(0, Math.Min(column, table.Columns.Count - 1));
        var modelColumn = table.ConvertColumnIndexToModel(viewColumn);

        if (extend)
        {
            var lead = table.CurrentRow?.Index ?? -1;
            table.CurrentCell = table.Rows[row].Cells[modelColumn];
            if (lead >= 0)
            {
                var low = Math.Min(lead, row);
                var high = Math.Max(lead, row);
                for (var selectedRow = low; selectedRow <= high; selectedRow++)
                {
                    SelectRow(table, selectedRow);
                }
            }

            return;
        }

        if (toggle)
        {
            table.Rows[row].Selected = !table.Rows[row].Selected;
            table.CurrentCell = table.Rows[row].Cells[modelColumn];
            return;
        }

        table.ClearSelection();
        SelectRow(table, row);
        table.CurrentCell = table.Rows[row].Cells[modelColumn];
    }
}   //  Info
