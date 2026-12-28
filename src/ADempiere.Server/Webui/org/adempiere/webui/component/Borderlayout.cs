namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.Borderlayout</c> (84 J): the five append methods returning the layout (ZK Borderlayout).
/// </summary>
public class Borderlayout
{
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
        return this;
    }

    /// <summary>Java <c>appendWest(Component)</c>.</summary>
    public Borderlayout appendWest(object? c)
    {
        West = c;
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
        return this;
    }

    /// <summary>Java <c>appendEast(Component)</c>.</summary>
    public Borderlayout appendEast(object? c)
    {
        East = c;
        return this;
    }

    /// <summary>Java <c>appendCenter(Component)</c>.</summary>
    public Borderlayout appendCenter(object? c)
    {
        Center = c;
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
                break;
            case South south:
                South = south;
                break;
            case Center center:
                Center = center;
                break;
            case West west:
                West = west;
                break;
        }
    }
}
