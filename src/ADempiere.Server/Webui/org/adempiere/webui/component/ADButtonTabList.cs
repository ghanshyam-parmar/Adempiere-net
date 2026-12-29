namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ADButtonTabList</c> (178 J, partial): the IADTabList state. As in Java it is
/// a <see cref="Panel"/> (the ZK <c>org.zkoss.zhtml.Panel</c> stand-in) so the window panel can attach it to the West/East
/// region through <c>setParent</c> and add the "adwindow-nav-content" sclass.</summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java extends <c>org.zkoss.zhtml.Panel</c> → the ported <see cref="Panel"/> (an <see cref="HtmlBasedComponent"/>:
/// style/sclass/parent/children/event-listener state).</item>
/// <item>The Java <c>refresh()</c> button-building body is not rendered by the port; the list items and the
/// selection-event listeners are kept (the same partial state the class had before this round).</item>
/// </list>
/// </remarks>
public class ADButtonTabList : Panel, IADTabList
{
    /// <summary>Java <c>ADButtonTabList()</c> constructor: the list has no margin/padding.</summary>
    public ADButtonTabList()
    {
        setStyle("margin:0;padding:0");
    }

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
