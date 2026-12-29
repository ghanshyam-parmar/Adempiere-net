namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Combobox</c> (138 J): enabled flag, appendItem, removeAllItems.</summary>
public class Combobox
{
    /// <summary>Java ZK <c>Component.getParent()</c>: the parent component (the list cell for a rendered editor).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    private readonly List<ComboItem> items = [];

    /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>).</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java ZK <c>getItems()</c>: the mutable item list (the caller clears it and resets the selection, as ZK does).</summary>
    public List<ComboItem> getItems() => items;

    /// <summary>Java ZK <c>getSelectedIndex()</c>: -1 when nothing is selected.</summary>
    public int getSelectedIndex() => SelectedItem is null ? -1 : items.IndexOf(SelectedItem);

    /// <summary>
    /// Java ZK <c>getRawText()</c>: the text shown in the combo box's entry. In ZK that is the selected item's label
    /// (or the free-typed text); the port has no free-typed text buffer, so it returns the selected label, or
    /// <see langword="null"/> when nothing is selected.
    /// </summary>
    public string? getRawText() => SelectedItem?.getLabel();

    /// <summary>Java ZK <c>getItemAtIndex(int)</c>.</summary>
    public ComboItem? getItemAtIndex(int index) => index >= 0 && index < items.Count ? items[index] : null;

    /// <summary>Java ZK <c>appendChild(Comboitem)</c>.</summary>
    public void appendChild(ComboItem? item)
    {
        if (item is not null)
        {
            items.Add(item);
        }
    }

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>The items (Java getItems).</summary>
    public IReadOnlyList<ComboItem> Items => items;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>appendItem(String label)</c>: a ComboItem with the label, parent this.</summary>
    public ComboItem appendItem(string label)
    {
        var item = new ComboItem(label);
        items.Add(item);
        return item;
    }

    /// <summary>Java <c>removeAllItems</c>.</summary>
    public void removeAllItems()
    {
        for (var i = items.Count - 1; i >= 0; i--)
        {
            items.RemoveAt(i);
        }
    }

    /// <summary>Java <c>getItemCount</c>.</summary>
    public int getItemCount() => items.Count;

    /// <summary>The selected item (Java getSelectedItem/setSelectedItem).</summary>
    public ComboItem? SelectedItem { get; set; }

    /// <summary>Java <c>getSelectedItem()</c>.</summary>
    public ComboItem? getSelectedItem() => SelectedItem;

    /// <summary>Java <c>setSelectedItem(Comboitem)</c>.</summary>
    public void setSelectedItem(ComboItem? item) => SelectedItem = item;

    /// <summary>Java ZK <c>setSelectedIndex(int)</c>: select the item at the index (-1 clears the selection).</summary>
    public void setSelectedIndex(int index) => SelectedItem = index >= 0 && index < items.Count ? items[index] : null;

    /// <summary>Java ZK <c>removeItemAt(int)</c>.</summary>
    public void removeItemAt(int index)
    {
        if (index >= 0 && index < items.Count)
        {
            var removed = items[index];
            items.RemoveAt(index);
            if (ReferenceEquals(SelectedItem, removed))
            {
                SelectedItem = null;
            }
        }
    }

    /// <summary>Java <c>appendItem(String name, Object value)</c>: "" becomes " " (ZK skips null labels).</summary>
    public void appendItem(string? name, object? value)
    {
        if (name == string.Empty)
        {
            name = " ";
        }

        items.Add(new ComboItem(name ?? " ", value));
    }

    /// <summary>Java <c>setValue(Object)</c>: select the item whose value equals the given value.</summary>
    public void setValue(object? value)
    {
        setSelectedItem(null);
        if (value is null)
        {
            return;
        }

        foreach (var item in items)
        {
            var itemValue = item.Value;
            if (itemValue is null)
            {
                continue;
            }

            if (value.GetType() != itemValue.GetType())
            {
                //	Java: different classes -> compare as strings
                if (string.Equals(value.ToString(), itemValue.ToString(), StringComparison.Ordinal))
                {
                    setSelectedItem(item);
                    break;
                }
            }
            else if (value.Equals(itemValue))
            {
                setSelectedItem(item);
                break;
            }
        }
    }

    /// <summary>Java <c>isSelected(Object)</c>.</summary>
    public bool isSelected(object? value)
    {
        if (value is null)
        {
            return false;
        }

        var item = getSelectedItem();
        return item is not null && Equals(item.Value, value);
    }

    /// <summary>Java style flags.</summary>
    protected int styleFlags { get; set; }

    /// <summary>Java <c>getRealStyleFlags()</c>: the real combo-box style flags.</summary>
    protected int getRealStyleFlags() => styleFlags;

    private bool visible = true;

    /// <summary>Java <c>isVisible()</c>.</summary>
    public bool isVisible() => visible;

    /// <summary>Java <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => this.visible = visible;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>The registered ZK event listeners by event name (Java ZK <c>addEventListener</c>).</summary>
    private readonly Dictionary<string, List<object?>> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: records the listener under the event name (the ZK
    /// client dispatch is not ported).</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is null || listener is null)
        {
            return;
        }

        if (!eventListeners.TryGetValue(evt, out var list))
        {
            list = [];
            eventListeners[evt] = list;
        }

        list.Add(listener);
    }
}
