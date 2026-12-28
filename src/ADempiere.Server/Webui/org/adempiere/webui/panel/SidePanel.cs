using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.SidePanel</c> (53 J): the side menu panel (a full-size panel hosting
/// the <see cref="MenuPanel"/>).</summary>
public class SidePanel : Component.Panel
{
    /// <summary>The menu panel (Java MenuPanel pnlMenu).</summary>
    public MenuPanel? MenuPanel { get; private set; }

    /// <summary>Java ctor.</summary>
    public SidePanel()
    {
        init();
    }

    /// <summary>Java <c>init()</c>: creates the menu panel and fills the side panel with it.</summary>
    private void init()
    {
        MenuPanel = new MenuPanel();

        setWidth("100%");
        setHeight("100%");
        appendChild(MenuPanel);
    }

    /// <summary>Java <c>getMenuPanel()</c>: the menu panel.</summary>
    public MenuPanel? getMenuPanel() => MenuPanel;
}
