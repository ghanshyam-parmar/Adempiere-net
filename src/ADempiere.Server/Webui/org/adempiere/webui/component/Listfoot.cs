namespace org.adempiere.webui.component;

/// <summary>
/// Stand-in for the ZK <c>Listfoot</c> (used by <c>WTrialBalance.renderListBox</c>): the footer row of a listbox, holding
/// its <see cref="Listfooter"/> cells. The ZK DOM is not ported.
/// </summary>
public class Listfoot
{
    /// <summary>Height (Java ZK <c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>The owning listbox (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>The footer cells (Java ZK <c>getChildren()</c>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);
}

/// <summary>Stand-in for the ZK <c>Listfooter</c>: one footer cell with its label.</summary>
public class Listfooter
{
    /// <summary>The label (Java ZK <c>setLabel</c>/<c>getLabel</c>).</summary>
    public string? Label { get; private set; }

    /// <summary>Java ZK <c>Listfooter()</c>.</summary>
    public Listfooter()
    {
    }

    /// <summary>Java ZK <c>Listfooter(String label)</c>.</summary>
    public Listfooter(string? label) => Label = label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>getValue()</c>: the label text.</summary>
    public string? getValue() => Label;

    /// <summary>Java ZK <c>setValue(String)</c>.</summary>
    public void setValue(string? value) => Label = value;
}
