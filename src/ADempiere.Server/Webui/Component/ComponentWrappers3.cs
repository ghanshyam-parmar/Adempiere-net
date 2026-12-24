namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.ListItem</c> usage: a list item (label + value).</summary>
public class ListItem
{
    /// <summary>The label.</summary>
    public string? Label { get; }

    /// <summary>The value.</summary>
    public object? Value { get; }

    /// <summary>Creates the item.</summary>
    public ListItem(string? label, object? value)
    {
        Label = label;
        Value = value;
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.Listbox</c> (394 J, partial): the listbox state - mold, size, items, selection, value.</summary>
public class Listbox
{
    /// <summary>Mold (Java setMold).</summary>
    public string? Mold { get; set; }

    /// <summary>Width (Java setWidth).</summary>
    public string? Width { get; set; }

    /// <summary>Height (Java setHeight).</summary>
    public string? Height { get; set; }

    /// <summary>Fixed layout (Java setFixedLayout).</summary>
    public bool FixedLayout { get; set; }

    /// <summary>Vflex (Java setVflex).</summary>
    public bool Vflex { get; set; }

    /// <summary>The items (Java getItems).</summary>
    public List<ListItem> Items { get; } = [];

    /// <summary>Enabled (Java isEnabled/setEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>The selected index (Java getSelectedIndex).</summary>
    public int SelectedIndex { get; set; } = -1;

    /// <summary>The value (Java getValue/setValue).</summary>
    public object? Value { get; set; }

    /// <summary>Item draggable (Java isItemDraggable/setItemDraggable).</summary>
    public bool ItemDraggable { get; set; }

    /// <summary>Java <c>Listbox()</c>.</summary>
    public Listbox()
    {
    }

    /// <summary>Java <c>Listbox(KeyNamePair[] pairs)</c>.</summary>
    public Listbox(IEnumerable<KeyValuePair<string, object?>> pairs)
    {
        foreach (var pair in pairs)
        {
            _ = AppendItem(pair.Key, pair.Value);
        }
    }

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>appendItem(String label, Object value)</c>.</summary>
    public ListItem AppendItem(string? label, object? value)
    {
        var item = new ListItem(label, value);
        Items.Add(item);
        return item;
    }

    /// <summary>Java <c>getItemAtIndex</c>.</summary>
    public ListItem? GetItemAtIndex(int index) => index >= 0 && index < Items.Count ? Items[index] : null;

    /// <summary>Java <c>getSelectedItem</c>.</summary>
    public ListItem? GetSelectedItem() => GetItemAtIndex(SelectedIndex);

    /// <summary>Java <c>getItems</c>.</summary>
    public List<ListItem> GetItems() => Items;

    /// <summary>Java <c>removeAllItems</c>.</summary>
    public void RemoveAllItems() => Items.Clear();

    /// <summary>Java <c>getListHead</c>.</summary>
    public ListHead? GetListHead() => null;
}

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
    public bool AutoResize { get; private set; }

    /// <summary>The data model (Java getModel).</summary>
    public object? Model { get; private set; }

    /// <summary>Java <c>WListbox()</c>.</summary>
    public WListbox()
    {
    }

    /// <summary>Java <c>setAutoResize</c>.</summary>
    public void SetAutoResize(bool autoResize) => AutoResize = autoResize;

    /// <summary>Java <c>isAutoResize</c>.</summary>
    public bool IsAutoResize() => AutoResize;

    /// <summary>Java <c>setData(ListModelTable, List&lt;String&gt;)</c>.</summary>
    public void SetData(object model, IEnumerable<string> columnNames)
    {
        Model = model;
        foreach (var name in columnNames)
        {
            AddColumn(name);
        }
    }

    /// <summary>Java <c>setModel(ListModel)</c>.</summary>
    public void SetModel(object? model) => Model = model;

    /// <summary>Java <c>getModel()</c>.</summary>
    public object? GetModel() => Model;

    /// <summary>Java <c>addColumn(String)</c>.</summary>
    public void AddColumn(string header)
    {
    }

    /// <summary>Java <c>clear()</c>.</summary>
    public void Clear() => Items.Clear();

    /// <summary>Java <c>getSelectedRow()</c>.</summary>
    public int GetSelectedRow() => SelectedIndex;
}

/// <summary>Port of <c>org.adempiere.webui.component.ListboxFactory</c> (55 J).</summary>
public class ListboxFactory
{
    /// <summary>Java <c>newDropdownListbox()</c>: a Listbox with mold "select".</summary>
    public static Listbox NewDropdownListbox() => new() { Mold = "select" };

    /// <summary>Java <c>newDataTable()</c>: a WListbox 100%x100%, fixed layout, vflex.</summary>
    public static WListbox NewDataTable() => new()
    {
        Width = "100%",
        Height = "100%",
        FixedLayout = true,
        Vflex = true,
    };

    /// <summary>Java <c>newDropdownListbox(String[] items)</c>: the dropdown plus a ListItem per item.</summary>
    public static Listbox NewDropdownListbox(string?[]? items)
    {
        var listbox = NewDropdownListbox();
        if (items is { Length: > 0 })
        {
            foreach (var item in items)
            {
                listbox.Items.Add(new ListItem(item, item));
            }
        }

        return listbox;
    }
}


/// <summary>Port of <c>org.adempiere.webui.component.GridFactory</c> (31 J): a Grid with makeNoStrip.</summary>
public class GridFactory
{
    /// <summary>Java <c>newGridLayout()</c>.</summary>
    public static Grid NewGridLayout()
    {
        var grid = new Grid();
        grid.MakeNoStrip();
        return grid;
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.ToolBar</c> (30 J, ZK Toolbar subclass).</summary>
public class ToolBar
{
}

/// <summary>Port of <c>org.adempiere.webui.component.Searchbox</c> (30 J, an EditorBox with a default constructor).</summary>
public class Searchbox
{
}

/// <summary>Port of <c>org.adempiere.webui.component.Column</c> (38 J): ZK Column with the String ctor -> Label.</summary>
public class Column
{
    /// <summary>The column label (Java setLabel).</summary>
    public string? Label { get; set; }

    /// <summary>Java <c>Column()</c>.</summary>
    public Column() : this(null)
    {
    }

    /// <summary>Java <c>Column(String str)</c>.</summary>
    public Column(string? str) => Label = str;
}

/// <summary>Port of <c>org.adempiere.webui.component.Rows</c> (65 J): ZK Rows with newRow / setNoStrip / insertBefore.</summary>
public class Rows
{
    private bool noStrip;

    /// <summary>Children (Java getChildren).</summary>
    public System.Collections.IList Children { get; } = new System.Collections.ArrayList();

    /// <summary>Java <c>newRow()</c>: a new Row appended to the children.</summary>
    public Row NewRow()
    {
        var row = new Row();
        Children.Add(row);
        return row;
    }

    /// <summary>Java <c>setNoStrip(boolean)</c>: sets the style "border: none" on the rows when noStrip.</summary>
    public void SetNoStrip(bool b)
    {
        noStrip = b;
        var style = noStrip ? "border: none" : null;
        foreach (var o in Children)
        {
            if (o is Row row)
            {
                row.Style = style;
            }
        }
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.DesktopTabpanel</c> (29 J, ZK Tabpanel + IdSpace).</summary>
public class DesktopTabpanel
{
}
