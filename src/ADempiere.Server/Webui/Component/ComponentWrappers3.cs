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

/// <summary>Marker for ZK's Listbox (attributes the component package sets).</summary>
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

    /// <summary>Children (Java appendChild).</summary>
    public System.Collections.IList Items { get; } = new System.Collections.ArrayList();
}

/// <summary>Marker for the WListbox wrapper (a Listbox subclass in the component package).</summary>
public class WListbox : Listbox
{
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

/// <summary>Marker for ZK's Grid (GridFactory sets makeNoStrip).</summary>
public class Grid
{
    /// <summary>Whether the grid is markup as no-strip (Java makeNoStrip).</summary>
    public bool NoStrip { get; set; }
}

/// <summary>Port of <c>org.adempiere.webui.component.GridFactory</c> (31 J): a Grid with makeNoStrip.</summary>
public class GridFactory
{
    /// <summary>Java <c>newGridLayout()</c>.</summary>
    public static Grid NewGridLayout() => new() { NoStrip = true };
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
