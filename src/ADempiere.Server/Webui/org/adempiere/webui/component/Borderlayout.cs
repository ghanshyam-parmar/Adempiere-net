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
        }
    }
}
