namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Div</c> stand-in: a plain component container with the ZK members the ported
/// classes use (children, style/sclass, tooltip, listeners, droppable target, first child).</summary>
public class Div : HtmlBasedComponent
{
    /// <summary>The droppable type (Java ZK <c>setDroppable(String)</c>/<c>getDroppable()</c>).</summary>
    public string? Droppable { get; private set; }

    /// <summary>Java ZK <c>setDroppable(String)</c>.</summary>
    public void setDroppable(string? droppable) => Droppable = droppable;

    /// <summary>Java ZK <c>getDroppable()</c>.</summary>
    public string? getDroppable() => Droppable;

    /// <summary>Java ZK <c>setClass(String)</c>: maps to the CSS class.</summary>
    public void setClass(string? cssClass) => setSclass(cssClass);

    /// <summary>Java ZK <c>getFirstChild()</c>.</summary>
    public object? getFirstChild() => Children.Count > 0 ? Children[0] : null;

    /// <summary>Alignment (Java ZK <c>getAlign()</c>/<c>setAlign(String)</c>).</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;

    /// <summary>Java ZK <c>getAlign()</c>.</summary>
    public string? getAlign() => Align;
}
