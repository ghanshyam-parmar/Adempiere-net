namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tab</c> (49 J): a tab with the label constructor and onClose delegation.</summary>
public class Tab
{
    /// <summary>The tab label (Java setLabel).</summary>
    public string? Label { get; set; }

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>The tooltip text (Java ZK <c>getTooltiptext()</c>/<c>setTooltiptext(String)</c>).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? tooltiptext) => Tooltiptext = tooltiptext;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Closable state (Java ZK <c>isClosable()</c>/<c>setClosable(boolean)</c>).</summary>
    public bool Closable { get; private set; } = true;

    /// <summary>Java ZK <c>setClosable(boolean)</c>.</summary>
    public void setClosable(bool closable) => Closable = closable;

    /// <summary>Java ZK <c>isClosable()</c>.</summary>
    public bool isClosable() => Closable;

    /// <summary>The context popup (Java ZK <c>getContext()</c>/<c>setContext(Object)</c>).</summary>
    public object? Context { get; private set; }

    /// <summary>Java ZK <c>setContext(Object)</c>.</summary>
    public void setContext(object? context) => Context = context;

    /// <summary>Java ZK <c>getContext()</c>.</summary>
    public object? getContext() => Context;

    /// <summary>The page (Java ZK <c>getPage()</c>/<c>setPage(Object)</c>; recorded for the tab's context popup).</summary>
    public object? Page { get; private set; }

    /// <summary>Java ZK <c>getPage()</c>.</summary>
    public object? getPage() => Page;

    /// <summary>Java ZK <c>setPage(Object)</c>.</summary>
    public void setPage(object? page) => Page = page;

    /// <summary>Selected state (Java ZK <c>setSelected(boolean)</c>).</summary>
    public bool Selected { get; private set; }

    /// <summary>Java ZK <c>setSelected(boolean)</c>.</summary>
    public void setSelected(bool selected)
    {
        Selected = selected;
        if (selected)
        {
            tabbox?.setSelectedTab(this);
        }
    }

    /// <summary>Java ZK <c>getIndex()</c>: the tab's index in its tabbox (or -1).</summary>
    public int getIndex() => tabbox?.tabs.IndexOf(this) ?? -1;

    /// <summary>Java ZK <c>getPreviousSibling()</c>: the preceding tab in the tabbox (or null).</summary>
    public Tab? getPreviousSibling()
    {
        var index = getIndex();
        var tabs = tabbox?.tabs;
        return tabs != null && index > 0 && index - 1 < tabs.Count && tabs[index - 1] is Tab tab ? tab : null;
    }

    /// <summary>Java ZK <c>getNextSibling()</c>: the following tab in the tabbox (or null).</summary>
    public Tab? getNextSibling()
    {
        var index = getIndex();
        var tabs = tabbox?.tabs;
        return tabs != null && index >= 0 && index + 1 < tabs.Count && tabs[index + 1] is Tab tab ? tab : null;
    }

    /// <summary>The registered ZK event listeners by event name (Java <c>addEventListener</c>).</summary>
    public Dictionary<string, object?> eventListeners { get; } = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>.</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is not null && listener is not null)
        {
            eventListeners[evt] = listener;
        }
    }

    /// <summary>The linked panel close action (Java getLinkedPanel().onClose()).</summary>
    public Action? closeAction { get; set; }

    /// <summary>The tabbox this tab belongs to (Java ZK <c>getTabbox()</c>).</summary>
    private Tabbox? tabbox;

    /// <summary>The linked tab panel (Java ZK <c>getLinkedPanel()</c>).</summary>
    private Tabpanel? linkedPanel;

    /// <summary>Java ZK <c>getTabbox()</c>.</summary>
    public Tabbox? getTabbox() => tabbox;

    /// <summary>Java ZK <c>setTabbox(Tabbox)</c> (port helper used when the tab is added to a tabbox).</summary>
    public void setTabbox(Tabbox? tabbox) => this.tabbox = tabbox;

    /// <summary>Java ZK <c>getLinkedPanel()</c>.</summary>
    public Tabpanel? getLinkedPanel() => linkedPanel;

    /// <summary>Java ZK <c>setLinkedPanel(Tabpanel)</c> (port helper used when the tab and panel are paired in a tabbox).</summary>
    public void setLinkedPanel(Tabpanel? linkedPanel) => this.linkedPanel = linkedPanel;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    /// <summary>Java ZK <c>detach()</c>: removes the tab from its tabbox and marks it detached.</summary>
    public void detach()
    {
        Detached = true;
        tabbox?.tabs.Remove(this);
    }

    /// <summary>Java <c>Tab(String str)</c>.</summary>
    public Tab(string str) => Label = str;

    /// <summary>Java <c>Tab()</c>.</summary>
    public Tab()
    {
    }

    /// <summary>Java ZK <c>isSelected()</c>: true when the owning tabbox has this tab selected.</summary>
    public bool isSelected() => Selected || getTabbox()?.getSelectedTab() == this;

    /// <summary>Java <c>onClose()</c>: closes the linked <see cref="Tabpanel"/> (Java <c>getLinkedPanel().onClose()</c>); the
    /// port keeps the previous <see cref="closeAction"/> fallback when no panel is linked.</summary>
    public void onClose()
    {
        if (linkedPanel is not null)
        {
            linkedPanel.onClose();
        }
        else
        {
            closeAction?.Invoke();
        }
    }
}
