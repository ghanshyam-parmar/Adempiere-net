using Adempiere.Plaf;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Model-independent enhanced table: column sizing and packing, click-to-sort, hidden-column support, the column-control
/// button and the key-column contract. Port of <c>org.compiere.swing.CTable</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JTable</c> over a <c>DefaultTableModel</c>. The port derives from <see cref="DataGridView"/> and
/// keeps the same behaviour: the key column, the "selected key/value" accessors, column auto-sizing and packing, the
/// click-to-sort with the ascending/descending toggle and selection restore, the hidden-column attribute save/restore, and ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â
/// new in this revision ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â the column-control button with its visibility menu and the hierarchy listener that (re)configures
/// it.</para>
/// <para><b>The Java grid design is authoritative.</b> The table reproduces Java's construction and painting: the
/// look-and-feel font (the Visual Studio light theme's <c>UIManager</c> font, 12 pt), the row-height rule
/// <c>setRowHeight(getFont().getSize() + 8)</c> re-applied when the font changes (Java's <c>setFont</c> override), the
/// even-row <c>prepareRenderer</c> background, and the per-column cell/header renderers Java installed from
/// <c>GridController.setupVTable</c>/<c>MiniTable.setColumnClass</c>.</para>
/// <para><b>DPI note for the row height.</b> Java's <c>getFont().getSize()</c> is the font's point size, which under
/// Java's 96-DPI rendering is 1:1 with the pixel height of a 12 pt logical font. This WinForms process runs DPI-scaled, so
/// the same 12 pt font has <see cref="Font.Height"/> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â°Ãƒâ€¹Ã¢â‚¬Â  32 px here and a literal <c>(int)Font.Size + 8</c> would clip the
/// text. The Java rule is therefore expressed in pixels as <see cref="Font.Height"/> + 8 in
/// <see cref="ApplyJavaRowHeight"/> (ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â°Ãƒâ€¹Ã¢â‚¬Â  40 px at 200% DPI), and it is re-applied in <see cref="OnFontChanged"/>, exactly
/// where Java's <c>setFont</c> re-applied it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>TableModel</c>/<c>DefaultTableModel</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ the grid's own rows/cells; <c>getValueAt(row, col)</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢
/// <c>Rows[row].Cells[col].Value</c>.</item>
/// <item><c>TableColumn</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="DataGridViewColumn"/>; <c>setPreferredWidth</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="DataGridViewColumn.Width"/>;
/// <c>getMinWidth</c>/<c>getMaxWidth</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="DataGridViewColumn.MinimumWidth"/> (WinForms has no per-column
/// maximum width).</item>
/// <item><c>TableCellRenderer</c>/<c>TableCellEditor</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ the port's <see cref="IDataGridViewCellRenderer"/>/
/// <see cref="IDataGridViewCellEditor"/> contracts plus <see cref="DataGridViewCell.Style"/>; hiding a column saves the
/// original style/width and installs the <see cref="TableCellNone"/> placeholder, as Java does with its cell editor and
/// renderer.</item>
/// <item><c>AUTO_RESIZE_OFF</c> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="DataGridViewAutoSizeColumnsMode.None"/>; <c>setColumnSelectionAllowed(false)</c>
/// and the multiple-interval selection ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ <see cref="DataGridView.SelectionMode"/>.</item>
/// <item>Java sorts the model's data vector in place with <see cref="MSort"/>; an unbound <see cref="DataGridView"/> cannot be
/// re-sorted in place, so the port captures the row values, sorts the row order with the same <see cref="MSort"/> comparer,
/// and rebuilds the rows ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â same result, same toggle/selection behaviour. The method is <c>virtual</c> because the ported
/// <see cref="Compiere.Grid.VTable"/> sorts its tab's <c>GridTable</c> instead of its own rows.</item>
/// <item><b>Cell/renderer pipeline.</b> Java's <c>TableColumn.setCellRenderer</c>/<c>setHeaderRenderer</c> have no WinForms
/// install point (a cell is painted by its cell template). The port keeps the renderers in per-column registries
/// (<see cref="SetCellRenderer"/>/<see cref="SetHeaderRenderer"/>) and drives them from the grid events:
/// <see cref="DataGridView.CellFormatting"/> calls the cell renderer's Java
/// <c>getTableCellRendererComponent</c> and copies its text, alignment and colours into the cell style, then applies
/// <see cref="PrepareRenderer"/> (Java's zebra decision). A nested header cell calls the header renderer's component and
/// paints its text, sort arrow and select-all check box. Selected rows keep the Java background because the computed colour
/// is written to <see cref="DataGridViewCellStyle.SelectionBackColor"/> as well.</item>
/// <item><b>Column control.</b> Java's <c>JXTable</c>-style control is a button installed in the enclosing
/// <c>JScrollPane</c>'s <c>UPPER_TRAILING_CORNER</c>. A <see cref="DataGridView"/> has no scroll-pane corner, so the port
/// installs the ported <see cref="CColumnControlButton"/> as a child of the parent <see cref="CScrollPane"/> ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â the port's
/// <c>JScrollPane</c> counterpart ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â anchored to its top-right corner. The button's popup toggles column visibility through
/// <see cref="IsColumnVisible"/>/<see cref="SetColumnVisibility"/>; see <see cref="ConfigureColumnControl"/> for the exact
/// condition. Java's <c>setVerticalScrollBarPolicy(ALWAYS)</c> side effect has no counterpart: the ported
/// <see cref="CScrollPane"/> fixes its policies at construction, so only the corner host is installed.</item>
/// <item><b>Column-control icon.</b> SwingX's painted <c>org.jdesktop.swingx.icon.ColumnControlIcon</c> is not ported; the
/// default control gets the Font Awesome <c>fa-table-columns</c> glyph through <c>Compiere.Apps.AIcon</c> (the client's
/// icon idiom). When the font is unavailable <see cref="CColumnControlButton"/> accepts a <see langword="null"/> image and
/// renders a glyph-less button, so the control keeps working.</item>
/// <item><b>Hierarchy listener.</b> Java's <c>HierarchyListener</c> only reacts to <c>PARENT_CHANGED</c>; the port's
/// substitute is <see cref="Control.ParentChanged"/> (see <see cref="CreateHierarchyListener"/>/
/// <see cref="HierarchyChanged"/>). The event argument type <see cref="HierarchyEventArgs"/> carries the same
/// <see cref="HierarchyChangeFlags"/>.</item>
/// <item><b>Mouse listener.</b> Java attaches <c>CTableMouseListener</c> to the table header; its <c>mousePressed</c>/
/// <c>mouseReleased</c> cache the header's resizing column, <c>mouseClicked</c> packs the column on a double click in the
/// resize region or sorts otherwise, and <c>mouseExited</c>/<c>mouseDragged</c> uncache. A WinForms grid has no resizing
/// column property on its header, so the port detects the resize region with <see cref="DataGridView.HitTest"/> and the
/// column's right edge, caches the column there, and exposes the same Java-named methods
/// (<see cref="MousePressed"/>, <see cref="MouseReleased"/>, <see cref="MouseClicked"/>, <see cref="MouseDragged"/>,
/// <see cref="MouseEntered"/>, <see cref="MouseExited"/>). The resize <i>cursor</i> itself is native: a
/// <see cref="DataGridView"/> shows the split cursor over a resizable column border without help from this class.</item>
/// <item><b>"SortColumn" renderer property.</b> Java reads it from the column's <c>DefaultTableCellRenderer</c> and skips
/// sorting for the mini-grid's check/ID columns. The port's renderer contract is a marker interface and the
/// <see cref="DataGridView"/> paints cells itself, so there is no renderer instance to query; the port reads the same hint
/// from <see cref="DataGridViewColumn.Tag"/> (a <see cref="bool"/>, or the rendering <see cref="Control"/> that carries the
/// <see cref="ClientProperties"/> "SortColumn" entry) in <see cref="IsColumnSortable"/>. The ported
/// <see cref="Compiere.MiniGrid.CheckRenderer"/>/<c>IDColumnRenderer</c> keep the property on their rendering control, but
/// those controls are not installed as the grid's renderers, so a mini table's check/ID columns are sorted like any other
/// column unless a host sets the tag ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â reported as a remaining gap.</item>
/// <item><b>Action map.</b> Java's <c>VTable</c> registers its "Size All Column" action in <c>JTable.getActionMap()</c>, from
/// where <see cref="CColumnControlButton"/> collects the additional popup entries. A WinForms control has no action map, so
/// the port keeps one explicitly (<see cref="PutAction"/>/<see cref="GetAction"/>/<see cref="GetActionMapKeys"/>) and the
/// default column-control button reads it through the nested <c>TableColumnControlButton</c> subclass.</item>
/// </list>
/// </remarks>
public class CTable : DataGridView
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 975975420639030844L;

    /// <summary>Last model index sorted (Java <c>p_lastSortIndex</c>).</summary>
    protected int p_lastSortIndex = -1;

    /// <summary>Sort direction (Java <c>p_asc</c>).</summary>
    protected bool p_asc = true;

    /// <summary>Model index of the key column (Java <c>p_keyColumnIndex</c>).</summary>
    protected int p_keyColumnIndex = -1;

    /// <summary>Whether a sort is in progress (Java <c>sorting</c>).</summary>
    protected bool sorting;

    /// <summary>Sizing: slack that makes sure the content fits (Java <c>SLACK</c>).</summary>
    private const int SLACK = 15;

    /// <summary>Sizing: maximum width in points (Java <c>MAXSIZE</c>).</summary>
    private const int MAXSIZE = 250;

    /// <summary>The glyph of the default column-control icon (Font Awesome <c>fa-table-columns</c>).</summary>
    private const char ColumnControlGlyph = '\uf0db';

    private static readonly CLogger log = CLogger.GetCLogger(typeof(CTable));

    /// <summary>Whether the column control is visible (Java <c>columnControlVisible</c>).</summary>
    private bool m_columnControlVisible;

    /// <summary>The column control component, lazily created (Java <c>columnControlButton</c>).</summary>
    private Control? m_columnControlButton;

    /// <summary>The scroll pane the column control is installed in (the port's <c>JScrollPane</c> corner host).</summary>
    private CScrollPane? m_columnControlHost;

    /// <summary>The column cached as being resized (Java <c>CTableMouseListener.cachedResizingColumn</c>).</summary>
    private DataGridViewColumn? m_cachedResizingColumn;

    /// <summary>The hidden columns (Java <c>hiddenColumns</c>).</summary>
    private readonly List<DataGridViewColumn> hiddenColumns = new();

    /// <summary>The saved attributes of hidden columns (Java <c>columnAttributesMap</c>).</summary>
    private readonly Dictionary<DataGridViewColumn, ColumnAttributes> columnAttributesMap = new();

    /// <summary>
    /// The table action map (port-only substitute for <c>JTable.getActionMap()</c>): the column-control button reads the
    /// <c>"column."</c>-keyed entries from it.
    /// </summary>
    private readonly Dictionary<object, CColumnControlButton.ColumnControlAction> m_actionMap = new();

    /// <summary>The cell renderers installed per column (Java <c>TableColumn.setCellRenderer</c>).</summary>
    private readonly Dictionary<DataGridViewColumn, IDataGridViewCellRendererComponent> m_cellRenderers = new();

    /// <summary>The header renderers installed per column (Java <c>TableColumn.setHeaderRenderer</c>).</summary>
    private readonly Dictionary<DataGridViewColumn, IDataGridViewCellRendererComponent> m_columnHeaderRenderers = new();

    /// <summary>The glyph a rendered check box shows (port substitute for the renderer's Swing check-box control).</summary>
    private const string RenderedCheckGlyph = "X";

    /// <summary>Creates the table (Java <c>CTable()</c>).</summary>
    public CTable()
    {
        UIManager.ApplyControlDefaults(this);
        AutoGenerateColumns = false;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToOrderColumns = true;
        RowHeadersVisible = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        MultiSelect = true;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        //	Java: setSurrendersFocusOnKeystroke(true) ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â WinForms does this with EditOnKeystrokeOrF2.

        //	Java: setRowHeight(getFont().getSize() + 8); setFont() re-applies it (see ApplyJavaRowHeight/OnFontChanged).
        //	Java (Metal JTable): the table background, 1 px grid lines in the control shadow and a header as tall as the font plus its
        //	margins. The colours come from the theme (AdempierePLAF) so every ported grid - VTable, MiniTable, dialogs - uses the same
        //	style instead of WinForms' gray application background / 3D header defaults.
        BackgroundColor = global::Adempiere.Plaf.AdempierePLAF.GetTableBackground();
        GridColor = global::Adempiere.Plaf.AdempierePLAF.GetTableLine();
        CellBorderStyle = DataGridViewCellBorderStyle.Single;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        //	Theme header colours (same values UIManager.ApplyControlDefaults reads: control / controlText). Setting them on the
        //	grid as well keeps the header text painted by the DataGridView: with only the UI-defaults assignment the header band
        //	came up theme-coloured but the column titles were not drawn on screen.
        ColumnHeadersDefaultCellStyle.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetTableHeaderBackground();
        ColumnHeadersDefaultCellStyle.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        EnableHeadersVisualStyles = false;
        //	Java's cell renderers are driven through JTable.prepareRenderer; the port's equivalent hook is CellFormatting.
        CellFormatting += HandleCellFormatting;

        //	Java: setColumnControlVisible(true); addHierarchyListener(createHierarchyListener()).
        SetColumnControlVisible(true);
        var hierarchyListener = CreateHierarchyListener();
        ParentChanged += (_, _) => hierarchyListener(this, new HierarchyEventArgs(HierarchyChangeFlags.ParentChanged));

        //	Java's CTableMouseListener is attached to the table header. The WinForms header events report cell-relative
        //	coordinates, while the Java mouse methods take table coordinates, so the header events are converted and routed
        //	to the same Java-named methods; the grid-level press/release/move/enter/leave events drive the cache as well.
        ColumnHeaderMouseClick += (_, e) => MouseClicked(ToTableMouseArgs(e));
        ColumnHeaderMouseDoubleClick += (_, e) => MouseClicked(ToTableMouseArgs(e));
        MouseDown += (_, e) => MousePressed(e);
        MouseUp += (_, e) => MouseReleased(e);
        MouseMove += (_, e) =>
        {
            if (e.Button != MouseButtons.None)
            {
                MouseDragged(e);
            }
        };
        MouseEnter += (_, e) => MouseEntered(e);
        MouseLeave += (_, e) => MouseExited(e);

    }

    /// <summary>
    /// Applies Java's row-height rule <c>setRowHeight(getFont().getSize() + 8)</c> in pixel terms:
    /// <see cref="Font.Height"/> + 8 (Java's point size is 1:1 with the pixel height only at 96 DPI ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â see the class
    /// remarks). Rows are added from <see cref="DataGridView.RowTemplate"/>, so setting its height is what Java's
    /// <c>setRowHeight</c> did for every row; existing rows of an unbound grid are updated as well.
    /// </summary>
    protected void ApplyJavaRowHeight()
    {
        if (IsDisposed || RowTemplate is null)
        {
            return;
        }

        var height = Font.Height + 8;
        RowTemplate.Height = height;

        //	A virtual-mode grid keeps its rows shared (their properties cannot be assigned), and derives every row height
        //	from the template, so the template assignment above is the complete Java rule there.
        if (VirtualMode)
        {
            return;
        }

        foreach (DataGridViewRow row in Rows)
        {
            if (!row.IsNewRow)
            {
                row.Height = height;
            }
        }
    }

    /// <summary>
    /// Re-applies the Java row height when the font changes (Java <c>setFont</c> calls
    /// <c>setRowHeight(getFont().getSize() + 8)</c> right after <c>super.setFont</c>).

    /// </summary>
    /// <param name="e">the event arguments.</param>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyJavaRowHeight();
    }

    /// <summary>
    /// Builds the listener that (re)configures the column control when the table's parent changes (Java
    /// <c>createHierarchyListener</c>). The returned handler is wired to <see cref="Control.ParentChanged"/> in the
    /// constructor; <see cref="HierarchyChangeFlags.ParentChanged"/> is the only change Java reacts to.
    /// </summary>
    /// <returns>the hierarchy listener.</returns>
    protected virtual EventHandler<HierarchyEventArgs> CreateHierarchyListener()
        => (_, e) => HierarchyChanged(e);

    /// <summary>
    /// Handles a hierarchy change: reconfigures the column control when the parent changed (Java <c>hierarchyChanged</c>).
    /// </summary>
    /// <param name="e">the hierarchy event.</param>
    public void HierarchyChanged(HierarchyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if ((e.ChangeFlags & HierarchyChangeFlags.ParentChanged) != 0)
        {
            ConfigureColumnControl();
        }
    }

    /// <summary>Sets the model index of the key column; 0 is used when unset (Java <c>setKeyColumnIndex</c>).</summary>
    /// <param name="keyColumnIndex">the model index.</param>
    public void SetKeyColumnIndex(int keyColumnIndex) => p_keyColumnIndex = keyColumnIndex;

    /// <summary>The model index of the key column (Java <c>getKeyColumnIndex</c>).</summary>
    /// <returns>the index.</returns>
    public int GetKeyColumnIndex() => p_keyColumnIndex == -1 ? 0 : p_keyColumnIndex;

    /// <summary>The key-column value of the selected row, or <see langword="null"/> (Java <c>getSelectedKeyColumnValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? GetSelectedKeyColumnValue()
    {
        var row = CurrentRow;
        if (row is not null && p_keyColumnIndex != -1 && p_keyColumnIndex < row.Cells.Count)
        {
            return row.Cells[p_keyColumnIndex].Value;
        }

        return null;
    }

    /// <summary>The value of the selected cell, or <see langword="null"/> (Java <c>getSelectedValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? GetSelectedValue()
    {
        var cell = CurrentCell;
        return cell?.Value;
    }

    /// <summary>Stops editing and moves the focus on (Java <c>stopEditor</c>).</summary>
    /// <param name="saveValue">whether the edited value is committed.</param>
    public void StopEditor(bool saveValue)
    {
        if (saveValue)
        {
            EndEdit();
        }
        else
        {
            CancelEdit();
        }

        //	Change the focus to the next control (Java: transferFocus()).
        Parent?.SelectNextControl(this, true, true, true, true);
    }

    /// <summary>
    /// Sizes the columns to their header and first rows' content (Java <c>autoSize(boolean)</c>).
    /// </summary>
    /// <param name="useColumnIdentifier">when <see langword="true"/>, columns without an identifier or not displayed are
    /// skipped, as Java's <c>getIdentifier() == null || getMaxWidth() == 0 || identifier.length() == 0</c> test does.</param>
    /// <remarks>
    /// <b>Documented deviation:</b> WinForms has no per-column maximum width, so Java's <c>getMaxWidth() == 0</c> test for
    /// "not displayed" is expressed as <see cref="DataGridViewColumn.Visible"/>; the identifier is
    /// <see cref="DataGridViewColumn.Name"/>, falling back to <see cref="DataGridViewColumn.DataPropertyName"/>.
    /// </remarks>
    public new void AutoSize(bool useColumnIdentifier)
    {
        foreach (DataGridViewColumn column in Columns)
        {
            if (useColumnIdentifier && (string.IsNullOrEmpty(GetColumnIdentifier(column)) || !column.Visible))
            {
                continue;
            }

            column.Width = MeasureColumn(column);
        }
    }

    /// <summary>The identifier Java's sizing tests use (<c>TableColumn.getIdentifier()</c>).</summary>
    /// <param name="column">the column.</param>
    /// <returns>the identifier, possibly empty.</returns>
    private static string GetColumnIdentifier(DataGridViewColumn column)
        => !string.IsNullOrEmpty(column.Name) ? column.Name : column.DataPropertyName;

    /// <summary>Sizes one column to its header and first rows' content (Java <c>packColumn</c>).</summary>
    /// <param name="column">the column.</param>
    public void PackColumn(DataGridViewColumn? column)
    {
        if (column is null)
        {
            return;
        }

        column.Width = MeasureColumn(column);
    }

    /// <summary>
    /// Measures the width a column needs: the header plus the widest of the first 20 rows, plus slack, capped at
    /// <see cref="MAXSIZE"/> (Java's sizing loop).
    /// </summary>
    /// <param name="column">the column.</param>
    /// <returns>the width.</returns>
    private int MeasureColumn(DataGridViewColumn column)
    {
        var width = 0;
        try
        {
            width = TextRenderer.MeasureText(column.HeaderText, Font).Width;
            var maxRow = Math.Min(20, Rows.Count);
            for (var row = 0; row < maxRow; row++)
            {
                var value = Rows[row].Cells[column.Index].FormattedValue?.ToString() ?? string.Empty;
                width = Math.Max(width, TextRenderer.MeasureText(value, Font).Width);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentOutOfRangeException)
        {
            log.Severe(column.Name + ": " + exception.Message);
        }

        //	Width not greater than MAXSIZE.
        return Math.Min(MAXSIZE, width + SLACK);
    }

    /// <summary>
    /// Sorts by a model column, toggling the direction when the same column is sorted again and restoring the selection by
    /// key value (Java <c>sort(int)</c>).
    /// </summary>
    /// <param name="modelColumnIndex">the column index.</param>
    protected virtual void Sort(int modelColumnIndex)
    {
        var rows = Rows.Count;
        if (rows == 0 || modelColumnIndex < 0 || modelColumnIndex >= Columns.Count)
        {
            return;
        }

        sorting = true;

        //	Another column starts ascending; the same column toggles.
        p_asc = modelColumnIndex != p_lastSortIndex || !p_asc;
        p_lastSortIndex = modelColumnIndex;
        //
        log.Config("#" + modelColumnIndex + " - rows=" + rows + ", asc=" + p_asc);

        //	Selection: remember the key value so it can be restored.
        object? selected = null;
        var selCol = p_keyColumnIndex == -1 ? 0 : p_keyColumnIndex;
        var selRow = CurrentRow?.Index ?? -1;
        if (selRow >= 0 && selCol < Rows[selRow].Cells.Count)
        {
            selected = Rows[selRow].Cells[selCol].Value;
        }

        //	Prepare the sorting comparer (Java's MSort).
        var sort = new MSort(0, null);
        sort.SetSortAsc(p_asc);

        //	Capture the row order, sort it, then rebuild the rows (an unbound grid cannot be sorted in place).
        var order = new List<(int Index, object? Key)>(rows);
        for (var row = 0; row < rows; row++)
        {
            order.Add((row, Rows[row].Cells[modelColumnIndex].Value));
        }

        order.Sort((left, right) => sort.Compare(left.Key, right.Key));

        var snapshot = new List<object?[]>(rows);
        foreach (var (index, _) in order)
        {
            var values = new object?[Rows[index].Cells.Count];
            for (var cell = 0; cell < values.Length; cell++)
            {
                values[cell] = Rows[index].Cells[cell].Value;
            }

            snapshot.Add(values);
        }

        Rows.Clear();
        foreach (var values in snapshot)
        {
            _ = Rows.Add(values);
        }

        //	Restore the selection.
        ClearSelection();
        if (selected is not null)
        {
            for (var row = 0; row < Rows.Count; row++)
            {
                if (selected.Equals(Rows[row].Cells[selCol].Value))
                {
                    Rows[row].Selected = true;
                    CurrentCell = Rows[row].Cells[modelColumnIndex];
                    break;
                }
            }
        }

        sorting = false;
        Invalidate();   //	repaint the header (sort arrow) and the rows
    }

    /// <summary>The model index of the last sorted column, or -1 (Java <c>getSortColumn</c>).</summary>
    /// <returns>the index.</returns>
    public int GetSortColumn() => p_lastSortIndex;

    /// <summary>Whether the sort is ascending (Java <c>isSortAscending</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsSortAscending() => p_asc;

    /// <summary>
    /// Resets the sort state when the model is refreshed or emptied (Java's <c>tableChanged</c> override). The WinForms
    /// grid raises <see cref="DataGridView.RowsAdded"/>/<see cref="DataGridView.RowsRemoved"/> instead of one model event,
    /// so both reset the sort state when they leave the table empty.
    /// </summary>
    /// <param name="e">the event.</param>
    protected override void OnRowsRemoved(DataGridViewRowsRemovedEventArgs e)
    {
        base.OnRowsRemoved(e);
        ResetSortStateIfEmpty();
    }

    /// <summary>Whether the column control is visible (Java <c>isColumnControlVisible</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsColumnControlVisible() => m_columnControlVisible;

    /// <summary>
    /// Sets the column-control visibility (Java <c>setColumnControlVisible</c>): reconfigures the host and raises
    /// <see cref="ColumnControlVisibleChanged"/> when the value changed.
    /// </summary>
    /// <param name="visible">the flag.</param>
    public void SetColumnControlVisible(bool visible)
    {
        var old = m_columnControlVisible;
        m_columnControlVisible = visible;
        if (old == visible)
        {
            return;
        }

        ConfigureColumnControl();
        OnColumnControlVisibleChanged(EventArgs.Empty);
    }

    /// <summary>Raised when the column-control visibility changes (Java's <c>firePropertyChange</c>).</summary>
    public event EventHandler? ColumnControlVisibleChanged;

    /// <summary>Raises <see cref="ColumnControlVisibleChanged"/>.</summary>
    /// <param name="e">the event.</param>
    protected virtual void OnColumnControlVisibleChanged(EventArgs e)
        => ColumnControlVisibleChanged?.Invoke(this, e);

    /// <summary>
    /// Returns the component used as the column control, lazily creating the default one (Java <c>getColumnControl</c>).
    /// </summary>
    /// <returns>the control, guaranteed to be not <see langword="null"/>.</returns>
    public Control GetColumnControl() => m_columnControlButton ??= CreateDefaultColumnControl();

    /// <summary>
    /// Creates the default column control: a <see cref="CColumnControlButton"/> with the client's column glyph (Java
    /// <c>createDefaultColumnControl</c>, which used SwingX's <c>ColumnControlIcon</c>).
    /// </summary>
    /// <returns>the control.</returns>
    protected virtual Control CreateDefaultColumnControl()
        => new TableColumnControlButton(this, CreateColumnControlIcon());

    /// <summary>Creates the default column-control icon (the SwingX <c>ColumnControlIcon</c> substitute).</summary>
    /// <returns>the icon, or <see langword="null"/> when the icon font is unavailable.</returns>
    private static Image? CreateColumnControlIcon()
    {
        try
        {
            return Compiere.Apps.AIcon.ToImage(ColumnControlGlyph, 14);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            //	The control works without a glyph (see CColumnControlButton's remarks).
            log.Fine("column-control icon: " + exception.Message);
            return null;
        }
    }

    /// <summary>
    /// Configures the upper-trailing corner host of the column control (Java <c>configureColumnControl</c>): installs the
    /// control in the parent <see cref="CScrollPane"/> when the column control is visible, and removes it otherwise.
    /// </summary>
    /// <remarks>
    /// <para>Java installs the control in the enclosing <c>JScrollPane</c>'s <c>UPPER_TRAILING_CORNER</c> only when the table
    /// is the scroll pane's viewport view. The port's <see cref="CScrollPane"/> is a scrollable panel whose child is the
    /// view, so the equivalent host is the parent scroll pane; no other parent is touched (mirroring Java, which does
    /// nothing when the table is not in a scroll pane).</para>
    /// <para><b>Documented gap:</b> Java also forces the scroll pane's vertical scrollbar policy to
    /// <c>VERTICAL_SCROLLBAR_ALWAYS</c> while the control is installed and restores the saved policy when it is removed. The
    /// ported <see cref="CScrollPane"/> exposes its policies as read-only construction values (see its remarks), so the port
    /// leaves them alone and keeps only the corner host.</para>
    /// </remarks>
    protected virtual void ConfigureColumnControl()
    {
        if (Parent is CScrollPane scrollPane && IsColumnControlVisible())
        {
            var control = GetColumnControl();
            if (!ReferenceEquals(control.Parent, scrollPane))
            {
                var previousParent = control.Parent;
                previousParent?.Controls.Remove(control);
                scrollPane.Controls.Add(control);
            }

            if (!ReferenceEquals(m_columnControlHost, scrollPane))
            {
                DetachColumnControlHost();
                m_columnControlHost = scrollPane;
                scrollPane.Resize += OnColumnControlHostChanged;
                scrollPane.Scroll += OnColumnControlHostChanged;
            }

            control.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            control.Visible = true;
            PositionColumnControl();
            control.BringToFront();
            return;
        }

        DetachColumnControlHost();
        if (m_columnControlButton is not null)
        {
            m_columnControlButton.Visible = false;
            var previousParent = m_columnControlButton.Parent;
            previousParent?.Controls.Remove(m_columnControlButton);
        }
    }

    /// <summary>Detaches the column-control host listeners.</summary>
    private void DetachColumnControlHost()
    {
        if (m_columnControlHost is null)
        {
            return;
        }

        m_columnControlHost.Resize -= OnColumnControlHostChanged;
        m_columnControlHost.Scroll -= OnColumnControlHostChanged;
        m_columnControlHost = null;
    }

    /// <summary>Re-positions the column control after a host resize or scroll (port-only, the Swing corner did not need it).</summary>
    /// <param name="sender">the host.</param>
    /// <param name="e">the event.</param>
    private void OnColumnControlHostChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        PositionColumnControl();
    }

    /// <summary>Positions the column control in the host's top-right corner.</summary>
    /// <summary>Re-places the column-control button (port-only: the filter band changes the header's top edge).</summary>
    public void RepositionColumnControl() => PositionColumnControl();

    private void PositionColumnControl()
    {
        var control = m_columnControlButton;
        var host = m_columnControlHost;
        if (control is null || host is null)
        {
            return;
        }

        var width = control.Width > 0 ? control.Width : 22;
        var x = host.ClientSize.Width - width - 1 - host.AutoScrollPosition.X;
        //	The port-only filter band (VTable) owns the top strip of the scroll pane: the column-control button belongs to the
        //	header row below it, not on top of the band (it looked like a duplicated button).
        var top = 1;
        foreach (Control sibling in host.Controls)
        {
            if (sibling.Visible && sibling.Dock == DockStyle.Top && sibling.Height > 0)
            {
                top += sibling.Height;
            }
        }

        control.Location = new Point(Math.Max(0, x), top);
    }

    /// <summary>
    /// Whether a column may be sorted by the header click (Java's renderer <c>"SortColumn"</c> client-property check).
    /// </summary>
    protected virtual bool IsColumnSortable(DataGridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        switch (column.Tag)
        {
            case bool sortable:
                return sortable;
            case Control renderingControl when ClientProperties.Get(renderingControl, "SortColumn") is bool flag:
                return flag;
            default:
                return true;
        }
    }

    /// <summary>Whether a column is visible (Java <c>isColumnVisible</c>, extended with the native visible state).</summary>
    /// <param name="column">the column.</param>
    /// <returns>the flag.</returns>
    public bool IsColumnVisible(DataGridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return !hiddenColumns.Contains(column) && column.Visible;
    }

    /// <summary>
    /// Hides or shows a column, saving/restoring its style and widths (Java <c>setColumnVisibility</c>). Columns hidden
    /// outside this table (a <see cref="TableCellNone"/> tag and <see cref="DataGridViewColumn.Visible"/> cleared, the way
    /// the ported grid host hides fields) are shown natively when requested.
    /// </summary>
    /// <param name="column">the column.</param>
    /// <param name="visible">whether the column is visible.</param>
    public void SetColumnVisibility(DataGridViewColumn column, bool visible)
    {
        ArgumentNullException.ThrowIfNull(column);

        if (visible)
        {
            if (IsColumnVisible(column))
            {
                return;
            }

            if (!columnAttributesMap.TryGetValue(column, out var attributes))
            {
                //	Hidden outside this table: restore only what is needed to make the column visible.
                if (column.Tag is TableCellNone)
                {
                    column.Tag = null;
                }

                column.Visible = true;
                return;
            }

            column.DefaultCellStyle = attributes.CellStyle;
            column.MinimumWidth = attributes.MinWidth;
            column.Width = attributes.PreferredWidth;
            _ = columnAttributesMap.Remove(column);
            _ = hiddenColumns.Remove(column);
            column.Visible = true;
        }
        else
        {
            if (!IsColumnVisible(column))
            {
                return;
            }

            var attributes = new ColumnAttributes
            {
                CellStyle = column.DefaultCellStyle,
                MinWidth = column.MinimumWidth,
                PreferredWidth = column.Width,
            };
            columnAttributesMap[column] = attributes;

            //	Java installs the TableCellNone placeholder and zeroes the widths; WinForms needs a column width of at least 2
            //	and hides the column through Visible instead, so the widths are left alone and only Visible is cleared.
            if (column.Tag is not TableCellNone)
            {
                var name = string.IsNullOrEmpty(column.Name) ? column.HeaderText : column.Name;
                column.Tag = new TableCellNone(name ?? string.Empty);
                column.Visible = false;
            }

            hiddenColumns.Add(column);
        }
    }

    /// <summary>
    /// Returns an action of the table action map (port-only substitute for <c>JTable.getActionMap().get(key)</c>).
    /// </summary>
    /// <param name="actionKey">the key.</param>
    /// <returns>the action, or <see langword="null"/>.</returns>
    public CColumnControlButton.ColumnControlAction? GetAction(object actionKey)
    {
        ArgumentNullException.ThrowIfNull(actionKey);
        return m_actionMap.TryGetValue(actionKey, out var action) ? action : null;
    }

    /// <summary>Stores an action in the table action map (port-only substitute for <c>getActionMap().put(key, action)</c>).</summary>
    /// <param name="actionKey">the key.</param>
    /// <param name="action">the action.</param>
    public void PutAction(object actionKey, CColumnControlButton.ColumnControlAction action)
    {
        ArgumentNullException.ThrowIfNull(actionKey);
        ArgumentNullException.ThrowIfNull(action);
        m_actionMap[actionKey] = action;
    }

    /// <summary>Returns the keys of the table action map (port-only substitute for <c>getActionMap().allKeys()</c>).</summary>
    /// <returns>the keys.</returns>
    public IReadOnlyCollection<object> GetActionMapKeys() => m_actionMap.Keys.ToArray();

    /// <summary>Converts a header mouse event to table coordinates for the Java-named mouse methods.</summary>
    /// <param name="e">the header cell event.</param>
    /// <returns>the table-coordinate event.</returns>
    private MouseEventArgs ToTableMouseArgs(DataGridViewCellMouseEventArgs e)
    {
        var x = e.X;
        if (e.ColumnIndex >= 0 && e.ColumnIndex < Columns.Count)
        {
            var rectangle = GetColumnDisplayRectangle(e.ColumnIndex, true);
            if (!rectangle.IsEmpty)
            {
                x = rectangle.Left + e.X;
            }
        }

        return new MouseEventArgs(e.Button, e.Clicks, x, Math.Max(e.Y, 0), e.Delta);
    }

    /// <summary>
    /// Caches the column under the header's right edge as the column being resized (Java
    /// <c>CTableMouseListener.cacheResizingColumn</c>): a WinForms header has no "resizing column" property, so the resize
    /// region is detected from the hit test and the column's display rectangle.
    /// </summary>
    /// <param name="e">the mouse event in table coordinates.</param>
    private void CacheResizingColumn(MouseEventArgs e)
    {
        var hit = HitTest(e.X, e.Y);
        if (hit.Type != DataGridViewHitTestType.ColumnHeader || hit.ColumnIndex < 0
            || hit.ColumnIndex >= Columns.Count)
        {
            return;
        }

        var column = Columns[hit.ColumnIndex];
        if (column.Resizable == DataGridViewTriState.False)
        {
            return;
        }

        var rectangle = GetColumnDisplayRectangle(column.Index, true);
        if (rectangle.IsEmpty)
        {
            return;
        }

        //	Java: the header reports a non-null resizing column while the pointer is on a column border.
        var tolerance = Math.Max(2, SystemInformation.BorderSize.Width + 1);
        if (Math.Abs(e.X - rectangle.Right) <= tolerance)
        {
            m_cachedResizingColumn = column;
        }
    }

    /// <summary>Forgets the cached resizing column (Java <c>CTableMouseListener.uncacheResizingColumn</c>).</summary>
    private void UncacheResizingColumn() => m_cachedResizingColumn = null;

    /// <summary>Whether the event is inside the cached column's resize region (Java <c>isInResizeRegion</c>).</summary>
    /// <param name="e">the mouse event.</param>
    /// <returns>the flag.</returns>
    private bool IsInResizeRegion(MouseEventArgs e)
    {
        _ = e;
        return m_cachedResizingColumn is not null;
    }

    /// <summary>Handles a mouse press: caches the resizing column (Java <c>CTableMouseListener.mousePressed</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public void MousePressed(MouseEventArgs e) => CacheResizingColumn(e);

    /// <summary>Handles a mouse release: caches the resizing column (Java <c>CTableMouseListener.mouseReleased</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public void MouseReleased(MouseEventArgs e) => CacheResizingColumn(e);

    /// <summary>Handles a mouse drag: forgets the cached resizing column (Java <c>CTableMouseListener.mouseDragged</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public void MouseDragged(MouseEventArgs e)
    {
        _ = e;
        UncacheResizingColumn();
    }

    /// <summary>Handles the mouse entering the table: nothing to do, as in Java.</summary>
    /// <param name="e">the event.</param>
    public void MouseEntered(EventArgs e) => _ = e;

    /// <summary>Handles the mouse leaving the table: forgets the cached resizing column (Java
    /// <c>CTableMouseListener.mouseExited</c>).</summary>
    /// <param name="e">the event.</param>
    public void MouseExited(EventArgs e)
    {
        _ = e;
        UncacheResizingColumn();
    }

    /// <summary>
    /// Handles a header click: packs the cached column on a double click in the resize region, otherwise sorts the column
    /// (Java <c>CTableMouseListener.mouseClicked</c>).
    /// </summary>
    /// <param name="e">the mouse event in table coordinates.</param>
    public void MouseClicked(MouseEventArgs e)
    {
        //	Java's press listener cached the header's resizing column; a grid-level press may not be reported for a header
        //	click, so the cache is refreshed from the click's own coordinates here (and cleared first, so a stale cached
        //	column cannot turn a plain header click into a pack).
        UncacheResizingColumn();
        CacheResizingColumn(e);

        var hit = HitTest(e.X, e.Y);
        if (hit.Type != DataGridViewHitTestType.ColumnHeader || hit.ColumnIndex < 0
            || hit.ColumnIndex >= Columns.Count)
        {
            return;
        }

        if (IsInResizeRegion(e))
        {
            if (e.Clicks == 2 && m_cachedResizingColumn is not null)
            {
                PackColumn(m_cachedResizingColumn);
            }

            UncacheResizingColumn();
            return;
        }

        var column = Columns[hit.ColumnIndex];
        if (!IsColumnSortable(column))
        {
            return;
        }

        //	Java converts the view column index to the model index; the ported, unbound grid keeps one index space, so the
        //	column index is its own model index.
        Sort(column.Index);
    }

    /// <summary>Resets the sort state when the table becomes empty (Java's <c>tableChanged</c> reset).</summary>
    private void ResetSortStateIfEmpty()
    {
        if (Rows.Count == 0 && !sorting)
        {
            p_asc = true;
            p_lastSortIndex = -1;
        }
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString() => "CTable[" + Columns.Count + " columns]";

    /// <summary>
    /// Installs a column's cell renderer (Java <c>TableColumn.setCellRenderer</c>). The renderer is driven from
    /// <see cref="DataGridView.CellFormatting"/>; see the class remarks for the port mapping.
    /// </summary>
    /// <param name="column">the column.</param>
    /// <param name="renderer">the renderer, or <see langword="null"/> to remove it.</param>
    public void SetCellRenderer(DataGridViewColumn column, IDataGridViewCellRendererComponent? renderer)
    {
        ArgumentNullException.ThrowIfNull(column);
        if (renderer is null)
        {
            _ = m_cellRenderers.Remove(column);
        }
        else
        {
            m_cellRenderers[column] = renderer;
        }

        Invalidate();
    }

    /// <summary>Returns a column's cell renderer, or <see langword="null"/> (Java <c>TableColumn.getCellRenderer</c>).</summary>
    /// <param name="column">the column.</param>
    /// <returns>the renderer, or <see langword="null"/>.</returns>
    protected virtual IDataGridViewCellRendererComponent? GetColumnCellRenderer(DataGridViewColumn column)
        => column is not null && m_cellRenderers.TryGetValue(column, out var renderer) ? renderer : null;

    /// <summary>
    /// Installs a column's header renderer (Java <c>TableColumn.setHeaderRenderer</c>). The column's
    /// <see cref="DataGridViewColumn.HeaderCell"/> becomes the port's painting header cell, which calls the renderer for
    /// the header content.
    /// </summary>
    /// <param name="column">the column.</param>
    /// <param name="renderer">the renderer, or <see langword="null"/> to remove it.</param>
    public void SetHeaderRenderer(DataGridViewColumn column, IDataGridViewCellRendererComponent? renderer)
    {
        ArgumentNullException.ThrowIfNull(column);
        if (renderer is null)
        {
            _ = m_columnHeaderRenderers.Remove(column);
        }
        else
        {
            m_columnHeaderRenderers[column] = renderer;
            if (column.HeaderCell is not RendererHeaderCell)
            {
                column.HeaderCell = new RendererHeaderCell(this);
            }
        }

        Invalidate();
    }

    /// <summary>Returns a column's header renderer, or <see langword="null"/> (Java
    /// <c>TableColumn.getHeaderRenderer</c>).</summary>
    /// <param name="column">the column.</param>
    /// <returns>the renderer, or <see langword="null"/>.</returns>
    protected IDataGridViewCellRendererComponent? GetColumnHeaderRenderer(DataGridViewColumn column)
        => column is not null && m_columnHeaderRenderers.TryGetValue(column, out var renderer) ? renderer : null;

    /// <summary>
    /// Formats a cell through its renderer and applies Java's <c>prepareRenderer</c> colours (the port's replacement for
    /// the <c>JTable.prepareRenderer</c> chain).
    /// </summary>

    /// <param name="sender">the grid.</param>
    /// <param name="e">the formatting event.</param>
    private void HandleCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        _ = sender;
        if (e.RowIndex < 0 || e.RowIndex >= Rows.Count || e.ColumnIndex < 0 || e.ColumnIndex >= Columns.Count
            || e.CellStyle is null)
        {
            return;
        }

        var selected = Rows[e.RowIndex].Selected;
        var hasFocus = CurrentCellAddress.X == e.ColumnIndex && CurrentCellAddress.Y == e.RowIndex;

        //	Java: renderer.getTableCellRendererComponent(...) set the component's text, font, colours and alignment.
        var renderer = GetColumnCellRenderer(Columns[e.ColumnIndex]);
        if (renderer is not null)
        {
            Control? component = null;
            try
            {
                component = renderer.GetTableCellRendererComponent(this, e.Value, selected, hasFocus, e.RowIndex,
                    e.ColumnIndex);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException
                or InvalidCastException or FormatException)
            {
                log.Severe("cell " + e.RowIndex + "/" + e.ColumnIndex + ": " + exception.Message);
            }

            ApplyRenderedComponent(component, e);
        }

        //	Java: CTable.prepareRenderer(...) ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â the even-row background (MiniTable overrides it with its own rules).
        PrepareRenderer(e.CellStyle, e.RowIndex, e.ColumnIndex, selected);

    }

    /// <summary>
    /// Copies a renderer component's Java appearance into the cell style: the check-box state as
    /// <see cref="CheckedGlyph"/>, the label/button text, the alignment and the background/foreground.
    /// </summary>
    /// <param name="component">the renderer component, or <see langword="null"/>.</param>
    /// <param name="e">the formatting event whose style is updated.</param>
    protected virtual void ApplyRenderedComponent(Control? component, DataGridViewCellFormattingEventArgs e)
    {
        if (component is null || e.CellStyle is null)
        {
            return;
        }

        switch (component)
        {
            case CheckBox check:
                e.Value = check.Checked ? RenderedCheckGlyph : string.Empty;
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                e.FormattingApplied = true;
                break;
            case Label label:
                e.Value = label.Text ?? string.Empty;
                e.CellStyle.Alignment = ToCellAlignment(label.TextAlign);
                e.FormattingApplied = true;
                break;
            case ButtonBase button:
                e.Value = button.Text ?? string.Empty;
                e.CellStyle.Alignment = ToCellAlignment(button.TextAlign);
                e.FormattingApplied = true;
                break;
            default:
                if (!string.IsNullOrEmpty(component.Text))
                {
                    e.Value = component.Text;
                    e.FormattingApplied = true;
                }

                break;
        }

        //	Java: c.setBackground(bg)/c.setForeground(fg).
        e.CellStyle.BackColor = component.BackColor;
        e.CellStyle.ForeColor = component.ForeColor;
    }

    /// <summary>
    /// Java's <c>CTable.prepareRenderer</c>: a cell that is not editable and not selected keeps its renderer colours;
    /// otherwise even rows get the selected-field background and odd rows the table background.
    /// </summary>
    /// <param name="style">the cell style to update.</param>
    /// <param name="rowIndex">the row.</param>
    /// <param name="columnIndex">the column.</param>
    /// <param name="selected">whether the row is selected.</param>
    protected virtual void PrepareRenderer(DataGridViewCellStyle style, int rowIndex, int columnIndex, bool selected)
    {
        ArgumentNullException.ThrowIfNull(style);
        if (!IsCellEditable(rowIndex, columnIndex) || selected)
        {
            return;
        }

        style.BackColor = rowIndex % 2 == 0 ? AdempierePLAF.GetFieldBackground_Selected() : BackColor;
    }

    /// <summary>
    /// Whether a cell can be edited (Java <c>JTable.isCellEditable(row, column)</c>): the grid, the row, the column and
    /// the cell must all be writable. Virtual because Java's callers dispatch to the <c>MiniTable</c> override.
    /// </summary>
    /// <param name="rowIndex">the row.</param>
    /// <param name="columnIndex">the column.</param>
    /// <returns>whether the cell is editable.</returns>
    public virtual bool IsCellEditable(int rowIndex, int columnIndex)
        => rowIndex >= 0 && rowIndex < Rows.Count
            && columnIndex >= 0 && columnIndex < Columns.Count
            && !ReadOnly
            && !Rows[rowIndex].ReadOnly
            && !Columns[columnIndex].ReadOnly
            && !Rows[rowIndex].Cells[columnIndex].ReadOnly;

    /// <summary>Maps a label/button content alignment to the cell alignment (Java's <c>JLabel</c> alignment constants).</summary>
    /// <param name="alignment">the content alignment.</param>
    /// <returns>the cell alignment.</returns>
    private static DataGridViewContentAlignment ToCellAlignment(ContentAlignment alignment) => alignment switch
    {
        ContentAlignment.TopLeft => DataGridViewContentAlignment.TopLeft,
        ContentAlignment.TopCenter => DataGridViewContentAlignment.TopCenter,
        ContentAlignment.TopRight => DataGridViewContentAlignment.TopRight,
        ContentAlignment.MiddleCenter => DataGridViewContentAlignment.MiddleCenter,
        ContentAlignment.MiddleRight => DataGridViewContentAlignment.MiddleRight,
        ContentAlignment.BottomLeft => DataGridViewContentAlignment.BottomLeft,
        ContentAlignment.BottomCenter => DataGridViewContentAlignment.BottomCenter,
        ContentAlignment.BottomRight => DataGridViewContentAlignment.BottomRight,
        _ => DataGridViewContentAlignment.MiddleLeft,
    };

    /// <summary>Maps a cell alignment back to the content alignment (Java's <c>JLabel</c> alignment constants).</summary>
    /// <param name="alignment">the cell alignment.</param>
    /// <returns>the content alignment.</returns>
    private static ContentAlignment ToContentAlignment(DataGridViewContentAlignment alignment) => alignment switch
    {
        DataGridViewContentAlignment.TopLeft => ContentAlignment.TopLeft,
        DataGridViewContentAlignment.TopCenter => ContentAlignment.TopCenter,
        DataGridViewContentAlignment.TopRight => ContentAlignment.TopRight,
        DataGridViewContentAlignment.MiddleCenter => ContentAlignment.MiddleCenter,
        DataGridViewContentAlignment.MiddleRight => ContentAlignment.MiddleRight,
        DataGridViewContentAlignment.BottomLeft => ContentAlignment.BottomLeft,
        DataGridViewContentAlignment.BottomCenter => ContentAlignment.BottomCenter,
        DataGridViewContentAlignment.BottomRight => ContentAlignment.BottomRight,
        _ => ContentAlignment.MiddleLeft,
    };

    /// <summary>
    /// A column header cell that paints through the ported <c>VHeaderRenderer</c> (Java's
    /// <c>TableColumn.setHeaderRenderer</c> has no WinForms install point, so the header cell is the painting host).
    /// </summary>
    private sealed class RendererHeaderCell : DataGridViewColumnHeaderCell
    {
        /// <summary>The table whose header renderer is painted.</summary>
        private readonly CTable m_table;

        /// <summary>Creates the header cell for a table.</summary>
        /// <param name="table">the table.</param>
        public RendererHeaderCell(CTable table) => m_table = table;

        /// <summary>
        /// Paints the header: the native background/border, then the renderer component's text, alignment, colours, sort
        /// arrow and (multi-selection) check box.
        /// </summary>
        /// <param name="graphics">the graphics surface.</param>
        /// <param name="clipBounds">the clipped area.</param>
        /// <param name="cellBounds">the cell bounds.</param>
        /// <param name="rowIndex">the row (unused, headers have none).</param>
        /// <param name="dataGridViewElementState">the element state.</param>
        /// <param name="value">the header value.</param>
        /// <param name="formattedValue">the formatted header value.</param>
        /// <param name="errorText">the error text.</param>
        /// <param name="cellStyle">the header cell style.</param>
        /// <param name="advancedBorderStyle">the border style.</param>
        /// <param name="paintParts">the parts to paint.</param>
        protected override void Paint(Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex,
            DataGridViewElementStates dataGridViewElementState, object? value, object? formattedValue, string? errorText,
            DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle advancedBorderStyle,
            DataGridViewPaintParts paintParts)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            ArgumentNullException.ThrowIfNull(cellStyle);

            var column = OwningColumn;
            var renderer = column is null ? null : m_table.GetColumnHeaderRenderer(column);
            if (renderer is null)
            {
                base.Paint(graphics, clipBounds, cellBounds, rowIndex, dataGridViewElementState, value,
                    formattedValue, errorText, cellStyle, advancedBorderStyle, paintParts);
                return;
            }

            //	Native background/border; the renderer owns the content (Java's header renderer returned the component).
            base.Paint(graphics, clipBounds, cellBounds, rowIndex, dataGridViewElementState, value, formattedValue,
                errorText, cellStyle, advancedBorderStyle,
                paintParts & ~(DataGridViewPaintParts.ContentForeground | DataGridViewPaintParts.ErrorIcon));

            Control? component = null;
            try
            {
                component = renderer.GetTableCellRendererComponent(m_table, value, false, false, -1, column!.Index);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException
                or InvalidCastException or FormatException)
            {
                return;
            }

            if (component is null)
            {
                return;
            }

            var bounds = cellBounds;
            bounds.Inflate(-2, -2);
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            //	Multi-selection header: Java's VHeaderRenderer returns the "select all" check box.
            if (component is CheckBox check)
            {
                var size = Math.Min(16, Math.Min(bounds.Width - 2, bounds.Height - 2));
                if (size <= 0)
                {
                    return;
                }

                var box = new Rectangle(bounds.Left + ((bounds.Width - size) / 2),
                    bounds.Top + ((bounds.Height - size) / 2), size, size);
                ControlPaint.DrawCheckBox(graphics, box,
                    check.Checked ? ButtonState.Checked : ButtonState.Normal);
                return;
            }

            var backColor = cellStyle.BackColor.IsEmpty ? m_table.BackColor : cellStyle.BackColor;
            var foreColor = cellStyle.ForeColor.IsEmpty ? m_table.ForeColor : cellStyle.ForeColor;
            var image = component switch
            {
                Label label => label.Image,
                ButtonBase button => button.Image,
                _ => null,
            };
            var contentBounds = bounds;
            if (image is not null)
            {
                //	Java: setIcon(icon) + setHorizontalTextPosition(LEADING) ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â the image precedes the text.
                var imageBounds = new Rectangle(bounds.Left, bounds.Top + ((bounds.Height - image.Height) / 2),
                    image.Width, image.Height);
                graphics.DrawImage(image, imageBounds);
                contentBounds = Rectangle.FromLTRB(imageBounds.Right + 2, bounds.Top, bounds.Right, bounds.Bottom);
            }

            var text = component.Text;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            var alignment = component switch
            {
                Label label => label.TextAlign,
                ButtonBase button => button.TextAlign,
                _ => ToContentAlignment(cellStyle.Alignment),
            };
            TextRenderer.DrawText(graphics, text, cellStyle.Font ?? m_table.Font, contentBounds, foreColor, backColor,
                ToTextFormatFlags(alignment));
        }

        /// <summary>Maps a content alignment to text-rendering flags (vertically centred, as Java's header labels are).</summary>
        /// <param name="alignment">the content alignment.</param>
        /// <returns>the flags.</returns>
        private static TextFormatFlags ToTextFormatFlags(ContentAlignment alignment) => alignment switch
        {
            ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter =>
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
                | TextFormatFlags.EndEllipsis,
            ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight =>
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
                | TextFormatFlags.EndEllipsis,
            _ => TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
                | TextFormatFlags.EndEllipsis,
        };
    }

    /// <summary>Releases the column control and its host listeners.</summary>
    /// <param name="disposing">whether managed resources are released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DetachColumnControlHost();
            m_columnControlButton?.Dispose();
            m_columnControlButton = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// The default column-control button: a <see cref="CColumnControlButton"/> that also reads the table's explicit action
    /// map (port-only bridge between the Swing action map and <see cref="CColumnControlButton"/>'s overridable lookups).
    /// </summary>
    private sealed class TableColumnControlButton : CColumnControlButton
    {
        /// <summary>The table whose action map this button exposes; assigned after the base constructor ran.</summary>
        private CTable? m_actionTable;

        /// <summary>Creates the button for a table (port-only; see the enclosing class remarks).</summary>
        /// <param name="table">the table.</param>
        /// <param name="icon">the icon.</param>
        public TableColumnControlButton(CTable table, Image? icon)
            : base(table, icon)
        {
            m_actionTable = table;
            //	The base constructor populates the popup before this field is set (virtual calls during construction), so the
            //	popup is repopulated once the action-map bridge is live.
            PopulatePopup();
        }

        /// <summary>Returns the table action-map keys (Java <c>table.getActionMap().allKeys()</c>).</summary>
        /// <returns>the keys.</returns>
        protected override IReadOnlyCollection<object> GetTableActionMapKeys()
            => m_actionTable?.GetActionMapKeys() ?? base.GetTableActionMapKeys();

        /// <summary>Looks up an action of the table action map (Java <c>table.getActionMap().get(key)</c>).</summary>
        /// <param name="actionKey">the key.</param>
        /// <returns>the action, or <see langword="null"/>.</returns>
        protected override ColumnControlAction? GetTableAction(object actionKey)
            => m_actionTable?.GetAction(actionKey) ?? base.GetTableAction(actionKey);
    }

    /// <summary>The saved attributes of a hidden column (Java <c>CTable.ColumnAttributes</c>).</summary>
    /// <remarks>
    /// Java also saves <c>maxWidth</c>; WinForms has no per-column maximum width (only <see cref="DataGridViewColumn.MinimumWidth"/>),
    /// so that member is not carried over.
    /// </remarks>
    protected sealed class ColumnAttributes
    {
        /// <summary>The saved cell style (Java <c>cellRenderer</c>/<c>cellEditor</c>).</summary>
        public DataGridViewCellStyle? CellStyle { get; init; }

        /// <summary>The saved minimum width.</summary>
        public int MinWidth { get; init; }

        /// <summary>The saved preferred width.</summary>
        public int PreferredWidth { get; init; }
    }

    /// <summary>The hierarchy change flags Java's <c>HierarchyEvent</c> reports (only parent changes are used here).</summary>
    [Flags]
    public enum HierarchyChangeFlags
    {
        /// <summary>No change.</summary>
        None = 0,

        /// <summary>The parent changed (Java <c>HierarchyEvent.PARENT_CHANGED</c>).</summary>
        ParentChanged = 1,
    }

    /// <summary>Payload of a hierarchy change. Substitute for Swing's <c>HierarchyEvent</c>.</summary>
    public sealed class HierarchyEventArgs : EventArgs
    {
        /// <summary>Creates the payload.</summary>
        /// <param name="changeFlags">the change flags.</param>
        public HierarchyEventArgs(HierarchyChangeFlags changeFlags) => ChangeFlags = changeFlags;

        /// <summary>The change flags.</summary>
        public HierarchyChangeFlags ChangeFlags { get; }
    }
}