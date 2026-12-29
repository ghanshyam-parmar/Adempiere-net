using Compiere.Util;
using org.adempiere.webui.component;
using org.zkoss.zk.ui.@event;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.part;

/// <summary>
/// Port of <c>org.adempiere.webui.part.WindowContainer</c> (Java 288 lines): the window tab container. It creates the
/// tabbox (Tabs + Tabpanels, 100% width/height, attached to the parent or page), adds windows as tabs (title with '&amp;'
/// stripped, max title length 30 with the full text as tooltip, closable flag), creates the tab panel (reusing a
/// passed Tabpanel or wrapping the component; "desktop-tabpanel" zclass, 100% size, relative style), and installs the
/// per-tab listeners: the context menu (Close, CloseOtherWindows, CloseAllWindows, opened at the tab on right click),
/// the onSelect listener that calls the tab panel's first child's ITabOnSelectHandler when it has one, and the close
/// handling through Tab.onClose/Tabpanel.onClose. insertBefore inserts a tab before a reference tab/panel; insertAfter
/// inserts after a reference tab; setSelectedTab/closeActiveWindow/getSelectedTab/setTabTitle manage selection, closing
/// the active tab and renaming tabs; createFrom wraps an existing Tabbox.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ported <see cref="Tabbox"/>/<see cref="Tabs"/>/<see cref="Tabpanels"/>/<see cref="Tab"/>/
/// <see cref="Tabpanel"/> stand-ins carry the tabs/panels and pairing: <c>tabbox.appendChild(tabs/tabpanels)</c>
/// attaches the components, <c>insertBefore</c> on Tabs/Tabpanels inserts at the reference index, and
/// <c>tabbox.relinkTabs()</c> re-pairs tab/panel links after an insert (ZK's live pairing). <c>tab.getIndex()</c>,
/// <c>tab.getPreviousSibling()</c>, <c>tab.getNextSibling()</c> derive from the tabbox's tab list; the tab's page is
/// copied from the tabbox on insert so the context popup can record it.</item>
/// <item>ZK event dispatch is not ported: the listeners are the nested classes and are invoked through
/// <see cref="Tab"/>'s listener registration or directly; the helper reads the event name/target from the ported
/// <see cref="Event"/> / <see cref="ZkEvent"/> (or a raw target).</item>
/// <item><c>panel.getFirstChild().getAttribute(ITabOnSelectHandler.ATTRIBUTE_KEY)</c> is resolved over the ported
/// component stand-ins that carry attributes (<see cref="HtmlBasedComponent"/>, <see cref="Window"/>,
/// <see cref="Borderlayout"/>); the handler interface is <see cref="ITabOnSelectHandler"/>.</item>
/// <item><c>tab.getParent() == null</c> in closeActiveWindow is evaluated as the tab no longer being in the tabbox's
/// tab list (the port removes tabs via <see cref="Tab.detach"/>/<see cref="Tabpanel.onClose"/>).</item>
/// <item><c>Menupopup</c>/<c>Menuitem</c> are the ported stand-ins (recording children, opened target and position);
/// the menu labels use <see cref="Msg.GetMsg"/> as in Java (lowercase "Close"/"CloseOtherWindows"/"CloseAllWindows").</item>
/// </list>
/// </remarks>
public class WindowContainer : AbstractUIPart
{
    /// <summary>Java <c>MAX_TITLE_LENGTH</c>.</summary>
    private const int MAX_TITLE_LENGTH = 30;

    /// <summary>The tabbox (Java <c>tabbox</c>).</summary>
    private Tabbox? tabbox;

    /// <summary>Java <c>WindowContainer()</c>.</summary>
    public WindowContainer()
    {
    }

    /// <summary>Java <c>createFrom(Tabbox tb)</c>: wraps an existing tabbox.</summary>
    public static WindowContainer createFrom(Tabbox? tb)
    {
        var wc = new WindowContainer();
        wc.tabbox = tb;

        return wc;
    }

    /// <summary>Java <c>doCreatePart(Component parent)</c>: creates the tabbox with Tabs and Tabpanels, 100% size,
    /// attached to the parent or the page.</summary>
    protected override object? doCreatePart(object? parent)
    {
        tabbox = new Tabbox();

        var tabpanels = new Tabpanels();
        var tabs = new Tabs();

        tabbox.appendChild(tabs);
        tabbox.appendChild(tabpanels);
        tabbox.setWidth("100%");
        tabbox.setHeight("100%");

        if (parent != null)
        {
            tabbox.setParent(parent);
        }
        else
        {
            tabbox.setPage(page);
        }

        return tabbox;
    }

    /// <summary>Java <c>addWindow(Component comp, String title, boolean closeable)</c>.</summary>
    public void addWindow(object? comp, string? title, bool closeable)
    {
        addWindow(comp, title, closeable, true);
    }

    /// <summary>Java <c>addWindow(Component comp, String title, boolean closeable, boolean enable)</c>.</summary>
    public void addWindow(object? comp, string? title, bool closeable, bool enable)
    {
        insertBefore(null, comp, title, closeable, enable);
    }

