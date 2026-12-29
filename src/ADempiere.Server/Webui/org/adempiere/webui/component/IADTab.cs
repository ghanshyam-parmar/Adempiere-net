using Compiere.Model;
using org.adempiere.webui.panel;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.IADTab</c> (127 J): the tab container interface. As in Java it extends
/// <see cref="org.adempiere.webui.part.UIPart"/> (so <c>createPart</c>/<c>getComponent</c> are part of the contract); the
/// ported <see cref="AbstractADTab"/> implements them through <see cref="org.adempiere.webui.part.AbstractUIPart"/>.</summary>
public interface IADTab : org.adempiere.webui.part.UIPart
{
    /// <summary>Java <c>getSelectedIndex</c>.</summary>
    int getSelectedIndex();

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    void setSelectedIndex(int i);

    /// <summary>Java <c>updateSelectedIndex</c>.</summary>
    bool updateSelectedIndex(int oldTabIndex, int newTabIndex);

    /// <summary>Java <c>getSelectedTabpanel</c>.</summary>
    object? getSelectedTabpanel();

    /// <summary>Java <c>canNavigateTo</c>.</summary>
    bool canNavigateTo(int fromIndex, int toIndex);

    /// <summary>Java <c>isDisplay</c>.</summary>
    bool isDisplay(int index);

    /// <summary>Java <c>addTab(GridTab, IADTabPanel)</c>.</summary>
    void addTab(GridTab tab, IADTabPanel tabPanel);

    /// <summary>Java <c>getTabCount</c>.</summary>
    int getTabCount();

    /// <summary>Java <c>evaluate(DataStatusEvent)</c>.</summary>
    void evaluate(object? e);

    /// <summary>Java <c>getPath</c>.</summary>
    string getPath();

    /// <summary>Java <c>addSelectionEventListener</c>.</summary>
    void addSelectionEventListener(object? listener);

    /// <summary>Java <c>getTabSelectionComponent</c>.</summary>
    object? getTabSelectionComponent();

    /// <summary>Java <c>isUseExternalSelection</c>.</summary>
    bool isUseExternalSelection();

    /// <summary>Java <c>getADTabpanel(int)</c>.</summary>
    object? getADTabpanel(int index);

    /// <summary>Java <c>LEFT</c> constant: tabs placed on the left.</summary>
    const int LEFT = 0;

    /// <summary>Java <c>RIGHT</c> constant: tabs placed on the right.</summary>
    const int RIGHT = 1;

    /// <summary>Java <c>setTabplacement(int tabPlacement)</c>: left or right.</summary>
    void setTabplacement(int tabPlacement);

    /// <summary>Java <c>findADTabpanel(GridTab gTab)</c>: the tab panel for the grid tab, or null if not found.</summary>
    object? findADTabpanel(GridTab gTab);
}
