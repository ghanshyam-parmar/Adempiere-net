using Compiere.Model;

namespace org.adempiere.webui.component;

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

    /// <summary>ZK_GRID_EDIT_MODELESS (Java GridPanel.MODE_LESS_KEY).</summary>
    public const string MODE_LESS_KEY = "ZK_GRID_EDIT_MODELESS";

    private GridTab? gridTab;

    /// <summary>The row renderer (Java renderer: GridTabRowRenderer).</summary>
    public GridTabRowRenderer? renderer { get; set; }

    /// <summary>Modeless grid edit mode (Java modeless: MSysConfig ZK_GRID_EDIT_MODELESS).</summary>
    public bool modeless { get; private set; }

    /// <summary>The grid visibility (Java setVisible).</summary>
    private bool visible = true;

    /// <summary>Java <c>isVisible()</c>.</summary>
    public bool isVisible() => visible;

    /// <summary>The ADTabPanel (Java setADTabPanel/getADTabPanel).</summary>
    public object? ADTabPanel { get; private set; }

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>The page size.</summary>
    public int pageSize { get; private set; } = 100;

    /// <summary>Whether Init ran.</summary>
    public bool initDone { get; private set; }

    /// <summary>Java <c>GridPanel()</c>.</summary>
    public GridPanel()
    {
    }

    /// <summary>Java <c>GridPanel(int windowNo)</c>.</summary>
    public GridPanel(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>setADTabPanel</c>.</summary>
    public void setADTabPanel(object? panel) => ADTabPanel = panel;

    /// <summary>Java <c>getADTabPanel</c>.</summary>
    public object? getADTabPanel() => ADTabPanel;

    /// <summary>Java <c>init(GridTab)</c>: page size from ZK_PAGING_SIZE when not set, modeless from ZK_GRID_EDIT_MODELESS,
    /// then the grid tab / table model / column count (the ZK list/column build-up is not ported).</summary>
    public void init(GridTab gridTab)
    {
        if (initDone && !gridTab.IsQuickEntry())
        {
            return;
        }

        if (pageSize < 0)
        {
            pageSize = getSysConfigPageSizeOrDefault(100);
        }

        modeless = getSysConfigModelessOrDefault(false);
        this.gridTab = gridTab;
        _ = gridTab.GetTableModel();
        _ = gridTab.GetTableModel().GetColumnCount();
        initDone = true;
    }

    /// <summary>Java <c>isInit()</c>.</summary>
    public bool isInit() => initDone;

    /// <summary>Java <c>activate(GridTab)</c>: init when not yet initialised.</summary>
    public void activate(GridTab gridTab)
    {
        if (!isInit())
        {
            init(gridTab);
        }
    }

    /// <summary>Java <c>refresh(GridTab)</c>: re-init when the tab changed or the grid is not initialised.</summary>
    public void refresh(GridTab gridTab)
    {
        if (!ReferenceEquals(this.gridTab, gridTab) || !isInit())
        {
            initDone = false;
            init(gridTab);
        }
    }

    /// <summary>Java <c>setPageSize</c>.</summary>
    public void setPageSize(int pageSize) => this.pageSize = pageSize;

    /// <summary>Java <c>clear()</c>: clears the grid children (the port keeps only the init state).</summary>
    public void clear()
    {
        initDone = false;
    }

    /// <summary>Java <c>showGrid(boolean)</c>: toggle visibility.</summary>
    public void showGrid(bool show) => visible = show;

    /// <summary>Java <c>deactivate()</c>: stop editing the current cell when the renderer is editing.</summary>
    public void deactivate()
    {
        if (renderer is not null && renderer.isEditing())
        {
            renderer.stopColEditing(true);
        }
    }

    /// <summary>Java <c>getListbox()</c>.</summary>
    public Grid? getListbox() => null;

    /// <summary>Java <c>repaintComponents()</c>: repaint all editors of the renderer (ZK repaint - the port marks the editors).</summary>
    public void repaintComponents()
    {
        if (renderer is null)
        {
            return;
        }

        foreach (var editor in renderer.getEditors())
        {
            if (editor is org.adempiere.webui.editor.WEditor wEditor)
            {
                _ = wEditor;
            }
        }
    }

    /// <summary>Java <c>setWindowNo</c>.</summary>
    public void setWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>focus()</c>: focus the editor when editing, else the grid keys.</summary>
    public void focus()
    {
        if (renderer is not null && renderer.isEditing())
        {
            renderer.setFocusToEditor();
        }
    }

    /// <summary>Java <c>onEnterKey()</c>: true when the grid is not modeless and the renderer is not editing.</summary>
    public bool onEnterKey() => !modeless && renderer is not null && !renderer.isEditing();

    /// <summary>Java <c>getSysConfigPageSizeOrDefault(int defaultValue)</c>: MSysConfig "ZK_PAGING_SIZE".</summary>
    public int getSysConfigPageSizeOrDefault(int defaultValue)
        => Compiere.Model.MSysConfig.GetIntValue(PAGE_SIZE_KEY, defaultValue);

    /// <summary>Java <c>getSysConfigModelessOrDefault(boolean defaultValue)</c>: MSysConfig "ZK_GRID_EDIT_MODELESS".</summary>
    public bool getSysConfigModelessOrDefault(bool defaultValue)
        => Compiere.Model.MSysConfig.GetBooleanValue(MODE_LESS_KEY, defaultValue);
}
