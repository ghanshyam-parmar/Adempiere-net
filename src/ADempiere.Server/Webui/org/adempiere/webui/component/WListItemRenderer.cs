using org.adempiere.webui.@event;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.WListItemRenderer</c> (955 J, partial): the list-column renderer state
/// (columns, headers, widths, read-only flags, table-value listeners, column comparator). ZK Listitem render/event plumbing and the
/// editor creation are not ported yet.
/// </summary>
public class WListItemRenderer
{
    /// <summary>The listeners (Java m_listeners).</summary>
    protected readonly List<TableValueChangeListener> m_listeners = [];

    /// <summary>The header value.</summary>
    protected object? headerValue;

    /// <summary>The minimum width.</summary>
    protected int minWidth;

    /// <summary>The maximum width.</summary>
    protected int maxWidth;

    /// <summary>The preferred width.</summary>
    protected int preferredWidth;

    private readonly List<WTableColumn> columns = [];
    private readonly List<ListHeader> headers = [];
    private readonly List<bool> readOnly = [];
    private readonly List<WTableColumn> hiddenColumns = [];
    private readonly List<object?> m_selectedItems = [];

    /// <summary>Java ZK ListitemRendererExt.DETACH_ON_RENDER.</summary>
    public const int DETACH_ON_RENDER = 2;

    /// <summary>Java <c>WListItemRenderer()</c>.</summary>
    public WListItemRenderer()
    {
    }

    /// <summary>Java <c>WListItemRenderer(List&lt;String&gt; columnNames)</c>.</summary>
    public WListItemRenderer(IEnumerable<string> columnNames)
    {
        foreach (var name in columnNames)
        {
            addColumn(name);
        }
    }

    /// <summary>Java <c>getColumn(int)</c>.</summary>
    public WTableColumn? getColumn(int columnIndex) => columnIndex >= 0 && columnIndex < columns.Count ? columns[columnIndex] : null;

    /// <summary>Java <c>updateColumn(int index, String header)</c>.</summary>
    public void updateColumn(int index, string header)
    {
        if (index >= 0 && index < headers.Count)
        {
            headers[index] = new ListHeader();
            if (index < columns.Count)
            {
                columns[index].setHeaderValue(header);
            }
        }
    }

    /// <summary>Java <c>addColumn(String header)</c>.</summary>
    public void addColumn(string header)
    {
        var column = new WTableColumn();
        column.setHeaderValue(header);
        columns.Add(column);
        headers.Add(new ListHeader());
        readOnly.Add(false);
    }

    /// <summary>Java <c>getNoColumns()</c>.</summary>
    public int getNoColumns() => columns.Count;

    /// <summary>Java <c>setRO(int colIndex, Boolean readOnly)</c>.</summary>
    public void setRO(int colIndex, bool readOnlyValue)
    {
        if (colIndex >= 0 && colIndex < readOnly.Count)
        {
            readOnly[colIndex] = readOnlyValue;
        }
    }

    /// <summary>Java <c>setListHeader(int, ListHeader)</c>.</summary>
    public void setListHeader(int index, ListHeader header)
    {
        if (index >= 0 && index < headers.Count)
        {
            headers[index] = header;
        }
    }

    /// <summary>Java <c>getHeaders()</c>.</summary>
    public List<ListHeader> getHeaders() => headers;

    /// <summary>Java <c>getColumnComparator(boolean, int)</c> (returns a comparator).</summary>
    public IComparer<object?> getColumnComparator(bool ascending, int columnIndex) => new ColumnComparator(ascending, columnIndex);

    /// <summary>Java static <c>ColumnComparator</c>.</summary>
    public sealed class ColumnComparator : IComparer<object?>
    {
        private readonly bool ascending;
        private readonly int columnIndex;

        /// <summary>Java ctor.</summary>
        public ColumnComparator(bool ascending, int columnIndex)
        {
            this.ascending = ascending;
            this.columnIndex = columnIndex;
        }

        /// <summary>The column index.</summary>
        public int ColumnIndex => columnIndex;

        /// <summary>Java <c>getColumnIndex()</c>.</summary>
        public int getColumnIndex() => columnIndex;

        /// <summary>Compares two values by their string form (the Java comparator's simple fallback).</summary>
        public int Compare(object? a, object? b) => compare(a, b);

