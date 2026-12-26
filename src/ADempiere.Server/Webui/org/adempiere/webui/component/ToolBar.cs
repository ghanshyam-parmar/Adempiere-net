namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ToolBar</c> (30 J, ZK Toolbar subclass).</summary>
public class ToolBar
{
    /// <summary>The toolbar children (Java ZK getChildren).</summary>
    public List<object?> Items { get; } = [];

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Items.Add(child);
        }
    }
}
