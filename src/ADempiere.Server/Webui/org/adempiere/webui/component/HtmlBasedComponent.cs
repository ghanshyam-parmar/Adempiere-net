namespace org.adempiere.webui.component;

/// <summary>
/// Minimal stand-in for the ZK <c>org.zkoss.zk.ui.HtmlBasedComponent</c> the ported ZK widgets share: the child list and
/// the size / style / visibility state. The ZK DOM and rendering are not ported; the state is kept for the forms.
/// </summary>
public class HtmlBasedComponent : ISclassComponent
{
    /// <summary>The children (Java ZK <c>getChildren()</c>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>).</summary>
    public string? Id { get; set; }

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>The height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>The style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>The sclass (Java ZK <c>getSclass()</c>/<c>setSclass(String)</c>).</summary>
    public string? Sclass { get; private set; }

    /// <summary>The tooltip (Java ZK <c>getTooltiptext()</c>/<c>setTooltiptext(String)</c>).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Visible (Java ZK <c>isVisible()</c>/<c>setVisible(boolean)</c>).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public virtual void appendChild(object? child) => Children.Add(child);

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getSclass()</c>.</summary>
    public string? getSclass() => Sclass;

    /// <summary>Java ZK <c>setSclass(String)</c>.</summary>
    public void setSclass(string? sclass) => Sclass = sclass;

    /// <summary>The tab index (Java ZK <c>getTabindex()</c>/<c>setTabindex(int)</c>).</summary>
    public int Tabindex { get; private set; }

    /// <summary>Java ZK <c>setTabindex(int)</c>.</summary>
    public void setTabindex(int tabindex) => Tabindex = tabindex;

    /// <summary>Java ZK <c>getTabindex()</c>.</summary>
    public int getTabindex() => Tabindex;

    /// <summary>The client action script (Java ZK <c>getAction()</c>/<c>setAction(String)</c>).</summary>
    public string? Action { get; private set; }

    /// <summary>Java ZK <c>setAction(String)</c>.</summary>
    public void setAction(string? action) => Action = action;

    /// <summary>Java ZK <c>getAction()</c>.</summary>
    public string? getAction() => Action;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? tooltiptext) => Tooltiptext = tooltiptext;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>The parent component (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>The page (Java ZK <c>getPage()</c>/<c>setPage(Page)</c>).</summary>
    public object? Page { get; private set; }

    /// <summary>Java ZK <c>getPage()</c>.</summary>
    public object? getPage() => Page;

    /// <summary>Java ZK <c>setPage(Page)</c>.</summary>
    public void setPage(object? page) => Page = page;

    /// <summary>Java ZK <c>setParent(Component parent)</c>: attaches this component to the parent's children when the
    /// parent is a ported <see cref="HtmlBasedComponent"/>.</summary>
    public void setParent(object? parent)
    {
        Parent = parent;
        if (parent is HtmlBasedComponent parentComponent && !parentComponent.Children.Contains(this))
        {
            parentComponent.appendChild(this);
        }
    }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>getPreviousSibling()</c>: the previous child of the parent component (null when first or no
    /// parent).</summary>
    public object? getPreviousSibling()
    {
        if (Parent is HtmlBasedComponent parentComponent)
        {
            var index = parentComponent.Children.IndexOf(this);
            if (index > 0)
            {
                return parentComponent.Children[index - 1];
            }
        }

        return null;
    }

    /// <summary>Java ZK <c>detach()</c>: removes the component from its parent (the port keeps no parent link, so the
    /// call is recorded).</summary>
    public void detach() => Detached = true;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    /// <summary>The number of <see cref="invalidate"/> calls (port-only; replaces the ZK browser re-render).</summary>
    public int InvalidateCount { get; private set; }

    /// <summary>Java ZK <c>invalidate()</c>: requests a re-render (recorded in <see cref="InvalidateCount"/>).</summary>
    public void invalidate() => InvalidateCount++;

    /// <summary>Java ZK <c>removeChild(Component)</c>.</summary>
    public bool removeChild(object? child) => Children.Remove(child);

    private readonly Dictionary<string, List<object?>> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: records the listener under the event name (the
    /// ZK client dispatch is not ported).</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is null || listener is null)
        {
            return;
        }

        if (!eventListeners.TryGetValue(evt, out var list))
        {
            list = [];
            eventListeners[evt] = list;
        }

        list.Add(listener);
    }
}
