using System.Drawing;
using Compiere.Drawing;

namespace Compiere.Grid;

/// <summary>
/// UI-independent model of a ported grid: columns, rows of cell texts, the selected row and the sort state.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why:</b> Java separates the table model (<c>VTableModel</c>/<c>MiniTable</c> having a <c>TableModel</c>) from the view that
/// paints it. The WinForms port kept that data inside a <c>DataGridView</c>; the Avalonia table needs the same model, and the plan's
/// P3 asks for the model/view split. This class is that model: it owns the columns/rows, the selection and the sorting rule, and it
/// is independent of any UI toolkit so both clients can drive a view from it.
/// </para>
/// <para>
/// <b>Sorting</b> follows the Java table header behaviour: toggling the same column flips the direction and the second click on a
/// different column starts ascending; the comparison is numeric when both cells parse as numbers (the Java renderer's natural sort
/// for numeric columns), otherwise ordinal string comparison.
/// </para>
/// </remarks>
public sealed class GridModel
{
    private readonly List<GridColumnDefinition> m_columns = [];
    private readonly List<string?[]> m_rows = [];
    private int[] m_order = [];

    /// <summary>The columns.</summary>
    public IReadOnlyList<GridColumnDefinition> Columns => m_columns;

    /// <summary>The row count.</summary>
    public int RowCount => m_rows.Count;

    /// <summary>The selected row index, or -1.</summary>
    public int SelectedRow { get; set; } = -1;

    /// <summary>The selected column index (Java <c>JTable.getSelectedColumn</c>), or -1.</summary>
    public int SelectedColumn { get; set; } = -1;

    /// <summary>The sorted column index, or -1 when unsorted.</summary>
    public int SortColumn { get; private set; } = -1;

    /// <summary>Whether the sort direction is descending.</summary>
    public bool SortDescending { get; private set; }

    /// <summary>Adds a column and returns its index.</summary>
    /// <param name="column">the column definition.</param>
    /// <returns>the index.</returns>
    public int AddColumn(GridColumnDefinition column)
    {
        ArgumentNullException.ThrowIfNull(column);
        m_columns.Add(column);
        return m_columns.Count - 1;
    }

    /// <summary>Adds a row (padded/truncated to the current column count).</summary>
    /// <param name="cells">the cell texts.</param>
    public void AddRow(params string?[] cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var row = new string?[m_columns.Count];
        for (var index = 0; index < row.Length && index < cells.Length; index++)
        {
            row[index] = cells[index];
        }

        m_rows.Add(row);
        ReseedOrder();
    }

    /// <summary>Removes all rows (keeps the columns and the sort state).</summary>
    public void ClearRows()
    {
        m_rows.Clear();
        m_order = [];
        SelectedRow = -1;
    }

    /// <summary>The cell texts of a row in display order.</summary>
    /// <param name="displayRow">the zero-based display row.</param>
    /// <returns>the cells, or <see langword="null"/> when out of range.</returns>
    public string?[]? GetRow(int displayRow)
    {
        if (displayRow < 0 || displayRow >= m_order.Length)
        {
            return null;
        }

        return m_rows[m_order[displayRow]];
    }

    /// <summary>The absolute model row of a display row (the inverse of the current sort order).</summary>
    /// <param name="displayRow">the display row.</param>
    /// <returns>the model row index, or -1.</returns>
    public int GetModelRow(int displayRow)
        => displayRow >= 0 && displayRow < m_order.Length ? m_order[displayRow] : -1;

    /// <summary>
    /// Sorts by a column (Java <c>TableRowSorter.toggleSortOrder</c>): the same column flips the direction, a new column starts
    /// ascending; the order is rebuilt afterwards.
    /// </summary>
    /// <param name="column">the column index; out-of-range values clear the sort.</param>
    public void SortByColumn(int column)
    {
        if (column < 0 || column >= m_columns.Count)
        {
            SortColumn = -1;
            SortDescending = false;
            ReseedOrder();
            return;
        }

        if (SortColumn == column)
        {
            SortDescending = !SortDescending;
        }
        else
        {
            SortColumn = column;
            SortDescending = false;
        }

        m_order = Order();
        SelectedRow = SelectedRow >= 0 && SelectedRow < m_rows.Count ? SelectedRow : -1;
    }

    /// <summary>The display order after the last sort (identity when unsorted).</summary>
    /// <returns>the model row indices in display order.</returns>
    public IReadOnlyList<int> GetDisplayOrder() => m_order;

    /// <summary>
    /// Sets a column's width (Java <c>TableColumn.setPreferredWidth</c>, used by the header resize grip).
    /// </summary>
    /// <param name="column">the column index.</param>
    /// <param name="width">the new width in pixels (clamped to 24..1000).</param>
    /// <summary>Removes a column and its cell data (used when a window layout replaces the grid's columns).</summary>
    /// <param name="column">the column index.</param>
    public void RemoveColumnAt(int column)
    {
        if (column < 0 || column >= m_columns.Count)
        {
            return;
        }

        m_columns.RemoveAt(column);
        for (var index = 0; index < m_rows.Count; index++)
        {
            var cells = m_rows[index];
            var trimmed = new string?[Math.Max(0, cells.Length - 1)];
            Array.Copy(cells, 0, trimmed, 0, column);
            Array.Copy(cells, column + 1, trimmed, column, cells.Length - column - 1);
            m_rows[index] = trimmed;
        }

        if (SortColumn == column)
        {
            SortColumn = -1;
        }
        else if (SortColumn > column)
        {
            SortColumn--;
        }
    }