        /// <summary>Java <c>compare(Object o1, Object o2)</c>: compares the columnIndex-th value of two rows.</summary>
        public int compare(object? o1, object? o2)
        {
            object? item1 = o1 is System.Collections.IList l1 && columnIndex < l1.Count ? l1[columnIndex] : o1;
            object? item2 = o2 is System.Collections.IList l2 && columnIndex < l2.Count ? l2[columnIndex] : o2;
            var result = string.Compare(item1?.ToString(), item2?.ToString(), StringComparison.Ordinal);
            return ascending ? result : -result;
        }
    }

    /// <summary>Java <c>clearColumns()</c>: reset the renderer.</summary>
    public void clearColumns()
    {
        columns.Clear();
        headers.Clear();
        readOnly.Clear();
        hiddenColumns.Clear();
    }

    /// <summary>Java <c>clearSelection()</c>.</summary>
    public void clearSelection() => m_selectedItems.Clear();

    /// <summary>Java <c>addTableValueChangeListener(TableValueChangeListener)</c>.</summary>
    public void addTableValueChangeListener(TableValueChangeListener? listener)
    {
        if (listener is not null)
        {
            m_listeners.Add(listener);
        }
    }

    /// <summary>Java <c>removeTableValueChangeListener(TableValueChangeListener)</c>.</summary>
    public void removeTableValueChangeListener(TableValueChangeListener? listener)
    {
        if (listener is not null)
        {
            m_listeners.Remove(listener);
        }
    }

    /// <summary>Java <c>isColumnVisible(WTableColumn)</c>: not in hiddenColumns.</summary>
    public bool isColumnVisible(WTableColumn? column) => column is null || !hiddenColumns.Contains(column);

    /// <summary>Java <c>getControls()</c>: DETACH_ON_RENDER.</summary>
    public int getControls() => DETACH_ON_RENDER;

    /// <summary>Java <c>newListitem(Listbox)</c>: a new ListItem (applyProperties).</summary>
    public ListItem newListitem(object? listbox)
    {
        var item = new ListItem();
        item.applyProperties();
        return item;
    }

    /// <summary>Java <c>newListcell(Listitem)</c>: a new ListCell (applyProperties).</summary>
    public ListCell newListcell(object? item)
    {
        var cell = new ListCell();
        return cell;
    }

    /// <summary>Java <c>setColumnHeader(int index, String header)</c>: sets the header value with '&amp;' cleaned.</summary>
    public void setColumnHeader(int index, string? header)
    {
        if (index >= 0 && index < columns.Count)
        {
            columns[index].setHeaderValue(Compiere.Util.Util.CleanAmp(header ?? string.Empty));
        }
    }

    /// <summary>Java <c>setColumnClass(int index, Class classType)</c>.</summary>
    public void setColumnClass(int index, Type? classType)
    {
        if (index >= 0 && index < columns.Count)
        {
            columns[index].setColumnClass(classType);
        }
    }

    /// <summary>Java <c>setColumnVisibility(int index, boolean visible)</c>.</summary>
    public void setColumnVisibility(int index, bool visible)
    {
        if (index >= 0 && index < columns.Count)
        {
            setColumnVisibility(columns[index], visible);
        }
    }

    /// <summary>Java <c>setColumnVisibility(WTableColumn column, boolean visible)</c>.</summary>
    public void setColumnVisibility(WTableColumn? column, bool visible)
    {
        if (column is null)
        {
            return;
        }

        if (visible)
        {
            hiddenColumns.Remove(column);
        }
        else if (!hiddenColumns.Contains(column))
        {
            hiddenColumns.Add(column);
        }
    }

    /// <summary>Java <c>render(Listitem item, Object data)</c>: renders one list row (the ZK Listitem/Listcell rendering is
    /// not ported).</summary>
    public void render(object? item, object? data)
    {
    }

    /// <summary>Java <c>renderListHead(ListHead head)</c>: renders the column headers (the ZK Listhead is not ported).</summary>
    public void renderListHead(object? head)
    {
    }

    /// <summary>Java <c>getColumnPosition(Component source)</c>: the column index of a cell component (the ZK component tree is
    /// not ported; -1).</summary>
    public int getColumnPosition(object? source) => -1;

    /// <summary>Java <c>getRowPosition(Component source)</c>: the row index of a cell component (the ZK component tree is not
    /// ported; -1).</summary>
    public int getRowPosition(object? source) => -1;

    /// <summary>Java <c>onEvent(Event event)</c>: handles cell editor value changes (the ZK Event type is not ported).</summary>
    public void onEvent(object? eventArg)
    {
    }
}


