namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.GridFactory</c> (31 J): a Grid with makeNoStrip.</summary>
public class GridFactory
{
    /// <summary>Java <c>newGridLayout()</c>.</summary>
    public static Grid newGridLayout()
    {
        var grid = new Grid();
        grid.makeNoStrip();
        return grid;
    }
}
