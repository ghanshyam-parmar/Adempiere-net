using org.adempiere.webui.@event;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ListModelTable</c> (Java 396 lines): the list/table model — a list of rows,
/// each row a list of cell objects, with a column count (rows are grown/shrunk to the column count), cell get/set with
/// the Java IllegalArgumentException messages, row count setting (new rows initialized to the column count), table-model
/// listeners fired on cell changes and sorts, sorting through a ListModelExt sorter or the comparator, the Swing-alias
/// getValueAt/setValueAt/getRowCount and row re-render requests (updateComponent).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java extends ZK <c>ListModelList</c> (the inner list, element access, add/remove/removeRange, sort, and
/// <c>fireEvent(ListDataEvent, from, to)</c>) → the port keeps the inner row list (<c>List&lt;List&lt;object?&gt;&gt;</c>)
/// with <c>getSize</c>/<c>getElementAt</c>/<c>getInnerList</c>/<c>add</c>/<c>remove</c>/<c>removeRange</c>; row lists
/// replace the Java <c>Vector</c>/<c>ArrayList</c> rows.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> with the same messages;
/// <c>IndexOutOfBoundsException</c> → the port checks/throws the same <see cref="ArgumentException"/> messages.</item>
/// <item><c>updateComponent(fromRow, toRow)</c>: Java fires a ZK <c>ListDataEvent.CONTENTS_CHANGED</c> when a current
/// execution exists; the ported <c>ListModelList</c>/<c>ListDataListener</c> event plumbing is not ported, so the
/// request is recorded in <see cref="UpdateRequests"/> and, when set, forwarded to
/// <see cref="OnUpdateComponent"/> (the host/listbox layer re-renders the rows).</item>
/// <item><c>sort(Comparator, boolean)</c>: a <see cref="IListModelExt"/> sorter is called as in Java; otherwise the
/// inner rows are sorted with the comparator (<see cref="IComparer{Object}"/> over the row lists, or
/// <see cref="IComparer{List}"/> of <c>List&lt;object?&gt;</c>); a null comparator leaves the order unchanged (Java
/// Collections.sort would use natural ordering and fail on non-Comparable row lists). After sorting the all-rows
/// <see cref="WTableModelEvent"/> is fired to the table-model listeners.</item>
/// <item>The Java collection constructor requires every element to be a <c>List</c> (rows); the ported
/// <c>IEnumerable&lt;T&gt;</c> constructor accepts row lists (<c>List&lt;object?&gt;</c> or any non-string
/// <see cref="System.Collections.IEnumerable"/>) and throws the same IllegalArgumentException otherwise. The previous
/// partial port's <see cref="addRow"/> helper is kept (places the item in column 0).</item>
/// </list>
/// </remarks>
public class ListModelTable<T>
{
    /// <summary>The listeners (Java <c>protected ArrayList&lt;WTableModelListener&gt; m_listeners</c>).</summary>
    protected readonly List<WTableModelListener> m_listeners = [];

    /// <summary>The rows (Java <c>getInnerList()</c>): each row is a list of cell values.</summary>
    private readonly List<List<object?>> innerList = [];

    private int m_noColumns;

    private object? sorter;

    /// <summary>Row re-render requests recorded by <see cref="updateComponent(int, int)"/> (port-only; replaces the ZK
    /// ListDataEvent dispatch).</summary>
    public List<(int FromRow, int ToRow)> UpdateRequests { get; } = [];

    /// <summary>Optional host callback invoked by <see cref="updateComponent(int, int)"/> with the from/to rows (the
    /// ported listbox/UI layer can re-render them).</summary>
    public Action<int, int>? OnUpdateComponent { get; set; }

    /// <summary>Java <c>ListModelTable()</c>.</summary>
    public ListModelTable()
    {
    }

    /// <summary>
    /// Java <c>ListModelTable(Collection collection)</c>: copies the collection of row lists and determines the column
    /// count as the maximum row size; every element must be a list of objects (ArgumentException otherwise).
    /// </summary>
    public ListModelTable(IEnumerable<T> collection)
    {
        m_noColumns = 0;

        foreach (var row in collection)
        {
            List<object?> modelRow;
            if (row is List<object?> list)
            {
                modelRow = [.. list];
            }
            else if (row is System.Collections.IEnumerable enumerable && row is not string)
            {
                modelRow = [];
                foreach (var cell in enumerable)
                {
                    modelRow.Add(cell);
                }
            }
            else
            {
                throw new ArgumentException("The collection must contain list of objects");
            }

            m_noColumns = Math.Max(m_noColumns, modelRow.Count);
            innerList.Add(modelRow);
        }
    }

