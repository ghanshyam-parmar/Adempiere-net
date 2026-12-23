using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Table of a grid tab. Port of <c>org.compiere.grid.VTable</c> (the record grid).
/// </summary>
/// <remarks>
/// <para>Java extends the ported <see cref="CTable"/> and is bound to the tab's <c>GridTable</c> model; the port keeps the
/// same inheritance â€” <see cref="VTable"/> is a <see cref="CTable"/> â€” and reads its values through
/// <see cref="GridTab"/> instead of a Swing <c>TableModel</c>. One column is created per <see cref="GridField"/> shown in
/// the grid, the value is read from <see cref="GridTab.GetValue(int,string)"/> and a cell edit is committed through
/// <see cref="GridTab.SetValue(string?,object?)"/> after navigating to the row â€” the path <c>VEditor.setValue</c> used.
/// Column sorting delegates to the tab's <c>GridTable</c> (as Java's override does), and the "Size All Column" action is
/// registered in the inherited action map so the column-control popup offers it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c>/<c>GridTable</c> model â†’ the <see cref="DataGridView"/> row/cell store filled from
/// <see cref="GridTab"/>; <c>VTable()</c> took the model later through <c>setModel</c>, the port needs the tab at
/// construction (see <see cref="GridController"/>'s remarks).</item>
/// <item><c>setAutoscrolls(true)</c> â†’ nothing: a <see cref="DataGridView"/> auto-scrolls its current cell and has no
/// separate auto-scroll flag (documented, not stubbed).</item>
/// <item><c>putClientProperty("terminateEditOnFocusLost", TRUE)</c> â†’ stored in <see cref="ClientProperties"/>; WinForms
/// commits the edit when the cell loses focus through its normal validation path, so no switch is needed.</item>
/// <item><c>new VTableExcelAdapter(this)</c> â†’ constructed here as Java does; it hooks the table's <c>KeyDown</c> for the
/// Ctrl+C/Ctrl+Shift+C clipboard actions (see <see cref="VTableExcelAdapter"/>).</item>
/// <item><c>getActionMap().put(PACK_ALL_COMMAND, createPackAllAction())</c> â†’ the port's explicit action map
/// (<see cref="CTable.PutAction"/>) with a <see cref="CColumnControlButton.ColumnControlAction"/>; the SwingX
/// <c>BoundAction</c> has no counterpart and its long description is not carried over (the ported action interface keeps
/// name/command/enabled/icon only, see <see cref="CColumnControlButton.ColumnControlAction"/>).</item>
/// <item><c>propertyChange(PropertyChangeEvent)</c> â†’ <see cref="PropertyChange(PropertyChangeEventArgs)"/>; Java's
/// <c>GridController</c> registered the table as the tab's property listener, and the ported
/// <see cref="GridController"/> keeps its own equivalent handler, so the table does not register itself (the member stays
/// the Java listener entry point for a host that wants to).</item>
/// <item><c>editCellAt(row, column, EventObject)</c> â†’ <see cref="EditCellAt(int,int,EventArgs?)"/> with
/// <see cref="DataGridView.BeginEdit(bool)"/>; the Java cast to <c>VEditor</c>/<c>VCellEditor</c> becomes "focus the active
/// editing control", because the ported grid edits cells through the native editing control.</item>
/// <item><c>changeSelection(row, column, toggle, extend)</c> â†’ <see cref="ChangeSelection(int,int,bool,bool)"/>; Java's
/// <c>transferFocus()</c> after starting the edit becomes focusing the editing control (the intent of the Java change:
/// immediate editing in the multi-row view, #271).</item>
/// <item><c>sort(int)</c> â†’ <see cref="Sort(int)"/>, overriding <see cref="CTable.Sort"/>: the model column is resolved by
/// the grid column's name (<see cref="GridTable.FindColumn"/>) and the tab's table is sorted, then the grid rows are
/// re-read. The ported column index and the <c>GridTable</c> column index differ when fields are hidden from the grid, so
/// the name lookup is required.</item>
/// <item><c>getColorCode(row)</c> â†’ <see cref="GetColorCode"/>: the tab's <c>GridTable</c> color column decides.</item>
/// <item><c>packAll()</c> â†’ <see cref="PackAll"/>, which runs the inherited <see cref="CTable.AutoSize(bool)"/>; Java's
/// <c>autoSize(true)</c> used <c>AUTO_RESIZE_OFF</c>, and the port keeps <see cref="DataGridViewAutoSizeColumnsMode.None"/>
/// (set by the <see cref="CTable"/> constructor) so the measured widths are actually applied.</item>
/// <item><b>Java grid construction/painting:</b> the table inherits <see cref="CTable"/>'s Java construction â€” multiple-row
/// selection, <c>AUTO_RESIZE_OFF</c>, the <c>setRowHeight(getFont().getSize() + 8)</c> rule (applied in DPI terms as
/// <see cref="Font.Height"/> + 8, re-applied on a font change), the even-row <c>prepareRenderer</c> background and the
/// column-control button. <see cref="GridController"/> installs the <see cref="VCellRenderer"/> and
/// <see cref="VHeaderRenderer"/> on the inherited <see cref="CTable.SetCellRenderer"/>/
/// <see cref="CTable.SetHeaderRenderer"/> registries, so the grid formats and paints its cells and headers through the same
/// renderers Java's <c>setupVTable</c> installed.</item>
/// </list>
/// </remarks>
public class VTable : CTable
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; hides the inherited <see cref="CTable"/> UID).</summary>
    public new const long SerialVersionUid = -2655102084935019329L;

    /// <summary>Action-map key of the "size all columns" action (Java <c>PACK_ALL_COMMAND</c>).</summary>
    private const string PACK_ALL_COMMAND = CColumnControlButton.COLUMN_CONTROL_MARKER + "packAll";

    /// <summary>The client-property key Java used to commit the edit when the cell loses focus.</summary>
    private const string TerminateEditOnFocusLostKey = "terminateEditOnFocusLost";

    private static readonly CLogger log = CLogger.GetCLogger(typeof(VTable));

    /// <summary>The tab shown.</summary>
    private readonly GridTab? m_mTab;

    /// <summary>The column-filter band under the header (port-only; see <see cref="EnsureFilterRow"/>).</summary>
    private FilterRow? m_filterRow;

    /// <summary>Creates the grid (Java <c>VTable()</c> plus the model binding the host performs).</summary>
    /// <param name="gridTab">the tab to show.</param>
    public VTable(GridTab gridTab)
        : base()
    {
        m_mTab = gridTab;
        //	Java's VTable had a live JTable model: getRowCount() reads the GridTab and getValueAt(row, col) queries it on demand
        //	(no copy of the rows). The ported DataGridView runs in VirtualMode for the same reason â€” the tab model owns the data and
        //	the grid asks for a cell value when it paints it.
        VirtualMode = true;
        CellValueNeeded += OnCellValueNeeded;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToResizeRows = true;
        RowHeadersVisible = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        MultiSelect = false;
        EditMode = DataGridViewEditMode.EditOnEnter;
        Dock = DockStyle.Fill;

        EnsureFilterRow();
        ParentChanged += (_, _) => EnsureFilterRow();
        //	Java: putClientProperty("terminateEditOnFocusLost", Boolean.TRUE).
        ClientProperties.Put(this, TerminateEditOnFocusLostKey, true);

        CreateColumns();
        LoadRows();

        //	Java sizes the columns once its model is set (APanel calls vTable.autoSize(true) after setupVTable).
        AutoSize(true);

        //	Java: new VTableExcelAdapter(this) â€” the copy/paste key handling.
        _ = new VTableExcelAdapter(this);

        //	Java: getActionMap().put(PACK_ALL_COMMAND, createPackAllAction()).
        PutAction(PACK_ALL_COMMAND, CreatePackAllAction());

        //	Java's JTable scrolls inside a JScrollPane painting MetalScrollBarUI; the port docks the Metal bar over the native one.
        GridMetalScrollBars.Attach(this);
    }

    /// <summary>The tab shown (Java <c>getMTable</c>).</summary>
    /// <returns>the tab.</returns>
    public GridTab? GetMTable() => m_mTab;

    /// <summary>
    /// Creates the "Size All Column" action (Java <c>createPackAllAction</c>): a port action whose
    /// <see cref="CColumnControlButton.ColumnControlAction.ActionPerformed"/> calls <see cref="PackAll"/>.
    /// </summary>
    /// <returns>the action, registered by the constructor under <c>PACK_ALL_COMMAND</c>.</returns>
    private CColumnControlButton.ColumnControlAction CreatePackAllAction()
        => new PackAllAction(this);

    /// <summary>
    /// Sizes all columns to fit their content (Java <c>packAll</c>): the inherited
    /// <see cref="CTable.AutoSize(bool)"/> with the identifier test.
    /// </summary>
    public void PackAll() => AutoSize(true);
    /// <summary>
    /// Adds the column-filter band: a frozen row directly below the header, as tall as the header, with one text box per column
    /// (port-only, user request). Enter or leaving the box applies the filter to the tab through an <c>MQuery</c> restriction.
    /// </summary>
    /// <summary>Attaches the filter band again after the host cleared its controls (port-only).</summary>
    public void EnsureFilterBand() => EnsureFilterRow();
    /// <summary>
    /// Whether the port-only column-filter band is shown. It is OFF because Java has no such band: the band sat above the
    /// column header and read as a second header (user report "CColumnControlButton and column header show two times"),
    /// while Java's only column tools are the header itself and <c>CColumnControlButton</c>. Set to true to re-enable it.
    /// </summary>
    private static readonly bool EnableColumnFilterBand = false;


    private void EnsureFilterRow()
    {
        if (!EnableColumnFilterBand)
        {
            return;
        }

        if (m_mTab is null || IsDisposed)
        {
            return;
        }


        var host = Parent;
        if (host is null)
        {
            return;
        }

        if (m_filterRow is not null && !ReferenceEquals(m_filterRow.Parent, host))
        {
            m_filterRow.Dispose();
            m_filterRow = null;
        }

        if (m_filterRow is null)
        {
            m_filterRow = new FilterRow(this)
            {
                Dock = DockStyle.Top,
                Height = ColumnHeadersHeight,
            };
            host.Controls.Add(m_filterRow);
        }
        else if (!ReferenceEquals(m_filterRow.Parent, host))
        {
            host.Controls.Add(m_filterRow);
        }

        //	WinForms docks the controls in reverse collection order: the band must be the LAST child so its Top strip is taken
        host.Controls.SetChildIndex(m_filterRow, host.Controls.Count - 1);
        Scroll += (_, _) => m_filterRow?.SyncColumns();
        m_filterRow.SyncColumns();
        ColumnWidthChanged += (_, _) => m_filterRow?.SyncColumns();
        Scroll += (_, _) => m_filterRow?.SyncColumns();
        m_filterRow.SyncColumns();
        RepositionColumnControl();	//	the header moved down by the band height
    }


    /// <summary>Applies the filter boxes as a LIKE restriction on the tab and re-queries it.</summary>
    private void ApplyFilter()
    {
        if (m_mTab is null || m_filterRow is null)
        {
            return;
        }

        var query = new Compiere.Model.MQuery();
        var any = false;
        foreach (var (columnName, value) in m_filterRow.GetValues())
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            query.AddRestriction(columnName, Compiere.Model.MQuery.LIKE, "%" + value.Trim() + "%");
            any = true;
        }

        if (!any)
        {
            return;
        }

        m_mTab.SetQuery(query);
        m_mTab.Query(false);
        LoadRows();
    }


    /// <summary>
    /// Property-change listener for the tab's bound <c>CurrentRow</c> property: selects the current row when it is not
    /// already selected (Java <c>propertyChange</c>; required when navigating with the action buttons).
    /// </summary>
    /// <param name="evt">the property change.</param>
    public void PropertyChange(PropertyChangeEventArgs evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        if (!string.Equals(evt.PropertyName, GridTab.PROPERTY, StringComparison.Ordinal))
        {
            return;
        }

        var row = evt.NewValue switch
        {
            int value => value,
            null => -1,
            _ => Convert.ToInt32(evt.NewValue, System.Globalization.CultureInfo.InvariantCulture),
        };

        var selectedRow = CurrentRow?.Index ?? -1;
        if (row == selectedRow)
        {
            return;
        }

        log.Config(GridTab.PROPERTY + "=" + row + " from " + selectedRow);
        if (row < 0 || row >= Rows.Count)
        {
            return;
        }

        //	Java: setRowSelectionInterval(row, row); setColumnSelectionInterval(0, 0); scrollRectToVisible(getCellRect(...)).
        //	The ported grid is row-selected, and assigning the current cell scrolls it into view.
        Rows[row].Selected = true;
        _ = GridSelection.SelectRow(this, row);
        log.Config(GridTab.PROPERTY + "=" + row + " from " + selectedRow);
    }

    /// <summary>
    /// Returns the colour code of a row: the tab's <c>GridTable</c> compares the value of the colour column, negative = -1,
    /// positive = 1, otherwise 0 (Java <c>getColorCode</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <returns>the colour code.</returns>
    public int GetColorCode(int row)
    {
        if (m_mTab is null || row < 0 || row >= Rows.Count)
        {
            return 0;
        }

        return m_mTab.GetMTable()?.GetColorCode(row) ?? 0;
    }

    /// <summary>
    /// Sorts by a grid column. The model column is resolved from the grid column's name and the tab's <c>GridTable</c> is
    /// sorted, then the rows are re-read (Java's <c>sort(int)</c> override; it keeps the ascending toggle in the base
    /// fields).
    /// </summary>
    /// <param name="modelColumnIndex">the grid column index.</param>
    protected override void Sort(int modelColumnIndex)
    {
        var rows = Rows.Count;
        if (rows == 0)
        {
            return;
        }

        var table = m_mTab?.GetMTable();
        if (table is null || modelColumnIndex < 0 || modelColumnIndex >= Columns.Count)
        {
            base.Sort(modelColumnIndex);
            return;
        }

        sorting = true;
        try
        {
            //	Other sort column starts ascending; the same column toggles.
            p_asc = modelColumnIndex != p_lastSortIndex || !p_asc;
            p_lastSortIndex = modelColumnIndex;
            //
            log.Config("#" + modelColumnIndex + " - rows=" + rows + ", asc=" + p_asc);

            var columnName = Columns[modelColumnIndex].Name;
            var modelColumn = string.IsNullOrEmpty(columnName) ? modelColumnIndex : table.FindColumn(columnName);
            if (modelColumn < 0)
            {
                modelColumn = modelColumnIndex;
            }

            table.Sort(modelColumn, p_asc);
        }
        finally
        {
            sorting = false;
        }

        //	Re-read the re-ordered rows (Java's table model fired "Sorted" and its JTable repainted itself).
        LoadRows();
    }

    /// <summary>
    /// Transfers the focus to the editor of a cell after starting the edit (Java <c>editCellAt</c>), because the editor of
    /// a multi-component <c>VEditor</c> did not get it automatically.
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <param name="e">the event that triggered the edit (unused in the port, as in Java's body).</param>
    /// <returns>whether the cell is editing.</returns>
    public bool EditCellAt(int row, int column, EventArgs? e)
    {
        _ = e;
        if (row < 0 || row >= Rows.Count || column < 0 || column >= Columns.Count)
        {
            return false;
        }

        try
        {
            CurrentCell = Rows[row].Cells[column];
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentOutOfRangeException)
        {
            log.Fine("editCellAt " + row + "/" + column + ": " + exception.Message);
            return false;
        }

        if (!BeginEdit(true))
        {
            return false;
        }

        //	Java: if (ed instanceof VEditor) ((Component)ed).requestFocus(); else if (ed instanceof VCellEditor)
        //	((Component)((VCellEditor)ed).getEditor()).requestFocus();
        (EditingControl as Control)?.Focus();
        return true;
    }

    /// <summary>
    /// Changes the selection and, when the cell is editable, starts editing it and gives the focus to the editor (Java
    /// <c>changeSelection</c>, the fix for immediate editing in the multi-row view).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <param name="toggle">whether to toggle the row's selection.</param>
    /// <param name="extend">whether to extend the selection.</param>
    public void ChangeSelection(int row, int column, bool toggle, bool extend)
    {
        if (row < 0 || row >= Rows.Count || column < 0 || column >= Columns.Count)
        {
            return;
        }

        try
        {
            if (toggle)
            {
                Rows[row].Selected = !Rows[row].Selected;
            }
            else if (!extend)
            {
                ClearSelection();
            }

            Rows[row].Selected = true;
            CurrentCell = Rows[row].Cells[column];
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentOutOfRangeException)
        {
            log.Fine("changeSelection " + row + "/" + column + ": " + exception.Message);
            return;
        }

        var cell = Rows[row].Cells[column];
        if (!ReadOnly && !Rows[row].ReadOnly && !Columns[column].ReadOnly && !cell.ReadOnly)
        {
            //	Java: this.editCellAt(row, column); this.transferFocus().
            _ = EditCellAt(row, column, EventArgs.Empty);
        }
    }

    /// <summary>Creates one column per grid field (Java <c>VTable</c> built a <c>TableColumn</c> per field).</summary>
    private void CreateColumns()
    {
        Columns.Clear();
        if (m_mTab is null)
        {
            return;
        }

        foreach (var field in m_mTab.GetFields())
        {
            if (field is null || !field.IsDisplayedGrid())
            {
                continue;
            }

            var column = new DataGridViewTextBoxColumn
            {
                Name = field.GetColumnName(),
                HeaderText = field.GetHeader(),
                ReadOnly = field.IsReadOnly(),
                //	The grid sorts through the model, not through DataGridView's own (unbound-grid) sorting.
                SortMode = DataGridViewColumnSortMode.NotSortable,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            };
            Columns.Add(column);
        }
    }

    /// <summary>Publishes the model's row count to the grid (Java <c>JTable</c> re-reading <c>getRowCount()</c>).</summary>
    /// <remarks>
    /// In VirtualMode the cells are not stored: <see cref="OnCellValueNeeded"/> reads each value from the <see cref="GridTab"/> when the
    /// grid needs it, so this method only keeps <see cref="DataGridView.RowCount"/> in step with the model (plus the current-row selection).
    /// </remarks>
    public void LoadRows()
    {
        if (m_mTab is null)
        {
            return;
        }

        var rowCount = m_mTab.GetRowCount();
        if (RowCount != rowCount)
        {
            RowCount = rowCount;
        }

        if (rowCount > 0)
        {
            var current = m_mTab.GetCurrentRow();
            if (current >= 0 && current < rowCount)
            {
                _ = GridSelection.SelectRow(this, current);
            }
        }
    }

    /// <summary>Provides one cell's typed value from the tab model (Java <c>GridTable.getValueAt(row, column)</c>).</summary>
    /// <param name="sender">the grid.</param>
    /// <param name="e">the requested cell.</param>
    private void OnCellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        _ = sender;
        if (m_mTab is null || e.RowIndex < 0 || e.RowIndex >= RowCount || e.ColumnIndex < 0 || e.ColumnIndex >= Columns.Count)
        {
            return;
        }

        var columnName = Columns[e.ColumnIndex].Name;
        if (string.IsNullOrEmpty(columnName))
        {
            return;
        }

        //	Java: ((GridTable)getModel()).getValueAt(row, column) â€” the typed value (Boolean, BigDecimal, Timestamp, ...);
        //	the Java cell renderers format it and the native grid would otherwise show object.ToString().
        e.Value = m_mTab.GetValue(e.RowIndex, columnName);
    }


    /// <summary>Moves the model and the grid to a row (Java <c>navigate</c>).</summary>
    /// <param name="row">target row.</param>
    public void Navigate(int row)
    {
        if (m_mTab is null)
        {
            return;
        }

        m_mTab.Navigate(row);
        var current = m_mTab.GetCurrentRow();
        if (current >= 0 && current < Rows.Count)
        {
            _ = GridSelection.SelectRow(this, current);
        }
    }

    /// <summary>Commits a cell edit into the tab model (Java <c>VEditor.setValue</c> via the cell editor).</summary>
    /// <param name="row">row index.</param>
    /// <param name="columnName">column name.</param>
    /// <param name="text">new value.</param>
    /// <returns>the model message, or <see langword="null"/> when accepted.</returns>
    public string? SetValue(int row, string columnName, string? text)
    {
        if (m_mTab is null)
        {
            return null;
        }

        m_mTab.Navigate(row);
        return m_mTab.SetValue(columnName, text);
    }

    /// <summary>Re-reads the grid after a model change.</summary>
    public void DataRefresh() => LoadRows();

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
        => "VTable[" + (m_mTab?.GetTableModel()?.ToString() ?? string.Empty) + "]";

    /// <summary>
    /// The "size all columns" action (Java's <c>BoundAction</c> with the <c>packAll</c> callback). The SwingX
    /// <c>BoundAction</c> and its long description have no counterpart; <see cref="CColumnControlButton.ColumnControlAction"/>
    /// carries name, command, enabled state and icon only.
    /// </summary>
    private sealed class PackAllAction : CColumnControlButton.ColumnControlAction
    {
        /// <summary>The table whose columns are sized.</summary>
        private readonly VTable m_table;

        /// <summary>Creates the action for a table (Java's callback registration).</summary>
        /// <param name="table">the table.</param>
        public PackAllAction(VTable table)
            : base("Size All Column")
        {
            m_table = table;
            SetActionCommand(PACK_ALL_COMMAND);
        }

        /// <summary>
        /// Sizes all columns (Java's <c>BoundAction</c> callback to <c>packAll</c>).
        /// </summary>
        public override void ActionPerformed() => m_table.PackAll();
    }

    /// <summary>
    /// The column-filter band of the grid (port-only, user request): a strip directly below the column header, as tall as the
    /// header, holding one text box per visible column. Enter (or leaving a box) applies the typed values as <c>LIKE</c>
    /// restrictions on the tab and re-queries it.
    /// </summary>
    private sealed class FilterRow : Panel
    {
        /// <summary>Horizontal scroll offset of the grid, so the boxes follow the columns when the grid scrolls.</summary>
        private readonly VTable m_table;

        /// <summary>The text boxes by column name.</summary>
        private readonly Dictionary<string, TextBox> m_boxes = new();

        /// <summary>Creates the band for a table.</summary>
        /// <param name="table">the table.</param>
        public FilterRow(VTable table)
        {
            m_table = table;
            //	Theme colours, like the grid itself (Java has no filter band; the port keeps it native to the grid style).
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetTableHeaderBackground();
            AutoScroll = false;
            SyncColumns();
        }

        /// <summary>Re-creates the boxes so they match the current columns and their widths/positions.</summary>
        public void SyncColumns()
        {
            Name = "gc_filterRow";	//	the host may clear control names when it re-parents the grid

            if (m_table.IsDisposed || m_table.ColumnCount == 0)
            {
                return;
            }
            var known = new HashSet<string>();
            var left = -m_table.HorizontalScrollingOffset;
            foreach (DataGridViewColumn column in m_table.Columns)
            {
                if (!column.Visible)
                {
                    continue;
                }

                known.Add(column.Name);
                if (!m_boxes.TryGetValue(column.Name, out var box))
                {
                    box = new TextBox
                    {
                        Name = "filter_" + column.Name,
                        BorderStyle = BorderStyle.FixedSingle,
                        Font = m_table.Font,
                        //	No placeholder text: it repeated the column header inside the band ("header shown twice").
                        AccessibleDescription = column.HeaderText,
                    };
                    box.KeyDown += (_, e) =>
                    {
                        if (e.KeyCode == Keys.Enter)
                        {
                            e.Handled = true;
                            e.SuppressKeyPress = true;
                            m_table.ApplyFilter();
                        }
                    };
                    box.Leave += (_, _) => m_table.ApplyFilter();
                    m_boxes[column.Name] = box;
                    Controls.Add(box);
                }

                box.Visible = true;
                box.SetBounds(left, 2, Math.Max(20, column.Width - 2), Math.Max(18, Height - 5));
                left += column.Width;
            }

            foreach (var pair in m_boxes)
            {
                if (!known.Contains(pair.Key))
                {
                    pair.Value.Visible = false;
                }
            }
        }

        /// <summary>The typed values by column name (empty boxes omitted).</summary>
        /// <returns>the values.</returns>
        public IEnumerable<(string ColumnName, string Value)> GetValues()
        {
            foreach (var pair in m_boxes)
            {
                yield return (pair.Key, pair.Value.Text);
            }
        }

        /// <summary>Repaints the band with its background and the column separators.</summary>
        /// <param name="e">the paint event.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(global::Adempiere.Plaf.AdempierePLAF.GetTableLine());
            var left = -m_table.HorizontalScrollingOffset;
            foreach (DataGridViewColumn column in m_table.Columns)
            {
                if (!column.Visible)
                {
                    continue;
                }

                left += column.Width;
                var x = left - 1;
                if (x > 0 && x < Width)
                {
                    e.Graphics.DrawLine(pen, x, 0, x, Height - 1);
                }
            }

            e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }
    }
}
