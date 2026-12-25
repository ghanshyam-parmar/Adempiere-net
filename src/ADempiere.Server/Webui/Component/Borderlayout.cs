namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.Borderlayout</c> (84 J): the five append methods returning the layout (ZK Borderlayout).
/// </summary>
public class Borderlayout
{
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
}
