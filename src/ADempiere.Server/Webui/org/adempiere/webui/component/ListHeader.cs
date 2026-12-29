namespace org.adempiere.webui.component;

/// <summary>Port of <c>ListHeader</c> (35 J, ZK Listheader subclass): header text, width, style and sort comparators
/// (used by <see cref="WListItemRenderer.renderListHead"/>).</summary>
public class ListHeader : IStyleComponent
{
    /// <summary>Java ZK <c>setAlign(String)</c>: "right" for decimal columns.</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setSort(String)</c>: "none" to disable sorting.</summary>
    public string? Sort { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;

    /// <summary>Java ZK <c>getAlign()</c>.</summary>
    public string? getAlign() => Align;

    /// <summary>Java ZK <c>setSort(String)</c>.</summary>
    public void setSort(string? sort) => Sort = sort;

    /// <summary>Java ZK <c>getSort()</c>.</summary>
    public string? getSort() => Sort;

    /// <summary>The header text (Java ZK <c>getLabel()</c>).</summary>
    public string? Label { get; private set; }

    /// <summary>The tooltip text (Java ZK <c>getTooltiptext()</c>/<c>setTooltiptext(String)</c>; WAcctViewer sets the raw
    /// report column name as the header tooltip).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? tooltipText) => Tooltiptext = tooltipText;

    /// <summary>The width (Java ZK <c>getWidth()</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>The style (Java ZK <c>getStyle()</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>The ascending comparator (Java ZK <c>setSortAscending(Comparator)</c>).</summary>
    public object? SortAscending { get; private set; }

    /// <summary>The descending comparator (Java ZK <c>setSortDescending(Comparator)</c>).</summary>
    public object? SortDescending { get; private set; }

    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>Listheader()</c>.</summary>
    public ListHeader()
    {
    }

    /// <summary>The header children (Java ZK <c>getChildren()</c>): labels appended with <see cref="appendChild"/>.
    /// </summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>getFirstChild()</c>.</summary>
    public object? getFirstChild() => Children.Count > 0 ? Children[0] : null;

    /// <summary>Java <c>ListHeader(String label)</c>.</summary>
    public ListHeader(string? label) => Label = label;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary><see cref="IStyleComponent"/> bridge.</summary>
    public string? GetStyle() => Style;

    /// <summary><see cref="IStyleComponent"/> bridge.</summary>
    public void SetStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>setSortAscending(Comparator)</c>.</summary>
    public void setSortAscending(object? comparator) => SortAscending = comparator;

    /// <summary>Java ZK <c>getSortAscending()</c>.</summary>
    public object? getSortAscending() => SortAscending;

    /// <summary>Java ZK <c>setSortDescending(Comparator)</c>.</summary>
    public void setSortDescending(object? comparator) => SortDescending = comparator;

    /// <summary>Java ZK <c>getSortDescending()</c>.</summary>
    public object? getSortDescending() => SortDescending;

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;
}
