namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanels</c> (37 J, ZK Tabpanels subclass).</summary>
public class Tabpanels
{
    /// <summary>The child tab panels (Java ZK <c>getChildren()</c>; each entry is a <see cref="Tabpanel"/>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>appendChild(Component)</c>: appends a <see cref="Tabpanel"/> to the panels.</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Children.Add(child);
        }
    }

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;
}
