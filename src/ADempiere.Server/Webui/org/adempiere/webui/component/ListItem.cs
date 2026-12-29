namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ListItem</c> usage: a list item (label + value, cells, index,
/// selection, style and owning listbox).</summary>
public class ListItem
{
    /// <summary>Java ZK <c>Component.getParent()</c>: the owning listbox.</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The label.</summary>
    public string? Label { get; }

    /// <summary>The value.</summary>
    public object? Value { get; }

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>getValue()</c>.</summary>
    public object? getValue() => Value;

    /// <summary>The ZK children (Java <c>getChildren()</c>; the list cells).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>The row index in the listbox (Java ZK <c>getIndex()</c>).</summary>
    public int Index { get; private set; } = -1;

    /// <summary>Whether the item is selected (Java ZK <c>isSelected()</c>).</summary>
    public bool Selected { get; private set; }

    /// <summary>Java/ ZK <c>Listitem()</c> (used by newListitem).</summary>
    public ListItem()
    {
    }

    /// <summary>Java ZK <c>applyProperties()</c> (no-op in the port).</summary>
    public void applyProperties()
    {
    }

    /// <summary>Creates the item.</summary>
    public ListItem(string? label, object? value)
    {
        Label = label;
        Value = value;
    }

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>Java ZK <c>getIndex()</c>.</summary>
    public int getIndex() => Index >= 0 ? Index : listbox is Listbox owner ? owner.Items.IndexOf(this) : -1;

    /// <summary>Sets the row index.</summary>
    public void setIndex(int index) => Index = index;

    /// <summary>Java ZK <c>isSelected()</c>.</summary>
    public bool isSelected() => Selected;

    /// <summary>Java ZK <c>setSelected(boolean)</c>.</summary>
    public void setSelected(bool selected) => Selected = selected;

    /// <summary>The item style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>The owning listbox (Java ZK <c>getListbox()</c>).</summary>
    private object? listbox;

    /// <summary>Java ZK <c>getListbox()</c>: the listbox this item belongs to.</summary>
    public object? getListbox() => listbox;

    /// <summary>Sets the owning listbox (port helper for <c>getListbox()</c>).</summary>
    public void setListbox(object? owner) => listbox = owner;

    /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>; FindWindow derives the row's cell and
    /// list-box ids from it).</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>; the FindWindow advanced rows are 100% wide).
    /// </summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    private readonly List<object?> m_propertyChangeListeners = [];

    /// <summary>Java <c>addPropertyChangeListener(PropertyChangeListener l)</c>.</summary>
    public void addPropertyChangeListener(object? l)
    {
        if (l is not null)
        {
            m_propertyChangeListeners.Add(l);
        }
    }

    /// <summary>Java <c>toKeyNamePair()</c>: KeyNamePair((Integer)getValue(), getLabel()).</summary>
    public Compiere.Util.KeyNamePair toKeyNamePair()
        => new Compiere.Util.KeyNamePair(Value is int key ? key : 0, Label);

    /// <summary>Java <c>toValueNamePair()</c>: ValueNamePair((String)getValue(), getLabel()).</summary>
    public Compiere.Util.ValueNamePair toValueNamePair()
        => new Compiere.Util.ValueNamePair(Value?.ToString(), Label);

    /// <summary>Java <c>toString()</c>: getValue().toString().</summary>
    public override string ToString() => Value?.ToString() ?? string.Empty;
}
