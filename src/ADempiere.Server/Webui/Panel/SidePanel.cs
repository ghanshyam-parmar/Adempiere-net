using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.SidePanel</c> (53 J, partial): the side menu panel.</summary>
public class SidePanel : Component.Panel
{
    /// <summary>The menu panel (Java MenuPanel pnlMenu).</summary>
    public object? MenuPanel { get; private set; }

    /// <summary>Java ctor.</summary>
    public SidePanel()
    {
    }
}
