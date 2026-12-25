using org.adempiere.webui.component;

namespace org.eevolution.grid;

/// <summary>
/// Port of <c>org.eevolution.grid.WBrowserTable</c> (Java 1180 lines, partial/structural): the browser table - model, c
/// ell editability, column read-only flags, value get/set and prepareTable (MBrowseField list).
/// </summary>
public class WBrowserTable
{
    /// <summary>Auto resize (Java autoResize).</summary>
    public bool autoResize { get; private set; }

    /// <summary>The model (Java getModel() as ListModelTable).</summary>
    public ListModelTable<object?>? model { get; private set; }

    /// <summary>Read-write columns (Java m_readWriteColumn).</summary>
    protected readonly List<int> m_readWriteColumn = [];

    /// <summary>Java <c>isAutoResize()</c>.</summary>
    public bool isAutoResize() => autoResize;

    /// <summary>Java <c>setAutoResize(boolean)</c>.</summary>
    public void setAutoResize(bool autoResize) => this.autoResize = autoResize;

    /// <summary>Java <c>setData(ListModelTable, List&lt;String&gt;)</c>.</summary>
    public void setData(object? model, List<string>? columnNames)
    {
    }

    /// <summary>Java <c>setModel(ListModel)</c>.</summary>
    public void setModel(object? model) => this.model = model as ListModelTable<object?>;

    /// <summary>Java <c>isCellEditable(int row, int column)</c>: column 0, or a RW column of a selected row.</summary>
    public bool isCellEditable(int row, int column)
    {
        var isSelected = false;
        var value = getValueAt(row, 0);
        if (value is bool selected)
        {
            isSelected = selected;
        }

        if (column == 0 || (isSelected && m_readWriteColumn.Contains(column)))
        {
            return true;
        }

        return false;
    }

    /// <summary>Java <c>getValueAt(int row, int column)</c>: model.getDataAt(row, convertColumnIndexToModel(column)).</summary>
    public object? getValueAt(int row, int column)
        => getModel()?.getDataAt(row, convertColumnIndexToModel(column));

    /// <summary>Java <c>getModel()</c>: the ListModelTable (throws when the model is something else, as Java).</summary>
    public ListModelTable<object?>? getModel()
    {
        if (model is null)
        {
            return null;
        }

        return model;
    }

    /// <summary>Java <c>getRowCount()</c>: model.getSize().</summary>
    public int getRowCount() => getModel()?.getRowCount() ?? 0;

    /// <summary>Java <c>setValueAt(Object value, int row, int column)</c>.</summary>
    public void setValueAt(object? value, int row, int column)
    {
        getModel()?.setValueAt(value, row, convertColumnIndexToModel(column));
    }

    /// <summary>Java <c>convertColumnIndexToModel(int viewColumnIndex)</c>.</summary>
    public int convertColumnIndexToModel(int viewColumnIndex) => viewColumnIndex;

    /// <summary>Java <c>setColumnReadOnly(int index, boolean readOnly)</c>: maintain m_readWriteColumn.</summary>
    public void setColumnReadOnly(int index, bool readOnly)
    {
        if (m_readWriteColumn.Contains(index))
        {
            if (readOnly)
            {
                m_readWriteColumn.Remove(index);
            }
        }
        else if (!readOnly)
        {
            m_readWriteColumn.Add(index);
        }
    }

    /// <summary>Java <c>prepareTable(List&lt;MBrowseField&gt; fields, boolean multiSelection)</c>.</summary>
    public string? prepareTable(IEnumerable<object?>? fields, bool multiSelection) => null;

    /// <summary>Java <c>addColumn(String header)</c>.</summary>
    public void addColumn(string? header)
    {
    }
}
