using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.IADTabPanel</c> (144 J): the tab panel contract.</summary>
public interface IADTabPanel
{
    /// <summary>Java <c>getDisplayLogic()</c>.</summary>
    string? getDisplayLogic();

    /// <summary>Java <c>getTabLevel()</c>.</summary>
    int getTabLevel();

    /// <summary>Java <c>isCurrent()</c>.</summary>
    bool isCurrent();

    /// <summary>Java <c>getTitle()</c>.</summary>
    string? getTitle();

    /// <summary>Java <c>createUI()</c>.</summary>
    void createUI();

    /// <summary>Java <c>getGridTab()</c>.</summary>
    object? getGridTab();

    /// <summary>Java <c>activate(boolean)</c>.</summary>
    void activate(bool b);

    /// <summary>Java <c>query()</c>.</summary>
    void query();

    /// <summary>Java <c>refresh()</c>.</summary>
    void refresh();

    /// <summary>Java <c>query(boolean currentRows, int currentDays, int maxRows)</c>.</summary>
    void query(bool currentRows, int currentDays, int maxRows);

    /// <summary>Java <c>switchRowPresentation()</c>.</summary>
    void switchRowPresentation();

    /// <summary>Java <c>isGridView()</c>.</summary>
    bool isGridView();

    /// <summary>Java <c>dynamicDisplay(int i)</c>.</summary>
    void dynamicDisplay(int i);

    /// <summary>Java <c>afterSave(boolean onSaveEvent)</c>.</summary>
    void afterSave(bool onSaveEvent);

    /// <summary>Java <c>onEnterKey()</c>.</summary>
    bool onEnterKey();

    /// <summary>Java <c>setUnselected(IADTabPanel panel)</c>.</summary>
    void setUnselected(IADTabPanel panel);

    /// <summary>Java <c>setSelected(IADTabPanel panel)</c>.</summary>
    void setSelected(IADTabPanel panel);

    /// <summary>Java <c>getGrid()</c>.</summary>
    object? getGrid();

    /// <summary>Java <c>getListPanel()</c>.</summary>
    object? getListPanel();

    /// <summary>Java <c>getIncludedPanel()</c>.</summary>
    List<ADTabPanel.EmbeddedPanel> getIncludedPanel();

    /// <summary>Java <c>getHorizontalIncludedPanel()</c>.</summary>
    List<ADTabPanel.HorizontalEmbeddedPanel> getHorizontalIncludedPanel();

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    int getWindowNo();

    /// <summary>Java <c>setGlobalToolbar(CWindowToolbar toolbar)</c>.</summary>
    void setGlobalToolbar(Component.CWindowToolbar? toolbar);

    /// <summary>Java <c>getGlobalToolbar()</c>.</summary>
    Component.CWindowToolbar? getGlobalToolbar();

    /// <summary>Java <c>setIsEmbedded(boolean isEmbedded)</c>.</summary>
    void setIsEmbedded(bool isEmbedded);

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    bool isEmbedded();
}
