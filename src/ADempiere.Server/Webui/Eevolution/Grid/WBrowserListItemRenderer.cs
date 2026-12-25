namespace org.eevolution.grid;

/// <summary>
/// Port of <c>org.eevolution.grid.WBrowserListItemRenderer</c> (Java 1119 lines, partial/structural): the browser list item
/// renderer (columns, headers, read-only flags, comparator).
/// </summary>
public class WBrowserListItemRenderer
{
    /// <summary>Java <c>render(Listitem item, Object data)</c>.</summary>
    public void render(object? item, object? data)
    {
    }

    /// <summary>Java <c>updateColumn(int index, String header)</c>.</summary>
    public void updateColumn(int index, string? header)
    {
    }

    /// <summary>Java <c>addColumn(String header)</c>.</summary>
    public void addColumn(string? header)
    {
    }

    /// <summary>Java <c>getNoColumns()</c>.</summary>
    public int getNoColumns() => 0;

    /// <summary>Java <c>setRO(int colIndex, Boolean readOnly)</c>.</summary>
    public void setRO(int colIndex, bool readOnly)
    {
    }

    /// <summary>Java <c>setListHeader(int index, ListHeader header)</c>.</summary>
    public void setListHeader(int index, object? header)
    {
    }

    /// <summary>Java <c>renderListHead(ListHead head)</c>.</summary>
    public void renderListHead(object? head)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? evt)
    {
    }

    /// <summary>Java <c>clearColumns()</c>.</summary>
    public void clearColumns()
    {
    }

    /// <summary>Java <c>clearSelection()</c>.</summary>
    public void clearSelection()
    {
    }

    /// <summary>Java <c>static class ColumnComparator implements Comparator&lt;Object&gt;</c>.</summary>
    public sealed class ColumnComparator : IComparer<object?>
    {
        /// <summary>The column index.</summary>
        public int columnIndex;

        /// <summary>Java <c>compare(Object o1, Object o2)</c> (C# IComparer.Compare kept for the interface).</summary>
        public int Compare(object? o1, object? o2) => 0;

        /// <summary>Java <c>getColumnIndex()</c>.</summary>
        public int getColumnIndex() => columnIndex;
    }
}
