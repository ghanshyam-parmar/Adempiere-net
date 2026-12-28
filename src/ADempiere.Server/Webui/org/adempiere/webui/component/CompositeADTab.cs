using Compiere.Model;
using org.adempiere.webui.panel;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.CompositeADTab</c> (163 J, partial): the composite ADTab implementation.</summary>
public class CompositeADTab : AbstractADTab
{
    /// <summary>The tab list (Java ADButtonTabList tabList).</summary>
    public ADButtonTabList tabList { get; } = new();

    /// <summary>Java tabLabelList.</summary>
    private readonly List<ADTabListModel.ADTabLabel> tabLabelList = [];

    /// <summary>Java div (the tab body container; the ZK Div is not ported).</summary>
    private object? div;

    /// <summary>Java <c>CompositeADTab()</c>.</summary>
    public CompositeADTab()
    {
        tabList.setADTab(this);
    }

    /// <summary>Java <c>doCreatePart(Component parent)</c>: creates the tab body container.</summary>
    protected override object? doCreatePart(object? parent)
    {
        div = new object();
        return div;
    }

    /// <inheritdoc />
    protected override void doAddTab(GridTab tab, IADTabPanel tabPanel)
    {
        if (tabPanel is ADTabPanel atp)
        {
            atp.setVisible(false);
        }

        if (tab is not null)
        {
            var tabLabel = new ADTabListModel.ADTabLabel(tab.GetName() ?? string.Empty, tab.GetTabLevel(),
                tab.GetDescription() ?? string.Empty);
            tabLabelList.Add(tabLabel);
        }

        tabList.setItems(tabLabelList);
    }

    /// <summary>Java <c>evaluate(DataStatusEvent e)</c>: publishes the tab labels and evaluates the tab.</summary>
    public override void evaluate(object? e)
    {
        tabList.setItems(tabLabelList);
        base.evaluate(e);
    }

    /// <summary>Java <c>getSelectedTabpanel()</c>: the visible tab panel, or null.</summary>
    public override object? getSelectedTabpanel()
    {
        for (var i = 0; i < tabPanelList.Count; i++)
        {
            if (tabPanelList[i] is org.adempiere.webui.panel.ADTabPanel p && p.isVisible())
            {
                return tabPanelList[i];
            }
        }

        return null;
    }

    /// <summary>Java <c>getSelectedIndex()</c>: index of the visible tab panel, or -1.</summary>
    public override int getSelectedIndex()
    {
        for (var i = 0; i < tabPanelList.Count; i++)
        {
            if (tabPanelList[i] is org.adempiere.webui.panel.ADTabPanel p && p.isVisible())
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Java <c>addSelectionEventListener(EventListener listener)</c>.</summary>
    public override void addSelectionEventListener(object? listener) => tabList.addSelectionEventListener(listener);

    /// <summary>Java <c>getTabSelectionComponent()</c>: the tab list.</summary>
    public override object? getTabSelectionComponent() => tabList;

    /// <summary>Java <c>isUseExternalSelection()</c> - true.</summary>
    public override bool isUseExternalSelection() => true;

    /// <summary>Java <c>findADTabpanel(GridTab gTab)</c>: the tab panel whose grid tab is the given one.</summary>
    public override object? findADTabpanel(GridTab gTab)
    {
        foreach (var tabpanel in tabPanelList)
        {
            if (tabpanel is org.adempiere.webui.panel.ADTabPanel p && ReferenceEquals(p.getGridTab(), gTab))
            {
                return tabpanel;
            }
        }

        return null;
    }

    /// <inheritdoc />
    protected override void doTabSelectionChanged(int oldIndex, int newIndex)
    {
        var oldTabpanel = oldIndex >= 0 && oldIndex < tabPanelList.Count
            ? tabPanelList[oldIndex] as org.adempiere.webui.panel.ADTabPanel
            : null;
        var newTabpanel = newIndex >= 0 && newIndex < tabPanelList.Count
            ? tabPanelList[newIndex] as org.adempiere.webui.panel.ADTabPanel
            : null;
        oldTabpanel?.setVisible(false);
        if (newTabpanel is not null)
        {
            newTabpanel.createUI();
            newTabpanel.setVisible(true);
        }

        if (tabList.getSelectedIndex() != newIndex)
        {
            tabList.setSelectedIndex(newIndex);
        }
    }

    /// <inheritdoc />
    protected override void updateTabState()
    {
        tabList.refresh();
    }

    /// <summary>Java <c>setTabplacement</c>.</summary>
    public override void setTabplacement(int tabPlacement) => tabList.setTabplacement(tabPlacement);

    /// <summary>Java <c>getComponent</c>.</summary>
    public override object? getComponent() => this;
}
