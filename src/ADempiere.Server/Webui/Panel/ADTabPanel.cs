using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.ADTabPanel</c> (1995 J, partial): the tab panel the Blazor ADTabpanel component is the
/// counterpart of (windowNo, grid, gridTab, title, query, activate, refresh).
/// </summary>
public class ADTabPanel : IADTabPanel
{
    /// <summary>The window number (Java public int windowNo).</summary>
    public int windowNo;

    /// <summary>The grid (Java public Grid grid).</summary>
    public object? grid;

    /// <summary>The grid panel (Java GridPanel listPanel).</summary>
    public object? listPanel;

    /// <summary>The grid tab.</summary>
    private GridTab? m_gridTab;

    /// <summary>The panel title.</summary>
    private string? m_title = null;

    /// <summary>Current tab (Java isCurrent).</summary>
    private bool m_current;

    /// <summary>Java <c>ADTabPanel()</c>.</summary>
    public ADTabPanel()
    {
    }

    /// <summary>Java <c>init(AbstractADWindowPanel, windowNo, GridTab, ...)</c>.</summary>
    public void init(object? winPanel, int windowNo, GridTab gridTab)
    {
        this.windowNo = windowNo;
        m_gridTab = gridTab;
    }

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => windowNo;

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? getTitle() => m_title;

    /// <summary>Java <c>getTabLevel()</c>.</summary>
    public int getTabLevel() => 0;

    /// <summary>Java <c>isCurrent()</c>.</summary>
    public bool isCurrent() => m_current;

    /// <summary>Java <c>getDisplayLogic()</c>.</summary>
    public string? getDisplayLogic() => null;

    /// <summary>Java <c>getGridTab()</c>.</summary>
    public object? getGridTab() => m_gridTab;

    /// <summary>Java <c>setGridTab(GridTab)</c>.</summary>
    public void setGridTab(GridTab gridTab) => m_gridTab = gridTab;

    /// <summary>Java <c>createUI()</c>.</summary>
    public void createUI()
    {
    }

    /// <summary>Java <c>query()</c>.</summary>
    public void query() => query(false, 0, 0);

    /// <summary>Java <c>query(boolean, int, int)</c>.</summary>
    public void query(bool onlyCurrentRows, int onlyCurrentDays, int maxRows)
    {
    }

    /// <summary>Java <c>refresh()</c>.</summary>
    public void refresh()
    {
    }

    /// <summary>Java <c>activate(boolean)</c>.</summary>
    public void activate(bool activate) => m_current = activate;

    /// <summary>Java <c>dynamicDisplay(int)</c>.</summary>
    public void dynamicDisplay(int col)
    {
    }

    /// <summary>Java <c>get_ValueAsString(String)</c>.</summary>
    public string? get_ValueAsString(string variableName) => null;
}
