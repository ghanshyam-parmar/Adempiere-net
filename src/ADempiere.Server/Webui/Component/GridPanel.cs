using Compiere.Model;

namespace Adempiere.Server.Webui.Component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.GridPanel</c> (1184 J, partial): the grid panel over a GridTab
/// (init/activate/refresh/clear, page size, grid/edit-mode keys, ADTabPanel reference). ZK rendering/event plumbing not ported yet.
/// </summary>
public class GridPanel : Borderlayout
{
    /// <summary>#f5#del^d^s.</summary>
    public const string CNTRL_KEYS = "#f5#del^d^s";

    /// <summary>ZK_PAGING_SIZE.</summary>
    public const string PAGE_SIZE_KEY = "ZK_PAGING_SIZE";

    /// <summary>ZK_GRID_EDIT_MODELESS.</summary>
    public const string MODE_LESS_KEY = "ZK_GRID_EDIT_MODELESS";

    private GridTab? gridTab;

    /// <summary>The ADTabPanel (Java setADTabPanel/getADTabPanel).</summary>
    public object? ADTabPanel { get; private set; }

    /// <summary>The window number.</summary>
    public int WindowNo { get; private set; }

    /// <summary>The page size.</summary>
    public int PageSize { get; private set; } = 100;

    /// <summary>Whether Init ran.</summary>
    public bool InitDone { get; private set; }

    /// <summary>Java <c>GridPanel()</c>.</summary>
    public GridPanel()
    {
    }

    /// <summary>Java <c>GridPanel(int windowNo)</c>.</summary>
    public GridPanel(int windowNo) => WindowNo = windowNo;

    /// <summary>Java <c>setADTabPanel</c>.</summary>
    public void SetADTabPanel(object? panel) => ADTabPanel = panel;

    /// <summary>Java <c>getADTabPanel</c>.</summary>
    public object? GetADTabPanel() => ADTabPanel;

    /// <summary>Java <c>init(GridTab)</c>.</summary>
    public void Init(GridTab gridTab)
    {
        this.gridTab = gridTab;
        InitDone = true;
    }

    /// <summary>Java <c>isInit()</c>.</summary>
    public bool IsInit() => InitDone;

    /// <summary>Java <c>activate(GridTab)</c>.</summary>
    public void Activate(GridTab gridTab) => this.gridTab = gridTab;

    /// <summary>Java <c>refresh(GridTab)</c>.</summary>
    public void Refresh(GridTab gridTab) => this.gridTab = gridTab;

    /// <summary>Java <c>setPageSize</c>.</summary>
    public void SetPageSize(int pageSize) => PageSize = pageSize;

    /// <summary>Java <c>clear()</c>.</summary>
    public void Clear()
    {
    }

    /// <summary>Java <c>showGrid(boolean)</c>.</summary>
    public void ShowGrid(bool show)
    {
    }

    /// <summary>Java <c>deactivate()</c>.</summary>
    public void Deactivate()
    {
    }

    /// <summary>Java <c>getListbox()</c>.</summary>
    public Grid? GetListbox() => null;

    /// <summary>Java <c>repaintComponents()</c>.</summary>
    public void RepaintComponents()
    {
    }

    /// <summary>Java <c>setWindowNo</c>.</summary>
    public void SetWindowNo(int windowNo) => WindowNo = windowNo;

    /// <summary>Java <c>focus()</c>.</summary>
    public void Focus()
    {
    }

    /// <summary>Java <c>onEnterKey()</c>.</summary>
    public bool OnEnterKey() => false;
}
