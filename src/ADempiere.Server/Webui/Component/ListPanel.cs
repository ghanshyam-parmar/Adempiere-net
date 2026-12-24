using Compiere.Model;

namespace Adempiere.Server.Webui.Component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ListPanel</c> (432 J, partial): the list panel over a GridTab (init/activate/refresh/clear,
/// page size). The ZK listbox + renderers are not ported yet.
/// </summary>
public class ListPanel : Borderlayout
{
    /// <summary>ZK_PAGING_SIZE.</summary>
    public const string PAGE_SIZE_KEY = "ZK_PAGING_SIZE";

    private GridTab? gridTab;

    /// <summary>The window number.</summary>
    public int WindowNo { get; private set; }

    /// <summary>The page size.</summary>
    public int PageSize { get; private set; } = 100;

    /// <summary>Whether Init ran.</summary>
    public bool InitDone { get; private set; }

    /// <summary>Java <c>ListPanel()</c>.</summary>
    public ListPanel()
    {
    }

    /// <summary>Java <c>ListPanel(int windowNo)</c>.</summary>
    public ListPanel(int windowNo) => WindowNo = windowNo;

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

    /// <summary>Java <c>setPageSize(int)</c>.</summary>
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
    public Listbox? GetListbox() => null;

    /// <summary>Java <c>setWindowNo(int)</c>.</summary>
    public void SetWindowNo(int windowNo) => WindowNo = windowNo;
}
