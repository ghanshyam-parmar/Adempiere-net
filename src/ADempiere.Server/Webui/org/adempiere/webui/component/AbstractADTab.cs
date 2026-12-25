namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.AbstractADTab</c> (377 J, partial): the abstract tab container (tabPanelList, addTab,
/// selection index update, enable/display/navigation checks). ZK's UIPart/AbstractUIPart and the panel/GridTab types are not yet
/// ported - the port keeps object parameters and documents the substitution.
/// </summary>
public abstract class AbstractADTab
{
    /// <summary>The tab panels (Java protected List&lt;IADTabPanel&gt; tabPanelList).</summary>
    protected readonly List<object?> tabPanelList = [];

    /// <summary>The window panel (Java protected AbstractADWindowPanel adWindowPanel).</summary>
    protected object? adWindowPanel;

    /// <summary>The selected index.</summary>
    protected int SelectedIndexValue = -1;

    /// <summary>Java <c>addTab(GridTab, IADTabPanel)</c>.</summary>
    public void addTab(object? gTab, object? tabPanel)
    {
        tabPanelList.Add(tabPanel);
        doAddTab(gTab, tabPanel);
    }

    /// <summary>Java abstract <c>doAddTab</c>.</summary>
    protected abstract void doAddTab(object? tab, object? tabPanel);

    /// <summary>Java <c>isEnabledAt(int index)</c>.</summary>
    public bool isEnabledAt(int index) => index >= 0 && index < tabPanelList.Count;

    /// <summary>Java <c>updateSelectedIndex(int oldIndex, int newIndex)</c>.</summary>
    public bool updateSelectedIndex(int oldIndex, int newIndex)
    {
        if (newIndex < 0 || newIndex >= tabPanelList.Count)
        {
            return false;
        }

        SelectedIndexValue = newIndex;
        doTabSelectionChanged(oldIndex, newIndex);
        return true;
    }

    /// <summary>Java abstract <c>doTabSelectionChanged</c>.</summary>
    protected abstract void doTabSelectionChanged(int oldIndex, int newIndex);

    /// <summary>Java <c>isReadOnly(int index)</c>.</summary>
    public virtual bool isReadOnly(int index) => false;

    /// <summary>Java <c>isDisplay(int index)</c>.</summary>
    public virtual bool isDisplay(int index) => index >= 0 && index < tabPanelList.Count;

    /// <summary>Java <c>canNavigateTo(int fromIndex, int toIndex)</c>.</summary>
    public virtual bool canNavigateTo(int fromIndex, int toIndex) => toIndex >= 0 && toIndex < tabPanelList.Count;

    /// <summary>Java <c>getPath()</c>.</summary>
    public virtual string getPath() => string.Empty;

    /// <summary>Java <c>evaluate(DataStatusEvent)</c>.</summary>
    public virtual void evaluate(object? e)
    {
    }

    /// <summary>Java abstract <c>updateTabState()</c>.</summary>
    protected abstract void updateTabState();

    /// <summary>Java <c>getTabCount()</c>.</summary>
    public int getTabCount() => tabPanelList.Count;

    /// <summary>Java <c>getADTabpanel(int index)</c>.</summary>
    public object? getADTabpanel(int index) => index >= 0 && index < tabPanelList.Count ? tabPanelList[index] : null;

    /// <summary>Java <c>setSelectedIndex(int newIndex)</c>.</summary>
    public void setSelectedIndex(int newIndex) => SelectedIndexValue = newIndex;

    /// <summary>Java <c>setADWindowPanel</c>.</summary>
    public void setADWindowPanel(object? abstractADWindowPanel) => adWindowPanel = abstractADWindowPanel;
}
