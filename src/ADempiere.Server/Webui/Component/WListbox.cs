namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.WListbox</c> (1456 J, partial): the grid/listbox model wrapper (key column,
/// a ListModelTable data model, cell get/set, column helpers). ZK rendering / TableValueChangeListener plumbing not ported yet.</summary>
public class WListbox : Listbox
{
    /// <summary>INFO_DEFAULTSELECTED.</summary>
    public const string SYSCONFIG_INFO_DEFAULTSELECTED = "INFO_DEFAULTSELECTED";

    /// <summary>INFO_DOUBLECLICKTOGGLESSELECTION.</summary>
    public const string SYSCONFIG_INFO_DOUBLECLICKTOGGLESSELECTION = "INFO_DOUBLECLICKTOGGLESSELECTION";

    /// <summary>The key column index (Java m_keyColumnIndex).</summary>
    protected int m_keyColumnIndex = -1;

    /// <summary>Auto resize (Java isAutoResize/setAutoResize).</summary>
    public bool autoResize { get; private set; }

    /// <summary>The data model (Java getModel).</summary>
    public object? Model { get; private set; }

    /// <summary>Java <c>WListbox()</c>.</summary>
    public WListbox()
    {
    }

    /// <summary>Java <c>setAutoResize</c>.</summary>
    public void setAutoResize(bool autoResize) => this.autoResize = autoResize;

    /// <summary>Java <c>isAutoResize</c>.</summary>
    public bool isAutoResize() => autoResize;

    /// <summary>Java <c>setData(ListModelTable, List&lt;String&gt;)</c>.</summary>
    public void setData(object model, IEnumerable<string> columnNames)
    {
        Model = model;
        foreach (var name in columnNames)
        {
            addColumn(name);
        }
    }

    /// <summary>Java <c>setModel(ListModel)</c>.</summary>
    public void setModel(object? model) => Model = model;

    /// <summary>Java <c>getModel()</c>.</summary>
    public object? getModel() => Model;

    /// <summary>Java <c>addColumn(String)</c>.</summary>
    public void addColumn(string header)
    {
    }

    /// <summary>Java <c>clear()</c>.</summary>
    public void clear() => Items.Clear();

    /// <summary>Java <c>getSelectedRow()</c>.</summary>
    public int getSelectedRow() => selectedIndex;

    /// <summary>Read-write columns (Java m_readWriteColumn).</summary>
    protected readonly List<int> m_readWriteColumn = [];

    /// <summary>Java <c>isCellEditable(int row, int column)</c>.</summary>
    public bool isCellEditable(int row, int column)
    {
        //	if the first column holds a boolean and it is false, it is not editable
        if (column != 0 && getValueAt(row, 0) is bool first && !first)
        {
            return false;
        }

        return m_readWriteColumn.Contains(column);
    }

    /// <summary>Java <c>getValueAt(int row, int column)</c>: model.getDataAt(row, convertColumnIndexToModel(column)).</summary>
    public object? getValueAt(int row, int column)
        => (Model as ListModelTable<object?>)?.getDataAt(row, convertColumnIndexToModel(column));

    /// <summary>Java <c>setValueAt(Object value, int row, int column)</c>: model.setDataAt(value, row, convertColumnIndexToModel(column)).</summary>
    public void setValueAt(object? value, int row, int column)
        => (Model as ListModelTable<object?>)?.setDataAt(value, row, convertColumnIndexToModel(column));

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

    /// <summary>Java <c>getRowCount()</c>: the model's row count.</summary>
    public int getRowCount() => (Model as ListModelTable<object?>)?.getRowCount() ?? 0;

    /// <summary>Java <c>setRowCount(int rowCount)</c>: resize the model.</summary>
    public void setRowCount(int rowCount)
    {
        if (Model is ListModelTable<object?> model)
        {
            model.setNoRows(rowCount);
        }
    }

    /// <summary>Java <c>getSelectedRowKey()</c>: the Integer value of the selected row's key column, else null.</summary>
    public int? getSelectedRowKey()
    {
        var row = getSelectedRow();
        if (row != -1 && m_keyColumnIndex != -1)
        {
            var data = getValueAt(row, m_keyColumnIndex);
            if (data is int key)
            {
                return key;
            }
        }

        return null;
    }
}
