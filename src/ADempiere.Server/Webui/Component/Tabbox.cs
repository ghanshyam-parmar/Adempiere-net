namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabbox</c> (53 J): Tabbox with getTabpanel(index).</summary>
public class Tabbox
{
    /// <summary>The tab panels (Java getTabpanels().getChildren()).</summary>
    public System.Collections.IList Panels { get; set; } = new System.Collections.ArrayList();

    /// <summary>Java <c>getTabpanel(int index)</c>: index out of bounds throws.</summary>
    public object? GetTabpanel(int index)
    {
        try
        {
            return Panels[index];
        }
        catch (Exception exception)
        {
            throw new IndexOutOfRangeException(exception.Message, exception);
        }
    }
}
