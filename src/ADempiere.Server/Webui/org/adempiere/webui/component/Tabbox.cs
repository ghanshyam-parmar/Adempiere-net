namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabbox</c> (53 J): Tabbox with getTabpanel(index).</summary>
public class Tabbox
{
    /// <summary>The parent component (Java ZK <c>getParent()</c>/<c>setParent(Component)</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The page (Java ZK <c>getPage()</c>/<c>setPage(Object)</c>).</summary>
    public object? Page { get; private set; }

    /// <summary>Java ZK <c>getPage()</c>.</summary>
    public object? getPage() => Page;

    /// <summary>Java ZK <c>setPage(Object)</c>.</summary>
    public void setPage(object? page) => Page = page;

    /// <summary>Re-pairs tabs and panels after an insert/remove (port helper for ZK's live tab/panel pairing).</summary>
    public void relinkTabs() => linkTabPanels();

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>The height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    private readonly System.Collections.ArrayList tabList = new();
    private readonly System.Collections.ArrayList panelList = new();
    private Tabs? tabsComponent;
    private Tabpanels? tabpanelsComponent;

    /// <summary>The tab panels (Java getTabpanels().getChildren()): the children of the attached
    /// <see cref="Tabpanels"/> live, or the panels appended directly to the tabbox before any was attached.</summary>
    public System.Collections.IList panels
    {
        get => (System.Collections.IList?)tabpanelsComponent?.getChildren() ?? panelList;
        set
        {
            System.Collections.IList target = tabpanelsComponent is not null ? tabpanelsComponent.Children : panelList;
            target.Clear();
            if (value is not null)
            {
                foreach (var item in value)
                {
                    target.Add(item);
                }
            }
        }
    }

    /// <summary>The tabs (Java getTabs().getChildren()): the children of the attached <see cref="Tabs"/> live, or the
    /// tabs appended directly to the tabbox before any was attached.</summary>
    public System.Collections.IList tabs => (System.Collections.IList?)tabsComponent?.getChildren() ?? tabList;

    /// <summary>Java <c>getTabs()</c>: the attached <see cref="Tabs"/> component, or <see langword="null"/>.</summary>
    public Tabs? getTabs() => tabsComponent;

    /// <summary>Java <c>getTabpanels()</c>: the attached <see cref="Tabpanels"/> component, or <see langword="null"/>.</summary>
    public Tabpanels? getTabpanels() => tabpanelsComponent;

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

    /// <summary>Java <c>getSelectedTabpanel()</c>: the panel at the selected index, falling back to the explicitly set
    /// <see cref="selectedTabpanel"/> when there is none.</summary>
    public object? getSelectedTabpanel()
    {
        var panelCount = panels.Count;
        return selectedIndex >= 0 && selectedIndex < panelCount ? panels[selectedIndex] : selectedTabpanel;
    }

    /// <summary>The selected tab index (Java getSelectedIndex).</summary>
    public int selectedIndex { get; set; }

    /// <summary>Java <c>getSelectedIndex()</c>.</summary>
    public int getSelectedIndex() => selectedIndex;

    /// <summary>Java <c>setSelectedIndex(int)</c>.</summary>
    public void setSelectedIndex(int index)
    {
        selectedIndex = index;
        var tabList = tabs;
        selectedTab = index >= 0 && index < tabList.Count ? tabList[index] as Tab : null;
    }

    /// <summary>The selected tab (Java ZK <c>getSelectedTab()</c>; derived from the selected index, with the explicit
    /// <see cref="selectedTab"/> as fallback).</summary>
    public Tab? selectedTab { get; set; }

    /// <summary>Java ZK <c>getSelectedTab()</c>.</summary>
    public Tab? getSelectedTab()
    {
        var tabList = tabs;
        if (selectedIndex >= 0 && selectedIndex < tabList.Count && tabList[selectedIndex] is Tab tab)
        {
            return tab;
        }

        return selectedTab;
    }

    /// <summary>Java ZK <c>setSelectedTab(Tab)</c>: selects the tab and its index.</summary>
    public void setSelectedTab(Tab? tab)
    {
        selectedTab = tab;
        if (tab is not null)
        {
            var index = tabs.IndexOf(tab);
            if (index >= 0)
            {
                selectedIndex = index;
            }
        }
    }

    /// <summary>The registered ZK event listeners by event name (Java ZK <c>addEventListener</c>).</summary>
    public Dictionary<string, object?> eventListeners { get; } = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: stores the listener (the ZK client dispatch is
    /// not ported; <c>onEvent</c> is the dispatch entry).</summary>
    public bool addEventListener(string? evtnm, object? listener)
    {
        if (evtnm is not null && listener is not null)
        {
            eventListeners[evtnm] = listener;
        }

        return true;
    }

    /// <summary>Java ZK <c>appendChild(Component)</c>: a <see cref="Tabs"/> is attached as the tabs component and a
    /// <see cref="Tabpanels"/> as the tab-panels component (so later additions to their children are visible through
    /// <see cref="tabs"/>/<see cref="panels"/>, as in ZK); a <see cref="Tab"/> appended directly joins the attached
    /// tabs (or the standalone tab list), anything else joins the attached tab panels (or the standalone panel list).</summary>
    public void appendChild(object? child)
    {
        switch (child)
        {
            case null:
                return;
            case Tabs childTabs:
                tabsComponent = childTabs;
                break;
            case Tabpanels childPanels:
                tabpanelsComponent = childPanels;
                break;
            case Tab tab:
                System.Collections.IList tabTarget = tabsComponent is not null ? tabsComponent.Children : tabList;
                if (!tabTarget.Contains(tab))
                {
                    tabTarget.Add(tab);
                }

                break;
            default:
                System.Collections.IList panelTarget = tabpanelsComponent is not null ? tabpanelsComponent.Children : panelList;
                if (!panelTarget.Contains(child))
                {
                    panelTarget.Add(child);
                }

                break;
        }

        linkTabPanels();
    }

    /// <summary>Pairs each <see cref="Tab"/> with the <see cref="Tabpanel"/> at the same index and records the tabbox on every
    /// tab (the ZK link ZK creates when tabs/panels are attached; used by <see cref="Tab.getTabbox"/> and
    /// <see cref="Tabpanel.getLinkedTab"/> for the close handling).</summary>
    private void linkTabPanels()
    {
        var tabList = tabs;
        var panelList = panels;
        for (var i = 0; i < tabList.Count; i++)
        {
            if (tabList[i] is not Tab tab)
            {
                continue;
            }

            tab.setTabbox(this);
            if (i < panelList.Count && panelList[i] is Tabpanel panel)
            {
                tab.setLinkedPanel(panel);
                panel.setLinkedTab(tab);
            }
        }
    }
}
