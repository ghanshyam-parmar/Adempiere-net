namespace org.adempiere.webui.component;

/// <summary>Port of <c>Columns</c> (27 J, ZK Columns subclass).</summary>
public class Columns
{
    /// <summary>The columns (Java ZK <c>getChildren()</c>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;
}
