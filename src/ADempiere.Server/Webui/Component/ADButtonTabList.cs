namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ADButtonTabList</c> (178 J, partial): the IADTabList state.</summary>
public class ADButtonTabList : IADTabList
{
    private List<ADTabListModel.ADTabLabel> items = [];

    /// <summary>The tab placement (Java setTabplacement).</summary>
    public int TabPlacement { get; private set; }

    /// <summary>The selected index.</summary>
    public int SelectedIndex { get; private set; } = -1;

    /// <summary>Java <c>setTabplacement</c>.</summary>
    public void setTabplacement(int tabPlacement) => TabPlacement = tabPlacement;

    /// <summary>Java <c>getSelectedIndex</c>.</summary>
    public int getSelectedIndex() => SelectedIndex;

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    public void setSelectedIndex(int index) => SelectedIndex = index;

    /// <summary>Java <c>setItems</c>.</summary>
    public void SetItems(List<ADTabListModel.ADTabLabel> listItems) => items = listItems;

    /// <summary>Java <c>refresh</c>.</summary>
    public void Refresh()
    {
        //	re-render hook (the list model is read by the view on Refresh).
    }
}
