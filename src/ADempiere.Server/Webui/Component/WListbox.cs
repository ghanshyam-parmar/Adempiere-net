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
}
