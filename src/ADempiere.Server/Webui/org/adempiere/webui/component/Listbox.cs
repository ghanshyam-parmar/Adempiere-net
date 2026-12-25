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
    public bool fixedLayout { get; set; }

    /// <summary>vflex (Java setVflex).</summary>
    public bool vflex { get; set; }

    /// <summary>The items (Java getItems).</summary>
    public List<ListItem> Items { get; } = [];

    /// <summary>Enabled (Java isEnabled/setEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>The selected index (Java getSelectedIndex).</summary>
    public int selectedIndex { get; set; } = -1;

    /// <summary>The value (Java getValue/setValue).</summary>
    public object? Value { get; set; }

    /// <summary>Item draggable (Java isItemDraggable/setItemDraggable).</summary>
    public bool itemDraggable { get; set; }

    /// <summary>Java <c>Listbox()</c>.</summary>
    public Listbox()
    {
    }

    /// <summary>Java <c>Listbox(KeyNamePair[] pairs)</c>.</summary>
    public Listbox(IEnumerable<KeyValuePair<string, object?>> pairs)
    {
        foreach (var pair in pairs)
        {
            _ = appendItem(pair.Key, pair.Value);
        }
    }

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>appendItem(String label, Object value)</c>.</summary>
    public ListItem appendItem(string? label, object? value)
    {
        var item = new ListItem(label, value);
        Items.Add(item);
        return item;
    }

    /// <summary>Java <c>getItemAtIndex</c>.</summary>
    public ListItem? getItemAtIndex(int index) => index >= 0 && index < Items.Count ? Items[index] : null;

    /// <summary>Java <c>getSelectedItem</c>.</summary>
    public ListItem? getSelectedItem() => getItemAtIndex(selectedIndex);

    /// <summary>Java <c>getItems</c>.</summary>
    public List<ListItem> getItems() => Items;

    /// <summary>Java <c>removeAllItems</c>.</summary>
    public void removeAllItems() => Items.Clear();

    /// <summary>Java <c>getListHead</c>.</summary>
    public ListHead? getListHead() => null;

    /// <summary>Java <c>setSelectedItem(ListItem)</c>: select by identity, -1 when null.</summary>
    public void setSelectedItem(ListItem? item) => selectedIndex = item is null ? -1 : Items.IndexOf(item);

    /// <summary>Java ZK <c>getSelectedIndex()</c>.</summary>
    public int getSelectedIndex() => selectedIndex;

    /// <summary>Java <c>setSelectedIndex(int)</c>.</summary>
    public void setSelectedIndex(int index) => selectedIndex = index;

    /// <summary>Java <c>getItemCount()</c>.</summary>
    public int getItemCount() => Items.Count;

    /// <summary>Java <c>setValue(Object)</c>: select the item whose value equals the argument (string compare when classes differ).</summary>
    public void setValue(object? newValue)
    {
        setSelectedItem(null);
        if (newValue is null)
        {
            return;
        }

        foreach (var item in getItems())
        {
            var itemValue = item.Value;
            if (itemValue is null)
            {
                continue;
            }

            if (newValue.GetType() != itemValue.GetType())
            {
                if (string.Equals(newValue.ToString(), itemValue.ToString(), StringComparison.Ordinal))
                {
                    setSelectedItem(item);
                    break;
                }
            }
            else if (newValue.Equals(itemValue))
            {
                setSelectedItem(item);
                break;
            }
        }
    }

    /// <summary>Java <c>getValue()</c>: the selected item value.</summary>
    public object? getValue() => getSelectedItem()?.Value;

    /// <summary>Java <c>getSelectedIndices()</c>.</summary>
    public int[] getSelectedIndices() => selectedIndex >= 0 ? [selectedIndex] : [];

    /// <summary>Java <c>setSelectedIndices(int[])</c>.</summary>
    public void setSelectedIndices(int[]? selected) => selectedIndex = selected is { Length: > 0 } ? selected[0] : -1;

    /// <summary>Java <c>setSelectedValueNamePair(ValueNamePair)</c>: select by value.</summary>
    public void setSelectedValueNamePair(Compiere.Util.ValueNamePair? vp)
    {
        if (vp is null)
        {
            return;
        }

        for (var i = 0; i < getItemCount(); i++)
        {
            if (Equals(vp.GetID() ?? vp.Value, getItemAtIndex(i)?.Value))
            {
                setSelectedIndex(i);
                break;
            }
        }
    }

    /// <summary>Java <c>setSelectedKeyNamePair(KeyNamePair)</c>: select the Integer item with the pair key.</summary>
    public void setSelectedKeyNamePair(Compiere.Util.KeyNamePair? kp)
    {
        if (kp is null)
        {
            return;
        }

        for (var i = 0; i < getItemCount(); i++)
        {
            if (getItemAtIndex(i)?.Value is int value && value == kp.Key)
            {
                setSelectedIndex(i);
                break;
            }
        }
    }

    /// <summary>Java <c>addItem(KeyNamePair)</c>.</summary>
    public void addItem(Compiere.Util.KeyNamePair? pp)
    {
        if (pp is not null)
        {
            _ = appendItem(pp.Name, pp.Key);
        }
    }

    /// <summary>Java <c>addItem(ValueNamePair)</c>.</summary>
    public void addItem(Compiere.Util.ValueNamePair? pp)
    {
        if (pp is not null)
        {
            _ = appendItem(pp.Name, pp.GetID() ?? pp.Value);
        }
    }

    /// <summary>Java <c>appendItem(String label, String value)</c>.</summary>
    public ListItem appendItem(string? label, string? stringValue) => appendItem(label, (object?)stringValue);

    /// <summary>Java <c>addActionListener(EventListener)</c> - ZK listeners are not ported (kept as a list).</summary>
    public List<object?> ActionListeners { get; } = [];

    public void addActionListener(object? listener) => ActionListeners.Add(listener);

    public void removeActionListener(object? listener) => ActionListeners.Remove(listener);

    /// <summary>Java <c>addOnDropListener(EventListener)</c>.</summary>
    public List<object?> OnDropListeners { get; } = [];

    public void addOnDropListener(object? listener) => OnDropListeners.Add(listener);

    /// <summary>Java <c>addDoubleClickListener(EventListener)</c>.</summary>
    public List<object?> DoubleClickListeners { get; } = [];

    public void addDoubleClickListener(object? listener) => DoubleClickListeners.Add(listener);
}
