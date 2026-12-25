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
}
