using org.adempiere.webui.component;
using org.adempiere.webui.@event;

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

    /// <summary>Listeners (Java m_listeners).</summary>
    protected readonly List<TableValueChangeListener> m_listeners = [];

    /// <summary>Hidden columns (Java hiddenColumns).</summary>
    private readonly List<WTableColumn> hiddenColumns = [];

    /// <summary>Saved column widths of hidden columns (Java columnAttributesMap).</summary>
    private readonly Dictionary<WTableColumn, ColumnAttributes> columnAttributesMap = [];

    /// <summary>Java ZK ListitemRendererExt.DETACH_ON_RENDER.</summary>
    public const int DETACH_ON_RENDER = 2;

    /// <summary>Saved width attributes of a hidden column (Java static class ColumnAttributes).</summary>
    private sealed class ColumnAttributes
    {
        public int minWidth;
        public int maxWidth;
        public int preferredWidth;
    }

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

    /// <summary>Java <c>getColumnComparator(boolean ascending, int columnIndex)</c>.</summary>
    protected IComparer<object?> getColumnComparator(bool ascending, int columnIndex)
        => new ColumnComparator(ascending, columnIndex);

    /// <summary>Java <c>getRowPosition(Component source)</c>: the row index of a cell component (the ZK component tree is
    /// not ported; -1).</summary>
    protected int getRowPosition(object? source) => -1;

    /// <summary>Java <c>getColumnPosition(Component source)</c>: the column index of a cell component (the ZK component tree
    /// is not ported; -1).</summary>
    protected int getColumnPosition(object? source) => -1;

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

    /// <summary>Java <c>getControls()</c>: DETACH_ON_RENDER.</summary>
    public int getControls() => DETACH_ON_RENDER;

    /// <summary>Java <c>newListcell(Listitem item)</c>: a new ListCell.</summary>
    public ListCell newListcell(object? item) => new();

    /// <summary>Java <c>newListitem(Listbox listbox)</c>: a new ListItem with applyProperties.</summary>
    public ListItem newListitem(object? listbox)
    {
        var item = new ListItem();
        item.applyProperties();
        return item;
    }

    /// <summary>Java <c>setColumnHeader(int index, String header)</c>: sets the header value with '&amp;' cleaned.</summary>
    public void setColumnHeader(int index, string? header)
    {
        if (index >= 0 && index < m_tableColumns.Count)
        {
            m_tableColumns[index].setHeaderValue(Compiere.Util.Util.CleanAmp(header ?? string.Empty));
        }
    }

    /// <summary>Java <c>setColumnClass(int index, Class classType)</c>.</summary>
    public void setColumnClass(int index, Type? classType)
    {
        if (index >= 0 && index < m_tableColumns.Count)
        {
            m_tableColumns[index].setColumnClass(classType);
        }
    }

    /// <summary>Java <c>isColumnVisible(WTableColumn column)</c>: not in hiddenColumns.</summary>
    public bool isColumnVisible(WTableColumn? column) => column is null || !hiddenColumns.Contains(column);

    /// <summary>Java <c>setColumnVisibility(int index, boolean visible)</c>.</summary>
    public void setColumnVisibility(int index, bool visible)
    {
        if (index >= 0 && index < m_tableColumns.Count)
        {
            setColumnVisibility(m_tableColumns[index], visible);
        }
    }

    /// <summary>Java <c>setColumnVisibility(WTableColumn column, boolean visible)</c>: hiding saves the widths and sets
    /// them to 0; showing restores the saved widths.</summary>
    public void setColumnVisibility(WTableColumn? column, bool visible)
    {
        if (column is null)
        {
            return;
        }

        if (visible)
        {
            if (isColumnVisible(column))
            {
                return;
            }

            if (!columnAttributesMap.TryGetValue(column, out var attributes))
            {
                return;
            }

            column.setMinWidth(attributes.minWidth);
            column.setMaxWidth(attributes.maxWidth);
            column.setPreferredWidth(attributes.preferredWidth);
            columnAttributesMap.Remove(column);
            hiddenColumns.Remove(column);
        }
        else
        {
            if (!isColumnVisible(column))
            {
                return;
            }

            var attributes = new ColumnAttributes
            {
                minWidth = column.getMinWidth(),
                maxWidth = column.getMaxWidth(),
                preferredWidth = column.getPreferredWidth(),
            };
            columnAttributesMap[column] = attributes;
            column.setMinWidth(0);
            column.setMaxWidth(0);
            column.setPreferredWidth(0);
            hiddenColumns.Add(column);
        }
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: a WEditor change writes the new value into its grid field.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        if (evt.getSource() is org.adempiere.webui.editor.WEditor editor)
        {
            var changedField = editor.getGridField();
            if (changedField is not null)
            {
                changedField.SetValue(evt.getNewValue(), false);
                _ = changedField.GetVO().ColumnNameAlias;
            }
        }
    }
}
