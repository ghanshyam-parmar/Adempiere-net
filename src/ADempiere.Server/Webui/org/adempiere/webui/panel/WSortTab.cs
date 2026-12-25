using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WSortTab</c> (647 J, partial): the sort-tab panel (implements IADTabPanel).</summary>
public class WSortTab : Component.Panel, IADTabPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>The grid tab.</summary>
    public Compiere.Model.GridTab? GridTab { get; }

    /// <summary>Java ctor.</summary>
    public WSortTab(int windowNo, Compiere.Model.GridTab gridTab)
    {
        this.windowNo = windowNo;
        GridTab = gridTab;
    }

    /// <summary>Java <c>addElement(Object)</c>.</summary>
    public void addElement(object? obj)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c> (the double-click / button events of the sort lists).</summary>
    public void onEvent(object? e)
    {
    }

    /// <inheritdoc />
    public string? getDisplayLogic() => GridTab?.GetDisplayLogic();

    /// <inheritdoc />
    public int getTabLevel() => GridTab?.GetTabLevel() ?? 0;

    /// <inheritdoc />
    public bool isCurrent() => GridTab?.IsCurrent() ?? false;

    /// <inheritdoc />
    public string? getTitle() => GridTab?.GetName() ?? Title;

    /// <inheritdoc />
    public void createUI()
    {
        if (uiCreated)
        {
            return;
        }

        //	Java init(): the Available/Sequence labels + two list boxes + add/remove/up/down buttons (ZK build-up not ported).
        //	Java: sortTabController = new SortTabController(windowNo, gridTab.getAD_Table_ID(), gridTab.getAD_ColumnSortOrder_ID(),
        //	gridTab.getAD_ColumnSortYesNo_ID(), gridTab.getParent_Column_ID()) - the controller is WinForms-only.
        if (GridTab is not null)
        {
            _ = GridTab.GetAD_ColumnSortOrder_ID();
            _ = GridTab.GetAD_ColumnSortYesNo_ID();
            _ = GridTab.GetParent_Column_ID();
        }

        uiCreated = true;
    }

    /// <inheritdoc />
    public object? getGridTab() => GridTab;

    /// <inheritdoc />
    public void activate(bool b)
    {
        if (b && !uiCreated)
        {
            createUI();
        }
    }

    /// <inheritdoc />
    public void query() => loadData();

    /// <summary>The title.</summary>
    public string? Title { get; set; }

    /// <summary>Java <c>isEmbedded</c> / <c>uiCreated</c> state.</summary>
    /// <summary>Java isEmbedded (renamed: C# cannot have a property and method with the same name).</summary>
    private bool m_isEmbedded;

    private bool uiCreated;

    /// <summary>Java <c>globalToolbar</c> (CWindowToolbar).</summary>
    private org.adempiere.webui.component.CWindowToolbar? globalToolbar;

    /// <summary>Java <c>adWindowPanel</c>.</summary>
    private AbstractADWindowPanel? adWindowPanel;

    /// <summary>Java <c>isChanged</c> flag.</summary>
    public bool isChanged { get; private set; }

    /// <summary>Java <c>setIsChanged(boolean)</c>.</summary>
    public void setIsChanged(bool changed) => isChanged = changed;

    /// <summary>Java <c>registerAPanel(AbstractADWindowPanel panel)</c>.</summary>
    public void registerAPanel(AbstractADWindowPanel panel) => adWindowPanel = panel;

    /// <summary>Java <c>unregisterPanel()</c>: save the data then unregister the window panel.</summary>
    public void unregisterPanel()
    {
        saveData();
        adWindowPanel = null;
    }

    /// <summary>Java <c>saveData()</c>: only when the window toolbar allows Save; delegates to the sort tab controller
    /// (the WinForms SortTabController is not part of the Server project, so the save reports the unchanged state).</summary>
    public void saveData()
    {
        if (adWindowPanel is null)
        {
            return;
        }

        if (adWindowPanel.getToolbar() is org.adempiere.webui.component.CWindowToolbar toolbar && !toolbar.isSaveEnable())
        {
            return;
        }

        //	Java: String info = sortTabController.saveData(noModel.getElements(), yesModel.getElements());
        //	SortTabController lives in ADempiere.Client (WinForms) only; the Server port has no controller instance.
        setIsChanged(false);
    }

    /// <summary>Java <c>loadData()</c>.</summary>
    public void loadData()
    {
        //	Java loadData builds noModel/yesModel from SortTabController (WinForms-only); nothing to load without the controller.
    }

    /// <summary>Java <c>getGlobalToolbar()</c>.</summary>
    public org.adempiere.webui.component.CWindowToolbar? getGlobalToolbar() => globalToolbar;

    /// <summary>Java <c>setGlobalToolbar(CWindowToolbar)</c>.</summary>
    public void setGlobalToolbar(org.adempiere.webui.component.CWindowToolbar? globalToolbar) => this.globalToolbar = globalToolbar;

    /// <summary>Java <c>get_ValueAsString(String variableName)</c>: Env.getContext(ctx, windowNo, variableName).</summary>
    public string? get_ValueAsString(string? variableName) => Compiere.Util.Env.GetContext(Compiere.Util.Env.GetCtx(), windowNo, variableName);

    /// <summary>Java <c>query(boolean currentRows, int currentDays, int i)</c>: loadData().</summary>
    public void query(bool currentRows, int currentDays, int i) => loadData();

    /// <summary>Java <c>refresh()</c>: loadData().</summary>
    public void refresh() => loadData();

    /// <summary>Java <c>dynamicDisplay(int i)</c> - no-op in Java.</summary>
    public void dynamicDisplay(int i)
    {
    }

    /// <summary>Java <c>editRecord(boolean b)</c> - no-op in Java.</summary>
    public void editRecord(bool b)
    {
    }

    /// <summary>Java <c>switchRowPresentation()</c> - no-op in Java.</summary>
    public void switchRowPresentation()
    {
    }

    /// <summary>Java <c>afterSave(boolean onSaveEvent)</c> - no-op in Java.</summary>
    public void afterSave(bool onSaveEvent)
    {
    }

    /// <summary>Java <c>onEnterKey()</c> - false.</summary>
    public bool onEnterKey() => false;

    /// <summary>Java <c>isGridView()</c> - false (a sort tab is never a grid view).</summary>
    public bool isGridView() => false;

    /// <summary>Java <c>getGrid()</c> - null for the sort tab.</summary>
    public object? getGrid() => null;

    /// <summary>Java <c>getListPanel()</c> - null for the sort tab.</summary>
    public object? getListPanel() => null;

    /// <summary>Java <c>getIncludedPanel()</c> - empty for the sort tab.</summary>
    public List<ADTabPanel.EmbeddedPanel> getIncludedPanel() => [];

    /// <summary>Java <c>getHorizontalIncludedPanel()</c> - empty for the sort tab.</summary>
    public List<ADTabPanel.HorizontalEmbeddedPanel> getHorizontalIncludedPanel() => [];

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => windowNo;

    /// <summary>Java <c>setIsEmbedded(boolean)</c>.</summary>
    public void setIsEmbedded(bool isEmbedded) => m_isEmbedded = isEmbedded;

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    public bool isEmbedded() => m_isEmbedded;

    /// <summary>Java <c>setSelected(IADTabPanel)</c> - no-op for the sort tab.</summary>
    public void setSelected(IADTabPanel panel)
    {
    }

    /// <summary>Java <c>setUnselected(IADTabPanel)</c> - no-op for the sort tab.</summary>
    public void setUnselected(IADTabPanel panel)
    {
    }
}
