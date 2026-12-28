namespace org.adempiere.webui.component;

/// <summary>
/// Port of the component-package ZK wrapper subclasses with no members of their own
/// (<c>ListHead</c> 26, <c>Columns</c> 27, <c>VerticalBox</c> 32, <c>Row</c> 32, <c>ListCell</c> 34, <c>ListHeader</c> 35).
/// </summary>
/// <remarks>
/// Java: <c>public class ListHead extends org.zkoss.zul.Listhead</c> etc. - empty subclasses (only ListCell adds the two constructors).
/// ZK's concrete component classes (Listhead/Columns/Rows/Vbox) have no .NET counterpart yet; the Blazor counterparts live in Razor
/// components (ADWindowPanel, ADTabpanel ...). The port keeps the class + name and the ListCell constructors as marker classes so the
/// class-for-class mapping exists when the component layer is built out.
/// </remarks>
public class ListHead
{
    /// <summary>Java ZK <c>getParent()</c>/<c>setParent(Component)</c>: the owning listbox.</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>Java ZK <c>getChildren()</c>: the headers.</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>Whether the columns can be resized (Java ZK <c>isSizable()</c>).</summary>
    public bool Sizable { get; private set; }

    /// <summary>Java ZK <c>setSizable(boolean)</c>.</summary>
    public void setSizable(bool sizable) => Sizable = sizable;

    /// <summary>Java ZK <c>isSizable()</c>.</summary>
    public bool isSizable() => Sizable;
}