    /// <summary>Java <c>insertBefore(Tab refTab, Component comp, String title, boolean closeable, boolean enable)</c>:
    /// adds a tab (with the title/tooltip/closable flag and the context menu) and its panel before the reference tab
    /// (or at the end when null), optionally selecting it.</summary>
    public void insertBefore(Tab? refTab, object? comp, string? title, bool closeable, bool enable)
    {
        var tab = new Tab();
        title = (title ?? "").Replace("&", "");
        if (title.Length <= MAX_TITLE_LENGTH)
        {
            tab.setLabel(title);
        }
        else
        {
            tab.setTooltiptext(title);
            title = title.Substring(0, 27) + "...";
            tab.setLabel(title);
        }

        tab.setClosable(closeable);

        //	FR [ 1711 ] Add popup to close tabs on zk
        var popupClose = new Menupopup();
        Menuitem item;
        if (tab.getIndex() != 0)
        {
            item = new Menuitem(Msg.GetMsg(Env.GetCtx(), "Close"));
            popupClose.appendChild(item);
            item.addEventListener(Events.ON_CLICK, new CloseTabListener(this, tab));

            item = new Menuitem(Msg.GetMsg(Env.GetCtx(), "CloseOtherWindows"));
            popupClose.appendChild(item);
            item.addEventListener(Events.ON_CLICK, new CloseOtherWindowsListener(this, tab));
        }

        item = new Menuitem(Msg.GetMsg(Env.GetCtx(), "CloseAllWindows"));
        item.addEventListener(Events.ON_CLICK, new CloseAllWindowsListener(this));
        popupClose.appendChild(item);
        popupClose.setWidth("auto");
        tab.setContext(popupClose);

        tab.addEventListener(Events.ON_RIGHT_CLICK, new RightClickListener(popupClose, tab));

        //	fix scroll position lost coming back into a grid view tab
        tab.addEventListener(Events.ON_SELECT, new SelectListener(tab));

        Tabpanel? tabpanel;
        if (comp is Tabpanel existingPanel)
        {
            tabpanel = existingPanel;
        }
        else
        {
            tabpanel = new Tabpanel();
            tabpanel.appendChild(comp);
        }

        tabpanel.setZclass("desktop-tabpanel");
        tabpanel.setHeight("100%");
        tabpanel.setWidth("100%");
        tabpanel.setStyle("position: relative;");

        if (tabbox == null)
        {
            return;
        }

        if (refTab == null)
        {
            tabbox.getTabs()?.appendChild(tab);
            tabbox.getTabpanels()?.appendChild(tabpanel);
        }
        else
        {
            var refpanel = refTab.getLinkedPanel();
            tabbox.getTabs()?.insertBefore(tab, refTab);
            tabbox.getTabpanels()?.insertBefore(tabpanel, refpanel);
        }

        tab.setPage(tabbox.getPage());
        tabbox.relinkTabs();

        if (enable)
        {
            setSelectedTab(tab);
        }
    }

    /// <summary>Java <c>insertAfter(Tab refTab, Component comp, String title, boolean closeable, boolean enable)</c>.</summary>
    public void insertAfter(Tab? refTab, object? comp, string? title, bool closeable, bool enable)
    {
        if (refTab == null)
        {
            addWindow(comp, title, closeable, enable);
        }
        else
        {
            insertBefore(refTab.getNextSibling(), comp, title, closeable, enable);
        }
    }

    /// <summary>Java <c>setSelectedTab(Tab tab)</c>.</summary>
    public void setSelectedTab(Tab? tab)
    {
        tabbox?.setSelectedTab(tab);
    }

    /// <summary>Java <c>closeActiveWindow()</c>: closes the selected tab; true when the tab was closed.</summary>
    public bool closeActiveWindow()
    {
        Tab? tab = tabbox?.getSelectedTab();
        if (tab == null || tabbox == null)
        {
            return false;
        }

        tab.onClose();
        return !tabbox.tabs.Contains(tab);
    }

    /// <summary>Java <c>getSelectedTab()</c>.</summary>
    public Tab? getSelectedTab()
    {
        return tabbox?.getSelectedTab();
    }

    /// <summary>Java <c>setTabTitle(int tabNo, String title, String tooltip)</c>.</summary>
    public void setTabTitle(int tabNo, string? title, string? tooltip)
    {
        var tabs = tabbox?.getTabs();
        if (tabs == null || tabNo < 0 || tabNo >= tabs.Children.Count)
        {
            return;
        }

        if (tabs.Children[tabNo] is Tab tab)
        {
            tab.setLabel(title);
            tab.setTooltiptext(tooltip);
        }
    }

    /// <summary>Java <c>getComponent()</c>: the tabbox.</summary>
    public override object? getComponent()
    {
        return tabbox;
    }

    /// <summary>The event name of a ported ZK event (or a raw event-name string).</summary>
    private static string? getEventName(object? eventArg) => eventArg switch
    {
        ZkEvent zkEvent => zkEvent.getName(),
        Event zkUiEvent => zkUiEvent.getName(),
        string name => name,
        _ => null,
    };