    /// <summary>Java <c>getNoColumns()</c>: the number of columns (0 if uninitialised).</summary>
    public int getNoColumns()
    {
        return m_noColumns;
    }

    /// <summary>Java <c>addColumn()</c>: increments the column count and ensures every row has that size.</summary>
    public void addColumn()
    {
        m_noColumns++;

        ensureRowSize();
    }

    /// <summary>Java private <c>ensureRowSize()</c>: every row is grown with nulls or shrunk to the column count.</summary>
    private void ensureRowSize()
    {
        foreach (var list in innerList)
        {
            if (m_noColumns > list.Count)
            {
                for (var i = list.Count; i < m_noColumns; i++)
                {
                    list.Add(null);
                }
            }
            else if (m_noColumns < list.Count)
            {
                for (var i = list.Count; i > m_noColumns; i--)
                {
                    list.RemoveAt(i - 1);
                }
            }
        }
    }

    /// <summary>Java <c>setNoColumns(int columns)</c>: sets the column count and ensures the row size.</summary>
    public void setNoColumns(int columns)
    {
        m_noColumns = columns;

        ensureRowSize();
    }

    /// <summary>Java <c>getNoRows()</c>: the number of rows.</summary>
    public int getNoRows()
    {
        return getSize();
    }

    /// <summary>Java ZK <c>getSize()</c> (implementation note: the Java call is <c>getSize()</c>): the row count.</summary>
    public int getSize()
    {
        return innerList.Count;
    }

    /// <summary>Java ZK <c>getElementAt(int index)</c>: the row list at the index, or null when out of range.</summary>
    public object? getElementAt(int index)
    {
        return index >= 0 && index < innerList.Count ? innerList[index] : null;
    }

    /// <summary>Java <c>getInnerList()</c>: the row list.</summary>
    public List<List<object?>> getInnerList()
    {
        return innerList;
    }

    /// <summary>Java ZK <c>add(Object element)</c>: appends a row list element (ArgumentException for non-row elements).
    /// </summary>
    public void add(object? element)
    {
        if (element is List<object?> row)
        {
            innerList.Add(row);
            return;
        }

        if (element is System.Collections.IEnumerable enumerable && element is not string)
        {
            var converted = new List<object?>();
            foreach (var cell in enumerable)
            {
                converted.Add(cell);
            }

            innerList.Add(converted);
            return;
        }

        throw new ArgumentException("The ListModelTable cannot contain anything other than object vectors as its row elements");
    }

    /// <summary>Java ZK <c>remove(int index)</c>: removes the row at the index (returns it).</summary>
    public object? remove(int index)
    {
        var row = innerList[index];
        innerList.RemoveAt(index);
        return row;
    }

    /// <summary>Java ZK <c>removeRange(int fromIndex, int toIndex)</c>: removes rows from..to-1.</summary>
    public void removeRange(int fromIndex, int toIndex)
    {
        var count = toIndex - fromIndex;
        if (count > 0)
        {
            innerList.RemoveRange(fromIndex, count);
        }
    }

    /// <summary>Java <c>clear()</c>: removes all rows (ZK ListModelList.clear).</summary>
    public void clear()
    {
        innerList.Clear();
    }

    /// <summary>Port-compatibility helper (previous partial port): adds a row with the item in column 0 and returns its
    /// index.</summary>
    public int addRow(T item)
    {
        var row = new List<object?>();
        for (var i = 0; i < Math.Max(m_noColumns, 1); i++)
        {
            row.Add(i == 0 ? item : null);
        }

        innerList.Add(row);
        return innerList.Count - 1;
    }

    /// <summary>
    /// Java <c>getDataAt(int rowIndex, int columnIndex)</c>: the cell value; an out-of-range row/column throws
    /// ArgumentException "Attempted to access nonexistent ListModelTable field at rowIndex, columnIndex".
    /// </summary>
    public object? getDataAt(int rowIndex, int columnIndex)
    {
        List<object?> modelRow;
        object? dataObject;

        try
        {
            modelRow = (List<object?>)getElementAt(rowIndex)!;

            dataObject = modelRow[columnIndex];
        }
        catch (Exception)
        {
            throw new ArgumentException("Attempted to access "
                + "nonexistent ListModelTable field at "
                + rowIndex + ", " + columnIndex);
        }

        return dataObject;
    }

