using System.ComponentModel;
using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Apps.Search;
using Compiere.Grid;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.MiniGrid;

/// <summary>
/// Mini table: the default read-only grid for Boolean, String, Number and Timestamp values. Port of
/// <c>org.compiere.minigrid.MiniTable</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CTable</c> (a <c>JTable</c> over a <c>DefaultTableModel</c>) and implements <c>IMiniTable</c>. The
/// port derives from the ported <see cref="CTable"/> (which is a <see cref="DataGridView"/>) and implements the ported
/// <see cref="IMiniTable"/>, keeping the column layout, the load/size phase, the colour-code contract, the totals row, the
/// selection/check-row state machine, the row-selection event and the keyboard/mouse interactions.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c>/<c>DefaultTableModel</c> Ã¢â€ â€™ <see cref="DataGridView"/> rows and cells. <c>getValueAt(row, col)</c> Ã¢â€ â€™
/// <see cref="GetValueAt"/> (<c>Rows[row].Cells[col].Value</c>), <c>setValueAt</c> Ã¢â€ â€™ <see cref="SetValueAt"/>,
/// <c>getRowCount</c>/<c>getColumnCount</c> Ã¢â€ â€™ <see cref="DataGridView.Rows"/>/<see cref="DataGridView.Columns"/> counts.
/// The grid is unbound (<see cref="CTable.AutoGenerateColumns"/> is off in its constructor), so the model never changes and
/// <c>setRowCount</c> resizes <see cref="DataGridView.Rows"/> instead of a <c>DefaultTableModel</c>.</item>
/// <item><c>TableColumn</c> Ã¢â€ â€™ <see cref="DataGridViewColumn"/>: <c>setPreferredWidth</c>/<c>setMaxWidth</c> Ã¢â€ â€™
/// <see cref="DataGridViewColumn.Width"/>/<see cref="DataGridViewColumn.MinimumWidth"/> (WinForms has no maximum column
/// width and a minimum width of 2, so Java's ID-column maximum of 20 is applied as the preferred width plus a 10-pixel
/// minimum), <c>setResizable(false)</c> Ã¢â€ â€™ <see cref="DataGridViewColumn.Resizable"/>,
/// <c>setHeaderValue</c> Ã¢â€ â€™ <see cref="DataGridViewColumn.HeaderText"/>, <c>getHeaderRenderer</c>/
/// <c>setHeaderRenderer</c> Ã¢â€ â€™ <see cref="DataGridViewColumn.HeaderCell"/> style.</item>
/// <item><c>TableCellRenderer</c>/<c>TableCellEditor</c> Ã¢â€ â€™ the port's <see cref="IDataGridViewCellRenderer"/>/
/// <see cref="IDataGridViewCellEditor"/> contract instances, kept per column in <c>m_cellRenderers</c>/<c>m_cellEditors</c>
/// and exposed through <see cref="GetCellRenderer"/> / <see cref="GetCellEditor"/>. The renderers are also installed on the
/// inherited <see cref="CTable"/> registries (<see cref="CTable.SetCellRenderer"/>/<see cref="CTable.SetHeaderRenderer"/>),
/// which drive the Java formatting and header-painting pipeline (see <see cref="CTable"/>'s remarks): the renderer
/// component's text, alignment and colours become the cell style, and centred "X" glyphs show the check-box state (a
/// <see cref="DataGridView"/> cannot host the renderer's check-box control in a cell). The ported
/// <see cref="ROCellEditor"/>, <see cref="IDColumnEditor"/>, <see cref="MiniCellEditor"/>, <see cref="IDColumnRenderer"/>,
/// <see cref="CheckRenderer"/>, <see cref="VCellRenderer"/> and <see cref="VHeaderRenderer"/> are created and installed
/// exactly where Java put them on the <c>TableColumn</c>.</item>
/// <item><b>Renderer pipeline.</b> Java's <c>setColumnClass</c> installs <see cref="VCellRenderer"/> (number/date/string
/// formatting), <see cref="CheckRenderer"/>/<see cref="IDColumnRenderer"/> (check boxes) and a display-type
/// <see cref="VHeaderRenderer"/> per column; the port creates the same instances and registers them with the base
/// <see cref="CTable"/>, whose formatting/header-cell pipeline applies them. The multi-selection header's "select all"
/// check box is painted through <see cref="VHeaderRenderer"/> and its click is handled by that renderer's listeners; the
/// row-check-to-header <c>ChangeListener</c> wiring is applied through <see cref="AddChangeListener"/> (a programmatic
/// <see cref="IDColumn"/> change raises no WinForms check event, the same limitation Swing's programmatic
/// <c>setSelected</c> had).</item>
/// <item><c>IDColumn</c> (ported in <see cref="Compiere.Util.IDColumn"/>) keeps its selection contract unchanged; the port
/// only maps its <c>isSelected</c>/<c>setSelected</c>/<c>getRecord_ID</c> accessors to
/// <see cref="Compiere.Util.IDColumn.IsSelected"/>/<see cref="Compiere.Util.IDColumn.SetSelected"/>/
/// <see cref="Compiere.Util.IDColumn.GetRecord_ID"/>.</item>
/// <item><c>ListSelectionModel</c> Ã¢â€ â€™ <see cref="DataGridView.SelectionMode"/> plus
/// <see cref="DataGridViewRow.Selected"/>; <c>getSelectionModel().getLeadSelectionIndex()</c> Ã¢â€ â€™
/// <see cref="DataGridView.CurrentRow"/>'s index (the WinForms lead row); <c>isSelectedIndex</c> Ã¢â€ â€™
/// <see cref="DataGridViewRow.Selected"/>; <c>add/remove/setSelectionInterval</c> Ã¢â€ â€™ the same
/// <see cref="DataGridViewRow.Selected"/> assignments; <c>clearSelection</c> Ã¢â€ â€™
/// <see cref="DataGridView.ClearSelection"/>. <c>getSelectedRows()</c> Ã¢â€ â€™ <see cref="DataGridView.SelectedRows"/>.
/// <c>DefaultListSelectionModel.moveLeadSelectionIndex</c>/<c>setLeadSelectionIndex</c> have no WinForms counterpart
/// (the lead is bound to <see cref="DataGridView.CurrentRow"/>); where the port needs the lead to move it assigns
/// <see cref="DataGridView.CurrentCell"/>, and it does not restore the lead after toggling checks because toggling only
/// writes <see cref="DataGridViewRow.Selected"/> and therefore cannot move the lead.</item>
/// <item><c>getSelectionModel().addListSelectionListener(this)</c> Ã¢â‚¬â€ the Java class never implements <c>valueChanged</c>,
/// so the registration is inert; there is nothing to port (the checks are synchronised by
/// <see cref="MatchCheckWithSelectedRows"/> from the mouse and keyboard handlers, as in Java).</item>
/// <item><c>SwingConstants</c>/<c>JLabel.CENTER</c> Ã¢â€ â€™ <see cref="DataGridViewContentAlignment"/> (the port uses the
/// cell/header <c>Middle*</c> alignments). <c>Insets</c> Ã¢â€ â€™ <see cref="Padding"/>,
/// <c>Dimension</c> Ã¢â€ â€™ <see cref="Size"/>, <c>Rectangle</c> Ã¢â€ â€™ <see cref="Rectangle"/> (kept).</item>
/// <item><c>EventObject</c>/<c>AWTEvent</c> Ã¢â€ â€™ <see cref="EventArgs"/>/<see cref="MouseEventArgs"/>; the inner
/// <c>RowSelectionEvent</c> (an <c>AWTEvent</c> with <c>getSource</c>/<c>getID</c>) becomes an
/// <see cref="EventArgs"/> subclass with <see cref="RowSelectionEvent.Source"/> and
/// <see cref="RowSelectionEvent.Id"/> properties and the kept <c>ROW_TOGGLED</c> id (<c>AWTEvent.RESERVED_ID_MAX + 1</c>
/// = 2000, <see cref="RowSelectionEvent.RowToggled"/>).</item>
/// <item><c>KeyStroke</c>/<c>InputMap</c>/<c>AbstractAction</c>/<c>ActionMap</c> Ã¢â€ â€™ the <see cref="Keys"/> key-code switch in
/// <see cref="ProcessMiniTableKey"/> (called from <see cref="ProcessCmdKey"/>) plus the <c>DoÃ¢â‚¬Â¦</c> handler methods; the
/// keypad <c>KP_*</c> keystrokes map to <see cref="Keys.NumPad2"/>/<see cref="Keys.NumPad4"/>/
/// <see cref="Keys.NumPad6"/>/<see cref="Keys.NumPad8"/>. <c>ActionEvent</c>/<c>e.getSource()</c> Ã¢â€ â€™ the handler's
/// <c>this</c> (the Java actions acted on their own table).</item>
/// <item><c>EventListenerList</c>/<c>ChangeListener</c>/<c>PropertyChangeListener</c>/<c>PropertyChangeEvent</c>/
/// <c>EventListener</c> Ã¢â€ â€™ .NET delegates and events: the <c>MiniTableSelectionListener</c> interface becomes the
/// <see cref="MiniTableSelectionListener"/> delegate with <see cref="AddMiniTableSelectionListener"/>/
/// <see cref="RemoveMiniTableSelectionListener"/> (fired last-to-first as Java's <c>EventListenerList</c> loop did);
/// <c>ChangeListener</c> Ã¢â€ â€™ <see cref="EventHandler"/> on the ported renderers' <c>AddChangeListener</c>;
/// <c>PropertyChangeListener</c> Ã¢â€ â€™ <see cref="PropertyChangedEventHandler"/> on the nested
/// <see cref="TablePropertyListener"/>, reached through <see cref="DataGridView.DataSourceChanged"/> (the closest grid
/// notification; an unbound grid's model cannot be replaced, so it normally never fires). The Java focus adapter that
/// repainted the parent is kept as the <see cref="Control.OnEnter"/>/<see cref="Control.OnLeave"/> overrides.</item>
/// <item><c>ResultSet</c>/<c>SQLException</c> query loading Ã¢â€ â€™ the ported
/// <see cref="DbDataReader"/> plus <see cref="JdbcRead"/>'s JDBC-semantics accessors; the catch is
/// <see cref="DbException"/>. The reader is not closed, exactly as Java's contract says. Column ordinals are 0-based in
/// the reader (Java's JDBC indices are 1-based, so the port subtracts one).</item>
/// <item><c>BigDecimal</c> Ã¢â€ â€™ <see cref="decimal"/> (<c>Env.ZERO</c> Ã¢â€ â€™ <c>0m</c>: the ported <see cref="Env"/> declares no
/// <c>ZERO</c>); <c>Timestamp</c> Ã¢â€ â€™ <see cref="DateTime"/>; <c>Integer</c>/<c>Double</c>/<c>Boolean</c> Ã¢â€ â€™
/// <see cref="int"/>/<see cref="double"/>/<see cref="bool"/>; <c>StringBuffer</c> Ã¢â€ â€™ <see cref="StringBuilder"/>.</item>
/// <item><c>MSysConfig</c>/<c>MRole</c>/<c>PO</c>/<c>Env</c>/<c>Util.cleanAmp</c>/<c>DisplayType</c>/<c>KeyNamePair</c> Ã¢â€ â€™
/// the real ported APIs: <see cref="MSysConfig.GetBooleanValue(string,bool,int)"/>,
/// <see cref="MRole.GetDefault()"/> + <see cref="MRole.AddAccessSQL(string,string,bool,bool)"/> with the ported
/// boolean <see cref="MRole.SQL_FULLYQUALIFIED"/>/<see cref="MRole.SQL_RO"/> constants,
/// <see cref="PO.Get_Value(string)"/>, <see cref="Env.GetCtx"/>/<see cref="Env.GetAD_Client_ID"/>,
/// <see cref="Compiere.Util.Util.CleanAmp"/>, <see cref="DisplayType"/> (Java's <c>DisplayType.String</c> is
/// <see cref="DisplayType.StringType"/>) and <see cref="KeyNamePair"/>.</item>
/// <item><c>Info_Column</c> is the ported <see cref="Compiere.Apps.Search.Info_Column"/> (the Java
/// <c>addTotals(Info_Column[])</c> overload); <c>ColumnInfo</c> is the ported
/// <see cref="Compiere.MiniGrid.ColumnInfo"/> from <c>ADempiere.Core</c>.</item>
/// <item><c>JTable.setShowGrid</c> Ã¢â€ â€™ <see cref="SetShowGrid"/> (<see cref="DataGridView.CellBorderStyle"/>);
/// <c>setIntercellSpacing</c> has no WinForms counterpart and is a documented no-op; <c>setCellSelectionEnabled(true)</c>
/// + <c>setRowSelectionAllowed(true)</c> Ã¢â€ â€™ <see cref="DataGridViewSelectionMode.FullRowSelect"/> (a
/// <see cref="DataGridView"/> cannot allow cell and row selection at the same time; the whole class is row based);
/// <c>JTable.getCellRect</c>/<c>scrollRectToVisible</c> Ã¢â€ â€™ <see cref="DataGridView.GetCellDisplayRectangle"/> plus
/// <see cref="DataGridView.FirstDisplayedScrollingRowIndex"/>; <c>rowAtPoint</c>/<c>columnAtPoint</c> Ã¢â€ â€™
/// <see cref="DataGridView.HitTest(int,int)"/>; <c>repaint</c> Ã¢â€ â€™ <see cref="Control.Invalidate()"/>.</item>
/// <item>Java's own <c>MiniTable.autoSize</c> (SLACK 8, MAXSIZE 300, first 30 rows, <c>m_minWidth</c> floors) becomes
/// <see cref="AutoSize"/>, which <b>calls</b> <see cref="CTable.PackColumn"/> (the ported sizing, SLACK 15/MAXSIZE 250,
/// first 20 rows) and then applies the Java minimum widths as a floor; the different slack/cap constants are the
/// documented deviation. Sorting, the key-column index, hidden columns and zebra striping are <see cref="CTable"/>'s and
/// are only called, never re-implemented.</item>
/// <item><c>prepareRenderer</c> (background/border painting per cell) Ã¢â€ â€™ the override of
/// <see cref="CTable.PrepareRenderer"/>, which computes the <see cref="DataGridViewCellStyle"/> Java's
/// <c>prepareRenderer</c> assigned (lead-row, selected-row and even/odd backgrounds from the theme's
/// <c>AdempierePLAF</c> colours) and is applied by the inherited formatting pipeline. The 1-pixel
/// <c>MatteBorder</c>/<c>CompoundBorder</c> frame around the lead row is painted by <see cref="OnCellPainting"/>; the
/// <c>JCheckBox</c>/<c>JButton</c> border-painting toggles have no cell-painting counterpart (the cells show glyphs, not
/// controls). The public <see cref="PrepareRenderer(int,int)"/> returns the same computed style for hosts that want it.</item>
/// <item><c>BigDecimal</c> comparison in <c>getColorCode</c> Ã¢â€ â€™ <see cref="decimal.CompareTo(decimal)"/> with
/// <see cref="Convert.ToDecimal(object,IFormatProvider)"/> for the generic value; the catch-all remains.</item>
/// </list>
/// <para><b>Port gaps (documented, nothing faked):</b> a <see cref="DataGridView"/> cannot host the ported control-based
/// cell editors or a table-wide default editor; intercell spacing and the check-box/button border painting have no
/// WinForms counterpart; Java's <c>DefaultTableCellRenderer#getPreferredSize</c> header measurement is replaced by
/// <see cref="CTable.PackColumn"/>'s text measurement; Java's inconsistent null handling in the <c>Double</c> branch of
/// <c>addTotals</c> (which could throw) treats a null amount as zero; <c>getSelectedKeys</c> drops a null record id
/// (Java's <c>ArrayList&lt;Integer&gt;</c> could hold it, the ported <c>List&lt;int&gt;</c> cannot).</para>
/// </remarks>
public class MiniTable : CTable, IMiniTable
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2853772547464132497L;

    /// <summary>SysConfig name of "records selected by default" (Java <c>SYSCONFIG_INFO_DEFAULTSELECTED</c>).</summary>
    public const string SYSCONFIG_INFO_DEFAULTSELECTED = "INFO_DEFAULTSELECTED";

    /// <summary>SysConfig name of "double click toggles the selection" (Java
    /// <c>SYSCONFIG_INFO_DOUBLECLICKTOGGLESSELECTION</c>).</summary>
    public const string SYSCONFIG_INFO_DOUBLECLICKTOGGLESSELECTION = "INFO_DOUBLECLICKTOGGLESSELECTION";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MiniTable));

    /// <summary>The model columns that are read/write (Java <c>m_readWriteColumn</c>).</summary>
    private readonly List<int> m_readWriteColumn = new();

    /// <summary>Minimum width per model column (Java <c>m_minWidth</c>).</summary>
    private readonly List<int> m_minWidth = new();

    /// <summary>Ported cell renderers per model column (Java's <c>TableColumn#setCellRenderer</c>).</summary>
    private readonly Dictionary<int, IDataGridViewCellRenderer> m_cellRenderers = new();

    /// <summary>Ported cell editors per model column (Java's <c>TableColumn#setCellEditor</c>).</summary>
    private readonly Dictionary<int, IDataGridViewCellEditor> m_cellEditors = new();

    /// <summary>Listeners of the row-selection event (Java's <c>EventListenerList listenerList</c>).</summary>
    private readonly List<MiniTableSelectionListener> m_listenerList = new();

    /// <summary>
    /// The table-wide default cell editor (Java <c>setCellEditor(new ROCellEditor())</c>). A
    /// <see cref="DataGridView"/> has no table-level editor, so the instance is kept and returned as the fallback of
    /// <see cref="GetCellEditor"/> for columns that have none registered.
    /// </summary>
    private readonly IDataGridViewCellEditor m_defaultCellEditor = new ROCellEditor();

    /// <summary>Whether a mouse press happened inside the table (Java <c>pressedInTable</c>).</summary>
    private bool pressedInTable;

    /// <summary>Row of the last mouse press, or -1 (Java <c>pressedRow</c>).</summary>
    private int pressedRow = -1;

    /// <summary>View column of the last mouse press, or -1 (Java <c>pressedColumn</c>).</summary>
    private int pressedColumn = -1;

    /// <summary>Whether a drag started in the table (Java <c>wasDragged</c>).</summary>
    private bool wasDragged;

    /// <summary>Whether a single click toggles the row selection in multi-selection mode (Java
    /// <c>m_singleClickTogglesSelection</c>).</summary>
    private bool m_singleClickTogglesSelection = true;

    /// <summary>Whether a change of several rows is in progress (Java <c>m_changingMultipleRows</c>).</summary>
    private bool m_changingMultipleRows;

    /// <summary>Model index of the colour column, or -1 (Java <c>m_colorColumnIndex</c>).</summary>
    private int m_colorColumnIndex = -1;

    /// <summary>Comparison value of the colour column (Java <c>m_colorDataCompare</c>, initialised with
    /// <c>Env.ZERO</c> Ã¢â€ â€™ <c>0m</c>).</summary>
    private object? m_colorDataCompare = 0m;

    /// <summary>Multi-selection mode, default false (Java <c>m_multiSelection</c>).</summary>
    private bool m_multiSelection;

    /// <summary>Whether a double click toggles the row selection in multi-selection mode (Java
    /// <c>p_doubleClickTogglesSelection</c>, from <c>INFO_DOUBLECLICKTOGGLESSELECTION</c>).</summary>
    private bool p_doubleClickTogglesSelection = MSysConfig.GetBooleanValue(
        SYSCONFIG_INFO_DOUBLECLICKTOGGLESSELECTION, false, Env.GetAD_Client_ID(Env.GetCtx()));

    /// <summary>Whether the records are checked by default in multi-selection mode (Java
    /// <c>p_isDefaultSelected</c>, from <c>INFO_DEFAULTSELECTED</c>).</summary>
    private bool p_isDefaultSelected = MSysConfig.GetBooleanValue(
        SYSCONFIG_INFO_DEFAULTSELECTED, false, Env.GetAD_Client_ID(Env.GetCtx()));

    /// <summary>Column layout set by <see cref="PrepareTable"/> and used by the load methods (Java
    /// <c>m_layout</c>).</summary>
    private ColumnInfo[]? m_layout;

    /// <summary>Whether the totals row is shown (Java <c>showTotals</c>).</summary>
    private bool showTotals;

    /// <summary>Whether <see cref="AutoSize"/> may resize the columns (Java <c>autoResize</c>).</summary>
    private bool autoResize = true;

    /// <summary>Creates the mini table (Java <c>MiniTable()</c>).</summary>
    public MiniTable()
    {
        //  Java: setCellSelectionEnabled(true)/setRowSelectionAllowed(true) Ã¢â‚¬â€ a DataGridView cannot do both, and every
        //  behaviour of this class is row based, so the grid stays in full-row mode (CTable's own default).
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        //  Java: setCellEditor(new ROCellEditor()) Ã¢â‚¬â€ kept as the table-wide default (see m_defaultCellEditor).
        //  Java: setShowGrid(false) / setIntercellSpacing(new Dimension(0, 0)).
        SetShowGrid(false);
        SetIntercellSpacing(Size.Empty);

        //  Java: setSurrendersFocusOnKeystroke(true) Ã¢â‚¬â€ CTable already edits on keystroke (EditOnKeystrokeOrF2).

        //  Java's InputMap/ActionMap pairs are resolved by ProcessMiniTableKey from ProcessCmdKey (see the class remarks).

        SetShowTotals(false);

        //  Java: getSelectionModel().addListSelectionListener(this) Ã¢â‚¬â€ inert in Java (no valueChanged); see remarks.

        //  Java: addPropertyChangeListener(new TablePropertyListener()) Ã¢â‚¬â€ an unbound grid never replaces its model, so the
        //  closest notification is DataSourceChanged.
        DataSourceChanged += (_, _) =>
            new TablePropertyListener().PropertyChange(this, new PropertyChangedEventArgs("model"));

        ConfigTable();

        //  Java: the FocusAdapter that repaints the parent is the OnEnter/OnLeave override.

        //  Java painted the lead row's 1-pixel frame in prepareRenderer; a DataGridView cell is painted here.
        CellPainting += OnCellPainting;

        //  Java's MiniTable also scrolls inside a JScrollPane with the Metal scroll bar; the port docks the ported bar.
        GridMetalScrollBars.Attach(this);
    }

    /// <summary>
    /// A property-change listener that resets the grid when the Java <c>model</c> property changes. Port of the Java inner
    /// class <c>MiniTable.TablePropertyListener</c>.
    /// </summary>
    /// <remarks>
    /// The Java <c>PropertyChangeListener</c> becomes a <see cref="PropertyChangedEventHandler"/>-shaped method (the .NET
    /// counterpart of <c>propertyChange(PropertyChangeEvent)</c>), and the source cast becomes the sender test. Because an
    /// unbound <see cref="DataGridView"/> has no replaceable model, the listener is reached through
    /// <see cref="DataGridView.DataSourceChanged"/> and normally never fires; that is the documented gap.
    /// </remarks>
    public class TablePropertyListener
    {
        /// <summary>Resets the grid style when the <c>model</c> property changed (Java <c>propertyChange</c>).</summary>
        /// <param name="sender">the table (Java <c>e.getSource()</c>).</param>
        /// <param name="e">the property-change arguments (Java <c>PropertyChangeEvent</c>).</param>
        public void PropertyChange(object? sender, PropertyChangedEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            if (e.PropertyName != "model")
            {
                return;
            }

            //  Reset
            if (sender is MiniTable table)
            {
                table.SetShowGrid(false);
                table.SetIntercellSpacing(Size.Empty);
            }
        }
    }

    /// <summary>
    /// Listener of the row-selection event. Port of the Java inner interface
    /// <c>MiniTable.MiniTableSelectionListener</c> (an <c>EventListener</c>).
    /// </summary>
    /// <remarks>
    /// The Java listener interface is modelled as a delegate, which is the .NET event shape for
    /// <c>addMiniTableSelectionListener</c>/<c>removeMiniTableSelectionListener</c>; a multicast registration list keeps
    /// Java's "notify last-to-first" order.
    /// </remarks>
    /// <param name="e">the row-selection event.</param>
    public delegate void MiniTableSelectionListener(RowSelectionEvent e);

    /// <summary>
    /// Event raised when a row's check state changed. Port of the Java inner class <c>MiniTable.RowSelectionEvent</c>
    /// (an <c>AWTEvent</c>).
    /// </summary>
    /// <remarks>
    /// <c>AWTEvent</c> Ã¢â€ â€™ <see cref="EventArgs"/>: the Java <c>getSource()</c> becomes <see cref="Source"/> and
    /// <c>getID()</c> becomes <see cref="Id"/>; <c>AWTEvent.RESERVED_ID_MAX + 1</c> is kept as
    /// <see cref="RowToggled"/> (2000).
    /// </remarks>
    public class RowSelectionEvent : EventArgs
    {
        /// <summary>The event id of a toggled row (Java <c>ROW_TOGGLED</c> = <c>AWTEvent.RESERVED_ID_MAX + 1</c>).</summary>
        public const int RowToggled = 2000;

        /// <summary>Creates the event (Java <c>RowSelectionEvent(MiniTable, int)</c>).</summary>
        /// <param name="source">the table that raised the event.</param>
        /// <param name="id">the event id.</param>
        public RowSelectionEvent(MiniTable source, int id)
        {
            Source = source;
            Id = id;
        }

        /// <summary>The table that raised the event (Java <c>getSource()</c>).</summary>
        public MiniTable Source { get; }

        /// <summary>The event id (Java <c>getID()</c>).</summary>
        public int Id { get; }
    }

    /// <summary>Whether a click on a row adds or removes the row from the selection (Java
    /// <c>isSingleClickTogglesSelection</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsSingleClickTogglesSelection() => m_singleClickTogglesSelection;

    /// <summary>Sets whether a click toggles the row selection (Java <c>setSingleClickTogglesSelection</c>).</summary>
    /// <param name="clickTogglesSelection">the flag.</param>
    protected void SetSingleClickTogglesSelection(bool clickTogglesSelection)
        => m_singleClickTogglesSelection = clickTogglesSelection;

    /// <summary>Whether the columns may be resized by <see cref="AutoSize"/> (Java <c>isAutoResize</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsAutoResize() => autoResize;

    /// <summary>Sets whether the columns may be resized by <see cref="AutoSize"/> (Java <c>setAutoResize</c>).</summary>
    /// <param name="value">the flag.</param>
    public void SetAutoResize(bool value) => autoResize = value;

    /// <summary>Returns a column by view index (Java <c>getColumn(int)</c>, <c>getColumnModel().getColumn(col)</c>).</summary>
    /// <param name="col">the view column index.</param>
    /// <returns>the column.</returns>
    public DataGridViewColumn GetColumn(int col) => Columns[ConvertColumnIndexToModel(col)];

    /// <summary>Returns the number of columns (Java <c>getColumnCount</c>).</summary>
    /// <returns>the number of columns.</returns>
    public int GetColumnCount() => Columns.Count;

    /// <summary>Returns the number of rows (Java <c>getRowCount</c>; inherited from <c>JTable</c> in Java).</summary>
    /// <returns>the number of rows.</returns>
    public int GetRowCount() => Rows.Count;

    /// <summary>
    /// Sizes the columns, using the Java minimum widths as a floor. Port of Java <c>MiniTable.autoSize</c>.
    /// </summary>
    /// <remarks>
    /// The actual measurement is <see cref="CTable.PackColumn"/> (the ported sizing Ã¢â‚¬â€ header plus first 20 rows, slack 15,
    /// capped at 250); Java's own loop used slack 8, cap 300 and the first 30 rows, and those constants are the documented
    /// deviation. The <c>m_minWidth</c> floor is applied on top so Java's minimum widths survive.
    /// </remarks>
    public new void AutoSize()
    {
        if (!autoResize)
        {
            return;
        }

        for (var col = 0; col < Columns.Count; col++)
        {
            var column = Columns[col];
            PackColumn(column);
            if (m_minWidth.Count > col)
            {
                column.Width = Math.Max(column.Width, m_minWidth[col]);
            }
        }

        log.Finer("Cols=" + Columns.Count);
    }

    /// <summary>
    /// Determines whether the row is marked selected in the key column; the table selection (highlight) is not considered
    /// (Java <c>isRowChecked</c>).
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <returns><see langword="true"/> when the key column marks the row selected.</returns>
    public bool IsRowChecked(int row)
    {
        var keyColumn = GetKeyColumnIndex();
        if (keyColumn < 0)
        {
            return false;
        }

        //  The selection can be indicated by an IDColumn or a Boolean in the key column position.
        var data = GetValueAt(row, ConvertColumnIndexToView(keyColumn));
        return data switch
        {
            IDColumn idColumn => idColumn.IsSelected(),
            bool flagged => flagged,
            _ => false,
        };
    }

    /// <summary>
    /// Whether a cell is editable (Java <c>isCellEditable</c>): the column has to be read/write and the row has to be
    /// selected for the cell to be editable.
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    /// <returns><see langword="true"/> when the cell is read/write.</returns>
    public override bool IsCellEditable(int row, int column)
    {
        var modelColumn = ConvertColumnIndexToModel(column);

        if ((modelColumn == 0 && GetValueAt(row, column) is bool) || IsRowChecked(row))
        {
            //  Is the column read/write?
            if (m_readWriteColumn.Contains(modelColumn))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Sets a column read-only (Java <c>setColumnReadOnly</c>).</summary>
    /// <param name="column">the model column index.</param>
    /// <param name="readOnly">whether the column is read-only.</param>
    public void SetColumnReadOnly(int column, bool readOnly)
    {
        if (m_readWriteColumn.Contains(column))
        {
            if (readOnly)
            {
                _ = m_readWriteColumn.Remove(column);
            }
        }
        else if (!readOnly)
        {
            m_readWriteColumn.Add(column);
        }

        //  The native grid also needs the column flag to allow the edit at all (Java only kept the list, because its
        //  ROCellEditor/MiniCellEditor decided); the two are kept in step by the port.
        if (column >= 0 && column < Columns.Count)
        {
            Columns[column].ReadOnly = readOnly;
        }
    }

    /// <summary>
    /// Prepares the table layout and returns the SQL select (Java <c>prepareTable</c>).
    /// </summary>
    /// <param name="layout">array of column info.</param>
    /// <param name="from">the SQL <c>FROM</c> content.</param>
    /// <param name="where">the SQL <c>WHERE</c> content.</param>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    /// <param name="tableName">the table name (used for the role access SQL).</param>
    /// <returns>the SQL to run; the selector part only when <paramref name="from"/> is empty.</returns>
    public string? PrepareTable(ColumnInfo[] layout, string? from, string? where, bool multiSelection, string? tableName)
    {
        ArgumentNullException.ThrowIfNull(layout);
        m_layout = layout;
        SetMultiSelection(multiSelection);
        //
        var sql = new StringBuilder("SELECT ");
        //  Add columns & SQL
        for (var i = 0; i < layout.Length; i++)
        {
            //  Create SQL
            if (i > 0)
            {
                _ = sql.Append(", ");
            }

            _ = sql.Append(layout[i].GetColSQL());
            //  Adding ID column
            if (layout[i].IsKeyPairCol())
            {
                _ = sql.Append(',').Append(layout[i].GetKeyPairColSQL());
            }

            //  Add to model
            AddColumn(layout[i].GetColHeader() ?? string.Empty);
            if (layout[i].IsColorColumn())
            {
                SetColorColumn(i);
            }

            if (layout[i].GetColClass() == typeof(IDColumn))
            {
                p_keyColumnIndex = i;
            }
        }

        //  Set editors (two steps)
        for (var i = 0; i < layout.Length; i++)
        {
            SetColumnClass(i, layout[i].GetColClass(), layout[i].IsReadOnly(), layout[i].GetColHeader());
        }

        _ = sql.Append(" FROM ").Append(from);
        _ = sql.Append(" WHERE ").Append(where);

        //  Table selection (Java: setRowSelectionAllowed(true)); the port's grid is always full-row.
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        //  org.compiere.apps.form.VMatch.dynInit calls the routine for the initial init only.
        if ((from?.Length ?? 0) == 0)
        {
            return sql.ToString();
        }

        var finalSql = MRole.GetDefault().AddAccessSQL(sql.ToString(), tableName ?? string.Empty,
            MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        log.Finest(finalSql);
        return finalSql;
    }

    /// <summary>
    /// Adds a table column (Java <c>addColumn</c>). After adding a column the column classes still have to be set through
    /// <see cref="SetColumnClass(int,Type?,bool,string?)"/>.
    /// </summary>
    /// <param name="header">the header text.</param>
    /// <remarks>
    /// Java required the model to be a <c>DefaultTableModel</c> and threw <c>IllegalArgumentException</c> otherwise; an
    /// unbound <see cref="DataGridView"/> always has a model, so the check has no counterpart (documented gap).
    /// </remarks>
    public void AddColumn(string header)
    {
        ArgumentNullException.ThrowIfNull(header);
        var column = new DataGridViewTextBoxColumn
        {
            HeaderText = Compiere.Util.Util.CleanAmp(header) ?? string.Empty,
        };
        _ = Columns.Add(column);
    }

    /// <summary>
    /// Adds a change listener to the column's check-box renderer (Java <c>addChangeListener</c>). Only
    /// <see cref="IDColumnRenderer"/> and <see cref="CheckRenderer"/> columns are listened to.
    /// </summary>
    /// <param name="column">the view column index.</param>
    /// <param name="listener">the listener.</param>
    /// <remarks>
    /// Java's first branch tested both renderer types but cast to <see cref="IDColumnRenderer"/>, which would raise
    /// <c>ClassCastException</c> for a <see cref="CheckRenderer"/> (and left the second branch unreachable); the port
    /// dispatches on the actual renderer type instead.
    /// </remarks>
    public void AddChangeListener(int column, EventHandler listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        var renderer = GetColumnRenderer(column);
        if (renderer is IDColumnRenderer idColumnRenderer)
        {
            idColumnRenderer.AddChangeListener(listener);
        }
        else if (renderer is CheckRenderer checkRenderer)
        {
            checkRenderer.AddChangeListener(listener);
        }
    }

    /// <summary>Sets a column's class and read-only flag (Java <c>setColumnClass(int, Class, boolean)</c>).</summary>
    /// <param name="index">the model column index.</param>
    /// <param name="c">the value class Ã¢â‚¬â€ determines renderer/editor.</param>
    /// <param name="readOnly">whether the column is read-only.</param>
    public void SetColumnClass(int index, Type? c, bool readOnly) => SetColumnClass(index, c, readOnly, null);

    /// <summary>Sets a column's class, read-only flag and header (Java
    /// <c>setColumnClass(int, Class, boolean, String)</c>).</summary>
    /// <param name="index">the model column index.</param>
    /// <param name="c">the value class Ã¢â‚¬â€ determines renderer/editor.</param>
    /// <param name="readOnly">whether the column is read-only.</param>
    /// <param name="header">optional header value.</param>
    public void SetColumnClass(int index, Type? c, bool readOnly, string? header)
        => SetColumnClass(index, c, 0, readOnly, header);

    /// <summary>
    /// Sets a column's editor and renderer from the value class and display type (Java
    /// <c>setColumnClass(int, Class, int, boolean, String)</c>). Supported classes: <see cref="IDColumn"/>,
    /// <see cref="bool"/>, <see cref="double"/> (quantity), <see cref="decimal"/> (amount), <see cref="int"/>,
    /// <see cref="DateTime"/> and <see cref="string"/> (default).
    /// </summary>
    /// <param name="index">the model column index.</param>
    /// <param name="c">the value class.</param>
    /// <param name="displayType">the ADempiere display type (0 when only the class is known).</param>
    /// <param name="readOnly">whether the column is read-only.</param>
    /// <param name="header">optional header value.</param>
    public void SetColumnClass(int index, Type? c, int displayType, bool readOnly, string? header)
    {
        if (index < 0 || index >= Columns.Count)
        {
            return;
        }

        var column = Columns[index];

        //  Set R/O
        SetColumnReadOnly(index, readOnly);

        //  Header
        if (!string.IsNullOrEmpty(header))
        {
            column.HeaderText = Compiere.Util.Util.CleanAmp(header) ?? string.Empty;
        }

        //  Value type for the grid's own editing/parsing (Java's editors converted the value themselves).
        var valueType = GetColumnValueType(c, displayType);
        if (valueType is not null)
        {
            column.ValueType = valueType;
        }

        //  ID Column & Selection
        if (c == typeof(IDColumn))
        {
            var idColumnRenderer = new IDColumnRenderer(m_multiSelection);
            SetCellRenderer(index, idColumnRenderer);
            if (m_multiSelection)
            {
                //  Java: VHeaderRenderer(multiSelection) + IDColumnEditor + idcr.addChangeListener(vhr).
                var headerRenderer = new VHeaderRenderer(true);
                SetHeaderRenderer(index, headerRenderer);
                idColumnRenderer.AddChangeListener(headerRenderer.StateChanged);
                SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleCenter);
                SetCellEditor(index, new IDColumnEditor());
                SetColumnReadOnly(index, false);
            }
            else
            {
                SetHeaderRenderer(index, new VHeaderRenderer(DisplayType.Number));
                SetCellEditor(index, new ROCellEditor());
                SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleRight);
            }

            m_minWidth.Add(10);
            //  Java: setMaxWidth(20) / setPreferredWidth(20) / setResizable(false). WinForms has no maximum width.
            column.MinimumWidth = 10;
            column.Width = 20;
            column.Resizable = DataGridViewTriState.False;
        }
        //  Boolean
        else if (displayType == DisplayType.YesNo || c == typeof(bool))
        {
            var checkRenderer = new CheckRenderer();
            SetCellRenderer(index, checkRenderer);
            SetCellAlignment(index, DataGridViewContentAlignment.MiddleCenter);
            if (readOnly)
            {
                SetHeaderRenderer(index, new VHeaderRenderer(DisplayType.YesNo));
                SetCellEditor(index, new ROCellEditor());
                SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleCenter);
            }
            else if (m_multiSelection)
            {
                //  Java: VHeaderRenderer(multiSelection), setColumnReadOnly(false), CCheckBox (margin 0, centred) wrapped
                //  in a DefaultCellEditor, header renderer and change-listener wiring.
                var headerRenderer = new VHeaderRenderer(true);
                SetHeaderRenderer(index, headerRenderer);
                checkRenderer.AddChangeListener(headerRenderer.StateChanged);
                SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleCenter);
                SetColumnReadOnly(index, false);
            }

            m_minWidth.Add(30);
        }
        //  Date
        else if (displayType is DisplayType.Date or DisplayType.DateTime || c == typeof(DateTime))
        {
            //  Java: VCellRenderer(DateTime/Date) + a matching VHeaderRenderer.
            var dateType = displayType == DisplayType.DateTime ? DisplayType.DateTime : DisplayType.Date;
            SetCellRenderer(index, new VCellRenderer(dateType));
            SetHeaderRenderer(index, new VHeaderRenderer(dateType));
            SetCellAlignment(index, DataGridViewContentAlignment.MiddleLeft);
            if (readOnly)
            {
                SetCellEditor(index, new ROCellEditor());
            }
            else if (displayType is DisplayType.Date or DisplayType.DateTime)
            {
                SetCellEditor(index, new MiniCellEditor(c, displayType));
            }
            else
            {
                SetCellEditor(index, new MiniCellEditor(c));
            }

            m_minWidth.Add(30);
            SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleLeft);
        }
        //  Amount
        else if (displayType == DisplayType.Amount || c == typeof(decimal))
        {
            SetCellRenderer(index, new VCellRenderer(DisplayType.Amount));
            SetHeaderRenderer(index, new VHeaderRenderer(DisplayType.Number));
            SetCellAlignment(index, DataGridViewContentAlignment.MiddleRight);
            if (readOnly)
            {
                SetCellEditor(index, new ROCellEditor());
                m_minWidth.Add(70);
            }
            else
            {
                SetCellEditor(index, new MiniCellEditor(c));
                m_minWidth.Add(80);
            }

            SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleRight);
        }
        //  Number
        else if (displayType == DisplayType.Number || c == typeof(double))
        {
            SetCellRenderer(index, new VCellRenderer(DisplayType.Number));
            SetHeaderRenderer(index, new VHeaderRenderer(DisplayType.Number));
            SetCellAlignment(index, DataGridViewContentAlignment.MiddleRight);
            if (readOnly)
            {
                SetCellEditor(index, new ROCellEditor());
                m_minWidth.Add(70);
            }
            else
            {
                SetCellEditor(index, new MiniCellEditor(c));
                m_minWidth.Add(80);
            }

            SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleRight);
        }
        //  Integer
        else if (displayType == DisplayType.Integer || c == typeof(int))
        {
            SetCellRenderer(index, new VCellRenderer(DisplayType.Integer));
            SetHeaderRenderer(index, new VHeaderRenderer(DisplayType.Number));
            SetCellAlignment(index, DataGridViewContentAlignment.MiddleRight);
            if (readOnly)
            {
                SetCellEditor(index, new ROCellEditor());
            }
            else
            {
                SetCellEditor(index, new MiniCellEditor(c));
            }

            m_minWidth.Add(30);
            SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleRight);
        }
        //  String
        else
        {
            SetCellRenderer(index, new VCellRenderer(DisplayType.StringType));
            SetHeaderRenderer(index, new VHeaderRenderer(DisplayType.StringType));
            SetCellAlignment(index, DataGridViewContentAlignment.MiddleLeft);
            if (readOnly)
            {
                SetCellEditor(index, new ROCellEditor());
            }
            else
            {
                SetCellEditor(index, new MiniCellEditor(typeof(string)));
            }

            m_minWidth.Add(30);
            SetHeaderAlignment(index, DataGridViewContentAlignment.MiddleLeft);
        }
    }

    /// <summary>
    /// Sets the number of rows, adding empty rows or truncating (Java <c>setRowCount</c>).
    /// </summary>
    /// <param name="no">the number of rows.</param>
    public void SetRowCount(int no)
    {
        if (no < 0)
        {
            no = 0;
        }

        while (Rows.Count > no)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }

        while (Rows.Count < no)
        {
            Rows.Add();
        }
    }

    /// <summary>
    /// Loads the table from a reader with the column layout defined by <see cref="PrepareTable"/>; the reader is not
    /// closed (Java <c>loadTable(ResultSet)</c>, <c>ResultSet</c> Ã¢â€ â€™ <see cref="DbDataReader"/>).
    /// </summary>
    /// <param name="reader">the reader.</param>
    public void LoadTable(DbDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        if (m_layout is null)
        {
            throw new NotSupportedException("Layout not defined");
        }

        //  Clear table
        SetRowCount(0);
        //
        try
        {
            while (reader.Read())
            {
                var row = Rows.Count;
                SetRowCount(row + 1);
                var colOffset = 1;  //  columns start with 1 (JDBC); the reader ordinal is colIndex - 1
                for (var col = 0; col < m_layout.Length; col++)
                {
                    object? data = null;
                    var c = m_layout[col].GetColClass();
                    var colIndex = col + colOffset;
                    var ordinal = colIndex - 1;
                    if (c == typeof(IDColumn))
                    {
                        data = new IDColumn(JdbcRead.GetInt(reader, ordinal));
                    }
                    else if (c == typeof(bool))
                    {
                        data = string.Equals(JdbcRead.GetString(reader, ordinal), "Y", StringComparison.Ordinal);
                    }
                    else if (c == typeof(DateTime))
                    {
                        data = JdbcRead.GetTimestamp(reader, ordinal);
                    }
                    else if (c == typeof(decimal))
                    {
                        data = JdbcRead.GetDecimal(reader, ordinal);
                    }
                    else if (c == typeof(double))
                    {
                        data = reader.IsDBNull(ordinal) ? 0d : reader.GetDouble(ordinal);
                    }
                    else if (c == typeof(int))
                    {
                        data = JdbcRead.GetInt(reader, ordinal);
                    }
                    else if (c == typeof(KeyNamePair))
                    {
                        var display = JdbcRead.GetString(reader, ordinal);
                        var key = JdbcRead.GetInt(reader, ordinal + 1);
                        data = new KeyNamePair(key, display);
                        colOffset++;
                    }
                    else
                    {
                        var text = JdbcRead.GetString(reader, ordinal);
                        if (text is not null)
                        {
                            data = text.Trim();     //  problems with NCHAR
                        }
                    }

                    //  Store
                    SetValueAt(data, row, col);
                }
            }
        }
        catch (DbException exception)
        {
            log.Log(LogLevel.Severe, "", exception);
        }

        if (GetShowTotals())
        {
            AddTotals(m_layout);
        }

        AutoSize();
        log.Config("Row(rs)=" + Rows.Count);
    }

    /// <summary>
    /// Loads the table from an array of persistent objects with the column layout defined by
    /// <see cref="PrepareTable"/> (Java <c>loadTable(PO[])</c>).
    /// </summary>
    /// <param name="pos">the records.</param>
    public void LoadTable(PO[] pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        if (m_layout is null)
        {
            throw new NotSupportedException("Layout not defined");
        }

        //  Clear table
        SetRowCount(0);
        //
        foreach (var myPo in pos)
        {
            var row = Rows.Count;
            SetRowCount(row + 1);

            for (var col = 0; col < m_layout.Length; col++)
            {
                var columnName = m_layout[col].GetColSQL();
                var data = myPo.Get_Value(columnName);
                if (data is not null)
                {
                    var c = m_layout[col].GetColClass();
                    if (c == typeof(IDColumn))
                    {
                        data = new IDColumn(data is int recordId
                            ? recordId
                            : Convert.ToInt32(data, CultureInfo.InvariantCulture));
                    }
                    else if (c == typeof(double))
                    {
                        data = data is decimal amount
                            ? (double)amount
                            : Convert.ToDouble(data, CultureInfo.InvariantCulture);
                    }
                }

                //  Store
                SetValueAt(data, row, col);
            }
        }

        if (GetShowTotals())
        {
            AddTotals(m_layout);
        }

        AutoSize();
        log.Config("Row(array)=" + Rows.Count);
    }

    /// <summary>
    /// Sets the model index of the key column; if not set, column 0 is used (Java <c>setKeyColumnIndex</c>, which only
    /// delegated to <c>CTable</c>).
    /// </summary>
    /// <param name="keyColumnIndex">the model index.</param>
    public new void SetKeyColumnIndex(int keyColumnIndex) => base.SetKeyColumnIndex(keyColumnIndex);

    /// <summary>Returns the model index of the key column (Java <c>getKeyColumnIndex</c>).</summary>
    /// <returns>the model index.</returns>
    public new int GetKeyColumnIndex() => base.GetKeyColumnIndex();

    /// <summary>
    /// Returns the key of a row based on the layout defined in <see cref="PrepareTable"/> (Java <c>getRowKey</c>).
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <returns>the record id, or 0.</returns>
    public int GetRowKey(int row)
    {
        if (GetKeyColumnIndex() < 0)
        {
            throw new NotSupportedException("Key Column is not defined");
        }

        var rows = Rows.Count;

        if (GetShowTotals())
        {
            rows -= 1;
        }

        if (row >= 0 && row < rows)
        {
            var data = GetValueAt(row, ConvertColumnIndexToView(GetKeyColumnIndex()));
            if (data is IDColumn idColumn)
            {
                return idColumn.GetRecord_ID() ?? 0;
            }
        }

        return 0;
    }

    /// <summary>
    /// Returns the key of the currently selected row based on the layout defined in <see cref="PrepareTable"/> (Java
    /// <c>getSelectedRowKey</c>).
    /// </summary>
    /// <returns>the record id.</returns>
    public int? GetSelectedRowKey() => GetRowKey(GetSelectedRow());

    /// <summary>Returns the record ids of all checked rows (Java <c>getSelectedKeys</c>).</summary>
    /// <returns>the checked record ids.</returns>
    public List<int>? GetSelectedKeys()
    {
        if (p_keyColumnIndex < 0)
        {
            throw new NotSupportedException("Key Column is not defined");
        }

        //
        var list = new List<int>();
        for (var row = 0; row < Rows.Count; row++)
        {
            var data = Rows[row].Cells[p_keyColumnIndex].Value;    //  model index
            if (data is IDColumn record && record.IsSelected() && record.GetRecord_ID() is int recordId)
            {
                list.Add(recordId);
            }
        }

        return list;
    }

    /// <summary>Returns the record id of the lead (highlighted) row (Java <c>getLeadRowKey</c>).</summary>
    /// <returns>the selected key.</returns>
    public int GetLeadRowKey() => GetRowKey(GetLeadSelectionIndex());

    /// <summary>Returns the column layout set by <see cref="PrepareTable"/> (Java <c>getLayoutInfo</c>).</summary>
    /// <returns>the layout; may be <see langword="null"/> before <see cref="PrepareTable"/>, as in Java.</returns>
    public ColumnInfo[] GetLayoutInfo() => m_layout!;

    /// <summary>Sets single or multiple selection (Java <c>setMultiSelection</c>).</summary>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    public void SetMultiSelection(bool multiSelection)
    {
        m_multiSelection = multiSelection;
        ConfigTable();  //  Configure for multi selection
    }

    /// <summary>Whether multiple rows may be selected (Java <c>isMultiSelection</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMultiSelection() => m_multiSelection;

    /// <summary>Sets whether a double click toggles the row selection (multi-selection only; Java
    /// <c>setDoubleClickTogglesSelection</c>).</summary>
    /// <param name="value">the flag.</param>
    public void SetDoubleClickTogglesSelection(bool value) => p_doubleClickTogglesSelection = value;

    /// <summary>Whether a double click toggles the row selection (Java <c>isDoubleClickTogglesSelection</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsDoubleClickTogglesSelection() => p_doubleClickTogglesSelection;

    /// <summary>Sets the column that determines the colour of a row, by model index (Java <c>setColorColumn</c>).</summary>
    /// <param name="modelIndex">the model index.</param>
    public void SetColorColumn(int modelIndex) => m_colorColumnIndex = modelIndex;

    /// <summary>Sets whether records are checked by default (multi-selection only; Java
    /// <c>setDefaultSelected</c>).</summary>
    /// <param name="value">the flag.</param>
    public void SetDefaultSelected(bool value) => p_isDefaultSelected = value;

    /// <summary>Whether records are checked by default (Java <c>isDefaultSelected</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsDefaultSelected() => p_isDefaultSelected;

    /// <summary>Sets the colour-column comparison value (Java <c>setColorCompare</c>).</summary>
    /// <param name="dataCompare">the comparison value.</param>
    public void SetColorCompare(object? dataCompare) => m_colorDataCompare = dataCompare;

    /// <summary>
    /// Returns the colour code of a row: -1 for a negative comparison, 1 for a positive one, 0 otherwise (Java
    /// <c>getColorCode</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <returns>the colour code.</returns>
    public int GetColorCode(int row)
    {
        if (m_colorColumnIndex == -1)
        {
            return 0;
        }

        if (row < 0 || row >= Rows.Count || m_colorColumnIndex >= Columns.Count)
        {
            return 0;
        }

        var data = Rows[row].Cells[m_colorColumnIndex].Value;   //  model index, as Java's getModel().getValueAt
        int cmp;

        //  We need a number
        if (data is null)
        {
            return 0;
        }

        try
        {
            if (data is DateTime timestamp)
            {
                if (m_colorDataCompare is not DateTime compareTimestamp)
                {
                    compareTimestamp = DateTime.Now;
                    m_colorDataCompare = compareTimestamp;
                }

                cmp = compareTimestamp.CompareTo(timestamp);
            }
            else
            {
                if (m_colorDataCompare is not decimal compareDecimal)
                {
                    compareDecimal = 0m;
                    m_colorDataCompare = compareDecimal;
                }

                var value = data is decimal amount
                    ? amount
                    : Convert.ToDecimal(data, CultureInfo.InvariantCulture);
                cmp = compareDecimal.CompareTo(value);
            }
        }
        catch (Exception)
        {
            return 0;
        }

        if (cmp > 0)
        {
            return -1;
        }

        if (cmp < 0)
        {
            return 1;
        }

        return 0;
    }

    /// <summary>Sets whether the totals row is shown (Java <c>setShowTotals</c>).</summary>
    /// <param name="show">the flag.</param>
    public void SetShowTotals(bool show) => showTotals = show;

    /// <summary>Whether the totals row is shown (Java <c>getShowTotals</c>).</summary>
    /// <returns>the flag.</returns>
    public bool GetShowTotals() => showTotals;

    /// <summary>
    /// Adds a row with the totals of the amount and quantity columns (Java <c>addTotals(ColumnInfo[])</c>).
    /// </summary>
    /// <param name="layout">the column layout.</param>
    public void AddTotals(ColumnInfo[] layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (Rows.Count == 0 || layout.Length == 0)
        {
            return;
        }

        var total = new object?[layout.Length];

        for (var row = 0; row < Rows.Count; row++)
        {
            for (var col = 0; col < layout.Length; col++)
            {
                var modelRow = ConvertRowIndexToModel(row);
                var modelCol = ConvertColumnIndexToModel(col);
                var data = GetValueAt(modelRow, modelCol);
                var c = layout[modelCol].GetColClass();
                if (c == typeof(decimal))
                {
                    var subtotal = total[col] is decimal current ? current : 0m;
                    var amount = data is decimal value ? value : 0m;
                    total[col] = subtotal + amount;
                }
                else if (c == typeof(double))
                {
                    var subtotal = total[col] is double current ? current : 0d;
                    var amount = data is double value ? value : 0d;
                    total[col] = subtotal + amount;
                }
            }
        }

        //  Adding total row
        var totalRow = Rows.Count + 1;
        var markerSet = false;
        SetRowCount(totalRow);
        for (var col = 0; col < layout.Length; col++)
        {
            var modelCol = ConvertColumnIndexToModel(col);
            var c = layout[modelCol].GetColClass();
            if (c == typeof(decimal) || c == typeof(double))
            {
                SetValueAt(total[col], totalRow - 1, col);
            }
            else if (c == typeof(string) && !markerSet)
            {
                SetValueAt(" ÃŽÂ£  ", totalRow - 1, col);
                markerSet = true;
            }
            else
            {
                SetValueAt(null, totalRow - 1, col);
            }
        }
    }

    /// <summary>
    /// Adds a row with the totals of the amount and quantity columns, for an info-window layout (Java
    /// <c>addTotals(Info_Column[])</c>).
    /// </summary>
    /// <param name="layout">the info-column layout.</param>
    public void AddTotals(Info_Column[] layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        AddTotals((ColumnInfo[])layout);
    }

    /// <summary>
    /// Returns the value of a cell (Java's inherited <c>JTable.getValueAt(row, column)</c>; <c>column</c> is a view
    /// index).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the view column.</param>
    /// <returns>the value.</returns>
    public object? GetValueAt(int row, int column) => Rows[row].Cells[ConvertColumnIndexToModel(column)].Value;

    /// <summary>Sets the value of a cell (Java <c>setValueAt</c> via <c>IMiniTable</c>; <c>column</c> is a view index).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the view column.</param>
    public void SetValueAt(object? value, int row, int column)
    {
        if (row < 0 || row >= Rows.Count)
        {
            return;
        }

        var modelColumn = ConvertColumnIndexToModel(column);
        if (modelColumn < 0 || modelColumn >= Columns.Count)
        {
            return;
        }

        Rows[row].Cells[modelColumn].Value = value;
    }

    /// <summary>
    /// Converts a view column index to the model index (Java <c>convertColumnIndexToModel</c>). A
    /// <see cref="DataGridView"/> keeps the cells in model order and only the
    /// <see cref="DataGridViewColumn.DisplayIndex"/> follows the view order.
    /// </summary>
    /// <param name="viewColumnIndex">the view index.</param>
    /// <returns>the model index.</returns>
    public int ConvertColumnIndexToModel(int viewColumnIndex)
    {
        if (viewColumnIndex < 0)
        {
            return viewColumnIndex;
        }

        foreach (DataGridViewColumn column in Columns)
        {
            if (column.DisplayIndex == viewColumnIndex)
            {
                return column.Index;
            }
        }

        return viewColumnIndex;
    }

    /// <summary>
    /// Converts a model column index to the view index (Java <c>convertColumnIndexToView</c>).
    /// </summary>
    /// <param name="modelColumnIndex">the model index.</param>
    /// <returns>the view index.</returns>
    public int ConvertColumnIndexToView(int modelColumnIndex)
    {
        if (modelColumnIndex < 0 || modelColumnIndex >= Columns.Count)
        {
            return modelColumnIndex;
        }

        return Columns[modelColumnIndex].DisplayIndex;
    }

    /// <summary>
    /// Converts a view row index to the model index (Java <c>convertRowIndexToModel</c>). The port's
    /// <see cref="CTable"/> sorting rebuilds the rows instead of reordering the model, so a row's model index is its own.
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <returns>the model row.</returns>
    public int ConvertRowIndexToModel(int row) => row;

    /// <summary>Repaints the table (Java <c>repaint</c> Ã¢â€ â€™ <see cref="Control.Invalidate()"/>).</summary>
    public void Repaint() => Invalidate();

    /// <summary>Returns the currently selected row, or -1 (Java's inherited <c>JTable.getSelectedRow</c>).</summary>
    /// <returns>the view row index, or -1.</returns>
    public int GetSelectedRow()
    {
        var selected = SelectedRows;
        if (selected.Count > 0)
        {
            return selected[0].Index;
        }

        return -1;
    }

    /// <summary>
    /// Returns the renderer registered for a column (Java's overridden <c>getCellRenderer</c>). Java also installed the
    /// mandatory-field border on a <see cref="MiniCellEditor"/> here; the port keeps that logic and returns the ported
    /// renderer of the column.
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    /// <returns>the registered renderer, or <see langword="null"/>.</returns>
    public IDataGridViewCellRenderer? GetCellRenderer(int row, int column)
    {
        var editable = IsCellEditable(row, column);
        if (editable && GetCellEditor(row, column) is MiniCellEditor miniEditor)
        {
            var borderColor = AdempierePLAF.GetFieldBackground_Mandatory();
            CompoundBorder compoundBorder;
            if (column == 0)
            {
                compoundBorder = new CompoundBorder(new EmptyBorder(0, 0, 0, 1),
                    new MatteBorder(1, 1, 1, 0, borderColor));
            }
            else if (column == GetColumnCount() - 1)
            {
                compoundBorder = new CompoundBorder(new EmptyBorder(0, 1, 0, 0),
                    new MatteBorder(1, 0, 1, 1, borderColor));
            }
            else
            {
                compoundBorder = new CompoundBorder(new EmptyBorder(0, 1, 0, 1),
                    new MatteBorder(1, 0, 1, 0, borderColor));
            }

            miniEditor.SetBorder(compoundBorder);
        }

        return GetColumnRenderer(column);
    }

    /// <summary>
    /// Returns the editor registered for a column, or the table-wide default (Java's overridden
    /// <c>getCellEditor</c>, which only delegated to <c>JTable</c>).
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    /// <returns>the editor.</returns>
    public IDataGridViewCellEditor? GetCellEditor(int row, int column)
    {
        _ = row;
        return GetColumnEditor(column) ?? m_defaultCellEditor;
    }

    /// <summary>
    /// Computes the cell style Java's <c>prepareRenderer</c> applied (background of the lead row, of the selected rows and
    /// the zebra stripes). Port of Java <c>prepareRenderer(TableCellRenderer, int, int)</c>, with the renderer argument
    /// dropped and the result returned as a <see cref="DataGridViewCellStyle"/> (there is no component to paint).
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    /// <returns>the style, or <see langword="null"/> for an invalid cell.</returns>
    /// <remarks>
    /// The 1-pixel <c>MatteBorder</c>/<c>CompoundBorder</c> frame around the lead row and the
    /// <c>JCheckBox</c>/<c>JButton</c> border-painting switches have no WinForms cell counterpart; only the background
    /// colours are kept (documented gap).
    /// </remarks>
    public DataGridViewCellStyle? PrepareRenderer(int row, int column)
    {
        if (row < 0 || row >= Rows.Count || column < 0 || column >= Columns.Count)
        {
            return null;
        }

        var style = new DataGridViewCellStyle();
        ApplyMiniTableRenderer(style, row, column, IsRowSelected(row));
        style.SelectionBackColor = style.BackColor;
        return style;
    }

    /// <summary>
    /// Applies Java <c>MiniTable.prepareRenderer</c>'s background rules through the inherited formatting pipeline: the
    /// Java method ran after <c>CTable.prepareRenderer</c> and overrode its background for every cell.
    /// </summary>
    /// <param name="style">the cell style to update.</param>
    /// <param name="rowIndex">the view row.</param>
    /// <param name="columnIndex">the view column.</param>
    /// <param name="selected">whether the row is selected.</param>
    protected override void PrepareRenderer(DataGridViewCellStyle style, int rowIndex, int columnIndex, bool selected)
    {
        base.PrepareRenderer(style, rowIndex, columnIndex, selected);
        ApplyMiniTableRenderer(style, rowIndex, columnIndex, selected);
    }

    /// <summary>
    /// Computes the background Java's <c>prepareRenderer</c> assigned: the lead row shows the selected-field background
    /// (or the normal background when the row is checked and editable), other selected rows the selected-field background,
    /// and the remaining rows alternate the normal and info backgrounds (the zebra stripes).
    /// </summary>
    /// <param name="style">the cell style to update.</param>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    /// <param name="selected">whether the row is selected.</param>
    private void ApplyMiniTableRenderer(DataGridViewCellStyle style, int row, int column, bool selected)
    {
        var selectedColor = AdempierePLAF.GetFieldBackground_Selected();
        var normalColor = AdempierePLAF.GetFieldBackground_Normal();
        var backColor = AdempierePLAF.GetInfoBackground();
        var readOnly = !IsCellEditable(row, column);
        var leadRow = GetLeadSelectionIndex();

        if (row != leadRow)
        {
            if (selected)                    //  Highlighted but not the lead
            {
                style.BackColor = selectedColor;
            }
            else if (row % 2 == 0)           //  Not selected but even in number
            {
                style.BackColor = normalColor;
            }
            else                             //  Not selected and odd in number
            {
                style.BackColor = backColor;
            }

            //  Java turns the border off for a checkbox/button here; no WinForms counterpart.
        }
        else
        {
            //  Java: compound border around the lead cell (painted by OnCellPainting) and this background decision.
            if (!readOnly && IsRowChecked(row))
            {
                style.BackColor = normalColor;
            }
            else
            {
                style.BackColor = selectedColor;
            }
        }
    }

    /// <summary>
    /// Matches the row checks with the row selection (highlight) of the table (Java
    /// <c>matchCheckWithSelectedRows</c>).
    /// </summary>
    public void MatchCheckWithSelectedRows()
    {
        var rows = Rows.Count;

        if (GetShowTotals())
        {
            rows -= 1;
        }

        if (rows <= 0)
        {
            return;
        }

        //  Check if the lead row is selected; if not, select it
        var leadRow = GetLeadSelectionIndex();
        if (leadRow >= 0 && leadRow < rows && !IsRowSelected(leadRow))
        {
            if (IsMultiSelection())
            {
                SelectRow(leadRow);
            }
            else
            {
                ClearSelection();
                SelectRow(leadRow);
            }
        }

        //  In case
        if (GetShowTotals())
        {
            var totalRow = Rows.Count - 1;
            if (IsRowSelected(totalRow))
            {
                UnselectRow(totalRow);
            }
        }

        //  Set the id column to match the selection
        var selectedRows = GetSelectedRowIndices();

        m_changingMultipleRows = true;

        if (selectedRows.Length < rows)     //  Not everything is selected
        {
            //  Deselect everything
            for (var row = 0; row < rows; row++)
            {
                SetRowChecked(row, false);
            }
        }

        //  Set the selected rows
        foreach (var row in selectedRows)
        {
            SetRowChecked(row, true);
        }

        FireRowSelectionEvent();
        m_changingMultipleRows = false;
    }

    /// <summary>
    /// Toggles the check state of the lead row and adds/removes it from the selection (Java
    /// <c>toggleLeadRowChecked</c>).
    /// </summary>
    private void ToggleLeadRowChecked()
    {
        var leadRow = GetLeadSelectionIndex();
        if (leadRow == -1)
        {
            return;
        }

        //  Toggle
        SetRowChecked(leadRow, !IsRowChecked(leadRow));
        if (IsRowChecked(leadRow))
        {
            if (IsMultiSelection())
            {
                SelectRow(leadRow);
            }
            else
            {
                ClearSelection();
                SelectRow(leadRow);
            }
        }
        else
        {
            UnselectRow(leadRow);
            //  Java re-sets the lead selection index here; the port's lead is CurrentRow and does not move when a row's
            //  Selected flag changes, so no restore is needed.
        }
    }

    /// <summary>
    /// Toggles the check state of a row and adds/removes it from the selection (Java <c>toggleRowChecked</c>).
    /// </summary>
    /// <param name="row">the view row.</param>
    private void ToggleRowChecked(int row)
    {
        //  Range check
        var rows = Rows.Count;
        if (GetShowTotals())
        {
            rows -= 1;
        }

        if (row < 0 || row >= rows)
        {
            return;
        }

        //  Toggle
        SetRowChecked(row, !IsRowChecked(row));
        if (IsRowChecked(row))
        {
            if (IsMultiSelection())
            {
                SelectRow(row);
            }
            else
            {
                ClearSelection();
                SelectRow(row);
            }
        }
        else
        {
            UnselectRow(row);
        }
    }

    /// <summary>
    /// Toggles the check state of a range of rows (Java <c>toggleRowCheckedRange</c>).
    /// </summary>
    /// <param name="index0">one end of the range.</param>
    /// <param name="index1">the other end of the range.</param>
    private void ToggleRowCheckedRange(int index0, int index1)
    {
        if (!IsMultiSelection())
        {
            return;
        }

        if (GetKeyColumnIndex() < 0)
        {
            return;
        }

        var rows = Rows.Count;
        if (GetShowTotals())
        {
            rows -= 1;
        }

        if (index0 < 0 || index0 >= rows || index1 < 0 || index1 >= rows)
        {
            return;
        }

        var low = index0 <= index1 ? index0 : index1;
        var high = index0 <= index1 ? index1 : index0;

        //  Limit the number of row selection events to once per change
        m_changingMultipleRows = true;

        for (var row = low; row <= high; row++)
        {
            ToggleRowChecked(row);
        }

        //  Java returns the lead to its original location; the port's toggles do not move it (see ToggleLeadRowChecked).

        FireRowSelectionEvent();
        m_changingMultipleRows = false;
    }

    /// <summary>
    /// Toggles the check state of the selected rows, multi-selection only (Java <c>toggleRowCheckedBySelection</c>).
    /// </summary>
    private void ToggleRowCheckedBySelection()
    {
        if (!IsMultiSelection())
        {
            return;
        }

        var selectedRows = GetSelectedRowIndices();

        //  Limit the number of row selection events to once per change
        m_changingMultipleRows = selectedRows.Length > 1;

        foreach (var row in selectedRows)
        {
            ToggleRowChecked(row);
        }

        //  Java returns the lead to its original location; the port's toggles do not move it.

        if (m_changingMultipleRows)
        {
            FireRowSelectionEvent();
            m_changingMultipleRows = false;
        }
    }

    /// <summary>
    /// Sets the check state of a row in the key column when that column holds an <see cref="IDColumn"/> or a
    /// <see cref="bool"/> (Java <c>setRowChecked</c>).
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <param name="setValue">the check value.</param>
    public void SetRowChecked(int row, bool setValue)
    {
        if (row < 0 || row >= Rows.Count)
        {
            return;
        }

        //  The key column will be defined or zero by default. Selection columns can be of type IDColumn or Boolean.
        var viewColumn = ConvertColumnIndexToView(GetKeyColumnIndex());
        var data = GetValueAt(row, viewColumn);
        if (data is IDColumn idColumn)
        {
            idColumn.SetSelected(setValue);
        }
        else if (data is bool)
        {
            data = setValue;
        }
        else
        {
            return;
        }

        SetValueAt(data, row, viewColumn);

        if (!m_changingMultipleRows)
        {
            FireRowSelectionEvent();
        }
    }

    /// <summary>
    /// Raises the row-selection event, notifying the listeners last-to-first as Java's <c>EventListenerList</c> loop did
    /// (Java <c>fireRowSelectionEvent</c>).
    /// </summary>
    public void FireRowSelectionEvent()
    {
        var rowSelectionEvent = new RowSelectionEvent(this, RowSelectionEvent.RowToggled);

        for (var i = m_listenerList.Count - 1; i >= 0; i--)
        {
            m_listenerList[i](rowSelectionEvent);
        }
    }

    /// <summary>Adds a row-selection listener (Java <c>addMiniTableSelectionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddMiniTableSelectionListener(MiniTableSelectionListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        m_listenerList.Add(listener);
    }

    /// <summary>Removes a row-selection listener (Java <c>removeMiniTableSelectionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveMiniTableSelectionListener(MiniTableSelectionListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        _ = m_listenerList.Remove(listener);
    }

    /// <summary>
    /// Configures the grid for the selection mode (Java <c>config_table</c>, which rewrote the InputMap/ActionMap).
    /// </summary>
    /// <remarks>
    /// The key behaviour is resolved at key time by <see cref="ProcessMiniTableKey"/>, so the only state that has to
    /// follow the mode is the native multi-row selection capability. Java's <c>JTable</c> keeps multiple-interval
    /// selection in both modes and fences it in the handlers; the port does the same.
    /// </remarks>
    private void ConfigTable() => MultiSelect = true;

    /// <summary>
    /// Performs one of the selection actions (Java <c>doAction(ActionEvent, String, int)</c>). The <c>ActionEvent</c>
    /// argument is dropped: the action always operated on its own table in Java.
    /// </summary>
    /// <param name="actionName">which action to perform (the Java action name).</param>
    /// <param name="dy">the number of rows over which to perform the action.</param>
    private void DoAction(string actionName, int dy)
    {
        var leadRow = 0;

        if (Rows.Count <= 0 || Columns.Count <= 0)
        {
            //  Bail - don't try to move the selection on an empty table.
            return;
        }

        var index = GetLeadSelectionIndex();
        var compare = Rows.Count;

        if (GetShowTotals())
        {
            compare -= 1;
        }

        index = index < compare ? index : -1;

        if (dy != 0)
        {
            if (dy < 0)     //  Up Ã¢â‚¬â€ check the limit at the top
            {
                leadRow = Math.Min(Math.Max(index + dy, 0), index);
            }
            else if (dy > 0)    //  Down Ã¢â‚¬â€ check the limit at the bottom
            {
                leadRow = Math.Min(Math.Max(index + dy, 0), compare - 1);
            }

            if (actionName is "SelectRowUp" or "SelectRowDown")
            {
                ClearSelection();
                if (leadRow >= 0 && leadRow < Rows.Count)
                {
                    CurrentCell = Rows[leadRow].Cells[0];   //  lead + selection, the port's setSelectionInterval
                    SelectRow(leadRow);
                }

                MatchCheckWithSelectedRows();
            }
            else if (actionName is "AddRowUp" or "AddRowDown")
            {
                //  Determine if the focused row is selected
                var data = index >= 0 && index < Rows.Count
                    ? GetValueAt(index, ConvertColumnIndexToView(GetKeyColumnIndex()))
                    : null;
                if (data is IDColumn)
                {
                    if (index >= 0 && index < Rows.Count)
                    {
                        SelectRow(index);
                    }

                    if (leadRow >= 0 && leadRow < Rows.Count)
                    {
                        SelectRow(leadRow);
                    }

                    SetRowChecked(index, true);
                    SetRowChecked(leadRow, true);
                }
            }
            else if (actionName is "AddRowUpExtend" or "AddRowDownExtend")
            {
                ChangeSelection(index, 0, false, true);
                ChangeSelection(leadRow, 0, false, true);
                MatchCheckWithSelectedRows();
            }
            else if (actionName is "ChangeLeadUp" or "ChangeLeadDown")
            {
                //  Determine if the focused row is selected
                if (IsRowChecked(index))
                {
                    SelectRow(index);       //  Select the original row
                }
                else if (!IsRowChecked(index) && IsRowSelected(index))
                {
                    UnselectRow(index);
                }

                //  Java: ((DefaultListSelectionModel)rsm).moveLeadSelectionIndex(leadRow)
                if (leadRow >= 0 && leadRow < Rows.Count)
                {
                    CurrentCell = Rows[leadRow].Cells[0];
                }
            }
        }

        ScrollCellToVisible(leadRow, 0);
    }

    /// <summary>Does nothing; Java <c>doNothing</c> (<c>AbstractAction</c>) handler.</summary>
    protected void DoNothing()
    {
        //  Intentionally empty Ã¢â‚¬â€ Java's action does nothing.
    }

    /// <summary>Selects all rows (Java <c>doSelectAll</c>).</summary>
    protected void DoSelectAll()
    {
        if (Rows.Count <= 0 || Columns.Count <= 0)
        {
            //  Bail - don't try to move the selection on an empty table.
            return;
        }

        var compare = Rows.Count;

        if (GetShowTotals())
        {
            compare -= 1;
        }

        if (compare <= 0)
        {
            return;
        }

        var leadRow = compare - 1;

        ClearSelection();
        CurrentCell = Rows[0].Cells[0];     //  lead at index 0 (Java's moveLeadSelectionIndex(index))
        for (var row = 0; row <= leadRow; row++)
        {
            SelectRow(row);                 //  rsm.addSelectionInterval(index, leadRow)
        }

        MatchCheckWithSelectedRows();

        //  Java moves the lead back to index 0.
        CurrentCell = Rows[0].Cells[0];

        ScrollCellToVisible(0, 0);
    }

    /// <summary>Moves the selection one row down (Java <c>doSelectRowDown</c>).</summary>
    protected void DoSelectRowDown() => DoAction("SelectRowDown", 1);

    /// <summary>Moves the selection one row up (Java <c>doSelectRowUp</c>).</summary>
    protected void DoSelectRowUp() => DoAction("SelectRowUp", -1);

    /// <summary>Adds the rows above the lead row to the selection (Java <c>doAddRowUp</c>).</summary>
    protected void DoAddRowUp() => DoAction("AddRowUp", -1);

    /// <summary>Adds the rows below the lead row to the selection (Java <c>doAddRowDown</c>).</summary>
    protected void DoAddRowDown() => DoAction("AddRowDown", 1);

    /// <summary>Extends the selection one row up (Java <c>doAddRowUpExtend</c>).</summary>
    protected void DoAddRowUpExtend() => DoAction("AddRowUpExtend", -1);

    /// <summary>Extends the selection one row down (Java <c>doAddRowDownExtend</c>).</summary>
    protected void DoAddRowDownExtend() => DoAction("AddRowDownExtend", 1);

    /// <summary>Moves the lead one row up (Java <c>doChangeLeadUp</c>).</summary>
    protected void DoChangeLeadUp() => DoAction("ChangeLeadUp", -1);

    /// <summary>Moves the lead one row down (Java <c>doChangeLeadDown</c>).</summary>
    protected void DoChangeLeadDown() => DoAction("ChangeLeadDown", 1);

    /// <summary>Matches the checks with the selection (Java <c>doMatchIdToSelection</c>).</summary>
    protected void DoMatchIdToSelection() => MatchCheckWithSelectedRows();

    /// <summary>Toggles the lead row's check state (Java <c>doToggleID</c>).</summary>
    protected void DoToggleID() => ToggleLeadRowChecked();

    /// <summary>Toggles the check state of the selected rows (Java <c>doToggleBySelection</c>).</summary>
    protected void DoToggleBySelection() => ToggleRowCheckedBySelection();

    /// <summary>
    /// Handles the mouse press: records where the press happened and forwards it to the grid only when it was inside the
    /// table (Java's <c>processMouseEvent</c> <c>MOUSE_PRESSED</c> branch).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        //  Java: a popup trigger is forwarded unchanged.
        if (IsPopupTrigger(e))
        {
            base.OnMouseDown(e);
            return;
        }

        var rows = Rows.Count;
        var columns = Columns.Count;

        if (GetShowTotals())
        {
            rows -= 1;
        }

        pressedRow = RowAtPoint(e.Location);
        pressedColumn = ColumnAtPoint(e.Location);
        if (pressedRow >= 0 && pressedRow < rows && pressedColumn >= 0 && pressedColumn < columns)
        {
            pressedInTable = true;
        }
        else
        {
            pressedInTable = false;
            pressedRow = -1;
            pressedColumn = -1;
        }

        //  Java: for all events, a press that did not happen in the table is not forwarded.
        if (!pressedInTable)
        {
            return;
        }

        base.OnMouseDown(e);
    }

    /// <summary>
    /// Handles the mouse release: toggles the row checks according to the selection (Java's <c>processMouseEvent</c>
    /// <c>MOUSE_RELEASED</c> branch). The port resets the press state on every exit; Java could leave it set until the
    /// next press.
    /// </summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (IsPopupTrigger(e))
        {
            base.OnMouseUp(e);
            ResetPressState();
            return;
        }

        if (pressedInTable)
        {
            //  The mouse press happened in the table; the release may have happened anywhere.
            var releasedRow = RowAtPoint(e.Location);
            var releasedColumn = ColumnAtPoint(e.Location);
            var releasedInTable = releasedRow >= 0 && releasedColumn >= 0;

            if (!releasedInTable)
            {
                //  The mouse may be off the table. Toggle the ID columns according to the selection (highlight).
                ToggleRowCheckedBySelection();
                ResetPressState();
                return;
            }

            //  Check for the same cell and edit that cell if possible
            if (pressedRow == releasedRow && pressedColumn == releasedColumn && IsCellEditable(pressedRow, pressedColumn))
            {
                base.OnMouseUp(e);
                FireRowSelectionEvent();    //  To ensure the selection event is noticed.
                ResetPressState();
                return;
            }

            //  Check for Ctrl-click or drag
            var ctrlDown = (ModifierKeys & Keys.Control) == Keys.Control;
            if ((!wasDragged && ctrlDown) || (IsMultiSelection() && IsSingleClickTogglesSelection()))
            {
                if (pressedRow == releasedRow)
                {
                    ToggleLeadRowChecked();     //  The current row only
                }
                else
                {
                    ToggleRowCheckedRange(pressedRow, releasedRow);    //  A range
                }
            }
            else
            {
                MatchCheckWithSelectedRows();
            }
        }

        ResetPressState();
    }

    /// <summary>
    /// Handles a double click: toggles the lead row in multi-selection mode, otherwise forwards it to the grid (Java's
    /// <c>processMouseEvent</c> <c>MOUSE_CLICKED</c> branch with an even click count, which is the WinForms
    /// <see cref="Control.OnMouseDoubleClick"/>).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (IsMultiSelection() && IsDoubleClickTogglesSelection())
        {
            ToggleLeadRowChecked();
            return;
        }

        base.OnMouseDoubleClick(e);
    }

    /// <summary>
    /// Handles a drag that started in the table (Java's <c>processMouseMotionEvent</c>; <c>MOUSE_DRAGGED</c> is the
    /// <see cref="MouseEventArgs.Button"/> being pressed during <see cref="Control.OnMouseMove"/>).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        var dragging = e.Button != MouseButtons.None;
        if (!dragging)
        {
            base.OnMouseMove(e);
            return;
        }

        if (!pressedInTable)
        {
            wasDragged = false;
            return;     //  Pretend it did not originate in the table.
        }

        wasDragged = true;

        if (GetShowTotals())
        {
            //  Check if we are over the total row
            var totalRow = Rows.Count - 1;
            if (totalRow == RowAtPoint(e.Location))
            {
                return;     //  Mouse is being dragged over the total row. Ignore it.
            }
        }

        //  Java forces the selection interval to the lead row here while dragging in single-selection mode; a DataGridView
        //  does not extend a row selection on drag, so there is nothing to reset (documented gap).

        base.OnMouseMove(e);
    }

    /// <summary>Repaints the parent when the table gains the focus (Java's focus-gained adapter).</summary>
    /// <param name="e">the event.</param>
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        Parent?.Invalidate();
    }

    /// <summary>Repaints the parent when the table loses the focus (Java's focus-lost adapter).</summary>
    /// <param name="e">the event.</param>
    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        Parent?.Invalidate();
    }

    /// <summary>Prevents editing of the cells Java declared non-editable (Java's overridden <c>isCellEditable</c> is the
    /// grid's edit veto).</summary>
    /// <param name="e">the event.</param>
    protected override void OnCellBeginEdit(DataGridViewCellCancelEventArgs e)
    {
        base.OnCellBeginEdit(e);
        if (e.RowIndex >= 0 && e.ColumnIndex >= 0
            && !IsCellEditable(e.RowIndex, ConvertColumnIndexToView(e.ColumnIndex)))
        {
            e.Cancel = true;
        }
    }

    /// <summary>
    /// Resolves Java's <c>InputMap</c>/<c>ActionMap</c> key bindings (Java's constructor and <c>config_table</c>).
    /// </summary>
    /// <param name="msg">the message.</param>
    /// <param name="keyData">the pressed keys.</param>
    /// <returns>whether the key was handled.</returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (ProcessMiniTableKey(keyData))
        {
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>
    /// Applies the Java key bindings for one key stroke and reports whether it was consumed.
    /// </summary>
    /// <param name="keyData">the pressed keys.</param>
    /// <returns>whether the key was handled.</returns>
    private bool ProcessMiniTableKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        var control = (keyData & Keys.Control) == Keys.Control;
        var shift = (keyData & Keys.Shift) == Keys.Shift;

        switch (key)
        {
            case Keys.Space:
                if (control && shift)
                {
                    DoToggleBySelection();      //  ctrl shift SPACE
                }
                else if (control)
                {
                    DoToggleID();               //  ctrl SPACE
                }
                else
                {
                    DoMatchIdToSelection();     //  SPACE
                }

                return true;

            case Keys.Left:
            case Keys.Right:
            case Keys.NumPad4:
            case Keys.NumPad6:
                //  Disable column selections ("doNothing").
                DoNothing();
                return true;

            case Keys.Tab:
                if (shift)
                {
                    DoSelectRowUp();            //  shift TAB moves to the previous row
                }
                else
                {
                    DoSelectRowDown();          //  TAB moves to the next row
                }

                return true;

            case Keys.Up:
            case Keys.NumPad8:
                if (IsMultiSelection() && control && shift)
                {
                    DoAddRowUp();
                }
                else if (IsMultiSelection() && control)
                {
                    DoChangeLeadUp();
                }
                else if (IsMultiSelection() && shift)
                {
                    DoAddRowUpExtend();
                }
                else
                {
                    DoSelectRowUp();
                }

                return true;

            case Keys.Down:
            case Keys.NumPad2:
                if (IsMultiSelection() && control && shift)
                {
                    DoAddRowDown();
                }
                else if (IsMultiSelection() && control)
                {
                    DoChangeLeadDown();
                }
                else if (IsMultiSelection() && shift)
                {
                    DoAddRowDownExtend();
                }
                else
                {
                    DoSelectRowDown();
                }

                return true;

            case Keys.A:
                if (control)
                {
                    if (IsMultiSelection())
                    {
                        DoSelectAll();          //  ctrl A selects all in multi-selection mode
                    }
                    else
                    {
                        DoNothing();            //  ctrl A does nothing in single-selection mode
                    }

                    return true;
                }

                break;

            case Keys.Enter:
                if (!IsMultiSelection())
                {
                    DoNothing();                //  ENTER is ignored in single-selection mode
                    return true;
                }

                //  Multi-selection: the child class decides, so the default grid behaviour is left alone.
                break;
        }

        return false;
    }

    /// <summary>
    /// Paints the 1-pixel frame Java's <c>MiniTable.prepareRenderer</c> drew around the lead row: the top and bottom edge of
    /// every cell in the lead row, the left edge of its first cell and the right edge of its last cell, in the mandatory-field
    /// colour (Java's <c>MatteBorder</c> around the lead cell, <c>AdempierePLAF.getFieldBackground_Mandatory()</c>).
    /// </summary>
    /// <param name="sender">the grid.</param>
    /// <param name="e">the cell-painting event.</param>
    private void OnCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        _ = sender;
        if (e.Graphics is null || e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        if (e.RowIndex != GetLeadSelectionIndex())
        {
            return;
        }

        var bounds = e.CellBounds;
        if (bounds.Width <= 1 || bounds.Height <= 1)
        {
            return;
        }

        //  Java: c = super.prepareRenderer(...); the background was already set, then the compound border drew the frame.
        e.PaintBackground(bounds, true);
        var borderColor = AdempierePLAF.GetFieldBackground_Mandatory();
        using (var pen = new Pen(borderColor))
        {
            e.Graphics.DrawLine(pen, bounds.Left, bounds.Top, bounds.Right - 1, bounds.Top);
            e.Graphics.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right - 1, bounds.Bottom - 1);
            if (e.ColumnIndex == 0)
            {
                e.Graphics.DrawLine(pen, bounds.Left, bounds.Top, bounds.Left, bounds.Bottom - 1);
            }

            if (e.ColumnIndex == Columns.Count - 1)
            {
                e.Graphics.DrawLine(pen, bounds.Right - 1, bounds.Top, bounds.Right - 1, bounds.Bottom - 1);
            }
        }

        e.PaintContent(bounds);
        e.Handled = true;
    }

    /// <summary>
    /// Whether a column may be sorted by the header click. Java skipped the sort when the column renderer's
    /// <c>"SortColumn"</c> client property was false; <see cref="IDColumnRenderer"/> and <see cref="CheckRenderer"/> set it to
    /// false, so their columns are not sortable (the port has no renderer instance on the column, so the registered
    /// renderer type decides).
    /// </summary>
    /// <param name="column">the column.</param>
    /// <returns>whether the column is sortable.</returns>
    protected override bool IsColumnSortable(DataGridViewColumn column)
        => GetColumnRenderer(column.Index) is not (IDColumnRenderer or CheckRenderer) && base.IsColumnSortable(column);

    /// <summary>Returns the model index of the lead row, or -1 (Java's <c>getLeadSelectionIndex</c>).</summary>
    /// <returns>the index.</returns>
    private int GetLeadSelectionIndex() => CurrentRow?.Index ?? -1;

    /// <summary>Returns the indices of the selected rows (Java's <c>getSelectedRows</c>).</summary>
    /// <returns>the view row indices.</returns>
    private int[] GetSelectedRowIndices()
    {
        var selected = SelectedRows;
        var indices = new int[selected.Count];
        for (var i = 0; i < selected.Count; i++)
        {
            indices[i] = selected[i].Index;
        }

        return indices;
    }

    /// <summary>Whether a row is selected (Java's <c>isRowSelected</c>).</summary>
    /// <param name="row">the view row.</param>
    /// <returns>the flag.</returns>
    private bool IsRowSelected(int row) => row >= 0 && row < Rows.Count && Rows[row].Selected;

    /// <summary>Selects a row (Java's <c>ListSelectionModel.addSelectionInterval</c>).</summary>
    /// <param name="row">the view row.</param>
    private void SelectRow(int row)
    {
        if (row >= 0 && row < Rows.Count)
        {
            Rows[row].Selected = true;
        }
    }

    /// <summary>Unselects a row (Java's <c>ListSelectionModel.removeSelectionInterval</c>).</summary>
    /// <param name="row">the view row.</param>
    private void UnselectRow(int row)
    {
        if (row < 0 || row >= Rows.Count)
        {
            return;
        }

        try
        {
            Rows[row].Selected = false;
        }
        catch (InvalidOperationException)
        {
            //  A DataGridView in full-row mode has no unselected current row; Java's lead/selection split has no
            //  counterpart here (documented gap).
        }
    }

    /// <summary>
    /// Selects a range the way Java's <c>JTable.changeSelection(row, column, toggle, extend)</c> did.
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    /// <param name="toggle">whether the row's selection is toggled.</param>
    /// <param name="extend">whether the selection is extended from the lead row.</param>
    private void ChangeSelection(int row, int column, bool toggle, bool extend)
    {
        if (row < 0 || row >= Rows.Count)
        {
            return;
        }

        var viewColumn = Math.Max(0, Math.Min(column, Columns.Count - 1));
        var modelColumn = ConvertColumnIndexToModel(viewColumn);

        if (extend)
        {
            var lead = GetLeadSelectionIndex();
            CurrentCell = Rows[row].Cells[modelColumn];
            if (lead >= 0)
            {
                var low = Math.Min(lead, row);
                var high = Math.Max(lead, row);
                for (var selectedRow = low; selectedRow <= high; selectedRow++)
                {
                    SelectRow(selectedRow);
                }
            }

            return;
        }

        if (toggle)
        {
            Rows[row].Selected = !Rows[row].Selected;
            CurrentCell = Rows[row].Cells[modelColumn];
            return;
        }

        ClearSelection();
        SelectRow(row);
        CurrentCell = Rows[row].Cells[modelColumn];
    }

    /// <summary>
    /// Scrolls a cell into view (Java's <c>getCellRect</c>/<c>scrollRectToVisible</c>).
    /// </summary>
    /// <param name="row">the view row.</param>
    /// <param name="column">the view column.</param>
    private void ScrollCellToVisible(int row, int column)
    {
        if (row < 0 || row >= Rows.Count || Columns.Count == 0)
        {
            return;
        }

        var modelColumn = ConvertColumnIndexToModel(Math.Max(0, Math.Min(column, Columns.Count - 1)));
        var cellRect = GetCellDisplayRectangle(modelColumn, row, false);
        if (cellRect.IsEmpty || !ClientRectangle.Contains(cellRect))
        {
            try
            {
                FirstDisplayedScrollingRowIndex = row;
            }
            catch (InvalidOperationException)
            {
                //  The grid has no displayed rows yet; Java's scrollRectToVisible is a no-op in that case too.
            }
        }
    }

    /// <summary>Maps a point to a row index, or -1 (Java's <c>JTable.rowAtPoint</c>).</summary>
    /// <param name="point">the point.</param>
    /// <returns>the row index, or -1.</returns>
    private int RowAtPoint(Point point)
    {
        try
        {
            return HitTest(point.X, point.Y).RowIndex;
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }

    /// <summary>Maps a point to a view column index, or -1 (Java's <c>JTable.columnAtPoint</c>).</summary>
    /// <param name="point">the point.</param>
    /// <returns>the view column index, or -1.</returns>
    private int ColumnAtPoint(Point point)
    {
        try
        {
            var columnIndex = HitTest(point.X, point.Y).ColumnIndex;
            return columnIndex < 0 ? -1 : ConvertColumnIndexToView(columnIndex);
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }

    /// <summary>Whether the event is a popup trigger (Java's <c>MouseEvent.isPopupTrigger</c>).</summary>
    /// <param name="e">the mouse event.</param>
    /// <returns>the flag.</returns>
    private static bool IsPopupTrigger(MouseEventArgs e) => e.Button == MouseButtons.Right;

    /// <summary>Resets the mouse-press state (Java's trailing reset in <c>processMouseEvent</c>).</summary>
    private void ResetPressState()
    {
        pressedInTable = false;
        pressedRow = -1;
        pressedColumn = -1;
        wasDragged = false;
    }

    /// <summary>Sets the grid's grid-line visibility (Java's <c>JTable.setShowGrid</c>; there is no such member on
    /// <see cref="CTable"/>).</summary>
    /// <param name="show">the flag.</param>
    private void SetShowGrid(bool show)
        => CellBorderStyle = show ? DataGridViewCellBorderStyle.Single : DataGridViewCellBorderStyle.None;

    /// <summary>Java's <c>JTable.setIntercellSpacing</c>: a <see cref="DataGridView"/> has no intercell spacing, only
    /// cell margins and borders, so the call is a documented no-op.</summary>
    /// <param name="spacing">the spacing.</param>
    private void SetIntercellSpacing(Size spacing)
    {
        _ = spacing;
        //  No WinForms counterpart: cells touch each other unless a border/margin is set.
    }

    /// <summary>Stores a column's ported renderer and applies its centre alignment (Java's
    /// <c>TableColumn.setCellRenderer</c>).</summary>
    /// <param name="modelIndex">the model column index.</param>
    /// <param name="renderer">the renderer.</param>
    private void SetCellRenderer(int modelIndex, IDataGridViewCellRenderer renderer)
    {
        m_cellRenderers[modelIndex] = renderer;
        if (modelIndex >= 0 && modelIndex < Columns.Count && renderer is IDataGridViewCellRendererComponent component)
        {
            base.SetCellRenderer(Columns[modelIndex], component);
        }

        if (renderer is IDColumnRenderer or CheckRenderer)
        {
            SetCellAlignment(modelIndex, DataGridViewContentAlignment.MiddleCenter);
        }
    }

    /// <summary>Stores a column's ported header renderer (Java's <c>TableColumn.setHeaderRenderer</c>).</summary>
    /// <param name="modelIndex">the model column index.</param>
    /// <param name="renderer">the header renderer.</param>
    private void SetHeaderRenderer(int modelIndex, IDataGridViewCellRenderer renderer)
    {
        if (modelIndex >= 0 && modelIndex < Columns.Count && renderer is IDataGridViewCellRendererComponent component)
        {
            base.SetHeaderRenderer(Columns[modelIndex], component);
        }
    }

    /// <summary>Stores a column's ported editor (Java's <c>TableColumn.setCellEditor</c>).</summary>
    /// <param name="modelIndex">the model column index.</param>
    /// <param name="editor">the editor.</param>
    private void SetCellEditor(int modelIndex, IDataGridViewCellEditor editor)
        => m_cellEditors[modelIndex] = editor;

    /// <summary>Sets a column's cell alignment (Java's <c>VCellRenderer</c> alignment).</summary>
    /// <param name="modelIndex">the model column index.</param>
    /// <param name="alignment">the alignment.</param>
    private void SetCellAlignment(int modelIndex, DataGridViewContentAlignment alignment)
    {
        if (modelIndex >= 0 && modelIndex < Columns.Count)
        {
            Columns[modelIndex].DefaultCellStyle.Alignment = alignment;
        }
    }

    /// <summary>Sets a column's header alignment (the part of Java's <c>VHeaderRenderer</c> that maps to a
    /// <see cref="DataGridViewColumn"/>; its sort arrow and select-all check box are gaps).</summary>
    /// <param name="modelIndex">the model column index.</param>
    /// <param name="alignment">the alignment.</param>
    private void SetHeaderAlignment(int modelIndex, DataGridViewContentAlignment alignment)
    {
        if (modelIndex >= 0 && modelIndex < Columns.Count)
        {
            Columns[modelIndex].HeaderCell.Style.Alignment = alignment;
        }
    }

    /// <summary>Returns the ported renderer registered for a view column, or <see langword="null"/>.</summary>
    /// <param name="column">the view column index.</param>
    /// <returns>the renderer, or <see langword="null"/>.</returns>
    private IDataGridViewCellRenderer? GetColumnRenderer(int column)
    {
        var modelColumn = ConvertColumnIndexToModel(column);
        return m_cellRenderers.TryGetValue(modelColumn, out var renderer) ? renderer : null;
    }

    /// <summary>Returns the ported editor registered for a view column, or <see langword="null"/>.</summary>
    /// <param name="column">the view column index.</param>
    /// <returns>the editor, or <see langword="null"/>.</returns>
    private IDataGridViewCellEditor? GetColumnEditor(int column)
    {
        var modelColumn = ConvertColumnIndexToModel(column);
        return m_cellEditors.TryGetValue(modelColumn, out var editor) ? editor : null;
    }

    /// <summary>
    /// Maps a column class/display type to the CLR type the grid should parse and format (Java's
    /// <c>MiniCellEditor</c>/<c>VCellRenderer</c> knew the value type themselves).
    /// </summary>
    /// <param name="c">the column class.</param>
    /// <param name="displayType">the display type.</param>
    /// <returns>the value type, or <see langword="null"/> to leave the grid's default.</returns>
    private static Type? GetColumnValueType(Type? c, int displayType)
    {
        if (c == typeof(IDColumn) || c == typeof(KeyNamePair))
        {
            return null;
        }

        if (c is not null
            && (c == typeof(bool) || c == typeof(DateTime) || c == typeof(decimal) || c == typeof(double)
                || c == typeof(int) || c == typeof(string)))
        {
            return c;
        }

        if (displayType <= 0)
        {
            return null;
        }

        var mapped = DisplayType.GetClass(displayType, true);
        return mapped == typeof(object) ? null : mapped;
    }
}