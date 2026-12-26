namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ADButtonTabList</c> (178 J, partial): the IADTabList state.</summary>
public class ADButtonTabList : IADTabList
{
    private List<ADTabListModel.ADTabLabel> items = [];

    /// <summary>The tab placement (Java setTabplacement).</summary>
    public int tabPlacement { get; private set; }

    /// <summary>The selected index.</summary>
    public int selectedIndex { get; private set; } = -1;

    /// <summary>Java <c>setTabplacement</c>.</summary>
    public void setTabplacement(int tabPlacement) => this.tabPlacement = tabPlacement;

    /// <summary>Java <c>getSelectedIndex</c>.</summary>
    public int getSelectedIndex() => selectedIndex;

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    public void setSelectedIndex(int index) => selectedIndex = index;

    /// <summary>Java <c>setItems</c>.</summary>
    public void setItems(List<ADTabListModel.ADTabLabel> listItems) => items = listItems;

    /// <summary>Java <c>refresh</c>.</summary>
    public void refresh()
    {
        //	re-render hook (the list model is read by the view on Refresh).
    }

    private readonly List<object?> selectionEventListeners = [];

    private object? adTab;

    /// <summary>Java <c>setADTab(IADTab adTab)</c>.</summary>
    public void setADTab(object? tab) => adTab = tab;

    /// <summary>Java <c>addSelectionEventListener(EventListener listener)</c>.</summary>
    public void addSelectionEventListener(object? listener)
    {
        if (listener is not null)
        {
            selectionEventListeners.Add(listener);
        }
    }

    /// <summary>Java <c>removeSelectionEventListener(EventListener listener)</c>.</summary>
    public bool removeSelectionEventListener(object? listener) => selectionEventListeners.Remove(listener);

    /// <summary>Java <c>onEvent(Event event)</c>.</summary>
    public void onEvent(object? eventArg)
    {
    }
}
