namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabs</c> (37 J, ZK Tabs subclass with the default constructor).</summary>
public class Tabs
{
    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>The child tabs (Java ZK <c>getChildren()</c>; each entry is a <see cref="Tab"/>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>appendChild(Component)</c>: appends a <see cref="Tab"/> to the tabs.</summary>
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
