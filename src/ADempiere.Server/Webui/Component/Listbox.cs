namespace org.adempiere.webui.component;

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
