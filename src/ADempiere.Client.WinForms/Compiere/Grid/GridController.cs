using System.Globalization;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Grid.Ed;
using Compiere.Grid.Tree;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// The grid controller: the panel that shows one tab either as a single record (<see cref="VPanel"/>) or as a multi-row
/// table (<see cref="VTable"/>), bound to the tab's <see cref="GridTab"/> model, plus the optional tree to its left.
/// Port of <c>org.compiere.grid.GridController</c> (1,583 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java UI structure (kept in the port):</b></para>
/// <code>
/// this            (BorderLayout)
///     splitPane   (JSplitPane)
///         left    graphPanel
///         right   cardPanel (CardLayout)
///                     srPane/vPane (scroll pane)
///                         vPanel   (single row)
///                     mrPane (scroll pane)
///                         vTable   (multi row)
/// </code>
/// <para><b>Documented substitutions (no Swing, AWT, <c>java.beans</c> or ECX type is referenced):</b></para>
/// <list type="bullet">
/// <item><description><c>BorderLayout</c> â†’ <see cref="Control.Dock"/> (the <c>mainLayout</c>, <c>graphLayout</c> and
/// <c>xLayout</c> fields therefore have no port counterpart; <c>BorderLayout.setHgap/setVgap(0)</c> of <c>xLayout</c> has no
/// WinForms equivalent to set â€” a <see cref="TableLayoutPanel"/> has no inter-cell gap property).</description></item>
/// <item><description><c>JSplitPane</c> â†’ <see cref="SplitContainer"/>: <c>LEFT</c>/<c>RIGHT</c> components â†’
/// <see cref="SplitContainer.Panel1"/>/<see cref="SplitContainer.Panel2"/>; <c>setDividerLocation(int)</c> â†’
/// <see cref="SplitContainer.SplitterDistance"/> through <see cref="ApplyDividerLocation"/> (a WinForms split container throws
/// when the distance is out of range); <c>setDividerSize(0)</c> â†’ the smallest legal
/// <see cref="SplitContainer.SplitterWidth"/> plus <see cref="SplitContainer.IsSplitterFixed"/> (WinForms has no zero-width
/// splitter); Java's "no graphics" branch (<c>setDividerLocation(0)</c>) becomes
/// <see cref="SplitContainer.Panel1Collapsed"/> â€” the same mapping the ported <c>VTreePanel</c> records.</description></item>
/// <item><description><c>JScrollPane</c>/<c>CScrollPane</c> â†’ <see cref="CScrollPane"/>; <c>getViewport().add(comp, null)</c>
/// â†’ the pane's own control collection (the ported pane is its own viewport, as its remarks state).
/// <c>setBorder(...)</c> on a scroll pane â†’ the port's <c>BorderSupport.Apply</c> (the pane is not a
/// <see cref="CPanel"/>, so it has no <c>SetBorder</c> member).</description></item>
/// <item><description><c>CardLayout</c> â†’ the port-only nested <see cref="CardLayout"/>: it keeps Java's
/// <c>addLayoutComponent</c>/<c>show</c>/<c>first</c>/<c>last</c> API and implements it by toggling
/// <see cref="Control.Visible"/> (precedent: the ported <c>VPayment</c>).</description></item>
/// <item><description><b><c>VTable</c> shape:</b> Java's <c>new VTable()</c> took the <c>GridTable</c> model through
/// <c>setModel</c>, and <c>setupVTable</c> configured its <c>TableColumnModel</c>. The ported
/// <see cref="VTable"/> has a <see cref="VTable(GridTab)"/> constructor, builds one column per field shown in the grid
/// (FR 3051618) and reads the values through the tab, so the table is created in <see cref="Init"/> and
/// <see cref="SetupVTable"/> configures the existing columns (<see cref="DataGridViewColumn.MinimumWidth"/>,
/// <see cref="DataGridViewColumn.HeaderText"/>, <see cref="DataGridViewColumn.Width"/>, visibility) instead of a column
/// model.</description></item>
/// <item><description><b>Cell renderers/editors:</b> <c>tc.setCellRenderer(...)</c>/<c>tc.setHeaderRenderer(...)</c> have no
/// direct <see cref="DataGridView"/> install point â€” a WinForms cell is painted by its cell template and edited by an
/// <see cref="IDataGridViewEditingControl"/>. The port installs the renderers on the table's own Java-named registries
/// (<see cref="CTable.SetCellRenderer"/>/<see cref="CTable.SetHeaderRenderer"/>), which drive them from the grid's
/// formatting and header-painting pipeline exactly as Java's <c>JTable.prepareRenderer</c> and header renderer did
/// (see <see cref="CTable"/>'s remarks); <see cref="VCellEditor"/>/<see cref="VRowIDEditor"/> stay in the port-only
/// <see cref="GetCellEditor"/> registry because their editing path is the native editing control.
/// <c>TableCellNone</c> stays in <see cref="DataGridViewColumn.Tag"/> (the ported <c>CTable</c>'s hidden-column marker,
/// applied locally by <see cref="SetColumnVisibility"/>). <c>setMinWidth(2)</c>/<c>setMaxWidth(2)</c> of the
/// RowID/include-tab columns become
/// <see cref="DataGridViewColumn.MinimumWidth"/> 2 plus <see cref="DataGridViewColumn.Width"/> 2: a WinForms
/// <see cref="DataGridViewColumn"/> has no maximum width and its width cannot be 0, so the minimum width is what pins the
/// column.</description></item>
/// <item><description><b><c>VPanel</c> shape:</b> the ported <see cref="VPanel"/> is a <see cref="CTabbedPane"/> like Java's and
/// hosts <see cref="VEditor"/> instances created through <see cref="VEditorFactory"/>; it also implements Java's
/// <c>addFieldBuffered</c>/<c>setMnemonic</c>/<c>setMnemonics</c>/<c>includeTab</c>/<c>getComponentsRecursive</c> members. The
/// panel is constructed with the tab (the port's <see cref="VPanel(GridTab)"/> constructor, kept from the earlier revision) and
/// therefore builds its editors itself, so <see cref="Init"/> does not create them: it keeps Java's "Add Fields" loop and
/// performs the fieldâ†”editor registration (<see cref="WireSingleRowField"/>) on the editors the panel hosts, and
/// <see cref="SetMnemonics"/> delegates to <see cref="VPanel.SetMnemonics"/>. Because that constructor reads the tab's fields,
/// <c>initGrid</c> initialises the tab meta data first (<c>InitTab</c> is idempotent), which Java left to the caller. The
/// included (detail) tab is embedded through <see cref="VPanel.IncludeTab"/> â€” Java's collapsible section of the field that
/// carries the <c>AD_Tab_ID</c>; the port keeps its earlier extra-row placement as the fallback for a tab whose fields carry no
/// <c>AD_Tab_ID</c> (see <see cref="IncludeTab(GridController,APanel?,GridSynchronizer?)"/>).</description></item>
/// <item><description><b>Component names:</b> Java keyed dynamic display off <c>Component.getName()</c> (the column name, set by
/// <c>VEditorFactory</c>/<c>VPanel</c>). The ported editors are the ones <see cref="VEditorFactory"/> names after the column (and
/// <see cref="VEditor.GetName"/> reads that name), so <see cref="GetColumnName"/> reads <see cref="Control.Name"/> first; it still
/// falls back to <see cref="Control.Tag"/>, which the earlier revision of the panel used for its plain WinForms controls.</description></item>
/// <item><description><c>ListSelectionListener</c>/<c>getSelectionModel().addListSelectionListener</c> â†’
/// <see cref="DataGridView.SelectionChanged"/> (<see cref="ValueChanged"/>; the settled selection change â€” the ported
/// table is a <see cref="DataGridView"/>, whose selection event is <c>SelectionChanged</c>, with
/// <c>CurrentCellChanged</c> the cell-level companion); <c>getSelectedRow()</c> â†’
/// <see cref="DataGridView.CurrentRow"/>; <c>setRowSelectionInterval(row, row)</c> â†’
/// <see cref="DataGridView.CurrentCell"/> through <see cref="SelectRow"/> (WinForms selects the row of the current cell and
/// clears the previous selection, which is what Java's call did); <c>getRowCount()</c> â†’
/// <see cref="DataGridView.Rows"/> count; <c>isEditing()</c> â†’ <see cref="DataGridView.IsCurrentCellInEditMode"/>;
/// <c>stopEditor(save)</c> â†’ <see cref="DataGridView.EndEdit"/>/<see cref="DataGridView.CancelEdit"/> plus the focus move
/// (the ported <c>CTable.StopEditor</c> sequence); <c>autoSize(true)</c> â†’ <see cref="DataGridView.AutoResizeColumns"/>
/// (the ported <see cref="VTable"/> sets <see cref="DataGridView.AutoSizeColumnsMode"/>); <c>setModel(new
/// DefaultTableModel())</c> â†’ clearing the rows and columns.</description></item>
/// <item><description><c>MouseListener</c> (the controller registers itself on the included controller so mouse events are
/// forwarded) â†’ the <see cref="Control"/> mouse events: <c>MouseClicked</c>â†’<see cref="MouseClicked"/>,
/// <c>mousePressed</c>â†’<see cref="MousePressed"/>, <c>mouseReleased</c>â†’<see cref="MouseReleased"/>,
/// <c>mouseEntered</c>â†’<see cref="MouseEntered"/>, <c>mouseExited</c>â†’<see cref="MouseExited"/>.
/// <c>enableEvents(AWTEventâ€¦)</c> has no counterpart â€” a WinForms control always raises its mouse events.</description></item>
/// <item><description><c>java.beans.VetoableChangeListener</c> â†’ <see cref="IVetoableChangeListener"/> (the same
/// <see cref="PropertyChangeEvent"/> carrier); <c>VetoableChange</c> keeps Java's body, including the
/// <see cref="PropertyVetoException"/> throw (a C# exception is not a checked one).</description></item>
/// <item><description><c>java.beans.PropertyChangeListener</c> of the tree â†’ <see cref="VTreePanel.NodeSelected"/>
/// (<see cref="EventHandler{TEventArgs}"/> of <see cref="PropertyChangeEvent"/>), which is exactly the
/// <c>NODE_SELECTION</c> property Java registered for. The parent tab's bound <c>CurrentRow</c> property (Java:
/// <c>m_mTab.addPropertyChangeListener(vTable)</c>, i.e. the table listened directly) â†’ the handler
/// <see cref="OnTabPropertyChanged"/> over the ported <see cref="GridTab.PropertyChange"/> event, because the ported
/// <see cref="VTable"/> is not a listener object.</description></item>
/// <item><description><c>DataStatusListener</c> â†’ the ported <see cref="Compiere.MiniGrid.DataStatusListener"/>
/// (<see cref="DataStatusChanged"/>), registered on the tab and on its table model exactly as in Java; the port also removes
/// the tab-level registration in <c>dispose</c> (Java's tab-level <c>add</c> delegated to the table-model list and its
/// <c>dispose</c> removed it there).</description></item>
/// <item><description><b>Multi-row binding</b> ("is automatic between VTable and MTable" in the Java comment): Java's
/// <c>VTable</c> was a <c>JTable</c> whose model was the tab's <c>GridTable</c>, so it repainted through the
/// <c>TableModelListener</c>. The ported <see cref="VTable"/> reads its values through <see cref="GridTab"/> and does not
/// observe the model, so <see cref="OnTableDataChanged"/> reloads the rows, <see cref="OnTableCellUpdated"/> refreshes the
/// changed row and <see cref="Query"/> reloads once after the query.</description></item>
/// <item><description><c>KeyStroke.getKeyStroke(KeyEvent.VK_ESCAPE, 0)</c> in the table's input/action map â†’
/// <see cref="DataGridView.KeyDown"/> (<see cref="OnTableKeyDown"/>): WinForms has no input or action maps, so the bound
/// <see cref="AppsAction"/> is performed by the key handler. The split pane's <c>"F6"/"F8" â†’ "none"</c> input-map entries
/// (they disabled the look-and-feel's focus traversal keys) have no WinForms counterpart at all â€” a
/// <see cref="SplitContainer"/> declares no input map and WinForms has no such global bindings; the port keeps a defensive
/// suppression handler (<see cref="OnSplitPaneKeyDown"/>) for the two keys.</description></item>
/// <item><description>The <c>Env.getContextAsInt</c> tab/window overloads and <c>Env.setContext</c> (including its tab-level
/// overload) are ported and used directly; <see cref="GetContextAsInt(IDictionary{string,object?}?,int,string,bool)"/> is
/// only a thin forwarder to <see cref="Env.GetContextAsInt(IDictionary{string,object?}?,int,string?,bool)"/>.
/// <c>Env.isAutoCommit</c>/<c>Env.getWindow</c> are not ported, so the private <see cref="IsAutoCommit"/> and the
/// <c>FindForm()</c> parent resolve those two â€” the substitutions <c>GridTab</c>/<c>GridTable</c>/<c>VAlert</c> already
/// document.</description></item>
/// <item><description><c>Env.getWindow(WindowNo)</c> (a <c>Container</c> lookup by window number) â†’ <see cref="Control.FindForm"/>
/// for the dialogs' owner, because the ported <see cref="Env"/> keeps no window-number â†’ window map the other way round
/// (<c>Env.GetWindowNo</c> only maps an owner to its number). <c>ADialog.ask(WindowNo, this, "SaveChanges?",
/// commitWarning)</c> â†’ the ported three-argument <see cref="ADialog.Ask(int,IWin32Window?,string?)"/> preceded by
/// <see cref="ADialog.Warn(int,IWin32Window?,string?)"/> when the tab has a commit warning, because that dialog has no
/// info-line parameter.</description></item>
/// <item><description><c>MTree.getParent_Column_ID()</c> does not exist on the ported <see cref="MTree"/>; the same
/// dictionary value is the <see cref="X_AD_Tree.Parent_Column_ID"/> property of the generated base class, so
/// <see cref="GetParent_ID"/> reads that and <see cref="MColumn.Get(IDictionary{string,object?},int)"/> /
/// <see cref="MColumn.GetColumnName"/> resolve the column â€” the Java chain unchanged.</description></item>
/// <item><description><c>GridTab.getFieldTrxInfo()</c> is omitted by the ported <see cref="GridTab"/> (its remarks record the
/// omission: the map comes from the unported <c>org.spin.util.ContextInfo</c>). <see cref="SetFieldTrxInfo"/> is the port-only
/// hook that lets the host supply the map; <see cref="ReloadFieldTrxInfo()"/> applies it to the editors' tooltips exactly as
/// Java did (<c>JComponent.setToolTipText</c> â†’ <see cref="ToolTip.SetToolTip"/>).</description></item>
/// <item><description><c>APanel</c> as the <c>ActionListener</c> of the grid's buttons (<c>((JButton)vEditor).addActionListener
/// (m_aPanel)</c>, <c>VCellEditor.setActionListener(aPanel)</c>): the ported <see cref="APanel"/> declares no public action
/// entry point (its actions are private toolbar handlers), so the port exposes the port-only
/// <see cref="ActionListener"/> hook with Java's <c>ActionListener</c> shape
/// (<see cref="AppsAction.ActionListenerHandler"/>) and routes both call sites to it â€” the panel can attach itself or any
/// other sink. Java's unused <c>aPanel</c> parameter of <c>includeTab</c> is kept and ignored, as in Java.</description></item>
/// <item><description><c>Integer[]</c> (multiple lookup selection) â†’ <see cref="int"/>[]; the <c>Object[]</c> guard becomes an
/// <see cref="object"/>[] test; <c>System.arraycopy</c> â†’ <see cref="Array.Copy(Array,int,Array,int,int)"/>;
/// <c>IllegalStateException</c> â†’ <see cref="InvalidOperationException"/>; <c>Trx.get/createTrxName/start/commit/rollback/close/
/// getTrxName</c> â†’ <see cref="Trx.Get"/>/<see cref="Trx.CreateTrxName"/>/<see cref="Trx.Start"/>/<see cref="Trx.Commit()"/>/
/// <see cref="Trx.Rollback()"/>/<see cref="Trx.Close"/>/<see cref="Trx.TrxName"/>.</description></item>
/// <item><description><c>Dimension</c> â†’ <see cref="Size"/> (<c>setPreferredSize</c> â†’ <see cref="Control.MinimumSize"/>,
/// the size the layout pass needs; <c>Insets</c> â†’ <see cref="Padding"/>); <c>setOpaque(false)</c> on the split pane is
/// omitted because a <see cref="SplitContainer"/> is a <see cref="ContainerControl"/> and rejects a transparent background
/// (the ported <c>CompiereSplitPaneUI</c> records that); <c>setBorder(null)</c> â†’ <see cref="SplitContainer.BorderStyle"/>
/// <see cref="BorderStyle.None"/>, and for the <see cref="CPanel"/>s <see cref="CPanel.SetBorder"/>.</description></item>
/// <item><description><c>CLogMgt.isLevelFinest()</c>/<c>log.finest/config/fine/warning/severe/log(Level, â€¦)</c> â†’
/// <see cref="CLogMgt.IsLevelFinest"/> and <see cref="CLogger"/>; <c>java.util.logging.Level</c> â†’ <see cref="LogLevel"/>.
/// <c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/> (no Java serialization in .NET).</description></item>
/// <item><description><c>VString.getVFormat()</c> comparisons: Java tested <c>null</c>/length/equality separately because
/// Swing's mask may be <see langword="null"/>; the ported <see cref="VString"/> stores an empty string instead of
/// <see langword="null"/> and <see cref="GridField.GetVFormat"/> returns a non-null string, so "different mask" is the same
/// test (documented at the call site).</description></item>
/// <item><description><c>dispose()</c> (a public <c>Component.dispose</c> override in Java) â†’ the
/// <see cref="Control.Dispose(bool)"/> override, which calls the inherited <c>Dispose()</c>; the Java body is kept verbatim in
/// <see cref="DisposeGrid"/>.</description></item>
/// </list>
/// <para><b>Nested types:</b> Java declares none. The port adds the port-only <see cref="CardLayout"/> (the
/// <c>java.awt.CardLayout</c> substitute described above); everything else is a method or a field of this class.</para>
/// <para><b>Peer assumptions (verified against the ported sources):</b> <see cref="GridTab"/> exposes
/// <c>GetField/GetFields/GetFieldCount/GetRowCount/GetCurrentRow/Navigate/GetKeyID/GetTableModel</c>, the
/// <c>Data/Add/Remove</c> listener methods, <c>Query</c>, <c>DataRefresh(All)</c>, <c>DataSave/DataNew/DataIgnore</c>,
/// <c>ProcessFieldChange</c>, <c>HasDependants/GetDependantFields</c>, the tree flags and the value accessors;
/// <see cref="GridTable"/> keeps <c>FindColumn/SetValueAt/SetChanged/GetTableName</c> and both listener registries;
/// <see cref="GridField"/> keeps <c>IsDisplayed(bool)/IsDisplayedGrid/IsEditable(bool)/IsMandatory(bool)/IsError</c>, the
/// display-type/format/header accessors, <c>GetCallout</c>, <c>GetLookup</c>, <c>GetIncluded_Tab_ID</c>, <c>GetVO</c> and
/// the property-change listener methods; <see cref="GridWindow"/> keeps <c>InitTab/GetTabIndex</c>;
/// <see cref="VTreePanel"/> keeps <c>InitTree/NodeChanged/SetSelectedNode/GetTreeId</c> and the
/// <see cref="VTreePanel.NodeSelected"/> event; <see cref="MTree"/>/<see cref="MTreeNode"/>/<see cref="MRole"/>/
/// <see cref="MLookup"/>/<see cref="MMemo"/>/<see cref="MColumn"/> are the ported model classes. No missing member is
/// re-implemented outside this file.</para>
/// </remarks>
public class GridController : CPanel, DataStatusListener, Evaluatee, IVetoableChangeListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 7308782933999556880L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(GridController));

    /// <summary>Context key of the tree id (Java's local <c>treeName</c>).</summary>
    private const string TreeName = "AD_Tree_ID";

    //	--- Java layout fields -------------------------------------------------------------------------------------
    //	mainLayout/graphLayout/xLayout (BorderLayout) have no port counterpart: WinForms docking needs no layout object.

    /// <summary>The split pane between the tree and the cards (Java <c>splitPane</c>).</summary>
    private SplitContainer? splitPane;

    /// <summary>The panel that holds the tree (Java <c>graphPanel</c>).</summary>
    private CPanel? graphPanel;

    /// <summary>The panel that holds the single-row and multi-row cards (Java <c>cardPanel</c>).</summary>
    private CPanel? cardPanel;

    /// <summary>The port-only <c>CardLayout</c> of <see cref="cardPanel"/> (Java <c>cardLayout</c>).</summary>
    private readonly CardLayout cardLayout = new();

    /// <summary>The scroll pane of the single-row presentation (Java <c>vPane</c>, a <c>JScrollPane</c>).</summary>
    private CScrollPane? vPane;

    /// <summary>The scroll pane of the multi-row presentation (Java <c>mrPane</c>).</summary>
    private CScrollPane? mrPane;

    /// <summary>The panel inside <see cref="vPane"/> that holds the single-row panel(s) (Java <c>xPanel</c>).</summary>
    private CPanel? xPanel;

    /// <summary>
    /// The vertical layout of <see cref="xPanel"/> (port-only): Java's <see cref="VPanel"/> added the included grid
    /// controllers to its <c>GridBagLayout</c>; the ported <see cref="VPanel"/> owns its layout, so the grid controller
    /// stacks the <see cref="VPanel"/> and the included controllers in this <see cref="TableLayoutPanel"/> instead.
    /// </summary>
    /// <summary>The single-row host of <see cref="xPanel"/>, or <see langword="null"/> until the first panel is added.</summary>
    private CPanel? m_panels;

    /// <summary>The ported BoxLayout(Y_AXIS) of <see cref="m_panels"/> (Java's vertical stack of field panels).</summary>
    private Compiere.Swing.Layout.BoxLayout? m_panelsLayout;

    //	--- Java model/UI fields -----------------------------------------------------------------------------------

    /// <summary>The multi-row table (Java <c>vTable</c>).</summary>
    private VTable? vTable;

    /// <summary>The single-row panel (Java <c>vPanel</c>).</summary>
    private VPanel? vPanel;

    /// <summary>Whether this controller is the grid of an included tab (Java <c>detailGrid</c>, FR [ 1757088 ]).</summary>
    private bool detailGrid;

    /// <summary>The tab model (Java <c>m_mTab</c>).</summary>
    private GridTab? m_mTab;

    /// <summary>The window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>Only the multi-row presentation exists (Java <c>m_onlyMultiRow</c>).</summary>
    private bool m_onlyMultiRow;

    /// <summary>Whether the single-row presentation is shown (Java <c>m_singleRow</c>).</summary>
    private bool m_singleRow = true;

    /// <summary>Whether a veto is in progress (Java <c>m_vetoActive</c>).</summary>
    private bool m_vetoActive;

    /// <summary>The optional tree panel (Java <c>m_tree</c>).</summary>
    private VTreePanel? m_tree;

    /// <summary>The application panel that receives the grid's button actions (Java <c>m_aPanel</c>).</summary>
    private APanel? m_aPanel;

    /// <summary>Whether the grid has been initialised (Java <c>init</c>).</summary>
    private bool init;

    /// <summary>The synchronizers of the included tabs (Java <c>synchronizerList</c>).</summary>
    private readonly List<GridSynchronizer> synchronizerList = [];

    /// <summary>The parent grid controller of an included controller (Java <c>m_Parent</c>, FR 1953734).</summary>
    private GridController? m_Parent;

    //	--- Port-only state ---------------------------------------------------------------------------------------

    /// <summary>The fieldâ†”editor registrations of the single-row presentation (port-only: Java re-read them from the
    /// component tree when disposing).</summary>
    private readonly List<(GridField Field, VEditor Editor, EventHandler<PropertyChangeEvent> Handler)> m_editorBindings = [];

    /// <summary>The renderer/editor/header-renderer registered per column (port-only registry, see the class remarks).</summary>
    private readonly Dictionary<string, ColumnAdapters> m_columnAdapters = new(StringComparer.Ordinal);

    /// <summary>The detail border of the single-row panel (port-only: a <see cref="VPanel"/> is not a
    /// <see cref="CPanel"/>, so the border is stored here and painted through the port's border support).</summary>
    private Border? m_vPanelBorder;

    /// <summary>Whether the paint handler for <see cref="m_vPanelBorder"/> is attached.</summary>
    private bool m_vPanelBorderAttached;

    /// <summary>The requested divider location (Java's <c>setDividerLocation</c> argument; applied when the pane has a
    /// size).</summary>
    private int m_dividerLocation = 250;

    /// <summary>Whether the graphics (tree) area of this tab is hidden — Java sets the divider to 0 when the tab has no tree.</summary>
    private bool m_hideGraph = true;
    /// <summary>Whether a guard against the selection/navigation event loop is active (port-only).</summary>
    private bool m_inValueChanged;

    /// <summary>Whether the controller has been disposed (port-only: <see cref="Control.Dispose()"/> may run twice).</summary>
    private bool m_disposed;

    /// <summary>The action registered for ESC (Java bound it in the table's input/action map).</summary>
    private AppsAction? m_escapeAction;

    /// <summary>Whether the ESC key handler is attached to the table.</summary>
    private bool m_escapeAttached;

    /// <summary>The tooltip used for the field transaction info (port-only: <c>JComponent.setToolTipText</c> has no
    /// WinForms control property).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>The field transaction-info map (port-only replacement for the omitted
    /// <c>GridTab.getFieldTrxInfo</c>, see <see cref="SetFieldTrxInfo"/>).</summary>
    private IDictionary<string, string?>? m_fieldTrxInfo;

    /// <summary>The handler registered on the tab's bound <c>CurrentRow</c> property (port-only: a .NET event needs a
    /// delegate instance to add and remove).</summary>
    private EventHandler<PropertyChangeEventArgs>? m_tabPropertyChangeHandler;

    /// <summary>
    /// Creates the grid controller (Java <c>GridController()</c>). The grid is not usable before
    /// <see cref="InitGrid(GridTab,bool,int,APanel?,GridWindow?)"/> was called â€” the class comment of the Java
    /// constructor says the same.
    /// </summary>
    public GridController()
    {
        try
        {
            JbInit();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>"GridController for " and the tab.</returns>
    public override string ToString() => "GridController for " + m_mTab;

    /// <summary>
    /// The static layout (Java <c>jbInit</c>): builds the split pane, the tree panel, the card panel with the two scroll
    /// panes and the single-row host.
    /// </summary>
    /// <remarks>
    /// Java's <c>add(comp, BorderLayout.â€¦)</c> become docked children; the initial card is the single-row pane because Java
    /// added <c>vPane</c> first ("Sequence Important!" in the Java source). The multi-row table is not added here because the
    /// ported <see cref="VTable"/> needs its tab at construction time â€” <see cref="CreateTable"/> adds it when the tab is
    /// known.
    /// </remarks>
    private void JbInit()
    {
        //	this.setLayout(mainLayout); this.add(splitPane, BorderLayout.CENTER);
        splitPane = new SplitContainer
        {
            Orientation = Orientation.Vertical,
            BorderStyle = BorderStyle.None,
            Name = "gc_splitPane",
            Dock = DockStyle.Fill,
            Panel1MinSize = 0,
            Panel2MinSize = 0,
        };
        //	Java: splitPane.setOpaque(false) â€” a SplitContainer is a ContainerControl and cannot be transparent.
        //	Java showed the graphics area only when a tab has a tree: keep it collapsed until init() says otherwise, so a tab that
        //	is not initialised yet (lazy load) fills its whole page with the form/grid instead of an empty 250 px column.
        splitPane.Panel1Collapsed = true;
        splitPane.KeyDown += OnSplitPaneKeyDown;
        splitPane.SizeChanged += OnSplitPaneSizeChanged;
        Controls.Add(splitPane);

        //	splitPane.add(graphPanel, JSplitPane.LEFT)
        graphPanel = new CPanel { Name = "gc_graphPanel", Dock = DockStyle.Fill };
        graphPanel.SetBorder(null);
        splitPane.Panel1.Controls.Add(graphPanel);

        //	splitPane.add(cardPanel, JSplitPane.RIGHT)
        cardPanel = new CPanel { Name = "gc_cardPanel", Dock = DockStyle.Fill };
        cardPanel.SetBorder(null);
        splitPane.Panel2.Controls.Add(cardPanel);

        //	cardPanel.add(vPane, "vPane"); cardPanel.add(mrPane, "mrPane");
        vPane = new CScrollPane { Name = "gc_vPane", Dock = DockStyle.Fill };
        BorderSupport.Apply(vPane, BorderFactory.CreateEmptyBorder());
        mrPane = new CScrollPane { Name = "gc_mrPane", Dock = DockStyle.Fill };
        BorderSupport.Apply(mrPane, null);
        cardPanel.Controls.Add(vPane);
        cardPanel.Controls.Add(mrPane);
        cardLayout.AddLayoutComponent(vPane, "vPane");	//	Sequence Important!
        cardLayout.AddLayoutComponent(mrPane, "mrPane");
        cardLayout.Show(cardPanel, "vPane");

        //	xPanel: the single-row host inside vPane (Java: vPane.getViewport().add(xPanel); xPanel.add(vPanel, CENTER)).
        xPanel = new CPanel { Name = "gc_xPanel", Dock = DockStyle.Fill };
        xPanel.SetBorder(BorderFactory.CreateEmptyBorder());
        vPane.Controls.Add(xPanel);

        //	vPane.setBorder(BorderFactory.createEmptyBorder()) â€” applied above.
    }

    /// <summary>
    /// Initializes the grid for a tab without lazy loading (Java <c>initGrid(GridTab, boolean, int, APanel, GridWindow)</c>).
    /// </summary>
    /// <param name="mTab">the tab.</param>
    /// <param name="onlyMultiRow">whether only the table is shown.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="aPanel">the optional application panel for the button listeners.</param>
    /// <param name="mWindow">the parent window model (Java does not use it either).</param>
    /// <returns><see langword="true"/> when initialized.</returns>
    public bool InitGrid(GridTab mTab, bool onlyMultiRow, int WindowNo, APanel? aPanel, GridWindow? mWindow)
        => InitGrid(mTab, onlyMultiRow, WindowNo, aPanel, mWindow, false);

    /// <summary>
    /// Initializes the grid (Java <c>initGrid(GridTab, boolean, int, APanel, GridWindow, boolean)</c>):
    /// <list type="number">
    /// <item>map the table to the model (the ported <see cref="VTable"/> constructor),</item>
    /// <item>build the single-row panel,</item>
    /// <item>update the (multi-row) table info with the renderers/editors,</item>
    /// <item>initialize the display.</item>
    /// </list>
    /// </summary>
    /// <param name="mTab">the tab.</param>
    /// <param name="onlyMultiRow">whether only the table is shown.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="aPanel">the optional application panel for the button listeners.</param>
    /// <param name="mWindow">the parent window model (unused in Java too).</param>
    /// <param name="lazy">whether the display initialisation is deferred to <see cref="Activate"/>.</param>
    /// <returns><see langword="true"/> when initialized.</returns>
    public bool InitGrid(GridTab mTab, bool onlyMultiRow, int WindowNo, APanel? aPanel, GridWindow? mWindow, bool lazy)
    {
        log.Config("(" + mTab + ")");
        m_mTab = mTab;
        m_WindowNo = WindowNo;
        m_onlyMultiRow = onlyMultiRow;
        m_aPanel = aPanel;
        _ = mWindow;	//	Java accepts and ignores the parent window model.
        Name = "GC-" + mTab;

        //	FR [ 1757088 ]: the single-row panel of this tab.
        //	The ported VPanel/VTable read the tab's fields in their constructors (Java's VPanel built only its layout and
        //	GridController added the editors afterwards), so the tab meta data is loaded first; InitTab is idempotent.
        _ = mTab.InitTab(false);
        vPanel = new VPanel(mTab);
        ClientProperties.Put(vPanel, AdempiereLookAndFeel.HIDE_IF_ONE_TAB, true);
        if (IsDetailGrid())
        {
            ApplyVPanelBorder(BorderFactory.CreateLineBorder(AdempierePLAF.GetPrimary2()));
        }

        AddPanelRow(vPanel);

        SetTabLevel(mTab.GetTabLevel());

        if (!lazy)
        {
            Init();
        }
        else
        {
            //	Load the tab meta data, needed for includeTab to work.
            _ = m_mTab.InitTab(false);
        }

        return true;
    }

    /// <summary>
    /// Builds the table, the single-row editors/listeners, the tree and the initial presentation (Java <c>init</c>).
    /// </summary>
    private void Init()
    {
        if (m_mTab is null)
        {
            return;
        }

        //	Set up Multi Row Table.
        CreateTable();
        if (vTable is null)
        {
            return;
        }

        //	Update Table Info.
        var size = SetupVTable(m_aPanel, m_mTab, vTable);

        //	Set Color on Tab Level (Java: this.setBackgroundColor(mTab.getColor()) â€” the ported GridTab has no colour).

        //	Single Row.
        if (!m_onlyMultiRow)
        {
            //	Set Softcoded Mnemonic &amp;x and add the fields: the ported VPanel does both in its own "BuildFields"
            //	(Java did them here, but Java's panel was created without the tab and its editors were created by this loop;
            //	the ported panel is constructed with the tab, so it owns the loops â€” see the class remarks).
            //	Add Fields: wire the VEditors the panel hosts.
            for (var i = 0; i < size; i++)
            {
                var mField = m_mTab.GetField(i);
                if (mField is not null && mField.IsDisplayed())
                {
                    WireSingleRowField(mField);
                }
            }

            //	No Included Grid Controller (Java's srPane block is commented out in the Java source too).
            //	Use SR to size MR.
            if (vPanel is not null && mrPane is not null)
            {
                mrPane.MinimumSize = vPanel.GetPreferredSize(Size.Empty);
            }
        }

        //	Tree Graphics Layout.
        var treeId = Env.GetContextAsInt(Env.GetCtx(), m_WindowNo, m_mTab.GetTabNo(), TreeName);
        if (m_mTab.IsTreeTab() && treeId == 0)
        {
            treeId = MTree.GetDefaultTreeIdFromTableId(Env.GetAD_Client_ID(Env.GetCtx()), m_mTab.GetAD_Table_ID());
        }

        if (treeId > 0)
        {
            Env.SetContext(Env.GetCtx(), m_WindowNo, TreeName, treeId);
        }

        if (m_mTab.IsTreeTab() && treeId > 0)
        {
            m_tree = new VTreePanel(m_WindowNo, false, !m_mTab.IsReadOnly() && !m_mTab.IsReadOnlyFromContext());
            if (m_mTab.GetTabLevel() == 0)
            {
                //	Other tabs are initialized later.
                _ = m_tree.InitTree(treeId, m_mTab.GetWhereExtended());
            }

            m_tree.NodeSelected += PropertyChange;
            if (graphPanel is not null)
            {
                graphPanel.Controls.Add(m_tree);
                m_tree.Dock = DockStyle.Fill;
            }

            if (splitPane is not null)
            {
                splitPane.Panel1Collapsed = false;
            }

            SetDividerLocation(250);
        }
        else
        {
            //	No Graphics - hide.
            if (graphPanel is not null)
            {
                graphPanel.MinimumSize = Size.Empty;
            }

            SetDividerSize(0);
            SetDividerLocation(0);
            m_hideGraph = true;
            if (splitPane is not null)
            {
                splitPane.Panel1Collapsed = true;
            }
        }

        //	Receive DataStatusChanged info from MTab.
        m_mTab.AddDataStatusListener(this);
        //	Receive vetoableChange info from MTable when saving.
        m_mTab.GetTableModel().AddVetoableChangeListener(this);
        //	Multi-row binding: Java's JTable listened to the TableModel and repainted itself. The ported VTable does not
        //	observe the model, so the same events drive the row (re)load here.
        m_mTab.GetTableModel().TableDataChanged += OnTableDataChanged;
        m_mTab.GetTableModel().TableCellUpdated += OnTableCellUpdated;
        //	Selection Listener -> valueChanged.
        if (vTable is not null)
        {
            vTable.SelectionChanged += OnSelectionChanged;
            if (m_escapeAction is not null)
            {
                AttachEscapeAction(vTable);
            }
        }

        //	Navigation (RowChanged).
        EventHandler<PropertyChangeEventArgs> propertyHandler = OnTabPropertyChanged;
        m_tabPropertyChangeHandler = propertyHandler;
        m_mTab.AddPropertyChangeListener(propertyHandler);

        //	Update UI.
        AutoSizeColumns(true);

        //	Set initial presentation.
        if (m_onlyMultiRow || !m_mTab.IsSingleRow())
        {
            SwitchMultiRow();
        }
        else
        {
            SwitchSingleRow();
        }

        init = true;
    }

    /// <summary>
    /// Creates the multi-row table for the tab and adds it to <see cref="mrPane"/> (Java created the <see cref="VTable"/>
    /// in the field initialiser and added it in <c>jbInit</c>; the ported table needs the tab).
    /// </summary>
    private void CreateTable()
    {
        if (m_mTab is null || mrPane is null)
        {
            return;
        }

        vTable = new VTable(m_mTab) { Dock = DockStyle.Fill };
        mrPane.Controls.Clear();
        mrPane.Controls.Add(vTable);
        vTable.EnsureFilterBand();	//	port-only: re-attach the column-filter band after the clear above
    }

    /// <summary>
    /// Returns the vertical layout of <see cref="xPanel"/>, creating it on first use (port-only, see
    /// <see cref="m_panels"/>).
    /// </summary>
    /// <returns>the layout.</returns>
    private CPanel EnsurePanelLayout()
    {
        if (m_panels is not null)
        {
            return m_panels;
        }

        //	Java stacked the field panels vertically; the port uses the ported BoxLayout(Y_AXIS) on a CPanel host.
        m_panels = new CPanel
        {
            //	The single-row host fills the tab body (Java: xPanel is the viewport CENTER component and vPanel grows).
            Dock = DockStyle.Fill,
            AutoSize = false,
            //	A field panel taller than the tab body scrolls (Java: the panel sits in vPane's JScrollPane viewport).
            AutoScroll = true,
        };
        m_panelsLayout = new Compiere.Swing.Layout.BoxLayout(Compiere.Swing.Layout.BoxLayout.Y_AXIS);
        m_panels.SetLayout(m_panelsLayout);
        xPanel?.Controls.Add(m_panels);
        return m_panels;
    }

    /// <summary>
    /// Adds a panel as the next row of the single-row host (port-only replacement of <c>VPanel.addFieldBuffered</c>'s
    /// included-tab row, see the class remarks).
    /// </summary>
    /// <param name="panel">the panel.</param>
    private void AddPanelRow(Control panel)
    {
        var layout = EnsurePanelLayout();
        if (layout.Controls.Contains(panel))
        {
            return;
        }

        //	Java: the panels are appended to the vertical stack in order.
        m_panelsLayout!.Add(layout, panel);

        //	A single field panel fills the whole host (Java's xPanel handed the panel the whole viewport); with included tabs the
        //	ported BoxLayout stacks the rows instead.
        if (layout.Controls.Count == 1)
        {
            layout.SetLayout(null);
            panel.Dock = DockStyle.Fill;
        }
        else
        {
            layout.SetLayout(m_panelsLayout);
            panel.Dock = DockStyle.None;
        }
    }

    /// <summary>
    /// Registers the single-row listeners of a field on the <see cref="VEditor"/> that hosts it (Java's "Add Fields" loop).
    /// </summary>
    /// <param name="mField">the field.</param>
    /// <remarks>
    /// The ported <see cref="VPanel"/> creates plain WinForms controls and writes their values into the tab itself (its
    /// remarks describe that substitution), so most fields have no <see cref="VEditor"/> to wire; the loop is kept because a
    /// <see cref="VPanel"/> revision that hosts <see cref="VEditor"/> instances must get Java's registration. The button
    /// action of a <see cref="DisplayType.Button"/> field is routed to the port-only <see cref="ActionListener"/> (Java passed
    /// the <see cref="APanel"/> as the <c>ActionListener</c>; the ported panel declares no action entry point).
    /// </remarks>
    private void WireSingleRowField(GridField mField)
    {
        var vEditor = FindEditor(mField.GetColumnName());
        if (vEditor is null)
        {
            return;
        }

        var editor = vEditor!;
        EventHandler<PropertyChangeEvent> handler = (_, evt) => editor.PropertyChange(evt);
        //	MField => VEditor - new field value to be updated in the editor.
        mField.AddPropertyChangeListener(handler);
        //	VEditor => this - new editor value to be updated here (MTable).
        editor.AddVetoableChangeListener(this);
        m_editorBindings.Add((mField, editor, handler));

        //	APanel listens to the buttons.
        if (mField.GetDisplayType() == DisplayType.Button && m_aPanel is not null)
        {
            editor.AddActionListener(OnEditorControlClick);
        }
    }

    /// <summary>
    /// Finds the <see cref="VEditor"/> a ported <see cref="VPanel"/> hosts for a column, or <see langword="null"/> when the
    /// field is shown by a plain control (port-only helper, see <see cref="WireSingleRowField"/>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the editor, or <see langword="null"/>.</returns>
    private VEditor? FindEditor(string columnName)
    {
        if (vPanel is null || string.IsNullOrEmpty(columnName))
        {
            return null;
        }

        foreach (var comp in GetComponentsRecursive(vPanel))
        {
            if (comp is VEditor editor && string.Equals(editor.GetName(), columnName, StringComparison.Ordinal))
            {
                return editor;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns whether the grid has been initialized (Java <c>isInit</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsInit() => init;

    /// <summary>
    /// Includes the grid controller of an included tab below the single-row panel (Java <c>includeTab</c>, FR [ 1757088 ]).
    /// </summary>
    /// <param name="gc">the grid controller of the included tab.</param>
    /// <param name="aPanel">the application panel (unused in Java too).</param>
    /// <param name="sync">the synchronizer of the two grids.</param>
    /// <returns><see langword="true"/>.</returns>
    public bool IncludeTab(GridController gc, APanel? aPanel, GridSynchronizer? sync)
    {
        _ = aPanel;	//	Java accepts and ignores the application panel here.

        var detail = gc;
        detail.SetDetailGrid(true);
        //	Java: detail.addMouseListener(detail) â€” the controller listened to its own mouse events (AWT event mask).
        detail.MouseClick += detail.MouseClicked;
        detail.MouseDown += detail.MousePressed;
        detail.MouseUp += detail.MouseReleased;
        //	Java's mouseEntered/mouseExited received a MouseEvent; WinForms' MouseEnter/MouseLeave are plain
        //	EventHandler notifications that carry none, so the handlers are called with an empty mouse event.
        detail.MouseEnter += (_, _) => detail.MouseEntered(detail, new MouseEventArgs(MouseButtons.None, 0, 0, 0, 0));
        detail.MouseLeave += (_, _) => detail.MouseExited(detail, new MouseEventArgs(MouseButtons.None, 0, 0, 0, 0));

        //	Java: vPanel.includeTab(detail) â€” the panel embeds the controller in the collapsible section that the field carrying
        //	the AD_Tab_ID created (FR 1757088; the panel applies it even when includeTab runs before addField).
        vPanel?.IncludeTab(detail);
        if (detail.Parent is null)
        {
            //	Port fallback: no displayed field carries the AD_Tab_ID, so the panel created no section and Java's includeTab
            //	would not show the included grid at all. The previous port revision always showed the included controller as an
            //	extra row of the single-row host, so it does not disappear from the window.
            AddPanelRow(detail);
        }

        //	BEGIN - [FR 1953734]
        gc.SetGCParent(this);
        if (gc.GetGCParent() is { } gcParent && vPanel is not null)
        {
            //	Java: gc.getGCParent().setPreferredSize(vPanel.getPreferredSize()).
            gcParent.MinimumSize = vPanel.GetPreferredSize(Size.Empty);
        }
        //	END - [FR 1953734]

        if (sync is not null)
        {
            synchronizerList.Add(sync);
        }

        return true;
    }

    /// <summary>
    /// Marks this controller as the grid of an included tab and gives the single-row panel its detail border (Java
    /// <c>setDetailGrid</c>, FR [ 1757088 ]).
    /// </summary>
    /// <param name="value">the flag.</param>
    public void SetDetailGrid(bool value)
    {
        detailGrid = value;
        if (detailGrid && vPanel is not null)
        {
            ApplyVPanelBorder(BorderFactory.CreateLineBorder(AdempierePLAF.GetPrimary2()));
        }
    }

    /// <summary>
    /// Whether this controller is the grid of an included tab (Java <c>isDetailGrid</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsDetailGrid() => detailGrid;

    /// <summary>The title of the grid: the tab name (Java <c>getTitle</c>).</summary>
    /// <returns>the title.</returns>
    public string GetTitle() => m_mTab?.GetName() ?? string.Empty;

    /// <summary>
    /// Configures the multi-row table: hidden columns, the include-tab and RowID columns, and the per-column
    /// renderer/editor/header of every displayed field (Java <c>setupVTable</c>).
    /// </summary>
    /// <param name="aPanel">the application panel for the button actions.</param>
    /// <param name="mTab">the tab.</param>
    /// <param name="table">the table.</param>
    /// <returns>the field count.</returns>
    private int SetupVTable(APanel? aPanel, GridTab mTab, VTable table)
    {
        if (!mTab.IsDisplayed())
        {
            return 0;
        }

        var size = mTab.GetFieldCount();
        //	Java: if (size != tcm.getColumnCount()) throw new IllegalStateException("TableColumn Size <> TableModel").
        //	The ported VTable builds a column only for the fields shown in the grid (FR 3051618), so "fewer columns" is the
        //	normal case; the guard keeps the Java failure for the impossible "more columns" case.
        if (table.Columns.Count > size)
        {
            throw new InvalidOperationException("TableColumn Size <> TableModel");
        }

        for (var i = 0; i < size; i++)
        {
            var mField = mTab.GetField(i);
            if (mField is null)
            {
                continue;
            }

            var tc = FindColumn(table, mField.GetColumnName());
            if (tc is null)
            {
                //	FR 3051618 - Hide in list view: the ported VTable already omitted the column of a field that is not
                //	displayed in the grid, so there is nothing left to hide.
                continue;
            }

            tc.MinimumWidth = Math.Max(tc.MinimumWidth, 30);

            //	FR 3051618 - Hide in list view.
            if (!mField.IsDisplayedGrid())
            {
                SetColumnVisibility(tc, false);
            }

            if (!string.Equals(mField.GetColumnName(), tc.Name, StringComparison.Ordinal))
            {
                log.Log(LogLevel.Severe, "TableColumn " + tc.Name + " <> MField " + mField.GetColumnName()
                    + mField.GetHeader());
                continue;
            }

            var columnName = mField.GetColumnName();

            //	Don't show an included-tab field in the grid.
            if (mField.GetIncluded_Tab_ID() > 0)
            {
                //	Java: renderer/editor = new TableCellNone(columnName); header = null; min/max/preferred width = 0.
                //	The port installs the placeholder through SetColumnVisibility (the CTable registry) and uses the smallest
                //	legal WinForms width, because a column cannot be 0 pixels wide.
                tc.HeaderText = string.Empty;
                tc.MinimumWidth = 2;
                tc.Width = 2;
                tc.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                SetColumnVisibility(tc, false);
            }
            else if (mField.GetDisplayType() == DisplayType.RowID)
            {
                RegisterColumnAdapter(table, tc, columnName, new VRowIDRenderer(false), new VRowIDEditor(false));
                tc.HeaderText = string.Empty;
                tc.MinimumWidth = 2;
                tc.Width = 2;
                tc.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            }
            else
            {
                //	Need to set the cell editor explicitly, as the default editor based on the class causes a problem
                //	(YesNo -> Boolean).
                if (mField.IsDisplayed() && mField.IsDisplayedGrid())
                {
                    var ce = new VCellEditor(mField);
                    RegisterColumnAdapter(table, tc, columnName, new VCellRenderer(mField), ce,
                        new VHeaderRenderer(mField));
                    //
                    tc.HeaderText = mField.GetHeader();
                    //	Java: tc.setPreferredWidth(Math.max(mField.getDisplayLength(), 30)) — a preferred width, which Swing may exceed.
                    //	WinForms rejects a column width above 65535 (GardenWorld''s Memo/Comments field carries 999999), so the value is clamped:
                    //	both toolkits then show the widest possible column with horizontal scrolling (documented substitution).
                    tc.Width = Math.Clamp(mField.GetDisplayLength(), 30, 65535);
                    if (mField.GetDisplayType() == DisplayType.Button && aPanel is not null)
                    {
                        ce.SetActionListener(EditorActionPerformed);
                    }
                }
                else	//	Column not displayed.
                {
                    tc.HeaderText = string.Empty;
                    tc.MinimumWidth = 2;
                    tc.Width = 2;
                    tc.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    SetColumnVisibility(tc, false);
                }
            }
        }

        return size;
    }

    /// <summary>Finds a column of the table by its name (port-only helper for <see cref="SetupVTable"/>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="columnName">the column name.</param>
    /// <returns>the column, or <see langword="null"/>.</returns>
    private static DataGridViewColumn? FindColumn(VTable table, string columnName)
    {
        foreach (DataGridViewColumn column in table.Columns)
        {
            if (string.Equals(column.Name, columnName, StringComparison.Ordinal))
            {
                return column;
            }
        }

        return null;
    }

    /// <summary>
    /// Hides or shows a column (the ported <c>CTable.SetColumnVisibility</c> semantics: the hidden column keeps the
    /// <see cref="TableCellNone"/> placeholder in its <see cref="DataGridViewColumn.Tag"/>).
    /// </summary>
    /// <param name="column">the column.</param>
    /// <param name="visible">whether the column is visible.</param>
    private static void SetColumnVisibility(DataGridViewColumn column, bool visible)
    {
        if (visible)
        {
            if (column.Tag is TableCellNone)
            {
                column.Tag = null;
                column.Visible = true;
            }

            return;
        }

        if (column.Tag is not TableCellNone)
        {
            var name = string.IsNullOrEmpty(column.Name) ? column.HeaderText : column.Name;
            column.Tag = new TableCellNone(name);
            column.Visible = false;
        }
    }

    /// <summary>
    /// Registers the adapters Java installed on a <c>TableColumn</c> (port-only, see the class remarks).
    /// </summary>
    /// <param name="table">the table that owns the column.</param>
    /// <param name="column">the column the adapters are installed on.</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="renderer">the cell renderer, or <see langword="null"/>.</param>
    /// <param name="editor">the cell editor, or <see langword="null"/>.</param>
    /// <param name="headerRenderer">the header renderer, or <see langword="null"/>.</param>
    private void RegisterColumnAdapter(VTable table, DataGridViewColumn column, string columnName, object? renderer,
        object? editor, object? headerRenderer = null)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(column);
        m_columnAdapters.TryGetValue(columnName, out var existing);
        m_columnAdapters[columnName] = new ColumnAdapters
        {
            Renderer = renderer ?? existing?.Renderer,
            Editor = editor ?? existing?.Editor,
            HeaderRenderer = headerRenderer ?? existing?.HeaderRenderer,
        };

        //	Java put the renderers on the TableColumn; the ported table paints through them from its own registries.
        if (renderer is IDataGridViewCellRendererComponent cellRenderer)
        {
            table.SetCellRenderer(column, cellRenderer);
        }

        if (headerRenderer is IDataGridViewCellRendererComponent header)
        {
            table.SetHeaderRenderer(column, header);
        }
    }

    /// <summary>The renderer kept for a column (port-only accessor; see the class remarks).</summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the renderer (<see cref="VCellRenderer"/>/<see cref="VRowIDRenderer"/>/
    /// <see cref="TableCellNone"/>), or <see langword="null"/>.</returns>
    public object? GetCellRenderer(string columnName)
        => m_columnAdapters.TryGetValue(columnName, out var adapters) ? adapters.Renderer : null;

    /// <summary>The cell editor kept for a column (port-only accessor; see the class remarks).</summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the editor (<see cref="VCellEditor"/>/<see cref="VRowIDEditor"/>), or <see langword="null"/>.</returns>
    public object? GetCellEditor(string columnName)
        => m_columnAdapters.TryGetValue(columnName, out var adapters) ? adapters.Editor : null;

    /// <summary>The header renderer kept for a column (port-only accessor; see the class remarks).</summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the header renderer (<see cref="VHeaderRenderer"/>), or <see langword="null"/>.</returns>
    public object? GetHeaderRenderer(string columnName)
        => m_columnAdapters.TryGetValue(columnName, out var adapters) ? adapters.HeaderRenderer : null;

    /// <summary>
    /// Activates the grid controller; called by the application panel when the grid is displayed in the foreground (Java
    /// <c>activate</c>).
    /// </summary>
    public void Activate()
    {
        if (!init)
        {
            Init();
        }

        //	Tree to be initiated on second/.. tab.
        var tab = m_mTab;
        if (tab is not null && tab.IsTreeTab() && tab.GetTabNo() != 0)
        {
            var treeId = GetContextAsInt(Env.GetCtx(), m_WindowNo, TreeName, true);
            log.Config(TreeName + " = " + treeId);
            if ((tab.IsTreeTab() && treeId == 0) || tab.GetTabLevel() == 0)
            {
                treeId = MTree.GetDefaultTreeIdFromTableId(Env.GetAD_Client_ID(Env.GetCtx()),
                    tab.GetAD_Table_ID());
            }

            if (treeId == 0)
            {
                treeId = MTree.GetDefaultTreeIdFromTableId(Env.GetAD_Client_ID(Env.GetCtx()),
                    tab.GetAD_Table_ID());
                if (treeId > 0)
                {
                    Env.SetContext(Env.GetCtx(), m_WindowNo, TreeName, treeId);
                }
            }

            if (tab.IsTreeTab() && treeId > 0 && m_tree is not null)
            {
                //	Init Tree.
                _ = m_tree.InitTree(treeId, tab.GetWhereExtended());
            }
        }

        ActivateChilds();
    }

    /// <summary>Activates the child grid controllers (the included tabs) (Java <c>activateChilds</c>).</summary>
    private void ActivateChilds()
    {
        foreach (var synchronizer in synchronizerList)
        {
            synchronizer.ActivateChild();
        }
    }

    /// <summary>
    /// Finds the grid controller of an included tab (Java <c>findChild</c>).
    /// </summary>
    /// <param name="gTab">the included tab.</param>
    /// <returns>the controller, or <see langword="null"/>.</returns>
    public GridController? FindChild(GridTab gTab)
    {
        foreach (var synchronizer in synchronizerList)
        {
            var child = synchronizer.GetChild();
            if (child?.GetMTab() is { } childTab && childTab.Equals(gTab))
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>
    /// Registers an ESC action, replacing the table's own ESC keystroke assignment (Java <c>registerESCAction</c>).
    /// </summary>
    /// <param name="aIgnore">the action (Java's parameter name: the action is only bound, not executed here).</param>
    public void RegisterESCAction(AppsAction aIgnore)
    {
        m_escapeAction = aIgnore;
        if (vTable is not null)
        {
            AttachEscapeAction(vTable);
        }
    }

    /// <summary>Attaches the ESC key handler to the table (port-only, see <see cref="RegisterESCAction"/>).</summary>
    /// <param name="table">the table.</param>
    private void AttachEscapeAction(VTable table)
    {
        if (m_escapeAttached)
        {
            return;
        }

        table.KeyDown += OnTableKeyDown;
        m_escapeAttached = true;
    }

    /// <summary>Performs the registered ESC action (Java's table input/action-map binding).</summary>
    /// <param name="sender">the table.</param>
    /// <param name="e">the key event.</param>
    private void OnTableKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.KeyCode != Keys.Escape || m_escapeAction is null)
        {
            return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
        m_escapeAction.Perform();
    }

    /// <summary>
    /// Suppresses F6/F8 on the split pane (Java removed the look-and-feel bindings of both keys from the pane's input map;
    /// WinForms declares no input map and no such traversal keys â€” see the class remarks).
    /// </summary>
    /// <param name="sender">the split pane.</param>
    /// <param name="e">the key event.</param>
    private void OnSplitPaneKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.KeyCode is not (Keys.F6 or Keys.F8))
        {
            return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    /// <summary>Applies a deferred splitter location when the pane gets its size (port-only).</summary>
    /// <param name="sender">the split pane.</param>
    /// <param name="e">the event arguments.</param>
    private void OnSplitPaneSizeChanged(object? sender, EventArgs e)
    {
        _ = sender;
        //	Re-apply the "no graphics" state: a SplitContainer that receives its size/handle after Init() can restore the
        //	divider (Java keeps the divider at 0 for a tree-less tab, so the form fills the whole tab body).
        if (m_hideGraph && splitPane is { Panel1Collapsed: false })
        {
            splitPane.Panel1Collapsed = true;
            return;
        }

        ApplyDividerLocation();
    }

    public void SetDividerLocation(int location)
    {
        m_dividerLocation = location;
        ApplyDividerLocation();
    }

    /// <summary>The requested divider location (Java <c>getDividerLocation</c>).</summary>
    /// <returns>the location.</returns>
    public int GetDividerLocation()
        => splitPane is null || splitPane.Panel1Collapsed
            ? 0
            : splitPane.Width > 0 ? splitPane.SplitterDistance : m_dividerLocation;

    /// <summary>
    /// Applies <see cref="m_dividerLocation"/> within the split container's valid range (port-only; a WinForms
    /// <see cref="SplitContainer"/> throws when <see cref="SplitContainer.SplitterDistance"/> is out of range).
    /// </summary>
    private void ApplyDividerLocation()
    {
        if (splitPane is null || splitPane.Panel1Collapsed)
        {
            return;
        }

        var width = splitPane.Width;
        if (width <= 0)
        {
            return;
        }

        var lower = splitPane.Panel1MinSize;
        var upper = width - splitPane.SplitterWidth - splitPane.Panel2MinSize;
        if (upper < lower)
        {
            return;
        }

        var location = Math.Clamp(m_dividerLocation, lower, upper);
        if (splitPane.SplitterDistance != location)
        {
            splitPane.SplitterDistance = location;
        }
    }

    /// <summary>
    /// Sets the splitter size; 0 fixes the splitter (Java <c>setDividerSize</c>; WinForms has no zero-width splitter).
    /// </summary>
    /// <param name="size">the divider size.</param>
    public void SetDividerSize(int size)
    {
        if (splitPane is null)
        {
            return;
        }

        var zero = size <= 0;
        splitPane.IsSplitterFixed = zero;
        splitPane.SplitterWidth = Math.Max(1, size);
    }

    /// <summary>
    /// Queries the tab and resizes the table (Java <c>query</c>).
    /// </summary>
    /// <param name="onlyCurrentRows">only current rows.</param>
    /// <param name="onlyCurrentDays">how many days back.</param>
    /// <param name="maxRows">maximum rows, or 0 for all.</param>
    public void Query(bool onlyCurrentRows, int onlyCurrentDays, int maxRows)
    {
        if (m_mTab is null)
        {
            return;
        }

        //	Start loading while building the screen.
        m_mTab.Query(onlyCurrentRows, onlyCurrentDays, maxRows);
        //	Update UI: the ported table does not observe the model, so the host reloads its rows once the query is done.
        ReloadTableRows();
        if (!IsSingleRow())
        {
            AutoSizeColumns(true);
        }

        //	Yamel Senih [ 9223372036854775807 ]: refresh the tree (activateChilds is called by activate).
        Activate();
    }

    /// <summary>
    /// Whether the parent record must be saved before this (detail) tab can be used (Java <c>isNeedToSaveParent</c>).
    /// </summary>
    /// <returns><see langword="true"/> when this tab is a detail tab whose parent link value is still empty, i.e. the parent
    /// record is new and unsaved.</returns>
    /// <remarks>
    /// <para>Java's <c>GridController.isNeedToSaveParent</c> is <b>commented out</b> in this source level, exactly like the
    /// <c>GridTab.isNeedToSaveParent</c> it delegates to and the <c>APanel</c> caller that would show "SaveParentFirst" when a
    /// tab switch jumps to a detail tab of an unsaved parent. The port restores the member â€” with Java's body â€” because the
    /// commented Java call sites describe its contract and the flag it reads is live in the ported
    /// <see cref="GridTab"/> (it is set when the detail tab has no parent link value, and it already makes the tab read-only
    /// and blocks <c>DataNew</c> there).</para>
    /// <para><b>Documented substitution:</b> the delegate is the port-only <see cref="GridTab.IsNeedToSaveParent"/> accessor
    /// added to the <c>GridTab</c> partial class, because the ported <see cref="GridTab"/> left the commented Java method
    /// unported and its <c>m_parentNeedSave</c> flag is private.</para>
    /// </remarks>
    public bool IsNeedToSaveParent() => m_mTab?.IsNeedToSaveParent() ?? false;

    /// <summary>
    /// Switches from the single-row to the multi-row presentation and back (Java <c>switchRowPresentation</c>).
    /// </summary>
    public void SwitchRowPresentation()
    {
        StopEditor(true);
        if (m_singleRow)
        {
            SwitchMultiRow();
        }
        else
        {
            SwitchSingleRow();
        }
    }

    /// <summary>Switches to the single-row presentation (Java <c>switchSingleRow</c>).</summary>
    public void SwitchSingleRow()
    {
        if (m_onlyMultiRow || cardPanel is null)
        {
            return;
        }

        cardLayout.First(cardPanel);
        m_singleRow = true;
        DynamicDisplay(0);
        //	vPanel.requestFocus();
    }

    /// <summary>Switches to the multi-row presentation (Java <c>switchMultiRow</c>).</summary>
    public void SwitchMultiRow()
    {
        if (cardPanel is null)
        {
            return;
        }

        cardLayout.Last(cardPanel);
        vTable?.EnsureFilterBand();	//	port-only: the band must come back whenever the multi-row card is shown
        m_singleRow = false;
        AutoSizeColumns(true);	//	resizes
        //	vTable.requestFocus();
    }

    /// <summary>Whether the single-row presentation is shown (Java <c>isSingleRow</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsSingleRow() => m_singleRow;

    /// <summary>
    /// Removes a data-status listener, passed on to the tab (Java <c>removeDataStatusListener</c>).
    /// </summary>
    /// <param name="l">the listener.</param>
    public void RemoveDataStatusListener(DataStatusListener l) => m_mTab?.RemoveDataStatusListener(l);

    /// <summary>
    /// Adds a data-status listener, passed on to the tab (Java <c>addDataStatusListener</c>).
    /// </summary>
    /// <param name="l">the listener.</param>
    public void AddDataStatusListener(DataStatusListener l) => m_mTab?.AddDataStatusListener(l);

    /// <summary>
    /// Data-status listener for the tab's events: processes the callout of the changed column, shows the alert of a
    /// lookup field and calls <see cref="DynamicDisplay(int)"/> (Java <c>dataStatusChanged</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    public void DataStatusChanged(DataStatusEvent e)
    {
        if (m_mTab is null)
        {
            return;
        }

        var col = e.GetChangedColumn();
        log.Config("(" + m_mTab + ") Col=" + col + ": " + e);

        //	Process Callout.
        var mField = m_mTab.GetField(col);
        if (mField is not null
            && (mField.GetCallout().Length > 0 || m_mTab.HasDependants(mField.GetColumnName())))
        {
            var msg = m_mTab.ProcessFieldChange(mField);		//	Dependencies & Callout
            if (msg.Length > 0)
            {
                ADialog.Error(m_WindowNo, FindForm(), msg);
            }
        }

        if (mField is not null && mField.IsLookup())
        {
            if (mField.GetLookup() is MLookup mlookup)
            {
                var value = mField.GetValue();
                if (mlookup.IsAlert() && value is int recordId)
                {
                    var alert = MMemo.GetAlerts(Env.GetCtx(), mlookup.GetTableName(), recordId);
                    if (!Compiere.Util.Util.IsEmpty(alert))
                    {
                        var memo = new VAlert(FindForm());
                        memo.TopMost = true;	//	Java: memo.setAlwaysOnTop(true)
                        memo.SetText(alert);
                        AEnv.ShowCenterScreen(memo);
                        //	Java dropped the local reference here (memo = null); the local is out of scope anyway.
                    }
                }
            }
        }

        //	if (col >= 0)
        DynamicDisplay(col);

        //	Port-only synchronization: Java's JTable read the GridTab live, so a tab query was visible without any refresh. The ported
        //	VTable keeps its own rows and only reloads on GridTable.TableDataChanged, which can fire before the rows are in the model.
        //	Reloading here (after the data status change) makes a queried tab visible in the grid; measured with the account dialog:
        //	120 C_ValidCombination rows in the tab, 0 in the table before this.
        if (vTable is not null && vTable.Columns.Count > 0 && m_mTab.GetRowCount() != vTable.RowCount)
        {
            ReloadTableRows();
        }
    }

    /// <summary>
    /// List selection listener of the table: navigates the model to the selected row and synchronizes the tree (Java
    /// <c>valueChanged(ListSelectionEvent)</c>).
    /// </summary>
    /// <param name="e">the event arguments (Java's <c>ListSelectionEvent</c>; the ported grid raises a plain event).</param>
    public void ValueChanged(EventArgs e)
    {
        _ = e;
        if (m_mTab is null || vTable is null || m_inValueChanged)
        {
            return;
        }

        //	No rows.
        if (m_mTab.GetRowCount() == 0)
        {
            return;
        }

        var rowTable = vTable.CurrentRow?.Index ?? -1;
        var rowCurrent = m_mTab.GetCurrentRow();
        log.Config("(" + m_mTab + ") Row in Table=" + rowTable + ", in Model=" + rowCurrent);

        m_inValueChanged = true;
        try
        {
            if (rowTable == -1)	//	Nothing selected.
            {
                if (rowCurrent >= 0)
                {
                    SelectRow(rowCurrent);	//	causes this method to be called again
                    return;
                }
            }
            else
            {
                if (rowTable != rowCurrent)
                {
                    //	Make sure the table selection is consistent with the model.
                    var t = m_mTab.Navigate(rowTable);
                    if (t != rowTable)
                    {
                        rowTable = t;
                        SelectRow(rowTable);
                    }
                }

                DynamicDisplay(0);
            }

            //	TreeNavigation - Synchronize: select the node in the tree (ignores new (-1)).
            if (m_tree is not null)
            {
                _ = m_tree.SetSelectedNode(m_mTab.GetRecord_ID());
            }
        }
        finally
        {
            m_inValueChanged = false;
        }
    }

    /// <summary>
    /// Property-change listener of the tree panel: navigates the table/ model to the row of the selected node (Java
    /// <c>propertyChange(PropertyChangeEvent)</c>).
    /// </summary>
    /// <param name="sender">the tree panel.</param>
    /// <param name="e">the event; <see cref="PropertyChangeEvent.NewValue"/> is the selected <see cref="MTreeNode"/>.</param>
    public void PropertyChange(object? sender, PropertyChangeEvent e)
    {
        _ = sender;
        if (e is null || m_mTab is null)
        {
            return;
        }

        var value = e.NewValue;
        if (value is null)
        {
            return;
        }

        log.Config(e.PropertyName + "=" + value + " - " + value.GetType());
        if (value is not MTreeNode treeNode)
        {
            return;
        }

        //	We have a tree node.
        var nodeID = treeNode.GetNode_ID();
        //	Search all rows for the node id.
        var size = m_mTab.GetRowCount();
        var row = -1;
        for (var i = 0; i < size; i++)
        {
            if (m_mTab.GetKeyID(i) == nodeID)
            {
                row = i;
                break;
            }
        }

        if (row == -1)
        {
            if (nodeID > 0)
            {
                log.Log(LogLevel.Warning, "Tab does not have ID with Node_ID=" + nodeID);
            }

            return;
        }

        //	Navigate to the node row.
        _ = m_mTab.Navigate(row);
    }

    /// <summary>
    /// Dynamic display: maintains the single-row layout and the dynamic lookups (Java <c>dynamicDisplay</c>).
    /// <para>
    /// Single-row layout: a component's name is the column name; when it matches, <see cref="GridField.IsDisplayed(bool)"/>
    /// decides whether the component is visible, and a <see cref="VEditor"/> gets its read-write state and background from
    /// the field. The multi-row layout is not changed (the cell renderer/editor ask the field).
    /// </para>
    /// <para>
    /// Called from <see cref="ValueChanged"/>/<see cref="DataStatusChanged"/> and the application panel.
    /// </para>
    /// </summary>
    /// <param name="col">selective column number, or 0 for all.</param>
    public void DynamicDisplay(int col)
    {
        //	Don't update if multi-row.
        if (!IsSingleRow() || m_onlyMultiRow || m_mTab is null)
        {
            return;
        }

        if (!m_mTab.IsOpen())
        {
            return;
        }

        //	Selective.
        if (col > 0)
        {
            var changedField = m_mTab.GetField(col);
            if (changedField is null)
            {
                return;
            }

            var changedColumnName = changedField.GetColumnName();
            var dependants = m_mTab.GetDependantFields(changedColumnName);
            log.Config("(" + m_mTab + ") " + changedColumnName + " - Dependents=" + dependants.Count);
            //	No dependents and no callout - set just the background.
            if (dependants.Count == 0 && changedField.GetCallout().Length == 0)
            {
                foreach (var comp in GetPanelComponents())
                {
                    if (!string.Equals(changedColumnName, GetColumnName(comp), StringComparison.Ordinal)
                        || comp is not VEditor editor)
                    {
                        continue;
                    }

                    var manMissing = false;
                    var value = changedField.GetValue();
                    var noValue = value is null || value.ToString()?.Length == 0;
                    if (noValue && changedField.IsEditable(true) && changedField.IsMandatory(true))	//	check context
                    {
                        manMissing = true;
                    }

                    editor.SetBackground(manMissing || changedField.IsError());
                    break;
                }

                return;
            }
        }	//	selective

        //	Complete single-row re-display.
        var noData = m_mTab.GetRowCount() == 0;
        log.Config(m_mTab + " - Rows=" + m_mTab.GetRowCount());
        //	All components in vPanel (single row).
        var hiddens = new HashSet<string>();
        var comps = GetPanelComponents();
        foreach (var comp in comps)
        {
            var columnName = GetColumnName(comp);

            if (comp is VChart chart && IsSingleRow())
            {
                chart.CreateChart();
            }

            if (string.IsNullOrEmpty(columnName))
            {
                continue;
            }

            var mField = m_mTab.GetField(columnName);
            if (mField is null)
            {
                continue;
            }

            if (mField.IsDisplayed(true))		//	check context
            {
                if (!comp.Visible)
                {
                    comp.Visible = true;		//	visibility
                }

                //	Feature Request [1707462]: enable runtime change of VFormat (fer_luck).
                if (comp is VString vs)
                {
                    //	Java tested null/length/equality of the two masks separately; the ported VString stores an empty
                    //	mask instead of null and GridField.GetVFormat returns a non-null string, so "not equal" is the
                    //	same condition.
                    if (!string.Equals(vs.GetVFormat(), mField.GetVFormat(), StringComparison.Ordinal))
                    {
                        vs.SetVFormat(mField.GetVFormat());
                    }
                }

                //	End Feature Request [1707462]
                if (comp is VEditor ve)
                {
                    if (noData)
                    {
                        ve.SetReadWrite(false);
                    }
                    else
                    {
                        var rw = mField.IsEditable(true);	//	r/w - check context
                        ve.SetReadWrite(rw);
                        //	Least expensive operations first: missing mandatory.
                        var manMissing = false;
                        var value = mField.GetValue();
                        //	Some fields can return "" instead of null.
                        if (rw && (value is null || value.ToString()?.Length == 0) && mField.IsMandatory(true))
                        {
                            manMissing = true;
                        }

                        ve.SetBackground(manMissing || mField.IsError());
                    }
                }
            }
            else
            {
                if (comp.Visible)
                {
                    comp.Visible = false;
                }

                _ = hiddens.Add(columnName);
            }
        }	//	all components

        //	Hide an empty field group based on the environment.
        foreach (var comp in comps)
        {
            if (comp is not CollapsiblePanel collapsible)
            {
                continue;
            }

            if (collapsible.Name.Length == 0
                || collapsible.Name.StartsWith("IncludedTab#", StringComparison.Ordinal))
            {
                continue;
            }

            var hasVisible = false;
            //	Java read the content pane's direct children; the ported section wraps its label/editor pairs in a layout panel
            //	(<see cref="VPanel"/>'s grid), so the walk is recursive â€” the same test (a visible component whose name is a
            //	field of the tab) on every descendant.
            foreach (var child in GetComponentsRecursive(collapsible.GetCollapsiblePane()))
            {
                if (!child.Visible)
                {
                    continue;
                }

                var columnName = GetColumnName(child);
                if (string.IsNullOrEmpty(columnName))
                {
                    continue;
                }

                if (m_mTab.GetField(columnName) is not null)
                {
                    hasVisible = true;
                    break;
                }
            }

            if (collapsible.Visible != hasVisible)
            {
                collapsible.Visible = hasVisible;
            }
        }

        log.Config(m_mTab + " - fini - " + (col <= 0 ? "complete" : "seletive"));
    }

    /// <summary>
    /// Row changed - synchronizes the tree with the changed node (Java <c>rowChanged</c>).
    /// </summary>
    /// <param name="save">whether the row was saved (changed/added); <see langword="false"/> when it was deleted.</param>
    /// <param name="keyID">the id of the changed row.</param>
    public void RowChanged(bool save, int keyID)
    {
        if (m_tree is null || keyID <= 0 || m_mTab is null)
        {
            return;
        }

        var name = m_mTab.GetValue("Name") as string;
        var description = m_mTab.GetValue("Description") as string;
        var isSummary = ToBoolean(m_mTab.GetValue("IsSummary"));
        var imageIndicator = m_mTab.GetValue("Action") as string;	//	Menu - Action
        //	FR [ 729 ]: the parent column of the tree.
        m_tree.NodeChanged(save, keyID, name, description, isSummary, imageIndicator, GetParent_ID());
    }

    /// <summary>
    /// Converts a model value to a boolean the way Java's <c>(Boolean)</c> cast expected it (port-only helper for
    /// <see cref="RowChanged"/>: the ported field values arrive as <see cref="bool"/> or as the <c>"Y"</c>/<c>"N"</c> string
    /// of the database).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the flag.</returns>
    private static bool ToBoolean(object? value) => value switch
    {
        bool flag => flag,
        string text => string.Equals(text, "Y", StringComparison.OrdinalIgnoreCase),
        int number => number != 0,
        _ => false,
    };

    /// <summary>
    /// Reads the parent id from the parent column of the tree (Java <c>getParent_ID</c>, FR [ 729 ]).
    /// </summary>
    /// <returns>the parent id, or 0.</returns>
    private int GetParent_ID()
    {
        if (m_tree is null || m_mTab is null)
        {
            return 0;
        }

        //	Java: MTree.get(ctx, m_tree.getTreeId(), null).getParent_Column_ID(); the ported MTree has no such method â€”
        //	the value is the AD_Tree.Parent_Column_ID property of the generated base class.
        var tree = MTree.Get(Env.GetCtx(), m_tree.GetTreeId(), null);
        var parentColumnId = tree.Parent_Column_ID;
        var parentColumn = MColumn.Get(Env.GetCtx(), parentColumnId);
        var parentId = parentColumn.GetColumnName() is { } columnName ? m_mTab.GetValue(columnName) : null;
        return parentId is int id ? id : 0;
    }

    /// <summary>
    /// Saves multiple records: clones the current record once per value and assigns the value to the given column (Java
    /// <c>saveMultipleRecords</c>, ashley).
    /// </summary>
    /// <param name="ctx">the context (unused in Java too).</param>
    /// <param name="tableName">the table name (unused in Java too).</param>
    /// <param name="columnName">the column whose value is changed.</param>
    /// <param name="recordId">the record to clone (unused in Java too).</param>
    /// <param name="values">the values to assign to the clones.</param>
    /// <param name="trxName">the transaction name (unused in Java too).</param>
    /// <exception cref="InvalidOperationException">when a clone cannot be created or saved.</exception>
    protected void SaveMultipleRecords(IDictionary<string, object?> ctx, string tableName, string columnName,
        int recordId, int[]? values, string? trxName)
    {
        _ = ctx;
        _ = tableName;
        _ = recordId;
        _ = trxName;
        if (m_mTab is null || values is null)
        {
            return;
        }

        var oldRow = m_mTab.GetCurrentRow();
        var lineField = m_mTab.GetField("Line");

        for (var i = 0; i < values.Length; i++)
        {
            if (!m_mTab.DataNew(true))
            {
                throw new InvalidOperationException("Could not clone tab");
            }

            _ = m_mTab.SetValue(columnName, values[i]);

            if (lineField is not null)
            {
                _ = m_mTab.SetValue(lineField, 0);
            }

            if (!m_mTab.DataSave(false))
            {
                throw new InvalidOperationException("Could not update tab");
            }

            m_mTab.SetCurrentRow(oldRow);
        }
    }

    /// <summary>
    /// Vetoable change listener: called from the editors (Java <c>vetoableChange</c>).
    /// <list type="bullet">
    /// <item>for the save-confirmation dialog,</item>
    /// <item>for the single row: update the table model.</item>
    /// </list>
    /// </summary>
    /// <param name="e">the event.</param>
    /// <exception cref="PropertyVetoException">when the user denies the save or the value cannot be stored.</exception>
    public void VetoableChange(PropertyChangeEvent e)
    {
        if (m_mTab is null)
        {
            return;
        }

        if (m_mTab.IsProcessed() || !m_mTab.IsActive())		//	only active records
        {
            if (e.Source is VEditor source)
            {
                if (!source.IsReadWrite())
                {
                    log.Config("(" + m_mTab + ") " + e.PropertyName);
                    return;
                }
            }
            else
            {
                log.Config("(" + m_mTab + ") " + e.PropertyName);
                return;
            }
        }	//	processed

        log.Config("(" + m_mTab + ") " + e.PropertyName + "=" + e.NewValue + " (" + e.OldValue + ") "
            + (e.OldValue is null ? string.Empty : e.OldValue.GetType().FullName));

        //	Save Confirmation dialog: MTable-RowSave.
        if (string.Equals(e.PropertyName, GridTable.PROPERTY, StringComparison.Ordinal))
        {
            //	throw new PropertyVetoException will call this listener again to revert to the old value.
            if (m_vetoActive)
            {
                //	Ignore.
                m_vetoActive = false;
                return;
            }

            if (!IsAutoCommit(Env.GetCtx(), m_WindowNo) || (m_mTab.GetCommitWarning()?.Length ?? 0) > 0)
            {
                if (!AskSaveChanges())
                {
                    m_vetoActive = true;
                    throw new PropertyVetoException("UserDeniedSave", e);
                }
            }

            return;
        }	//	saveConfirmation

        //	Get row/col info.
        var mTable = m_mTab.GetTableModel();
        var row = m_mTab.GetCurrentRow();
        var col = mTable.FindColumn(e.PropertyName);
        //
        if ((e.NewValue is null || e.NewValue.ToString()?.Length == 0)
            && e.OldValue is not null && e.OldValue.ToString()?.Length > 0)		//	some editors return "" instead of null
        {
            //	#283 Set the value to null.
            var gridField = m_mTab.GetField(col);
            if (gridField is not null && !gridField.GetVO().IsMandatory)
            {
                mTable.SetValueAt(null, row, col);	//	-> dataStatusChanged -> dynamicDisplay
            }

            mTable.SetChanged(true);
        }
        else
        {
            //	Changes: added the logic below to handle multiple values for a single field due to multiple selection in
            //	Lookup (Info) â€” ashley.
            object? newValue = e.NewValue;
            int[]? newValues = null;

            if (newValue is int[] integers)
            {
                newValues = integers;
                newValue = newValues[0];

                if (newValues.Length > 1)
                {
                    var valuesCopy = new int[newValues.Length - 1];
                    Array.Copy(newValues, 1, valuesCopy, 0, valuesCopy.Length);
                    newValues = valuesCopy;
                }
                else
                {
                    newValues = null;
                }
            }
            else if (newValue is object[])
            {
                log.Severe("Multiple values can only be processed for IDs (Integer)");
                throw new PropertyVetoException("Multiple Selection values not available for this field", e);
            }

            mTable.SetValueAt(newValue, row, col);	//	-> dataStatusChanged -> dynamicDisplay

            //	Force callout.
            if (string.Equals(e.PropertyName, "S_ResourceAssignment_ID", StringComparison.Ordinal))
            {
                var mField = m_mTab.GetField(col);
                if (mField is not null && mField.GetCallout().Length > 0)
                {
                    _ = m_mTab.ProcessFieldChange(mField);		//	Dependencies & Callout
                }
            }

            if (newValues is not null && newValues.Length > 0)
            {
                //	Save data, since the record needs to be used for generating clones.
                if (!m_mTab.DataSave(false))
                {
                    throw new PropertyVetoException("SaveError", e);
                }

                //	Retrieve the current record id.
                var recordId = m_mTab.GetKeyID(m_mTab.GetCurrentRow());

                var trx = Trx.Get(Trx.CreateTrxName(), true);
                if (trx is null)
                {
                    throw new PropertyVetoException("SaveError", e);
                }

                _ = trx.Start();
                try
                {
                    SaveMultipleRecords(Env.GetCtx(), mTable.GetTableName(), e.PropertyName, recordId, newValues,
                        trx.TrxName);
                    _ = trx.Commit();
                    m_mTab.DataRefreshAll();
                }
                catch (Exception ex)
                {
                    _ = trx.Rollback();
                    log.Severe(ex.Message);
                    throw new PropertyVetoException("SaveError", e);
                }
                finally
                {
                    _ = trx.Close();
                }
            }
        }
    }

    /// <summary>
    /// Asks the user whether the pending change may be saved (Java's four-argument <c>ADialog.ask(windowNo, this,
    /// "SaveChanges?", commitWarning)</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the change may be saved.</returns>
    /// <remarks>
    /// The ported <see cref="ADialog"/> keeps only the three-argument <see cref="ADialog.Ask(int,IWin32Window?,string?)"/>,
    /// which has no info-line parameter, so a tab commit warning is shown first with
    /// <see cref="ADialog.Warn(int,IWin32Window?,string?)"/> and the question is asked afterwards (documented substitution).
    /// </remarks>
    private bool AskSaveChanges()
    {
        var parent = FindForm();
        var commitWarning = m_mTab?.GetCommitWarning();
        if (!string.IsNullOrEmpty(commitWarning))
        {
            ADialog.Warn(m_WindowNo, parent, commitWarning);
        }

        return ADialog.Ask(m_WindowNo, parent, "SaveChanges?");
    }

    /// <summary>
    /// The model tab of this controller (Java <c>getMTab</c>); <see langword="null"/> before the first
    /// <see cref="InitGrid(GridTab,bool,int,APanel?,GridWindow?)"/>.
    /// </summary>
    /// <returns>the tab.</returns>
    public GridTab? GetMTab() => m_mTab;

    /// <summary>The display logic of the tab (Java <c>getDisplayLogic</c>).</summary>
    /// <returns>the display logic.</returns>
    public string? GetDisplayLogic() => m_mTab?.GetDisplayLogic();

    /// <summary>The multi-row table (Java <c>getTable</c>).</summary>
    /// <returns>the table, or <see langword="null"/> before initialisation.</returns>
    public VTable? GetTable() => vTable;

    /// <summary>
    /// Sets (or removes) the window-level mnemonics of the single-row panel (Java <c>setMnemonics</c>).
    /// </summary>
    /// <param name="set">whether the mnemonics are set.</param>
    /// <remarks>
    /// Java's body is a single delegation to <c>vPanel.setMnemonics(set)</c>; the ported <see cref="VPanel"/> now implements
    /// that member (labels, check boxes and buttons), so the port delegates to it instead of the previous port-only
    /// label-prefix workaround.
    /// </remarks>
    public void SetMnemonics(bool set)
    {
        vPanel?.SetMnemonics(set);
    }

    /// <summary>
    /// Stops the table and single-row editors and moves the focus to the tree panel (Java <c>stopEditor</c>).
    /// </summary>
    /// <param name="saveValue">whether the edited value is committed.</param>
    public void StopEditor(bool saveValue)
    {
        log.Config("(" + m_mTab + ") TableEditing=" + (vTable?.IsCurrentCellInEditMode ?? false));

        //	Multi-row - remove the editors.
        StopTableEditor(saveValue);

        //	Single-row - stop the editors by changing the focus.
        if (m_singleRow && vPanel is not null)
        {
            //	Java: vPanel.transferFocus().
            _ = SelectNextControl(vPanel, true, true, true, true);
        }

        //	graphPanel.requestFocus();
    }

    /// <summary>The ported <c>CTable.StopEditor</c> sequence: ends or cancels the edit and moves the focus on.</summary>
    /// <param name="saveValue">whether the edited value is committed.</param>
    private void StopTableEditor(bool saveValue)
    {
        if (vTable is null)
        {
            return;
        }

        try
        {
            if (saveValue)
            {
                _ = vTable.EndEdit();
            }
            else
            {
                _ = vTable.CancelEdit();
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            log.Fine("stopEditor: " + ex.Message);
        }

        if (vTable.Parent is { } parent)
        {
            _ = parent.SelectNextControl(vTable, true, true, true, true);
        }
    }

    /// <summary>Mouse clicked (Java <c>mouseClicked</c>).</summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the event.</param>
    public void MouseClicked(object? sender, MouseEventArgs e)
    {
        _ = sender;
        if (CLogMgt.IsLevelFinest())
        {
            log.Finest(ToString() + " - " + e);
        }
    }

    /// <summary>Mouse pressed (Java <c>mousePressed</c>).</summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the event.</param>
    public void MousePressed(object? sender, MouseEventArgs e)
    {
        _ = sender;
        if (CLogMgt.IsLevelFinest())
        {
            log.Finest(ToString() + " - " + e);
        }
    }

    /// <summary>Mouse released (Java <c>mouseReleased</c>).</summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the event.</param>
    public void MouseReleased(object? sender, MouseEventArgs e)
    {
        _ = sender;
        if (CLogMgt.IsLevelFinest())
        {
            log.Finest(ToString() + " - " + e);
        }
    }

    /// <summary>Mouse entered (Java <c>mouseEntered</c>).</summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the event.</param>
    public void MouseEntered(object? sender, MouseEventArgs e)
    {
        _ = sender;
        if (CLogMgt.IsLevelFinest())
        {
            log.Finest(ToString() + " - " + e);
        }
    }

    /// <summary>Mouse exited (Java <c>mouseExited</c>).</summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the event.</param>
    public void MouseExited(object? sender, MouseEventArgs e)
    {
        _ = sender;
        if (CLogMgt.IsLevelFinest())
        {
            log.Finest(ToString() + " - " + e);
        }
    }

    /// <summary>
    /// Returns the value of a context variable of this window (Java <c>get_ValueAsString</c>, the <see cref="Evaluatee"/>
    /// contract).
    /// </summary>
    /// <param name="variableName">the name.</param>
    /// <returns>the value.</returns>
    public string? Get_ValueAsString(string? variableName)
        => Env.GetContext(Env.GetCtx(), m_WindowNo, variableName);

    /// <summary>Whether the data of the controller is not stale (Java <c>isCurrent</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsCurrent() => m_mTab?.IsCurrent() ?? false;

    /// <summary>The single-row panel (Java <c>getvPanel</c>, FR [ 1757088 ]).</summary>
    /// <returns>the panel, or <see langword="null"/> before initialisation.</returns>
    public VPanel? GetvPanel() => vPanel;

    /// <summary>Sets the parent grid controller (Java <c>setGCParent</c>, FR 1953734).</summary>
    /// <param name="gc">the parent controller.</param>
    public void SetGCParent(GridController gc) => m_Parent = gc;

    /// <summary>The parent grid controller (Java <c>getGCParent</c>, FR 1953734).</summary>
    /// <returns>the parent, or <see langword="null"/>.</returns>
    public GridController? GetGCParent() => m_Parent;

    /// <summary>
    /// Refreshes this tab while keeping the included tab's current row (Java <c>refreshMTab</c>, FR 1953734).
    /// </summary>
    /// <param name="includedTab">the included grid controller.</param>
    public void RefreshMTab(GridController includedTab)
    {
        if (includedTab is null || includedTab.m_mTab is null || m_mTab is null)
        {
            return;
        }

        var includedModel = includedTab.m_mTab;
        var currentRowBeforeSave = includedModel.GetCurrentRow();
        m_mTab.DataRefresh(m_mTab.GetCurrentRow());
        includedModel.SetCurrentRow(currentRowBeforeSave);
    }

    /// <summary>
    /// Accepts the pending changes of the editor that has the focus (Java <c>acceptEditorChanges</c>): walks from the focus
    /// owner up to this controller and commits the first <see cref="VManagedEditor"/> it finds.
    /// </summary>
    public void AcceptEditorChanges()
    {
        if (!IsSingleRow())
        {
            return;
        }

        var focusOwner = GetFocusOwner();
        if (focusOwner is null || !Contains(focusOwner))
        {
            return;
        }

        Control? current = focusOwner;
        while (current is not null && !ReferenceEquals(current, this))
        {
            if (current is VManagedEditor managedEditor)
            {
                managedEditor.CommitChanges();
                return;
            }

            current = current.Parent;
        }
    }

    /// <summary>
    /// Returns the control that has the keyboard focus, or <see langword="null"/> (Java's
    /// <c>KeyboardFocusManager.getCurrentKeyboardFocusManager().getFocusOwner()</c>).
    /// </summary>
    /// <returns>the focus owner.</returns>
    private static Control? GetFocusOwner()
    {
        var form = Form.ActiveForm;
        Control? active = form?.ActiveControl;
        while (active is ContainerControl container && container.ActiveControl is { } child)
        {
            active = child;
        }

        return active;
    }

    /// <summary>
    /// Changes the label of each field that has context info configured (Java <c>reloadFieldTrxInfo</c>).
    /// </summary>
    public void ReloadFieldTrxInfo()
    {
        if (vPanel is null || m_mTab is null)
        {
            return;
        }

        foreach (var comp in GetComponentsRecursive(vPanel))
        {
            var columnName = GetColumnName(comp);
            if (string.IsNullOrEmpty(columnName))
            {
                continue;
            }

            var mField = m_mTab.GetField(columnName);
            if (mField is null)
            {
                continue;
            }

            if (mField.IsDisplayed(true) && comp is VEditor editor)		//	check context
            {
                //	Change the context info.
                ReloadFieldTrxInfo(editor);
            }
        }	//	all components
    }

    /// <summary>
    /// Sets the tooltip of an editor from the field transaction-info map (Java's private
    /// <c>reloadFieldTrxInfo(VEditor)</c>).
    /// </summary>
    /// <param name="editor">the editor.</param>
    private void ReloadFieldTrxInfo(VEditor editor)
    {
        //	Java: if (!(editor instanceof JComponent)) return;
        if (editor is not Control control)
        {
            return;
        }

        var contextValues = m_fieldTrxInfo;
        if (contextValues is null || contextValues.Count == 0)
        {
            return;
        }

        //	Change the fields.
        var field = editor.GetField();
        if (field is null)
        {
            return;
        }

        //	Get the trx info.
        contextValues.TryGetValue(field.GetColumnName(), out var messageValue);
        if (Compiere.Util.Util.IsEmpty(messageValue))
        {
            return;
        }

        //	Set the context info (Java: ((JComponent)editor).setToolTipText(messageValue)).
        m_toolTip.SetToolTip(control, messageValue ?? string.Empty);
    }

    /// <summary>
    /// Sets the field transaction-info map that <see cref="ReloadFieldTrxInfo()"/> applies (port-only hook: the ported
    /// <see cref="GridTab"/> omits <c>getFieldTrxInfo</c> â€” see the class remarks).
    /// </summary>
    /// <param name="values">the map from column name to the tooltip text, or <see langword="null"/>.</param>
    public void SetFieldTrxInfo(IDictionary<string, string?>? values) => m_fieldTrxInfo = values;

    /// <summary>
    /// The hook that receives the grid's button actions (port-only: Java passed the <see cref="APanel"/> itself as the
    /// <c>ActionListener</c>; the ported panel declares no public action entry point â€” see the class remarks).
    /// </summary>
    public AppsAction.ActionListenerHandler? ActionListener { get; set; }

    /// <summary>Forwards an editor action to <see cref="ActionListener"/> (port-only, see the class remarks).</summary>
    /// <param name="actionCommand">the action command (the column name for an editor button).</param>
    /// <param name="source">the control that raised it.</param>
    private void EditorActionPerformed(string actionCommand, Control? source)
    {
        log.Fine("Editor action " + actionCommand + " - APanel=" + m_aPanel);
        ActionListener?.Invoke(actionCommand, source);
    }

    /// <summary>Forwards a single-row editor button click to <see cref="EditorActionPerformed"/>.</summary>
    /// <param name="sender">the editor control.</param>
    /// <param name="e">the event arguments.</param>
    private void OnEditorControlClick(object? sender, EventArgs e)
    {
        _ = e;
        var command = sender is Control control && !string.IsNullOrEmpty(control.Name)
            ? control.Name
            : string.Empty;
        EditorActionPerformed(command, sender as Control);
    }

    /// <summary>
    /// Synchronizes the table selection with the tab's bound <c>CurrentRow</c> property (Java registered the
    /// <see cref="VTable"/> itself as the property listener; the ported table is not a listener object, so this handler does
    /// what <c>VTable.propertyChange</c> did: select the current row).
    /// </summary>
    /// <param name="sender">the tab.</param>
    /// <param name="e">the property change.</param>
    private void OnTabPropertyChanged(object? sender, PropertyChangeEventArgs e)
    {
        _ = sender;
        if (m_mTab is null || !string.Equals(e.PropertyName, GridTab.PROPERTY, StringComparison.Ordinal))
        {
            return;
        }

        SelectRow(m_mTab.GetCurrentRow());
    }

    /// <summary>Table selection listener: forwards to <see cref="ValueChanged"/>.</summary>
    /// <param name="sender">the table.</param>
    /// <param name="e">the event arguments.</param>
    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        _ = sender;
        ValueChanged(EventArgs.Empty);
    }

    /// <summary>
    /// Reloads the ported table after a structural change of the tab's table model (Java's <c>JTable</c> repainted itself
    /// from the <c>TableModel</c>; the ported <see cref="VTable"/> does not observe the model).
    /// </summary>
    /// <param name="sender">the table model.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTableDataChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ReloadTableRows();
    }

    /// <summary>
    /// Reloads the ported table's rows when it has columns (port-only helper: <see cref="VTable.LoadRows"/> assumes at
    /// least one column, as the ported table builds no column for a tab without grid fields).
    /// </summary>
    /// <summary>
    /// Reloads the ported table from the tab model (port-only synchronization).
    /// </summary>
    /// <remarks>
    /// Java's <c>VTable</c> was a <c>JTable</c> whose model read the <c>GridTab</c> live, so a tab query showed up in the grid with no explicit
    /// refresh. The ported table now runs in VirtualMode with the same live behaviour (see <see cref="VTable.LoadRows"/>); this method is kept
    /// as the explicit re-publish call the ported components already use after a query.
    /// </remarks>
    public void SynchronizeTableRows() => ReloadTableRows();

    private void ReloadTableRows()
    {
        if (vTable is null || vTable.Columns.Count == 0)
        {
            return;
        }

        log.Config("ReloadTableRows: tabRows=" + (m_mTab?.GetRowCount() ?? -1) + " tableRows=" + vTable.RowCount
            + " columns=" + vTable.Columns.Count);
        vTable.LoadRows();
        log.Config("ReloadTableRows: after tableRows=" + vTable.RowCount);
    }

    /// <summary>
    /// Refreshes one row after a cell change of the tab's table model (Java's <c>JTable</c> repainted the changed cell).
    /// </summary>
    /// <param name="sender">the table model.</param>
    /// <param name="cell">the changed row and model column.</param>
    private void OnTableCellUpdated(object? sender, (int Row, int Column) cell)
    {
        _ = sender;
        if (vTable is null || m_mTab is null || cell.Row < 0 || cell.Row >= vTable.RowCount)
        {
            return;
        }

        //	The table model is live now (VirtualMode): Java's JTable repainted the changed cell because its model read the GridTab
        //	directly. The ported equivalent is to ask the grid to re-read that row from the model.
        vTable.InvalidateRow(cell.Row);
    }


    /// <summary>
    /// Selects a row in the table without navigating the model (port-only replacement of
    /// <c>VTable.setRowSelectionInterval</c>; the selection change raises <see cref="ValueChanged"/>, which is guarded
    /// against re-entrance).
    /// </summary>
    /// <param name="row">the row.</param>
    private void SelectRow(int row)
    {
        if (vTable is null || vTable.Columns.Count == 0 || row < 0 || row >= vTable.Rows.Count)
        {
            return;
        }

        var previous = m_inValueChanged;
        m_inValueChanged = true;
        try
        {
            _ = GridSelection.SelectRow(vTable, row);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            log.Fine("select row " + row + ": " + ex.Message);
        }
        finally
        {
            m_inValueChanged = previous;
        }
    }

    /// <summary>
    /// Sizes the table columns to their content (Java <c>vTable.autoSize(true)</c>).
    /// </summary>
    /// <param name="useColumnIdentifier">Java's flag that skips columns without an identifier; kept for parity (the ported
    /// table sizes every visible column, see the class remarks).</param>
    private void AutoSizeColumns(bool useColumnIdentifier)
    {
        _ = useColumnIdentifier;
        if (vTable is null)
        {
            return;
        }

        try
        {
            vTable.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.DisplayedCells);
        }
        catch (InvalidOperationException ex)
        {
            log.Severe("autoSize: " + ex.Message);
        }
    }

    /// <summary>
    /// Returns every descendant of a control (port-only walker; <see cref="VPanel"/> now declares Java's
    /// <c>getComponentsRecursive</c> too, but the walker is also used for the included-row host and for the panels below it, so
    /// it stays).
    /// </summary>
    /// <param name="control">the root.</param>
    /// <returns>the descendants.</returns>
    private static Control[] GetComponentsRecursive(Control control)
    {
        var result = new List<Control>();
        foreach (Control child in control.Controls)
        {
            result.Add(child);
            result.AddRange(GetComponentsRecursive(child));
        }

        return [.. result];
    }

    /// <summary>The descendants of the single-row panel, or an empty list (port-only helper).</summary>
    /// <returns>the descendants.</returns>
    private Control[] GetPanelComponents()
        => vPanel is null ? Array.Empty<Control>() : GetComponentsRecursive(vPanel);

    /// <summary>
    /// Returns the column name a single-row component carries (Java's <c>Component.getName()</c>; the ported editors are named
    /// after the column by <see cref="VEditorFactory"/>, and <see cref="Control.Tag"/> is still read for a control that only
    /// carries it there).
    /// </summary>
    /// <param name="control">the component.</param>
    /// <returns>the column name, or <see langword="null"/>.</returns>
    private static string? GetColumnName(Control control)
    {
        if (!string.IsNullOrEmpty(control.Name))
        {
            return control.Name;
        }

        return control.Tag as string;
    }

    /// <summary>
    /// Applies the border of the single-row panel, attaching the port's border painter the first time (port-only: a
    /// <see cref="VPanel"/> is a plain <see cref="Panel"/> and therefore has no <c>SetBorder</c>).
    /// </summary>
    /// <param name="border">the border, or <see langword="null"/>.</param>
    private void ApplyVPanelBorder(Border? border)
    {
        if (vPanel is null)
        {
            return;
        }

        m_vPanelBorder = border;
        if (!m_vPanelBorderAttached)
        {
            BorderSupport.Attach(vPanel, () => m_vPanelBorder);
            m_vPanelBorderAttached = true;
        }

        BorderSupport.Apply(vPanel, border);
    }

    /// <summary>
    /// Whether the window is in auto-commit mode (Java <c>Env.isAutoCommit(ctx, WindowNo)</c>, which the ported
    /// <see cref="Env"/> does not declare; the same private helper <c>GridTab</c>/<c>GridTable</c> carry).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the flag.</returns>
    private static bool IsAutoCommit(IDictionary<string, object?> ctx, int windowNo)
        => Env.GetContext(ctx, windowNo, "AutoCommit", false) == "Y";

    /// <summary>A window context value as an integer (Java <c>Env.getContextAsInt(ctx, WindowNo, context, onlyWindow)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the key.</param>
    /// <param name="onlyWindow">whether the global context is not searched.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context, bool onlyWindow)
        => ToInt(Env.GetContext(ctx, windowNo, context, onlyWindow), context);

    /// <summary>Parses a context value (port-only helper of the context readers).</summary>
    /// <param name="value">the value.</param>
    /// <param name="context">the key (for the log line).</param>
    /// <returns>the number, or 0.</returns>
    private static int ToInt(string? value, string context)
    {
        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        log.Log(LogLevel.Severe, "(" + context + ") = " + value, null);
        return 0;
    }

    /// <summary>
    /// Disposes the grid: stops the editors, drops the listeners, disposes the editors and releases the children (Java
    /// <c>dispose</c>). Called from the <see cref="Control.Dispose(bool)"/> override, which is the port's
    /// <c>Component.dispose</c>.
    /// </summary>
    private void DisposeGrid()
    {
        if (m_mTab is not null)
        {
            log.Config("(" + m_mTab + ")");
        }

        //	Clear info.
        StopEditor(false);
        if (m_mTab is { } tab)
        {
            if (tab.IsLoadComplete() && tab.NeedSave(true, false))
            {
                tab.DataIgnore();
            }

            if (tab.IsLoadComplete())
            {
                var table = tab.GetTableModel();
                table.RemoveDataStatusListener(this);
                table.RemoveVetoableChangeListener(this);
                //	Multi-row binding (see Init).
                table.TableDataChanged -= OnTableDataChanged;
                table.TableCellUpdated -= OnTableCellUpdated;
            }

            //	Listeners.
            tab.RemoveDataStatusListener(this);
            if (m_tabPropertyChangeHandler is not null)
            {
                tab.RemovePropertyChangeListener(m_tabPropertyChangeHandler);
                m_tabPropertyChangeHandler = null;
            }
        }

        if (vTable is not null)
        {
            vTable.SelectionChanged -= OnSelectionChanged;
            vTable.Rows.Clear();
            vTable.Columns.Clear();	//	remove reference
            vTable = null;
        }

        //	Editors.
        if (vPanel is not null && m_mTab is not null)
        {
            foreach (var comp in GetComponentsRecursive(vPanel))
            {
                if (comp is not VEditor vEditor)
                {
                    continue;
                }

                vEditor.RemoveVetoableChangeListener(this);
                var columnName = vEditor.GetName();
                var mField = m_mTab.GetField(columnName);
                if (mField is not null)
                {
                    for (var i = 0; i < m_editorBindings.Count; i++)
                    {
                        if (!ReferenceEquals(m_editorBindings[i].Editor, vEditor))
                        {
                            continue;
                        }

                        mField.RemovePropertyChangeListener(m_editorBindings[i].Handler);
                        m_editorBindings.RemoveAt(i);
                        break;
                    }
                }

                vEditor.Dispose();
            }
        }

        m_editorBindings.Clear();
        m_columnAdapters.Clear();
        synchronizerList.Clear();
        m_fieldTrxInfo = null;
        m_escapeAction = null;

        /** @todo Remove APanel Button listeners */

        //	Java's removeAll() calls only dropped the component references; a WinForms control tree is disposed by the
        //	Control.Dispose chain, so clearing the fields is enough here (the base call at the end of Dispose(bool) releases
        //	the split pane and everything below it).
        vPanel = null;
        xPanel = null;
        m_panels = null;
        vPane = null;
        mrPane = null;
        graphPanel = null;
        cardPanel = null;
        splitPane = null;

        m_mTab = null;
        m_tree = null;
        m_Parent = null;
        m_aPanel = null;
    }

    /// <summary>
    /// Disposes the grid controller (Java <c>dispose</c>): see <see cref="DisposeGrid"/>.
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !m_disposed)
        {
            m_disposed = true;
            DisposeGrid();
            m_toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// The adapters Java installed on a <c>TableColumn</c>: cell renderer, cell editor and header renderer (port-only
    /// registry, see the class remarks â€” a WinForms column has no such installation point, so the instances are kept here so
    /// a later <see cref="VTable"/> revision or a host adapter can use them).
    /// </summary>
    private sealed class ColumnAdapters
    {
        /// <summary>The cell renderer (Java <c>setCellRenderer</c>).</summary>
        public object? Renderer { get; init; }

        /// <summary>The cell editor (Java <c>setCellEditor</c>).</summary>
        public object? Editor { get; init; }

        /// <summary>The header renderer (Java <c>setHeaderRenderer</c>).</summary>
        public object? HeaderRenderer { get; init; }
    }

    /// <summary>
    /// The <c>java.awt.CardLayout</c> counterpart: keeps the card names and shows one card at a time by toggling
    /// <see cref="Control.Visible"/> (WinForms has no card layout manager). Port-only nested type; it reproduces the Java
    /// calls this class makes (<c>addLayoutComponent</c>, <c>show</c>, <c>first</c> and <c>last</c>).
    /// </summary>
    private sealed class CardLayout
    {
        /// <summary>The card names by component (Java's <c>Hashtable</c> of components to names).</summary>
        private readonly Dictionary<Control, string> m_cards = new();

        /// <summary>The card order (Java's component order â€” <c>first</c>/<c>last</c> depend on it).</summary>
        private readonly List<Control> m_order = [];

        /// <summary>
        /// Registers a component under a card name (Java <c>addLayoutComponent(Component, Object)</c>); the name is also
        /// stored in <see cref="Control.Name"/> so the card can be found again.
        /// </summary>
        /// <param name="component">the card.</param>
        /// <param name="name">the card name.</param>
        public void AddLayoutComponent(Control component, string name)
        {
            m_cards[component] = name;
            component.Name = name;
            if (!m_order.Contains(component))
            {
                m_order.Add(component);
            }
        }

        /// <summary>
        /// Shows the named card and hides the others (Java <c>show(Container, String)</c>).
        /// </summary>
        /// <param name="parent">the container holding the cards.</param>
        /// <param name="name">the card name.</param>
        public void Show(Control parent, string name)
        {
            foreach (Control control in parent.Controls)
            {
                control.Visible = m_cards.TryGetValue(control, out var cardName)
                                  && string.Equals(cardName, name, StringComparison.Ordinal);
                if (control.Visible)
                {
                    control.BringToFront();
                }
            }
        }

        /// <summary>Shows the first card (Java <c>first(Container)</c>).</summary>
        /// <param name="parent">the container holding the cards.</param>
        public void First(Control parent)
        {
            if (m_order.Count > 0 && m_cards.TryGetValue(m_order[0], out var name))
            {
                Show(parent, name);
            }
        }

        /// <summary>Shows the last card (Java <c>last(Container)</c>).</summary>
        /// <param name="parent">the container holding the cards.</param>
        public void Last(Control parent)
        {
            if (m_order.Count > 0 && m_cards.TryGetValue(m_order[^1], out var name))
            {
                Show(parent, name);
            }
        }
    }
}