    /// <summary>The event target of a ported ZK event, or the argument itself when it is a component.</summary>
    private static object? getEventTarget(object? eventArg) => eventArg switch
    {
        ZkEvent zkEvent => zkEvent.getTarget(),
        Event zkUiEvent => zkUiEvent.getTarget(),
        string => null,
        _ => eventArg,
    };

    /// <summary>Reads a component attribute from the ported stand-ins that carry attributes.</summary>
    private static object? getAttributeValue(object? component, string key) => component switch
    {
        Borderlayout borderlayout => borderlayout.getAttribute(key),
        HtmlBasedComponent html => html.getAttribute(key),
        Window window => window.getAttribute(key),
        _ => null,
    };

    /// <summary>Java anonymous listener of the Close menu item.</summary>
    private sealed class CloseTabListener
    {
        private readonly WindowContainer owner;
        private readonly Tab tab;

        public CloseTabListener(WindowContainer owner, Tab tab)
        {
            this.owner = owner;
            this.tab = tab;
        }

        public void onEvent(object? eventArg)
        {
            var tabbox = owner.tabbox;
            var tabs = tabbox?.getTabs();
            if (tabbox == null || tabs == null)
            {
                return;
            }

            int currentTabIndex = tab.getIndex();
            int tabsSizeBeforeClose = tabs.getChildren().Count;

            if (tabsSizeBeforeClose == currentTabIndex + 1)
            {
                currentTabIndex--;
            }

            if (tab.getPreviousSibling() != null)
            {
                tab.onClose();
                //	Update the current tab index.
                if (tabsSizeBeforeClose != tabbox.getTabs()?.getChildren().Count)
                {
                    tabbox.setSelectedIndex(currentTabIndex);
                }
            }
        }
    }

    /// <summary>Java anonymous listener of the CloseOtherWindows menu item.</summary>
    private sealed class CloseOtherWindowsListener
    {
        private readonly WindowContainer owner;
        private readonly Tab tab;

        public CloseOtherWindowsListener(WindowContainer owner, Tab tab)
        {
            this.owner = owner;
            this.tab = tab;
        }

        public void onEvent(object? eventArg)
        {
            var tabbox = owner.tabbox;
            var tabs = tabbox?.getTabs()?.getChildren();
            if (tabbox == null || tabs == null)
            {
                return;
            }

            const int focusTabIndex = 1;
            for (int i = tabs.Count - 1; i > 0; i--)
            {
                if (i >= tabs.Count)
                {
                    continue;
                }

                if (tabs[i] is Tab t && !ReferenceEquals(t, tab))
                {
                    t.setSelected(false);
                    t.onClose();
                }
            }

            tabbox.setSelectedIndex(focusTabIndex);
        }
    }

    /// <summary>Java anonymous listener of the CloseAllWindows menu item.</summary>
    private sealed class CloseAllWindowsListener
    {
        private readonly WindowContainer owner;

        public CloseAllWindowsListener(WindowContainer owner)
        {
            this.owner = owner;
        }

        public void onEvent(object? eventArg)
        {
            var tabbox = owner.tabbox;
            var tabs = tabbox?.getTabs()?.getChildren();
            if (tabbox == null || tabs == null)
            {
                return;
            }

            const int focusTabIndex = 0;
            for (int i = tabs.Count - 1; i > 0; i--)
            {
                if (i >= tabs.Count)
                {
                    continue;
                }

                if (tabs[i] is Tab t)
                {
                    t.setSelected(false);
                    t.onClose();
                }
            }

            tabbox.setSelectedIndex(focusTabIndex);
        }
    }

    /// <summary>Java anonymous listener of the tab's onRightClick event: opens the close popup at the tab.</summary>
    private sealed class RightClickListener
    {
        private readonly Menupopup popupClose;
        private readonly Tab tab;

        public RightClickListener(Menupopup popupClose, Tab tab)
        {
            this.popupClose = popupClose;
            this.tab = tab;
        }

        public void onEvent(object? eventArg)
        {
            popupClose.setPage(tab.getPage());
            popupClose.open(getEventTarget(eventArg) as Tab ?? tab);
        }
    }

    /// <summary>Java anonymous listener of the tab's onSelect event: calls the tab panel's first child's
    /// <see cref="ITabOnSelectHandler"/> when it carries one.</summary>
    private sealed class SelectListener
    {
        private readonly Tab tab;

        public SelectListener(Tab tab)
        {
            this.tab = tab;
        }

        public void onEvent(object? eventArg)
        {
            Tab selectedTab = getEventTarget(eventArg) as Tab ?? tab;
            var panel = selectedTab.getLinkedPanel();
            object? component = panel?.getFirstChild();
            if (component != null
                && getAttributeValue(component, ITabOnSelectHandler.ATTRIBUTE_KEY) is ITabOnSelectHandler handler)
            {
                handler.onSelect();
            }
        }
    }
}
