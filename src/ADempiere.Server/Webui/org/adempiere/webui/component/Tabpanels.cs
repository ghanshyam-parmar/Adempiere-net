namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanels</c> (37 J, ZK Tabpanels subclass).</summary>
public class Tabpanels
{
    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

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

    /// <summary>Java ZK <c>insertBefore(Component child, Component reference)</c>: inserts the panel before the
    /// reference child (appends when the reference is null or not found).</summary>
    public void insertBefore(object? child, object? reference)
    {
        if (child is null)
        {
            return;
        }

        int index = reference is null ? -1 : Children.IndexOf(reference);
        if (index >= 0)
        {
            Children.Insert(index, child);
        }
        else
        {
            Children.Add(child);
        }
    }
}
