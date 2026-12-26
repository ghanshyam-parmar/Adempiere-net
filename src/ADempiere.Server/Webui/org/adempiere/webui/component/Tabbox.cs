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

    /// <summary>The selected tab index (Java getSelectedIndex).</summary>
    public int selectedIndex { get; set; }

    /// <summary>Java <c>getSelectedIndex()</c>.</summary>
    public int getSelectedIndex() => selectedIndex;

    /// <summary>Java <c>setSelectedIndex(int)</c>.</summary>
    public void setSelectedIndex(int index) => selectedIndex = index;

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c> (the ZK event listeners are not ported).</summary>
    public bool addEventListener(string? evtnm, object? listener) => true;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child)
    {
        if (child is not null && !panels.Contains(child))
        {
            panels.Add(child);
        }
    }
}
