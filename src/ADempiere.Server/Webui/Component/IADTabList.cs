namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.IADTabList</c> (16 J): the tab-list contract.</summary>
public interface IADTabList
{
    /// <summary>Java <c>getSelectedIndex()</c>.</summary>
    int getSelectedIndex();

    /// <summary>Java <c>setSelectedIndex(int)</c>.</summary>
    void setSelectedIndex(int curTabIndex);

    /// <summary>Java <c>refresh()</c>.</summary>
    void Refresh();
}
