namespace org.adempiere.webui.component;

/// <summary>Port of <c>Row</c> (32 J, ZK Row subclass).</summary>
public class Row
{
    /// <summary>The row style (Java setStyle, used by Rows.setNoStrip).</summary>
    public string? Style { get; set; }

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Alignment (Java ZK <c>getAlign()</c>/<c>setAlign(String)</c>).</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;

    /// <summary>Java ZK <c>getAlign()</c>.</summary>
    public string? getAlign() => Align;

    /// <summary>The column span (Java ZK <c>getSpans()</c>/<c>setSpans(String)</c>).</summary>
    public string? Spans { get; private set; }

    /// <summary>Java ZK <c>setSpans(String)</c>.</summary>
    public void setSpans(string? spans) => Spans = spans;

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>The row id (Java ZK setId/getId): used for the dynamic dashboard record id.</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>The row cells (Java ZK children).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>The event listeners by event name (Java ZK <c>addEventListener(String, EventListener)</c>).</summary>
    private readonly Dictionary<string, List<object?>> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: records the listener under the event name (the
    /// ZK client dispatch is not ported).</summary>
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

    /// <summary>The event listeners by event name (port-only accessor).</summary>
    public Dictionary<string, List<object?>> EventListeners => eventListeners;

    /// <summary>The parent rows (Java ZK <c>setParent(Rows)</c>).</summary>
    public Rows? Parent { get; private set; }

    /// <summary>Java ZK <c>setParent(Rows)</c>: attaches the row to the rows' children when not present.</summary>
    public void setParent(Rows? parent)
    {
        Parent = parent;
        if (parent is not null && !parent.Children.Contains(this))
        {
            parent.Children.Add(this);
        }
    }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public Rows? getParent() => Parent;

    /// <summary>Visible (Java ZK <c>isVisible()</c>/<c>setVisible(boolean)</c>; FindWindow hides the simple-query rows
    /// whose field is not a selection column).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;
}