    public void SetColumnWidth(int column, int width)
    {
        if (column < 0 || column >= m_columns.Count)
        {
            return;
        }

        var clamped = Math.Clamp(width, 24, 1000);
        m_columns[column] = m_columns[column] with { Width = clamped };
    }

    /// <summary>
    /// Shows or hides a column (the Java column control button's "hide/show column" action): hidden columns keep their data and
    /// are skipped by the view.
    /// </summary>
    /// <param name="column">the column index.</param>
    /// <param name="visible">whether the column is visible.</param>
    public void SetColumnVisible(int column, bool visible)
    {
        if (column < 0 || column >= m_columns.Count)
        {
            return;
        }

        m_columns[column] = m_columns[column] with { Visible = visible };
    }

    /// <summary>
    /// Moves a column to another position (Java's column reorder by dragging the header): the order changes and the data rows
    /// follow because the cells are stored per column index.
    /// </summary>
    /// <param name="from">the source column index.</param>
    /// <param name="to">the target column index.</param>
    public void MoveColumn(int from, int to)
    {
        if (from < 0 || from >= m_columns.Count || to < 0 || to >= m_columns.Count || from == to)
        {
            return;
        }

        var column = m_columns[from];
        m_columns.RemoveAt(from);
        m_columns.Insert(to, column);
        foreach (var row in m_rows)
        {
            var cell = row[from];
            for (var index = from; index < to; index++)
            {
                row[index] = row[index + 1];
            }

            for (var index = from; index > to; index--)
            {
                row[index] = row[index - 1];
            }

            row[to] = cell;
        }

        if (SortColumn == from)
        {
            SortColumn = to;
        }
        else if (SortColumn >= 0)
        {
            if (SortColumn > from && SortColumn <= to)
            {
                SortColumn--;
            }
            else if (SortColumn < from && SortColumn >= to)
            {
                SortColumn++;
            }
        }
    }

    /// <summary>Whether a cell can be edited (Java <c>TableModel.isCellEditable</c>; the port's model cells are editable).</summary>
    /// <param name="displayRow">the display row.</param>
    /// <param name="column">the column index.</param>
    /// <returns>whether the cell accepts an edit.</returns>
    public bool IsCellEditable(int displayRow, int column)
        => displayRow >= 0 && displayRow < m_order.Length && column >= 0 && column < m_columns.Count;

    /// <summary>Reads a cell's text (Java <c>TableModel.getValueAt</c>).</summary>
    /// <param name="displayRow">the display row.</param>
    /// <param name="column">the column index.</param>
    /// <returns>the cell text, or <see langword="null"/>.</returns>
    public string? GetCell(int displayRow, int column)
    {
        if (!IsCellEditable(displayRow, column))
        {
            return null;
        }

        return m_rows[m_order[displayRow]][column];
    }

    /// <summary>Writes a cell's text (Java <c>TableModel.setValueAt</c>).</summary>
    /// <param name="displayRow">the display row.</param>
    /// <param name="column">the column index.</param>
    /// <param name="value">the new text.</param>
    public void SetCell(int displayRow, int column, string? value)
    {
        if (!IsCellEditable(displayRow, column))
        {
            return;
        }

        m_rows[m_order[displayRow]][column] = value;

        //	A sorted column must re-sort after an edit (Java's sorter listens to the model).
        if (SortColumn == column)
        {
            ReseedOrder();
        }
    }

    /// <summary>Keeps the current sort when new rows arrive (Java's sorter re-sorts on model changes).</summary>
    private void ReseedOrder() => m_order = Order();

    private int[] Order()
    {
        if (SortColumn < 0 || m_rows.Count == 0)
        {
            return [.. Enumerable.Range(0, m_rows.Count)];
        }

        var indices = Enumerable.Range(0, m_rows.Count).ToArray();
        var comparer = new CellComparer();
        Array.Sort(indices, (left, right) => comparer.Compare(m_rows[left][SortColumn], m_rows[right][SortColumn]));
        if (SortDescending)
        {
            Array.Reverse(indices);
        }

        return indices;
    }

    /// <summary>Cell comparison of the Java table sorter: numeric when both sides parse, otherwise ordinal.</summary>
    private sealed class CellComparer : IComparer<string?>
    {
        public int Compare(string? x, string? y)
        {
            var left = x ?? string.Empty;
            var right = y ?? string.Empty;
            if (decimal.TryParse(left, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var leftNumber)
                && decimal.TryParse(right, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var rightNumber))
            {
                return leftNumber.CompareTo(rightNumber);
            }

            return string.CompareOrdinal(left, right);
        }
    }
}
