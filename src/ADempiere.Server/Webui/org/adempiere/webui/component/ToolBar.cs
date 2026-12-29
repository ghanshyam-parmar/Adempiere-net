namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ToolBar</c> (30 J, ZK Toolbar subclass).</summary>
public class ToolBar
{
    /// <summary>The toolbar children (Java ZK getChildren).</summary>
    public List<object?> Items { get; } = [];

    /// <summary>The orientation (Java ZK getOrient/setOrient).</summary>
    public string? Orient { get; private set; }

    /// <summary>The style (Java ZK getStyle/setStyle).</summary>
    public string? Style { get; private set; }

    /// <summary>The height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>; FindWindow's advanced-query toolbar).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>The tooltip (Java ZK <c>getTooltiptext()</c>/<c>setTooltiptext(String)</c>).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>Toolbar(String orient)</c>.</summary>
    public ToolBar(string? orient)
    {
        Orient = orient;
    }

    /// <summary>Java ZK <c>Toolbar()</c>.</summary>
    public ToolBar()
    {
    }

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? tooltiptext) => Tooltiptext = tooltiptext;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Java ZK <c>getOrient()</c>.</summary>
    public string? getOrient() => Orient;

    /// <summary>Java ZK <c>setOrient(String)</c>.</summary>
    public void setOrient(string? orient) => Orient = orient;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Items.Add(child);
        }
    }
}
