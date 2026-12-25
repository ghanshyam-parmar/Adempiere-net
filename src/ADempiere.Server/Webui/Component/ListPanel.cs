using Compiere.Model;

namespace org.adempiere.webui.component;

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
    public int windowNo { get; private set; }

    /// <summary>The page size.</summary>
    public int pageSize { get; private set; } = 100;

    /// <summary>Whether Init ran.</summary>
    public bool initDone { get; private set; }

    /// <summary>Java <c>ListPanel()</c>.</summary>
    public ListPanel()
    {
    }

    /// <summary>Java <c>ListPanel(int windowNo)</c>.</summary>
    public ListPanel(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>init(GridTab)</c>.</summary>
    public void init(GridTab gridTab)
    {
        this.gridTab = gridTab;
        initDone = true;
    }

    /// <summary>Java <c>isInit()</c>.</summary>
    public bool IsInit() => initDone;

    /// <summary>Java <c>activate(GridTab)</c>.</summary>
    public void activate(GridTab gridTab) => this.gridTab = gridTab;

    /// <summary>Java <c>refresh(GridTab)</c>.</summary>
    public void refresh(GridTab gridTab) => this.gridTab = gridTab;

    /// <summary>Java <c>setPageSize(int)</c>.</summary>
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
    public Listbox? getListbox() => null;

    /// <summary>Java <c>setWindowNo(int)</c>.</summary>
    public void setWindowNo(int windowNo) => this.windowNo = windowNo;
}
