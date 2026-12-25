using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.IADTab</c> (127 J): the tab container interface.</summary>
public interface IADTab
{
    /// <summary>Java <c>getSelectedIndex</c>.</summary>
    int GetSelectedIndex();

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    void SetSelectedIndex(int i);

    /// <summary>Java <c>updateSelectedIndex</c>.</summary>
    bool UpdateSelectedIndex(int oldTabIndex, int newTabIndex);

    /// <summary>Java <c>getSelectedTabpanel</c>.</summary>
    object? GetSelectedTabpanel();

    /// <summary>Java <c>canNavigateTo</c>.</summary>
    bool CanNavigateTo(int fromIndex, int toIndex);

    /// <summary>Java <c>isDisplay</c>.</summary>
    bool IsDisplay(int index);

    /// <summary>Java <c>addTab(GridTab, IADTabPanel)</c>.</summary>
    void AddTab(GridTab tab, object? tabPanel);

    /// <summary>Java <c>getTabCount</c>.</summary>
    int GetTabCount();

    /// <summary>Java <c>evaluate(DataStatusEvent)</c>.</summary>
    void Evaluate(object? e);

    /// <summary>Java <c>getPath</c>.</summary>
    string GetPath();

    /// <summary>Java <c>addSelectionEventListener</c>.</summary>
    void AddSelectionEventListener(object? listener);

    /// <summary>Java <c>getTabSelectionComponent</c>.</summary>
    object? GetTabSelectionComponent();

    /// <summary>Java <c>isUseExternalSelection</c>.</summary>
    bool IsUseExternalSelection();

    /// <summary>Java <c>getADTabpanel(int)</c>.</summary>
    object? GetADTabpanel(int index);
}
