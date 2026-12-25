using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.IADTabPanel</c> (144 J): the tab panel contract.</summary>
public interface IADTabPanel
{
    /// <summary>Java <c>getDisplayLogic()</c>.</summary>
    string? GetDisplayLogic();

    /// <summary>Java <c>getTabLevel()</c>.</summary>
    int GetTabLevel();

    /// <summary>Java <c>isCurrent()</c>.</summary>
    bool IsCurrent();

    /// <summary>Java <c>getTitle()</c>.</summary>
    string? GetTitle();

    /// <summary>Java <c>createUI()</c>.</summary>
    void CreateUI();

    /// <summary>Java <c>getGridTab()</c>.</summary>
    object? GetGridTab();

    /// <summary>Java <c>activate(boolean)</c>.</summary>
    void Activate(bool b);

    /// <summary>Java <c>query()</c>.</summary>
    void Query();
}
