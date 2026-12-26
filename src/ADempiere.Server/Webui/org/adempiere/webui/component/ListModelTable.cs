using org.adempiere.webui.@event;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ListModelTable</c> (396 J, partial): the generic list/table model (rows x columns,
/// data get/set, table-model listeners). The ZK ListModelList/sort plumbing is not ported yet.
/// </summary>
/// <typeparam name="T">the element type (Java <c>E</c>).</typeparam>
public class ListModelTable<T>
{
    /// <summary>The listeners (Java m_listeners).</summary>
    protected readonly List<WTableModelListener> m_listeners = [];

    private readonly List<object?[]> rows = [];
    private int noColumns;

    /// <summary>Java <c>ListModelTable()</c>.</summary>
    public ListModelTable()
    {
    }

    /// <summary>Java <c>ListModelTable(Collection collection)</c>.</summary>
    public ListModelTable(IEnumerable<T> collection)
    {
        foreach (var item in collection)
        {
            _ = addRow(item);
        }
    }

    /// <summary>The number of columns (Java getNoColumns).</summary>
    public int getNoColumns() => noColumns;

    /// <summary>Java <c>addColumn()</c>.</summary>
    public void addColumn()
    {
        noColumns++;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            Array.Resize(ref row, noColumns);
            rows[i] = row;
        }
    }

    /// <summary>Java <c>setNoColumns(int columns)</c>.</summary>
    public void setNoColumns(int columns) => noColumns = columns;

    /// <summary>The number of rows (Java getNoRows).</summary>
    public int getNoRows() => rows.Count;

    /// <summary>Java <c>getSize()</c> (ZK ListModelList): the row count.</summary>
    public int getSize() => rows.Count;

    /// <summary>Java <c>clear()</c>: removes all rows.</summary>
    public void clear() => rows.Clear();

    /// <summary>Java <c>getDataAt(int rowIndex, int columnIndex)</c>.</summary>
    public object? getDataAt(int rowIndex, int columnIndex)
    {
        if (rowIndex < 0 || rowIndex >= rows.Count || columnIndex < 0 || columnIndex >= rows[rowIndex].Length)
        {
            return null;
        }

        return rows[rowIndex][columnIndex];
    }

    /// <summary>Java <c>setDataAt(Object aValue, int row, int col)</c>.</summary>
    public void setDataAt(object? aValue, int row, int col)
    {
        if (row < 0 || row >= rows.Count)
        {
            return;
        }

        var values = rows[row];
        if (col >= values.Length)
        {
            Array.Resize(ref values, col + 1);
            rows[row] = values;
        }

        values[col] = aValue;
    }

    /// <summary>Java <c>setNoRows(int rowCount)</c>.</summary>
    public void setNoRows(int rowCount)
    {
        while (rows.Count < rowCount)
        {
            rows.Add(new object?[noColumns]);
        }

        while (rows.Count > rowCount)
        {
            rows.RemoveAt(rows.Count - 1);
        }
    }

    /// <summary>Adds a row (the collection ctor helper).</summary>
    public int addRow(T item)
    {
        rows.Add(new object?[noColumns]);
        rows[^1][0] = item;
        return rows.Count - 1;
    }

    /// <summary>Java <c>addTableModelListener</c>.</summary>
    public void addTableModelListener(WTableModelListener listener) => m_listeners.Add(listener);

    /// <summary>Java <c>removeTableModelListener</c>.</summary>
    public void removeTableModelListener(WTableModelListener listener) => m_listeners.Remove(listener);

    /// <summary>Java <c>getValueAt(int rowIndex, int columnIndex)</c>.</summary>
    public object? getValueAt(int rowIndex, int columnIndex) => getDataAt(rowIndex, columnIndex);

    /// <summary>Java <c>setValueAt(Object value, int row, int col)</c>.</summary>
    public void setValueAt(object? value, int row, int col) => setDataAt(value, row, col);

    /// <summary>Java <c>getRowCount()</c>.</summary>
    public int getRowCount() => rows.Count;

    /// <summary>Java <c>updateComponent(int row)</c>.</summary>
    public void updateComponent(int row)
    {
    }

    /// <summary>Java <c>updateComponent(int fromRow, int toRow)</c>.</summary>
    public void updateComponent(int fromRow, int toRow)
    {
    }

    private object? sorter;

    /// <summary>Java <c>setSorter(ListModelExt lme)</c>.</summary>
    public void setSorter(object? lme) => sorter = lme;

    /// <summary>Java <c>sort(Comparator cmpr, boolean ascending)</c>: sorts the rows with the comparator.</summary>
    public void sort(object? cmpr, bool ascending)
    {
        if (cmpr is IComparer<object?> comparer)
        {
            rows.Sort((a, b) => comparer.Compare(a, b));
        }
    }
}
