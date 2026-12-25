using org.adempiere.webui.component;

namespace org.eevolution.grid;

/// <summary>
/// Port of <c>org.eevolution.grid.WBrowserListItemRenderer</c> (Java 1119 lines, partial/structural): the browser list item
/// renderer (columns, headers, read-only flags, comparator).
/// </summary>
public class WBrowserListItemRenderer
{
    /// <summary>Table columns (Java m_tableColumns).</summary>
    protected readonly List<WTableColumn> m_tableColumns = [];

    /// <summary>Selected items (Java m_selectedItems).</summary>
    protected readonly List<object?> m_selectedItems = [];

    /// <summary>Java <c>render(Listitem item, Object data)</c>.</summary>
    public void render(object? item, object? data)
    {
    }

    /// <summary>Java <c>updateColumn(int index, String header)</c>: set the column header (Util.cleanAmp).</summary>
    public void updateColumn(int index, string? header)
    {
        var tableColumn = getColumn(index);
        tableColumn?.setHeaderValue(Compiere.Util.Util.CleanAmp(header));
    }

    /// <summary>Java <c>getColumn(int index)</c>.</summary>
    public WTableColumn? getColumn(int index) => index >= 0 && index < m_tableColumns.Count ? m_tableColumns[index] : null;

    /// <summary>Java <c>addColumn(String header)</c>: new WTableColumn with the cleaned header.</summary>
    public void addColumn(string? header)
    {
        var tableColumn = new WTableColumn();
        tableColumn.setHeaderValue(Compiere.Util.Util.CleanAmp(header));
        m_tableColumns.Add(tableColumn);
    }

    /// <summary>Java <c>getNoColumns()</c>: m_tableColumns.size().</summary>
    public int getNoColumns() => m_tableColumns.Count;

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

    /// <summary>Java <c>clearColumns()</c>: reset the renderer.</summary>
    public void clearColumns() => m_tableColumns.Clear();

    /// <summary>Java <c>clearSelection()</c>: m_selectedItems.clear().</summary>
    public void clearSelection() => m_selectedItems.Clear();

    /// <summary>Java <c>static class ColumnComparator implements Comparator&lt;Object&gt;</c>.</summary>
    public sealed class ColumnComparator : IComparer<object?>
    {
        /// <summary>The column index.</summary>
        public int columnIndex;

        /// <summary>The sort (Java MSort - the port's SortComparator).</summary>
        private readonly org.adempiere.webui.util.SortComparator sort;

        /// <summary>Java <c>ColumnComparator(boolean ascending, int columnIndex)</c>.</summary>
        public ColumnComparator(bool ascending, int columnIndex)
        {
            this.columnIndex = columnIndex;
            sort = new org.adempiere.webui.util.SortComparator(columnIndex, ascending,
                Compiere.Util.Language.GetLoginLanguage());
            sort.setSortAsc(ascending);
        }

        /// <summary>Java <c>compare(Object o1, Object o2)</c>: the column value of both rows, via the sort.</summary>
        public int Compare(object? o1, object? o2)
        {
            var item1 = o1 is System.Collections.IList list1 && columnIndex < list1.Count ? list1[columnIndex] : null;
            var item2 = o2 is System.Collections.IList list2 && columnIndex < list2.Count ? list2[columnIndex] : null;
            return sort.Compare(item1, item2);
        }

        /// <summary>Java <c>getColumnIndex()</c>.</summary>
        public int getColumnIndex() => columnIndex;
    }
}