    /// <summary>
    /// Java <c>setDataAt(Object aValue, int row, int col)</c>: sets the cell, throwing ArgumentException for a
    /// nonexistent row/column, and fires the one-row/one-column WTableModelEvent to the table-model listeners.
    /// </summary>
    public void setDataAt(object? aValue, int row, int col)
    {
        if (row < 0 || row >= innerList.Count)
        {
            throw new ArgumentException("Attempted to access "
                + "nonexistent ListModelTable row at index " + row);
        }

        var vector = innerList[row];

        if (col < 0 || col >= vector.Count)
        {
            throw new ArgumentException("Attempted to access "
                + "nonexistent ListModelTable column at index "
                + col);
        }

        vector[col] = aValue;

        //  create a new event and fire the event
        var tcEvent = new WTableModelEvent(this, row, col);
        fireTableChange(tcEvent);
    }

    /// <summary>
    /// Java <c>setNoRows(int rowCount)</c>: grows with new rows initialized to the column count (nulls) or removes the
    /// trailing rows down to the requested count.
    /// </summary>
    public void setNoRows(int rowCount)
    {
        var currentSize = getSize();
        if (rowCount >= currentSize)
        {
            while (getSize() < rowCount)
            {
                var newRow = new List<object?>(getNoColumns());
                for (var i = 0; i < getNoColumns(); i++)
                {
                    newRow.Add(null);
                }

                innerList.Add(newRow);
            }
        }
        else
        {
            removeRange(rowCount, currentSize);
        }
    }

    /// <summary>Java <c>addTableModelListener(WTableModelListener listener)</c>: adds the listener when not already
    /// present (null ignored).</summary>
    public void addTableModelListener(WTableModelListener listener)
    {
        if (listener == null)
        {
            return;
        }

        if (!m_listeners.Contains(listener))
        {
            m_listeners.Add(listener);
        }
    }

    /// <summary>Java <c>removeTableModelListener(WTableModelListener listener)</c>.</summary>
    public void removeTableModelListener(WTableModelListener listener)
    {
        m_listeners.Remove(listener);
    }

    /// <summary>Java private <c>fireTableChange(WTableModelEvent event)</c>: sends the event to all listeners.</summary>
    private void fireTableChange(WTableModelEvent evt)
    {
        foreach (var listener in m_listeners)
        {
            listener.tableChanged(evt);
        }
    }

    /// <summary>
    /// Java <c>sort(Comparator cmpr, boolean ascending)</c>: delegates to the ListModelExt sorter when set, otherwise
    /// sorts the inner rows with the comparator; then fires the all-rows/all-columns WTableModelEvent.
    /// </summary>
    public void sort(object? cmpr, bool ascending)
    {
        if (sorter != null && sorter is IListModelExt ext)
        {
            ext.sort(cmpr, ascending);
        }
        else if (cmpr is IComparer<object?> objectComparer)
        {
            innerList.Sort((a, b) => objectComparer.Compare(a, b));
        }
        else if (cmpr is IComparer<List<object?>> rowComparer)
        {
            innerList.Sort(rowComparer);
        }

        var evt = new WTableModelEvent(this,
            WTableModelEvent.ALL_ROWS,
            WTableModelEvent.ALL_COLUMNS);

        fireTableChange(evt);
    }

    /// <summary>Java <c>getValueAt(int rowIndex, int columnIndex)</c>: alias for getDataAt.</summary>
    public object? getValueAt(int rowIndex, int columnIndex)
    {
        return getDataAt(rowIndex, columnIndex);
    }

    /// <summary>Java <c>setValueAt(Object value, int row, int col)</c>: alias for setDataAt.</summary>
    public void setValueAt(object? value, int row, int col)
    {
        setDataAt(value, row, col);
    }

    /// <summary>Java <c>getRowCount()</c>: alias for getSize.</summary>
    public int getRowCount()
    {
        return getSize();
    }

    /// <summary>Java <c>updateComponent(int row)</c>: requests the row to be re-rendered (row..row).</summary>
    public void updateComponent(int row)
    {
        updateComponent(row, row);
    }

    /// <summary>Java <c>updateComponent(int fromRow, int toRow)</c>: the ZK ListDataEvent.CONTENTS_CHANGED request for
    /// the row range (recorded in <see cref="UpdateRequests"/> and forwarded to <see cref="OnUpdateComponent"/>).
    /// </summary>
    public void updateComponent(int fromRow, int toRow)
    {
        //  must run from the UI thread
        if (org.zkoss.zk.ui.Executions.getCurrent() != null)
        {
            UpdateRequests.Add((fromRow, toRow));
            OnUpdateComponent?.Invoke(fromRow, toRow);
        }
    }

    /// <summary>Java <c>setSorter(ListModelExt lme)</c>: the sorter used by <see cref="sort"/>.</summary>
    public void setSorter(object? lme)
    {
        sorter = lme;
    }
}
