namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabbox</c> (53 J): Tabbox with getTabpanel(index).</summary>
public class Tabbox
{
    /// <summary>The tab panels (Java getTabpanels().getChildren()).</summary>
    public System.Collections.IList panels { get; set; } = new System.Collections.ArrayList();

    /// <summary>Java <c>getTabpanel(int index)</c>: index out of bounds throws.</summary>
    public object? getTabpanel(int index)
    {
        try
        {
            return panels[index];
        }
        catch (Exception exception)
        {
            throw new IndexOutOfRangeException(exception.Message, exception);
        }
    }

    /// <summary>The selected tab panel (Java getSelectedTabpanel).</summary>
    public object? selectedTabpanel { get; set; }

    /// <summary>Java <c>getSelectedTabpanel()</c>.</summary>
    public object? getSelectedTabpanel() => selectedTabpanel;
}
