namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ListboxFactory</c> (55 J).</summary>
public class ListboxFactory
{
    /// <summary>Java <c>newDropdownListbox()</c>: a Listbox with mold "select".</summary>
    public static Listbox newDropdownListbox() => new() { Mold = "select" };

    /// <summary>Java <c>newDataTable()</c>: a WListbox 100%x100%, fixed layout, vflex.</summary>
    public static WListbox newDataTable() => new()
    {
        Width = "100%",
        Height = "100%",
        FixedLayout = true,
        Vflex = true,
    };

    /// <summary>Java <c>newDropdownListbox(String[] items)</c>: the dropdown plus a ListItem per item.</summary>
    public static Listbox newDropdownListbox(string?[]? items)
    {
        var listbox = newDropdownListbox();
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
