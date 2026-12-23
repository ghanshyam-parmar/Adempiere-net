using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Report.Core;

/// <summary>
/// The table that presents <see cref="RModel"/> information: it builds its columns from the report model, installs the
/// per-column renderers, sizes the columns to their content and sorts by a column on a header click. Port of
/// <c>org.compiere.report.core.ResultTable</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JTable</c> over a <see cref="ResultTableModel"/> and implements <c>MouseListener</c>; the port
/// derives from the ported <see cref="CTable"/> (a <see cref="DataGridView"/>) and keeps the model in
/// <see cref="ResultTableModel"/>. It is the table the ported <see cref="Compiere.Acct.AcctViewer"/> embeds.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="CTable"/>/<see cref="DataGridView"/>; <c>TableModel</c> → the inner model plus the
/// grid's rows, kept in step by <see cref="SetModel"/> and the private reload. <c>getValueAt</c>/<c>setValueAt</c> →
/// <see cref="GetValueAt"/>/<see cref="SetValueAt"/> (delegating to the model, as <c>JTable</c> did).</item>
/// <item><c>TableColumn</c>/<c>TableColumnModel</c> → <see cref="DataGridViewColumn"/>; <c>setHeaderValue</c> →
/// <see cref="DataGridViewColumn.HeaderText"/>; <c>setCellRenderer</c> → the port's
/// <see cref="IDataGridViewCellRenderer"/> instance kept per column (an unbound grid cannot host renderer controls) and
/// applied through the <see cref="DataGridView.CellFormatting"/> event, which copies the renderer control's text and
/// alignment onto the cell (the cell keeps the standard WinForms grid font and background — see <see cref="CTable"/>);
/// <c>getPreferredWidth</c> → <see cref="DataGridViewColumn.Width"/>.</item>
/// <item><c>setCellSelectionEnabled(false)</c>/<c>setColumnSelectionAllowed(false)</c>/<c>setRowSelectionAllowed(false)</c>
/// and <c>SINGLE_SELECTION</c> → <see cref="DataGridView.MultiSelect"/> = <see langword="false"/> on the row-based grid
/// (a <see cref="DataGridView"/> cannot enable cell and row selection at the same time);
/// <c>AUTO_RESIZE_OFF</c> is <see cref="DataGridViewAutoSizeColumnsMode.None"/>, which <see cref="CTable"/> already
/// sets.</item>
/// <item><c>setCellEditor(new ResultTableCellEditor())</c> → the <see cref="ResultTableCellEditor"/> instance is created
/// and reachable through <see cref="GetCellEditor"/>, but a <see cref="DataGridView"/> has no table-wide default editor
/// to install (the same documented gap the ported <see cref="Compiere.MiniGrid.MiniTable"/> records).</item>
/// <item><c>MouseListener</c>/<c>MouseEvent</c> → the <see cref="DataGridView.ColumnHeaderMouseClick"/> and
/// <see cref="DataGridView.CellClick"/> events: a header click sorts, a cell click only logs (Java's
/// <c>mouseClicked</c> body for a cell was empty). The empty <c>mousePressed</c>/<c>mouseReleased</c>/<c>mouseEntered</c>/
/// <c>mouseExited</c> implementations need no counterpart.</item>
/// <item><c>getColumnModel().getColumnIndexAtX(x)</c> → <see cref="DataGridViewCellMouseEventArgs.ColumnIndex"/> and
/// <c>convertColumnIndexToModel(col)</c> → the same index, because the port creates the columns in model order and
/// <see cref="CTable"/> does not reorder them.</item>
/// <item><b>Sorting:</b> Java sorted the live model list in place with <see cref="MSort"/> (<c>Collections.sort</c>, which
/// is stable) and let the table repaint. A <see cref="DataGridView"/> cannot be re-ordered in place, so the port sorts
/// the model's row list with the same <see cref="MSort"/> through a stable LINQ ordering, writes it back and rebuilds the
/// rows — the model and the grid can never diverge. <see cref="CTable"/> also subscribes its own header-click sort in its
/// constructor; that handler runs first and re-orders the rows by the same key, and this rebuild then replaces them, so
/// the final order is the model's (the intermediate step is redundant but harmless). Selection is not restored after the
/// rebuild (Java's in-place model sort never touched the selection; a rebuilt grid loses it) — documented UI
/// deviation.</item>
/// <item><b>Auto-size:</b> Java's own <c>autoSize()</c> (SLACK 8, MAXSIZE 300, first 30 rows) is ported as
/// <see cref="AutoSizeColumns"/> rather than <see cref="CTable.AutoSize(bool)"/>, whose constants and row window differ
/// (it is the ported <c>CTable</c> sizing).</item>
/// <item><b>Boolean cells:</b> a Yes/No column's check box is painted as a centred <c>X</c> glyph, the port's convention
/// for an unbound grid (the same choice the ported <see cref="Compiere.MiniGrid.MiniTable"/> documents).</item>
/// <item><c>log.config(reportModel.toString())</c> → <see cref="CLogger.Config"/>; <c>Level.SEVERE</c> →
/// <see cref="LogLevel.Severe"/>; <c>level</c> formatting of the header mismatch is kept.</item>
/// </list>
/// <para><b>Port gaps:</b> the <c>TableModel</c> overload of <c>setModel</c> (Java only had it so the default constructor's
/// <c>super.setModel</c> call would compile; an unbound <see cref="DataGridView"/> has no model object to replace) and
/// the <c>tableChanged(TableModelEvent)</c> override (the model event is an <see cref="EventHandler"/> on
/// <see cref="ResultTableModel"/>, which already rebuilds the rows, so there is no type to log). The Java cell
/// renderer/editor control instances stay reachable through <see cref="GetCellRenderer"/>/<see cref="GetCellEditor"/>;
/// their visuals are applied natively.</para>
/// </remarks>
public class ResultTable : CTable
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2633317327407673345L;

    /// <summary>The glyph that paints a checked Yes/No cell (the port's substitute for the renderer's check box).</summary>
    private const string CheckedGlyph = "X";

    /// <summary>Last model index sorted (Java <c>m_lastSortIndex</c>).</summary>
    private int m_lastSortIndex = -1;

    /// <summary>Sort direction (Java <c>m_asc</c>).</summary>
    private bool m_asc = true;

    /// <summary>The report model (Java <c>m_model</c>).</summary>
    private RModel? m_model;

    /// <summary>The table model built by <see cref="SetModel"/> (Java's <c>getModel()</c>).</summary>
    private ResultTableModel? m_resultModel;

    /// <summary>The cell renderers, by column (Java's <c>TableColumn#setCellRenderer</c> target).</summary>
    private readonly List<ResultTableCellRenderer?> m_cellRenderers = new();

    /// <summary>The table-wide cell editor (Java <c>setCellEditor</c>); a grid has no table-level editor to install.</summary>
    private readonly ResultTableCellEditor m_cellEditor;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ResultTable));

    /// <summary>
    /// Creates the result table (Java <c>ResultTable()</c>): single row selection, no auto-resize, the read-only cell
    /// editor and the mouse handling for the header sort.
    /// </summary>
    public ResultTable()
    {
        //  Java: setCellSelectionEnabled(false); setColumnSelectionAllowed(false); setRowSelectionAllowed(false);
        //        setSelectionMode(ListSelectionModel.SINGLE_SELECTION)
        //  The ported CTable is row based; single row selection is the closest WinForms mode.
        MultiSelect = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        //  Java: setAutoResizeMode(JTable.AUTO_RESIZE_OFF) — CTable's constructor already sets
        //  DataGridViewAutoSizeColumnsMode.None.

        //  Default Editor
        m_cellEditor = new ResultTableCellEditor();

        //  Mouse Listener (Java: addMouseListener(this); getTableHeader().addMouseListener(this))
        ColumnHeaderMouseClick += OnColumnHeaderMouseClick;
        CellClick += OnCellClick;
        //  Java's renderer painted the cells; the port applies its text and alignment here (the font and background stay
        //  the standard WinForms grid defaults — see CTable).
        CellFormatting += OnCellFormatting;
    }   //  ResultTable

    /// <summary>
    /// Creates the result table for a report model (Java <c>ResultTable(RModel)</c>).
    /// </summary>
    /// <param name="reportModel">the report model.</param>
    public ResultTable(RModel reportModel)
        : this()
    {
        SetModel(reportModel);
    }   //  ResultTable

    /// <summary>
    /// Sets the report model: creates the table model, builds one column per report column with its renderer, loads the
    /// rows and sizes the columns (Java <c>setModel(RModel)</c>).
    /// </summary>
    /// <param name="reportModel">the report model.</param>
    public void SetModel(RModel reportModel)
    {
        ArgumentNullException.ThrowIfNull(reportModel);
        s_log.Config(reportModel.ToString() ?? string.Empty);
        m_model = reportModel;
        if (m_resultModel is not null)
        {
            m_resultModel.TableChanged -= OnTableChanged;
        }

        m_resultModel = new ResultTableModel(reportModel);
        m_resultModel.TableChanged += OnTableChanged;
        BuildColumns(reportModel);
        ReloadRows();
        AutoSizeColumns();
    }   //  setModel

    /// <summary>
    /// Builds one grid column per report column and installs its renderer (the body of Java's
    /// <c>setModel(RModel)</c> after <c>super.setModel(new ResultTableModel(...))</c>).
    /// </summary>
    /// <param name="reportModel">the report model.</param>
    private void BuildColumns(RModel reportModel)
    {
        m_cellRenderers.Clear();
        Columns.Clear();
        for (var i = 0; i < reportModel.GetColumnCount(); i++)
        {
            var rc = reportModel.GetRColumn(i);
            var header = rc.GetColHeader() ?? string.Empty;
            var column = new DataGridViewTextBoxColumn
            {
                //  Java's TableColumn identifier is the report column name; a DataGridView requires unique column names,
                //  so the port uses the positional name (no member reads the grid column name).
                Name = "Column" + i,
                HeaderText = header,
                //  Java's cell editor and model never allow editing, so the grid cells are read-only; the values are
                //  formatted by the renderers through CellFormatting.
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
            };
            Columns.Add(column);

            //  Set Editor/Renderer
            var tableColumn = Columns[i];
            if (string.Equals(rc.GetColHeader(), tableColumn.HeaderText, StringComparison.Ordinal))
            {
                var rtcr = new ResultTableCellRenderer(reportModel, rc);
                m_cellRenderers.Add(rtcr);
            }
            else
            {
                s_log.Log(LogLevel.Severe,
                    "RColumn=" + rc.GetColHeader() + " <> TableColumn=" + tableColumn.HeaderText);
                m_cellRenderers.Add(null);
            }
        }
    }   //  BuildColumns

    /// <summary>
    /// Rebuilds the grid rows from the model rows (the port's substitute for a bound grid).
    /// </summary>
    private void ReloadRows()
    {
        var model = m_resultModel;
        if (model is null)
        {
            return;
        }

        Rows.Clear();
        var columnCount = model.GetColumnCount();
        for (var row = 0; row < model.GetRowCount(); row++)
        {
            var values = new object?[columnCount];
            for (var col = 0; col < columnCount; col++)
            {
                values[col] = model.GetValueAt(row, col);
            }

            _ = Rows.Add(values);
        }
    }

    /// <summary>
    /// Returns the report model (Java <c>getRModel()</c>).
    /// </summary>
    /// <returns>the report model, or <see langword="null"/> before <see cref="SetModel(RModel)"/>.</returns>
    public RModel? GetRModel() => m_model;

    /// <summary>
    /// Returns the table model built from the report model (Java's <c>getModel()</c>).
    /// </summary>
    /// <returns>the table model, or <see langword="null"/> before <see cref="SetModel(RModel)"/>.</returns>
    internal ResultTableModel? GetTableModel() => m_resultModel;

    /// <summary>
    /// Returns the cell renderer installed for a column (the port's counterpart of
    /// <c>TableColumn#getCellRenderer</c>).
    /// </summary>
    /// <param name="column">the column index.</param>
    /// <returns>the renderer, or <see langword="null"/> when the column has none.</returns>
    internal ResultTableCellRenderer? GetCellRenderer(int column)
        => column >= 0 && column < m_cellRenderers.Count ? m_cellRenderers[column] : null;

    /// <summary>
    /// Returns the read-only cell editor of the table (Java's <c>getCellEditor()</c>).
    /// </summary>
    /// <returns>the editor.</returns>
    public ResultTableCellEditor GetCellEditor() => m_cellEditor;

    /// <summary>
    /// Gets a cell value from the model (Java <c>getValueAt(int, int)</c>).
    /// </summary>
    /// <param name="row">the row index.</param>
    /// <param name="col">the column index.</param>
    /// <returns>the value, or <see langword="null"/> when there is no model.</returns>
    public object? GetValueAt(int row, int col) => m_resultModel?.GetValueAt(row, col);

    /// <summary>
    /// Sets a cell value on the model (Java <c>setValueAt(Object, int, int)</c>).
    /// </summary>
    /// <param name="aValue">the value.</param>
    /// <param name="row">the row index.</param>
    /// <param name="col">the column index.</param>
    public void SetValueAt(object? aValue, int row, int col) => m_resultModel?.SetValueAt(aValue, row, col);

    /// <summary>
    /// The selected row, or -1 (Java <c>getSelectedRow()</c>).
    /// </summary>
    /// <returns>the row index.</returns>
    public int GetSelectedRow() => CurrentRow?.Index ?? -1;

    /// <summary>
    /// The selected column, or -1 (Java <c>getSelectedColumn()</c>).
    /// </summary>
    /// <returns>the column index.</returns>
    public int GetSelectedColumn() => CurrentCell?.ColumnIndex ?? -1;

    /// <summary>
    /// Handles a header click: sorts by the clicked column (Java's <c>mouseClicked</c> header branch).
    /// </summary>
    /// <param name="sender">the grid.</param>
    /// <param name="e">the mouse event.</param>
    private void OnColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        _ = sender;
        if (e.Button != MouseButtons.Left || e.ColumnIndex < 0 || e.ColumnIndex >= Columns.Count)
        {
            return;
        }

        //  Java: int mc = convertColumnIndexToModel(col); sort(mc); — the port's view order is the model order.
        SortByColumn(e.ColumnIndex);
    }

    /// <summary>
    /// Handles a cell click: logs the clicked column and the selection (Java's <c>mouseClicked</c> cell branch, whose body
    /// was empty apart from the log).
    /// </summary>
    /// <param name="sender">the grid.</param>
    /// <param name="e">the cell event.</param>
    private void OnCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        _ = sender;
        if (e.ColumnIndex < 0 || e.ColumnIndex >= Columns.Count)
        {
            return;
        }

        s_log.Fine("Column " + e.ColumnIndex + " = " + Columns[e.ColumnIndex].HeaderText
            + ", Table r=" + GetSelectedRow() + " c=" + GetSelectedColumn());
    }   //  mouseClicked

    /// <summary>
    /// Applies Java's cell renderer to a cell's text and alignment (Java's <c>getTableCellRendererComponent</c>, which is a
    /// control in the port). The cell's font and background stay the standard WinForms grid defaults.
    /// </summary>
    /// <param name="sender">the grid.</param>
    /// <param name="e">the formatting event.</param>
    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        _ = sender;
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex >= Rows.Count || e.CellStyle is null)
        {
            return;
        }

        var renderer = GetCellRenderer(e.ColumnIndex);
        if (renderer is null)
        {
            return;
        }

        var component = renderer.GetTableCellRendererComponent(this, e.Value, Rows[e.RowIndex].Selected, false,
            e.RowIndex, e.ColumnIndex);
        if (component is CheckBox check)
        {
            e.Value = check.Checked ? CheckedGlyph : string.Empty;
            e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            e.FormattingApplied = true;
        }
        else if (component is Label label)
        {
            e.Value = label.Text;
            e.CellStyle.Alignment = ToDataGridViewAlignment(label.TextAlign);
            e.FormattingApplied = true;
        }

    }

    /// <summary>
    /// Sizes the columns to their header and first rows' content (Java's private <c>autoSize()</c>: SLACK 8, MAXSIZE 300,
    /// first 30 rows).
    /// </summary>
    private void AutoSizeColumns()
    {
        s_log.Config("");
        const int slack = 8;        //  making sure it fits in a column
        const int maxSize = 300;    //  max size of a column
        //  For all columns
        for (var col = 0; col < Columns.Count; col++)
        {
            var column = Columns[col];
            var width = 0;

            //  Header (Java measured the header renderer's preferred size)
            width = TextRenderer.MeasureText(column.HeaderText, Font).Width + slack;

            //  Cells
            var renderer = GetCellRenderer(col);
            var maxRow = Math.Min(30, Rows.Count);      //  first 30 rows
            for (var row = 0; row < maxRow; row++)
            {
                var value = Rows[row].Cells[col].Value;
                var rowWidth = renderer is not null
                    ? renderer.GetTableCellRendererComponent(this, value, false, false, row, col)
                        .GetPreferredSize(Size.Empty).Width + slack
                    : TextRenderer.MeasureText(value?.ToString() ?? string.Empty, Font).Width + slack;
                width = Math.Max(width, rowWidth);
            }

            //  Width not greater ..
            width = Math.Min(maxSize, width);
            column.Width = width;
        }
    }   //  autoSize

    /// <summary>
    /// Sorts the report model's rows by a column and rebuilds the grid (Java's private
    /// <c>sort(int modelColumnIndex)</c>): the direction toggles when the same column is sorted again and starts
    /// ascending for another column.
    /// </summary>
    /// <param name="modelColumnIndex">the model column index.</param>
    private void SortByColumn(int modelColumnIndex)
    {
        var rows = RowCount;
        if (rows == 0)
        {
            return;
        }

        //  other column
        m_asc = modelColumnIndex != m_lastSortIndex || !m_asc;
        m_lastSortIndex = modelColumnIndex;
        //
        s_log.Config("#" + modelColumnIndex + " - rows=" + rows + ", asc=" + m_asc);
        var model = m_resultModel;
        if (model is null)
        {
            return;
        }

        //  Prepare sorting
        var sort = new MSort(0, null);
        sort.SetSortAsc(m_asc);
        //  Sort the data list - teo_sarca [ 1734327 ]
        //  Java sorted the live model list in place; the port sorts it stably into a new list and writes it back, so the
        //  model keeps the Java order and the grid can be rebuilt from it.
        var data = model.GetDataList();
        var ordered = data
            .Select(row => (Row: row, Key: row![modelColumnIndex]))
            .OrderBy(item => item.Key, sort)
            .Select(item => item.Row)
            .ToList();
        data.Clear();
        data.AddRange(ordered);
        ReloadRows();
    }   //  sort

    /// <summary>
    /// Handles a model change: logs it and rebuilds the rows (Java's <c>tableChanged(TableModelEvent)</c>, which let the
    /// <c>JTable</c> repaint from the model).
    /// </summary>
    /// <param name="sender">the model.</param>
    /// <param name="e">the event.</param>
    private void OnTableChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        s_log.Fine("TableChanged");
        ReloadRows();
    }

    /// <summary>
    /// Converts a <see cref="ContentAlignment"/> to the grid's <see cref="DataGridViewContentAlignment"/> for the cell
    /// style (the port maps the renderer label's alignment this way).
    /// </summary>
    /// <param name="alignment">the label alignment.</param>
    /// <returns>the cell alignment.</returns>
    private static DataGridViewContentAlignment ToDataGridViewAlignment(ContentAlignment alignment)
        => alignment switch
        {
            ContentAlignment.TopLeft => DataGridViewContentAlignment.TopLeft,
            ContentAlignment.TopCenter => DataGridViewContentAlignment.TopCenter,
            ContentAlignment.TopRight => DataGridViewContentAlignment.TopRight,
            ContentAlignment.MiddleLeft => DataGridViewContentAlignment.MiddleLeft,
            ContentAlignment.MiddleCenter => DataGridViewContentAlignment.MiddleCenter,
            ContentAlignment.MiddleRight => DataGridViewContentAlignment.MiddleRight,
            ContentAlignment.BottomLeft => DataGridViewContentAlignment.BottomLeft,
            ContentAlignment.BottomCenter => DataGridViewContentAlignment.BottomCenter,
            ContentAlignment.BottomRight => DataGridViewContentAlignment.BottomRight,
            _ => DataGridViewContentAlignment.NotSet,
        };
}   //  ResultTable
