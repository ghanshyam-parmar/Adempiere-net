using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.gridPanel</c> (1184 J, partial): the grid panel over a GridTab
/// (init/activate/refresh/clear, page size, grid/edit-mode keys, ADTabPanel reference). ZK rendering/event plumbing not ported yet.
/// </summary>
public class gridPanel : Borderlayout
{
    /// <summary>#f5#del^d^s.</summary>
    public const string CNTRL_KEYS = "#f5#del^d^s";

    /// <summary>ZK_PAGING_SIZE.</summary>
    public const string PAGE_SIZE_KEY = "ZK_PAGING_SIZE";

    /// <summary>ZK_GRID_EDIT_MODELESS (Java GridPanel.MODE_LESS_KEY).</summary>
    public const string MODE_LESS_KEY = "ZK_GRID_EDIT_MODELESS";

    private GridTab? gridTab;

    /// <summary>The ADTabPanel (Java setADTabPanel/getADTabPanel).</summary>
    public object? ADTabPanel { get; private set; }

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>The page size.</summary>
    public int pageSize { get; private set; } = 100;

    /// <summary>Whether Init ran.</summary>
    public bool initDone { get; private set; }

    /// <summary>Java <c>gridPanel()</c>.</summary>
    public gridPanel()
    {
    }

    /// <summary>Java <c>gridPanel(int windowNo)</c>.</summary>
    public gridPanel(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>setADTabPanel</c>.</summary>
    public void setADTabPanel(object? panel) => ADTabPanel = panel;

    /// <summary>Java <c>getADTabPanel</c>.</summary>
    public object? getADTabPanel() => ADTabPanel;

    /// <summary>Java <c>init(GridTab)</c>.</summary>
    public void init(GridTab gridTab)
    {
        this.gridTab = gridTab;
        initDone = true;
    }

    /// <summary>Java <c>isInit()</c>.</summary>
    public bool isInit() => initDone;

    /// <summary>Java <c>activate(GridTab)</c>.</summary>
    public void activate(GridTab gridTab) => this.gridTab = gridTab;

    /// <summary>Java <c>refresh(GridTab)</c>.</summary>
    public void refresh(GridTab gridTab) => this.gridTab = gridTab;

    /// <summary>Java <c>setPageSize</c>.</summary>
    public void setPageSize(int pageSize) => this.pageSize = pageSize;

    /// <summary>Java <c>clear()</c>.</summary>
    public void clear()
    {
    }

    /// <summary>Java <c>showGrid(boolean)</c>.</summary>
    public void showGrid(bool show)
    {
    }

    /// <summary>Java <c>deactivate()</c>.</summary>
    public void deactivate()
    {
    }

    /// <summary>Java <c>getListbox()</c>.</summary>
    public Grid? getListbox() => null;

    /// <summary>Java <c>repaintComponents()</c>.</summary>
    public void repaintComponents()
    {
    }

    /// <summary>Java <c>setWindowNo</c>.</summary>
    public void setWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>focus()</c>.</summary>
    public void focus()
    {
    }

    /// <summary>Java <c>onEnterKey()</c>.</summary>
    public bool onEnterKey() => false;

    /// <summary>Java <c>getSysConfigPageSizeOrDefault(int defaultValue)</c>: MSysConfig "ZK_PAGING_SIZE".</summary>
    public int getSysConfigPageSizeOrDefault(int defaultValue)
        => Compiere.Model.MSysConfig.GetIntValue(PAGE_SIZE_KEY, defaultValue);

    /// <summary>Java <c>getSysConfigModelessOrDefault(boolean defaultValue)</c>: MSysConfig "ZK_GRID_EDIT_MODELESS".</summary>
    public bool getSysConfigModelessOrDefault(bool defaultValue)
        => Compiere.Model.MSysConfig.GetBooleanValue(MODE_LESS_KEY, defaultValue);
}
