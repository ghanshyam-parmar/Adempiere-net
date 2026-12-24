using Adempiere.Server.Webui.Event;

namespace Adempiere.Server.Webui.Component;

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

    /// <summary>Java <c>WListItemRenderer()</c>.</summary>
    public WListItemRenderer()
    {
    }

    /// <summary>Java <c>WListItemRenderer(List&lt;String&gt; columnNames)</c>.</summary>
    public WListItemRenderer(IEnumerable<string> columnNames)
    {
        foreach (var name in columnNames)
        {
            AddColumn(name);
        }
    }

    /// <summary>Java <c>getColumn(int)</c>.</summary>
    public WTableColumn? GetColumn(int columnIndex) => columnIndex >= 0 && columnIndex < columns.Count ? columns[columnIndex] : null;

    /// <summary>Java <c>updateColumn(int index, String header)</c>.</summary>
    public void UpdateColumn(int index, string header)
    {
        if (index >= 0 && index < headers.Count)
        {
            headers[index] = new ListHeader();
            if (index < columns.Count)
            {
                columns[index].SetHeaderValue(header);
            }
        }
    }

    /// <summary>Java <c>addColumn(String header)</c>.</summary>
    public void AddColumn(string header)
    {
        var column = new WTableColumn();
        column.SetHeaderValue(header);
        columns.Add(column);
        headers.Add(new ListHeader());
        readOnly.Add(false);
    }

    /// <summary>Java <c>getNoColumns()</c>.</summary>
    public int GetNoColumns() => columns.Count;

    /// <summary>Java <c>setRO(int colIndex, Boolean readOnly)</c>.</summary>
    public void SetRO(int colIndex, bool readOnlyValue)
    {
        if (colIndex >= 0 && colIndex < readOnly.Count)
        {
            readOnly[colIndex] = readOnlyValue;
        }
    }

    /// <summary>Java <c>setListHeader(int, ListHeader)</c>.</summary>
    public void SetListHeader(int index, ListHeader header)
    {
        if (index >= 0 && index < headers.Count)
        {
            headers[index] = header;
        }
    }

    /// <summary>Java <c>getHeaders()</c>.</summary>
    public List<ListHeader> GetHeaders() => headers;

    /// <summary>Java <c>getColumnComparator(boolean, int)</c> (returns a comparator).</summary>
    public IComparer<object?> GetColumnComparator(bool ascending, int columnIndex) => new ColumnComparator(ascending, columnIndex);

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

        /// <summary>Compares two values by their string form (the Java comparator's simple fallback).</summary>
        public int Compare(object? a, object? b)
        {
            var result = string.Compare(a?.ToString(), b?.ToString(), StringComparison.Ordinal);
            return ascending ? result : -result;
        }
    }
}
