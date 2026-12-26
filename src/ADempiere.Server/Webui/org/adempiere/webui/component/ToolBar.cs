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
