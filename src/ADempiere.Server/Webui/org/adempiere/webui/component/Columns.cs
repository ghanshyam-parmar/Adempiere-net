namespace org.adempiere.webui.component;

/// <summary>Port of <c>Columns</c> (27 J, ZK Columns subclass).</summary>
public class Columns
{
    /// <summary>The columns (Java ZK <c>getChildren()</c>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>Whether the columns can be resized (Java ZK <c>isSizable()</c>).</summary>
    public bool Sizable { get; private set; }

    /// <summary>Java ZK <c>setSizable(boolean)</c>.</summary>
    public void setSizable(bool sizable) => Sizable = sizable;

    /// <summary>Java ZK <c>isSizable()</c>.</summary>
    public bool isSizable() => Sizable;

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;
}
