namespace org.adempiere.webui.component;

/// <summary>Port of <c>ListCell</c> (34 J, ZK Listcell subclass with the String/empty constructors): label, value,
/// style, column index, attributes and the ZK event-listener registry used by <see cref="WListItemRenderer"/>.</summary>
public class ListCell : IStyleComponent
{
    /// <summary>The tooltip text (Java ZK <c>setTooltiptext</c>/<c>getTooltiptext</c>).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? text) => Tooltiptext = text;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>The cell text (Java super(str)).</summary>
    public string? Value { get; }

    /// <summary>The label (Java ZK <c>getLabel()</c>/<c>setLabel(String)</c>).</summary>
    public string? Label { get; private set; }

    /// <summary>The cell data value (Java ZK <c>Listcell.getValue()</c> from the ListModelTable).</summary>
    private object? cellValue;

    /// <summary>The owning list item (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>The column index in the row (Java ZK <c>Listcell.getColumnIndex()</c>).</summary>
    public int ColumnIndex { get; private set; } = -1;

    /// <summary>The cell style (Java ZK <c>setStyle</c>/<c>getStyle</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>; FindWindow names its advanced-query
    /// cells "cellColumn...", "cellQueryFrom...", ...).</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>The ZK context menu id (Java ZK <c>setContext(String)</c>).</summary>
    public string? Context { get; private set; }

    /// <summary>The ZK children (Java ZK <c>getChildren()</c>; holds the attached popup).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java <c>ListCell(String str)</c>.</summary>
    public ListCell(string? value)
    {
        Value = value;
        Label = value;
    }

    /// <summary>Java <c>ListCell()</c>.</summary>
    public ListCell()
    {
    }

    /// <summary>Java ZK <c>getValue()</c>: the model value (text when constructed with a String).</summary>
    public object? getValue() => cellValue ?? Value;

    /// <summary>Sets the model value.</summary>
    public void setValue(object? value) => cellValue = value;

    /// <summary>Java ZK <c>getColumnIndex()</c>.</summary>
    public int getColumnIndex() => ColumnIndex;

    /// <summary>Sets the column index.</summary>
    public void setColumnIndex(int columnIndex) => ColumnIndex = columnIndex;

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getContext()</c>.</summary>
    public string? getContext() => Context;

    /// <summary>Java ZK <c>setContext(String)</c>.</summary>
    public void setContext(string? context) => Context = context;

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>appendChild(Component)</c> (the attached popup).</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;

    /// <summary>Java ZK <c>applyProperties()</c> (no-op in the port).</summary>
    public void applyProperties()
    {
    }

    /// <summary><see cref="IStyleComponent"/> bridge (Java ZK <c>getStyle()</c>).</summary>
    public string? GetStyle() => Style;

    /// <summary><see cref="IStyleComponent"/> bridge (Java ZK <c>setStyle(String)</c>).</summary>
    public void SetStyle(string? style) => Style = style;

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

    /// <summary>The listeners registered for an event name (helper for the port's event dispatch).</summary>
    public IReadOnlyList<object?> getEventListeners(string evt)
        => eventListeners.TryGetValue(evt, out var list) ? list : [];
}
