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
    public bool isSelected() => getTabbox()?.getSelectedTab() == this;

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
