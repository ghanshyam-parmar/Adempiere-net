using Compiere.Model;

namespace Adempiere.Server.Webui.Panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoProductPanel</c> (2126 J, partial): the product info panel.</summary>
public class InfoProductPanel : InfoPanel
{
    /// <summary>M_ATP_M_Warehouse_ID.</summary>
    protected int m_ATP_M_Warehouse_ID;

    /// <summary>M_Product_Category_ID.</summary>
    public int M_Product_Category_ID { get; private set; }

    /// <summary>M_AttributeSet_ID.</summary>
    public int M_AttributeSet_ID { get; private set; }

    /// <summary>Java ctor.</summary>
    public InfoProductPanel(int windowNo, int recordId = 0, string? value = null)
    {
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>getFromClause()</c>.</summary>
    public string? GetFromClause() => null;

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;

    /// <summary>Java <c>zoom()</c>.</summary>
    public void Zoom()
    {
    }

    /// <summary>Java <c>showHistory()</c>.</summary>
    public void ShowHistory()
    {
    }

    /// <summary>Java <c>getM_Product_Category_ID()</c>.</summary>
    public int GetM_Product_Category_ID() => M_Product_Category_ID;

    /// <summary>Java <c>getM_AttributeSet_ID()</c>.</summary>
    public int GetM_AttributeSet_ID() => M_AttributeSet_ID;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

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
    public void Init(object? winPanel, int windowNo, GridTab gridTab)
    {
        this.windowNo = windowNo;
        m_gridTab = gridTab;
    }

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int GetWindowNo() => windowNo;

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? GetTitle() => m_title;

    /// <summary>Java <c>getTabLevel()</c>.</summary>
    public int GetTabLevel() => 0;

    /// <summary>Java <c>isCurrent()</c>.</summary>
    public bool IsCurrent() => m_current;

    /// <summary>Java <c>getDisplayLogic()</c>.</summary>
    public string? GetDisplayLogic() => null;

    /// <summary>Java <c>getGridTab()</c>.</summary>
    public object? GetGridTab() => m_gridTab;

    /// <summary>Java <c>setGridTab(GridTab)</c>.</summary>
    public void SetGridTab(GridTab gridTab) => m_gridTab = gridTab;

    /// <summary>Java <c>createUI()</c>.</summary>
    public void CreateUI()
    {
    }

    /// <summary>Java <c>query()</c>.</summary>
    public void Query() => Query(false, 0, 0);

    /// <summary>Java <c>query(boolean, int, int)</c>.</summary>
    public void Query(bool onlyCurrentRows, int onlyCurrentDays, int maxRows)
    {
    }

    /// <summary>Java <c>refresh()</c>.</summary>
    public void Refresh()
    {
    }

    /// <summary>Java <c>activate(boolean)</c>.</summary>
    public void Activate(bool activate) => m_current = activate;

    /// <summary>Java <c>dynamicDisplay(int)</c>.</summary>
    public void DynamicDisplay(int col)
    {
    }

    /// <summary>Java <c>get_ValueAsString(String)</c>.</summary>
    public string? Get_ValueAsString(string variableName) => null;
}
