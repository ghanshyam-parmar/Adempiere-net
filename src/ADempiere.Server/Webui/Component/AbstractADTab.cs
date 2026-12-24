namespace Adempiere.Server.Webui.Component;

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
    public void AddTab(object? gTab, object? tabPanel)
    {
        tabPanelList.Add(tabPanel);
        DoAddTab(gTab, tabPanel);
    }

    /// <summary>Java abstract <c>doAddTab</c>.</summary>
    protected abstract void DoAddTab(object? tab, object? tabPanel);

    /// <summary>Java <c>isEnabledAt(int index)</c>.</summary>
    public bool IsEnabledAt(int index) => index >= 0 && index < tabPanelList.Count;

    /// <summary>Java <c>updateSelectedIndex(int oldIndex, int newIndex)</c>.</summary>
    public bool UpdateSelectedIndex(int oldIndex, int newIndex)
    {
        if (newIndex < 0 || newIndex >= tabPanelList.Count)
        {
            return false;
        }

        SelectedIndexValue = newIndex;
        DoTabSelectionChanged(oldIndex, newIndex);
        return true;
    }

    /// <summary>Java abstract <c>doTabSelectionChanged</c>.</summary>
    protected abstract void DoTabSelectionChanged(int oldIndex, int newIndex);

    /// <summary>Java <c>isReadOnly(int index)</c>.</summary>
    public virtual bool IsReadOnly(int index) => false;

    /// <summary>Java <c>isDisplay(int index)</c>.</summary>
    public virtual bool IsDisplay(int index) => index >= 0 && index < tabPanelList.Count;

    /// <summary>Java <c>canNavigateTo(int fromIndex, int toIndex)</c>.</summary>
    public virtual bool CanNavigateTo(int fromIndex, int toIndex) => toIndex >= 0 && toIndex < tabPanelList.Count;

    /// <summary>Java <c>getPath()</c>.</summary>
    public virtual string GetPath() => string.Empty;

    /// <summary>Java <c>evaluate(DataStatusEvent)</c>.</summary>
    public virtual void Evaluate(object? e)
    {
    }

    /// <summary>Java abstract <c>updateTabState()</c>.</summary>
    protected abstract void UpdateTabState();

    /// <summary>Java <c>getTabCount()</c>.</summary>
    public int GetTabCount() => tabPanelList.Count;

    /// <summary>Java <c>getADTabpanel(int index)</c>.</summary>
    public object? GetADTabpanel(int index) => index >= 0 && index < tabPanelList.Count ? tabPanelList[index] : null;

    /// <summary>Java <c>setSelectedIndex(int newIndex)</c>.</summary>
    public void SetSelectedIndex(int newIndex) => SelectedIndexValue = newIndex;

    /// <summary>Java <c>setADWindowPanel</c>.</summary>
    public void SetADWindowPanel(object? abstractADWindowPanel) => adWindowPanel = abstractADWindowPanel;
}
