namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.Borderlayout</c> (84 J): the five append methods returning the layout (ZK Borderlayout).
/// </summary>
public class Borderlayout : ISclassComponent
{
    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>The CSS class (Java ZK <c>getSclass()</c>/<c>setSclass(String)</c>; ISclassComponent).</summary>
    private string? sclass;

    /// <summary>Java ZK <c>getSclass()</c>.</summary>
    public string? getSclass() => sclass;

    /// <summary>Java ZK <c>setSclass(String)</c>.</summary>
    public void setSclass(string? value) => sclass = value;

    /// <summary>Visible (Java ZK <c>isVisible()</c>/<c>setVisible(boolean)</c>).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>The parent component (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The children (Java ZK <c>getChildren()</c>): the appended region components.</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    /// <summary>Java ZK <c>detach()</c>: marks the layout detached (the port has no ZK page to detach it from).</summary>
    public void detach() => Detached = true;

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>Style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>North child.</summary>
    public object? North { get; private set; }

    /// <summary>West child.</summary>
    public object? West { get; private set; }

    /// <summary>South child.</summary>
    public object? South { get; private set; }

    /// <summary>East child.</summary>
    public object? East { get; private set; }

    /// <summary>Center child.</summary>
    public object? Center { get; private set; }

    /// <summary>Java <c>appendNorth(Component)</c>.</summary>
    public Borderlayout appendNorth(object? c)
    {
        North = c;
        Children.Add(c);
        attachParent(c);
        return this;
    }

    /// <summary>Java <c>appendWest(Component)</c>.</summary>
    public Borderlayout appendWest(object? c)
    {
        West = c;
        Children.Add(c);
        attachParent(c);
        return this;
    }

    /// <summary>Java ZK <c>getNorth()</c>.</summary>
    public object? getNorth() => North;

    /// <summary>Java ZK <c>getWest()</c>.</summary>
    public object? getWest() => West;

    /// <summary>Java ZK <c>getSouth()</c>.</summary>
    public object? getSouth() => South;

    /// <summary>Java ZK <c>getEast()</c>.</summary>
    public object? getEast() => East;

    /// <summary>Java ZK <c>getCenter()</c>.</summary>
    public object? getCenter() => Center;

    /// <summary>Java ZK <c>setPage(Page)</c>: stores the owning page (the port has no ZK Page; the value is recorded).
    /// </summary>
    public void setPage(object? page)
    {
        Page = page;
    }

    /// <summary>The owning page (recorded by <see cref="setPage"/>).</summary>
    public object? Page { get; private set; }

    /// <summary>Java ZK <c>getDesktop()</c>: no ZK Desktop exists in the port (null).</summary>
    public object? getDesktop() => Desktop;

    /// <summary>The ZK desktop stand-in (null in the port).</summary>
    public object? Desktop { get; private set; }

    /// <summary>The number of <see cref="invalidate"/> calls (port-only; replaces the ZK browser re-render).</summary>
    public int InvalidateCount { get; private set; }

    /// <summary>Java ZK <c>invalidate()</c>: requests a re-render (recorded in <see cref="InvalidateCount"/>).</summary>
    public void invalidate() => InvalidateCount++;

    /// <summary>Java <c>appendSouth(Component)</c>.</summary>
    public Borderlayout appendSouth(object? c)
    {
        South = c;
        Children.Add(c);
        attachParent(c);
        return this;
    }

    /// <summary>Java <c>appendEast(Component)</c>.</summary>
    public Borderlayout appendEast(object? c)
    {
        East = c;
        Children.Add(c);
        attachParent(c);
        return this;
    }

    /// <summary>Java <c>appendCenter(Component)</c>.</summary>
    public Borderlayout appendCenter(object? c)
    {
        Center = c;
        Children.Add(c);
        attachParent(c);
        return this;
    }

    /// <summary>Java ZK <c>appendChild(Component)</c>: a <see cref="North"/>, <see cref="South"/> or
    /// <see cref="Center"/> child becomes the corresponding named region.</summary>
    public void appendChild(object? c)
    {
        switch (c)
        {
            case North north:
                North = north;
                Children.Add(c);
                attachParent(c);
                break;
            case South south:
                South = south;
                Children.Add(c);
                attachParent(c);
                break;
            case Center center:
                Center = center;
                Children.Add(c);
                attachParent(c);
                break;
            case West west:
                West = west;
                Children.Add(c);
                attachParent(c);
                break;
            case East east:
                East = east;
                Children.Add(c);
                attachParent(c);
                break;
        }
    }

    /// <summary>The port's <see cref="HtmlBasedComponent.setParent"/> only registers a child on an
    /// <see cref="HtmlBasedComponent"/> parent, so a region appended to the non-HtmlBased <see cref="Borderlayout"/>
    /// is given the layout as its parent here (the ZK <c>appendChild</c>/<c>setParent</c> behaviour).</summary>
    private void attachParent(object? child)
    {
        if (child is HtmlBasedComponent html && !ReferenceEquals(html.getParent(), this))
        {
            html.setParent(this);
        }
    }
}
