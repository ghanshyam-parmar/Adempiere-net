namespace org.eevolution.grid;

/// <summary>
/// Port of <c>org.eevolution.grid.WBrowserTable</c> (Java 1180 lines, partial/structural): the browser table - model, c
/// ell editability, column read-only flags, value get/set and prepareTable (MBrowseField list).
/// </summary>
public class WBrowserTable
{
    /// <summary>Java <c>isAutoResize()</c>.</summary>
    public bool isAutoResize() => false;

    /// <summary>Java <c>setAutoResize(boolean)</c>.</summary>
    public void setAutoResize(bool autoResize)
    {
    }

    /// <summary>Java <c>setData(ListModelTable, List&lt;String&gt;)</c>.</summary>
    public void setData(object? model, List<string>? columnNames)
    {
    }

    /// <summary>Java <c>setModel(ListModel)</c>.</summary>
    public void setModel(object? model)
    {
    }

    /// <summary>Java <c>isCellEditable(int row, int column)</c>.</summary>
    public bool isCellEditable(int row, int column) => false;

    /// <summary>Java <c>getValueAt(int row, int column)</c>.</summary>
    public object? getValueAt(int row, int column) => null;

    /// <summary>Java <c>getModel()</c>.</summary>
    public object? getModel() => null;

    /// <summary>Java <c>setValueAt(Object value, int row, int column)</c>.</summary>
    public void setValueAt(object? value, int row, int column)
    {
    }

    /// <summary>Java <c>convertColumnIndexToModel(int viewColumnIndex)</c>.</summary>
    public int convertColumnIndexToModel(int viewColumnIndex) => viewColumnIndex;

    /// <summary>Java <c>setColumnReadOnly(int index, boolean readOnly)</c>.</summary>
    public void setColumnReadOnly(int index, bool readOnly)
    {
    }

    /// <summary>Java <c>prepareTable(List&lt;MBrowseField&gt; fields, boolean multiSelection)</c>.</summary>
    public string? prepareTable(IEnumerable<object?>? fields, bool multiSelection) => null;

    /// <summary>Java <c>addColumn(String header)</c>.</summary>
    public void addColumn(string? header)
    {
    }
}
