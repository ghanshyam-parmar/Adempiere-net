using Component = org.adempiere.webui.component;
using Compiere.MiniGrid;
using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.ADTabPanel</c> (1995 J, partial): the tab panel the Blazor ADTabpanel component is the
/// counterpart of (windowNo, grid, gridTab, title, query, activate, refresh).
/// </summary>
public class ADTabPanel : IADTabPanel, DataStatusListener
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

    /// <summary>Java CWindowToolbar globalToolbar.</summary>
    private Component.CWindowToolbar? globalToolbar;

    /// <summary>Java GridPanel quickPanel.</summary>
    private Component.GridPanel? quickPanel;

    /// <summary>Java boolean isSwitchRow.</summary>
    private bool isSwitchRow;

    /// <summary>Java boolean isEmbedded (renamed: C# cannot have a field and method with the same name).</summary>
    private bool m_isEmbedded;

    /// <summary>Java formComponent.isVisible() (the form view visibility).</summary>
    private bool formVisible = true;

    /// <summary>Java editor list.</summary>
    public List<org.adempiere.webui.editor.WEditor> editors = [];

    /// <summary>Java includedPanel (embedded detail tabs).</summary>
    private readonly List<EmbeddedPanel> includedPanel = [];

    /// <summary>Java horizontalIncludedPanel.</summary>
    private readonly List<HorizontalEmbeddedPanel> horizontalIncludedPanel = [];

    /// <summary>Last autoResize height (Java sets the window height to TAB_INCLUDING_HEIGHT in grid view).</summary>
    public int autoResizeHeight { get; private set; }

    /// <summary>Java inner class EmbeddedPanel.</summary>
    public class EmbeddedPanel
    {
        /// <summary>The embedded tab panel.</summary>
        public object? tabPanel;

        /// <summary>The grid window.</summary>
        public GridWindow? gridWindow;

        /// <summary>The tab index.</summary>
        public int tabIndex;

        /// <summary>The AD_Tab id.</summary>
        public int adTabId;

        /// <summary>The window panel.</summary>
        public object? windowPanel;
    }

    /// <summary>Java inner class HorizontalEmbeddedPanel.</summary>
    public class HorizontalEmbeddedPanel : EmbeddedPanel
    {
    }

    /// <summary>Java <c>ADTabPanel()</c>.</summary>
    public ADTabPanel()
    {
    }

    /// <summary>Java <c>init(AbstractADWindowPanel, windowNo, GridTab, ...)</c>.</summary>
    public void init(object? winPanel, int windowNo, GridTab gridTab)
    {
        this.windowNo = windowNo;
        m_gridTab = gridTab;
        windowPanel = winPanel;
    }

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => windowNo;

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? getTitle() => m_title;

    /// <summary>Java <c>getTabLevel()</c>: the grid tab's tab level (0 when no grid tab is attached).</summary>
    public int getTabLevel() => m_gridTab?.GetTabLevel() ?? 0;

    /// <summary>Java <c>isCurrent()</c>: the grid tab's current flag (or the ported activation flag when no grid tab is
    /// attached).</summary>
    public bool isCurrent() => m_gridTab is not null ? m_gridTab.IsCurrent() : m_current;

    /// <summary>Java <c>getDisplayLogic()</c>.</summary>
    public string? getDisplayLogic() => null;

    /// <summary>Java <c>getGridTab()</c>.</summary>
    public object? getGridTab() => m_gridTab;

    /// <summary>Visibility of the tab panel (ZK Component.isVisible/setVisible).</summary>
    private bool m_visible = true;

    /// <summary>Java <c>isVisible()</c>.</summary>
    public bool isVisible() => m_visible;

    /// <summary>Java <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => m_visible = visible;

    /// <summary>Java <c>setGridTab(GridTab)</c>.</summary>
    public void setGridTab(GridTab gridTab) => m_gridTab = gridTab;

    /// <summary>Java <c>createUI()</c>.</summary>
    public void createUI()
    {
        uiCreated = true;
    }

    /// <summary>Java boolean uiCreated: the ZK UI was created (the port's createUI is a no-op marker).</summary>
    private bool uiCreated;

    /// <summary>Java boolean m_vetoActive: a save veto is being reverted (ignore the re-fired event).</summary>
    private bool m_vetoActive;

    /// <summary>Java AbstractADWindowPanel windowPanel: the window panel this tab belongs to.</summary>
    private object? windowPanel;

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

    /// <summary>Java <c>getGlobalToolbar()</c>.</summary>
    public Component.CWindowToolbar? getGlobalToolbar() => globalToolbar;

    /// <summary>Java <c>setGlobalToolbar(CWindowToolbar)</c>.</summary>
    public void setGlobalToolbar(Component.CWindowToolbar? globalToolbar) => this.globalToolbar = globalToolbar;

    /// <summary>Java <c>getQuickPanel()</c>.</summary>
    public Component.GridPanel? getQuickPanel() => quickPanel;

    /// <summary>Java <c>setQuickPanel(GridPanel)</c>.</summary>
    public void setQuickPanel(Component.GridPanel? gridPanel) => quickPanel = gridPanel;

    /// <summary>Java <c>getListPanel()</c>.</summary>
    public object? getListPanel() => listPanel;

    /// <summary>Java <c>getGrid()</c>.</summary>
    public object? getGrid() => grid;

    /// <summary>Java <c>isGridView()</c>: listPanel.isVisible().</summary>
    public bool isGridView() => listPanel is Component.GridPanel gp ? gp.isVisible() : true;

    /// <summary>Java <c>isSwitchRowPresentation()</c>.</summary>
    public bool isSwitchRowPresentation() => isSwitchRow;

    /// <summary>Java <c>setSwitchRowPresentation(boolean)</c>.</summary>
    public void setSwitchRowPresentation(bool isSwitchRow) => this.isSwitchRow = isSwitchRow;

    /// <summary>Java <c>switchRowPresentation()</c>: toggles form/grid view, refreshes the grid when switching and
    /// auto-resizes.</summary>
    public void switchRowPresentation()
    {
        if (formVisible)
        {
            formVisible = false;
        }
        else
        {
            m_gridTab?.DataRefresh(m_gridTab.GetCurrentRow());
            formVisible = true;
            repaintComponents(false);
        }

        if (listPanel is Component.GridPanel gp)
        {
            gp.showGrid(!formVisible);
            if (!formVisible)
            {
                gp.refresh(m_gridTab!);
            }
            else
            {
                gp.deactivate();
            }
        }

        autoResize();
    }

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    public bool isEmbedded() => m_isEmbedded;

    /// <summary>Java <c>setIsEmbedded(boolean)</c>.</summary>
    public void setIsEmbedded(bool isEmbedded) => m_isEmbedded = isEmbedded;

    /// <summary>Java <c>getIncludedPanel()</c>.</summary>
    public List<EmbeddedPanel> getIncludedPanel() => includedPanel;

    /// <summary>Java <c>getHorizontalIncludedPanel()</c>.</summary>
    public List<HorizontalEmbeddedPanel> getHorizontalIncludedPanel() => horizontalIncludedPanel;

    /// <summary>Java <c>findEmbeddedPanel(GridTab)</c>: the embedded panel for the grid tab, or null.</summary>
    public IADTabPanel? findEmbeddedPanel(GridTab? gTab)
    {
        foreach (var ep in includedPanel)
        {
            if (ep.tabPanel is IADTabPanel panel && panel.getGridTab() is GridTab tab && Equals(tab, gTab))
            {
                return panel;
            }
        }

        foreach (var ep in horizontalIncludedPanel)
        {
            if (ep.tabPanel is IADTabPanel panel && panel.getGridTab() is GridTab tab && Equals(tab, gTab))
            {
                return panel;
            }
        }

        return null;
    }

    /// <summary>Java <c>setSelected(IADTabPanel)</c>: sets the current panel on the global toolbar.</summary>
    public void setSelected(IADTabPanel panel)
    {
        if (panel is not null)
        {
            getGlobalToolbar()?.setCurrentPanel(panel);
        }
    }

    /// <summary>Java <c>setUnselected(IADTabPanel)</c>: sets the previous panel on the global toolbar.</summary>
    public void setUnselected(IADTabPanel panel)
    {
        if (panel is not null)
        {
            getGlobalToolbar()?.setPreviousPanel(panel);
        }
    }

    /// <summary>Java <c>repaintComponents(boolean isRow)</c>: repaints every editor.</summary>
    public void repaintComponents(bool isRow)
    {
        foreach (var editor in editors)
        {
            editor.repaintComponent(isRow);
        }
    }

    /// <summary>Java <c>setFocusToField(String columnName)</c>: marks the editor matching the column as focused (and
    /// clears the others); in grid view the list panel takes the focus.</summary>
    public void setFocusToField(string? columnName)
    {
        if (formVisible)
        {
            var found = false;
            foreach (var editor in editors)
            {
                if (found)
                {
                    editor.setHasFocus(false);
                }
                else if (string.Equals(columnName, editor.getColumnName(), StringComparison.Ordinal))
                {
                    editor.setHasFocus(true);
                    found = true;
                }
            }
        }
    }

    /// <summary>Java <c>updateMandatoryLabels()</c>: re-applies the mandatory style of the editors.</summary>
    public void updateMandatoryLabels()
    {
        if (formVisible)
        {
            foreach (var editor in editors)
            {
                if (editor.isMandatoryStyle())
                {
                    editor.setMandatoryStyle();
                }
            }
        }
    }

    /// <summary>Java <c>onEnterKey()</c>: delegates to the list panel when visible.</summary>
    public bool onEnterKey()
    {
        if (listPanel is Component.GridPanel gp && gp.isVisible())
        {
            return gp.onEnterKey();
        }

        return false;
    }

    /// <summary>Java <c>focus()</c>: focuses the list panel.</summary>
    public void focus()
    {
        if (!formVisible && listPanel is Component.GridPanel gp)
        {
            gp.focus();
        }
    }

    /// <summary>Java ZK <c>Component.setFocus(boolean)</c> (ADTabPanel extends the ZK Div): when true the panel takes the
    /// focus through <see cref="focus"/>; the browser focus rendering is not ported.</summary>
    public void setFocus(bool focus)
    {
        if (focus)
        {
            this.focus();
        }
    }

    /// <summary>Java <c>autoResize()</c>: in grid view sets the height from MSysConfig TAB_INCLUDING_HEIGHT (default 400).</summary>
    public void autoResize()
    {
        if (isGridView())
        {
            autoResizeHeight = Compiere.Model.MSysConfig.GetIntValue("TAB_INCLUDING_HEIGHT", 400);
        }
    }

    /// <summary>Java <c>afterSave(boolean onSaveEvent)</c>: re-queries the embedded (detail) tab panels.</summary>
    public void afterSave(bool onSaveEvent)
    {
        foreach (var panel in includedPanel)
        {
            if (panel.tabPanel is IADTabPanel tabPanel)
            {
                tabPanel.query(false, 0, 0);
            }
        }

        foreach (var panel in horizontalIncludedPanel)
        {
            if (panel.tabPanel is IADTabPanel tabPanel)
            {
                tabPanel.query(false, 0, 0);
            }
        }
    }

    /// <summary>Java <c>reloadFieldTrxInfo()</c>: walks the editors and reloads the field context info of displayed fields.</summary>
    public void reloadFieldTrxInfo()
    {
        foreach (var comp in editors)
        {
            var mField = comp.getGridField();
            if (mField is not null && mField.IsDisplayed(true))
            {
                //	Java reloadFieldTrxInfo(comp) reloads the label context; the port has no per-editor context reload yet
            }
        }
    }

    /// <summary>Java <c>getGridView()</c>: the list panel.</summary>
    public object? getGridView() => listPanel;

    /// <summary>Java <c>doAutoSize()</c>: the summed auto-resize height of the embedded panels.</summary>
    public int doAutoSize()
    {
        var size = 0;
        foreach (var panel in includedPanel)
        {
            size += includedAutoResize(panel);
        }

        foreach (var panel in horizontalIncludedPanel)
        {
            size += includedAutoResize(panel);
        }

        return size;
    }

    /// <summary>Java <c>includedAutoResize(EmbeddedPanel)</c> (vertical embedded panel): the TAB_INCLUDING_HEIGHT when the
    /// panel's tab is not single-row and its window is embedded.</summary>
    public int includedAutoResize(EmbeddedPanel embeddedpanel)
    {
        if (embeddedpanel.windowPanel is AbstractADWindowPanel wp && wp.isEmbedded())
        {
            if (embeddedpanel.tabPanel is IADTabPanel tab && !(tab.getGridTab() is GridTab gt && gt.IsSingleRow()))
            {
                return Compiere.Model.MSysConfig.GetIntValue("TAB_INCLUDING_HEIGHT", 400);
            }
        }

        return 0;
    }

    /// <summary>Java <c>includedAutoResize(HorizontalEmbeddedPanel)</c> (horizontal embedded panel).</summary>
    public int includedAutoResize(HorizontalEmbeddedPanel embeddedPanel) => includedAutoResize((EmbeddedPanel)embeddedPanel);

    /// <summary>Java <c>embed(Properties ctx, int windowNo, GridWindow gridWindow, int adTabId, int tabIndex,
    /// IADTabPanel tabPanel)</c>: registers a vertical embedded detail panel and its window panel.</summary>
    public void embed(IDictionary<string, object?>? ctx, int windowNo, GridWindow gridWindow, int adTabId, int tabIndex, IADTabPanel tabPanel)
    {
        var ep = new EmbeddedPanel
        {
            tabPanel = tabPanel,
            adTabId = adTabId,
            tabIndex = tabIndex,
            gridWindow = gridWindow,
        };
        includedPanel.Add(ep);
        if (tabPanel is ADTabPanel atp && atp.listPanel is Component.GridPanel gp)
        {
            gp.setPageSize(-1);
        }

        ep.windowPanel = new ADWindowPanel(ctx ?? new Dictionary<string, object?>(), windowNo, gridWindow, tabIndex, tabPanel);
    }

    /// <summary>Java <c>HorizontalEmbedded(Properties ctx, int windowNo, GridWindow gridWindow, int adTabId, int tabIndex,
    /// IADTabPanel tabPanel)</c>: registers a horizontal embedded detail panel and its window panel.</summary>
    public void HorizontalEmbedded(IDictionary<string, object?>? ctx, int windowNo, GridWindow gridWindow, int adTabId, int tabIndex, IADTabPanel tabPanel)
    {
        var ep = new HorizontalEmbeddedPanel
        {
            tabPanel = tabPanel,
            adTabId = adTabId,
            tabIndex = tabIndex,
            gridWindow = gridWindow,
        };
        horizontalIncludedPanel.Add(ep);
        if (tabPanel is ADTabPanel atp && atp.listPanel is Component.GridPanel gp)
        {
            gp.setPageSize(-1);
        }

        ep.windowPanel = new ADWindowPanel(ctx ?? new Dictionary<string, object?>(), windowNo, gridWindow, tabIndex, tabPanel);
    }

    /// <summary>Java <c>onEvent(Event event)</c>: an IADTabPanel target switches the global toolbar's current panel
    /// (unselect/activate the last, select/activate the new one, autoResize and notify the window panel's data status when
    /// the tab differs); a listbox target switches the row presentation when not in quick entry. The ZK Tab/Tree target
    /// types are not ported.</summary>
    public void onEvent(object? eventArg)
    {
        var tab = m_gridTab;
        if (tab is null)
        {
            return;
        }

        if (eventArg is IADTabPanel panel)
        {
            var globalToolbar = panel.getGlobalToolbar();
            if (globalToolbar is not null && ReferenceEquals(panel, globalToolbar.getCurrentPanel()))
            {
                return;
            }

            if (globalToolbar is null)
            {
                return;
            }

            var last = globalToolbar.getCurrentPanel() as IADTabPanel;
            last?.setUnselected(last);
            last?.activate(false);
            panel.setSelected(panel);
            panel.activate(true);
            autoResize();
            if (tab.GetAD_Tab_ID() != (panel.getGridTab() as GridTab)?.GetAD_Tab_ID())
            {
                var dataStatusEvent = new DataStatusEvent(this, tab.GetRowCount(), false, false, false);
                (windowPanel as AbstractADWindowPanel)?.dataStatusChanged(dataStatusEvent);
            }
        }
        else if (eventArg is Component.Grid target
                 && listPanel is Component.GridPanel gridPanel
                 && ReferenceEquals(target, gridPanel.getListbox()))
        {
            //	BR [ 1063 ]
            if (isSwitchRowPresentation() && !tab.IsQuickEntry())
            {
                switchRowPresentation();
            }
        }
    }

    /// <summary>Java <c>dataStatusChanged(DataStatusEvent e)</c>: processes the field callout / dependent lookups for the
    /// changed column, refreshes the display and the grid list, and re-queries embedded panels on a whole-row change. The
    /// ZK tree synchronisation (treePanel/deleteNode/setSelectedNode) is not ported.</summary>
    public void dataStatusChanged(object? e)
    {
        if (e is not DataStatusEvent evt)
        {
            return;
        }

        var tab = m_gridTab;
        if (tab is null)
        {
            return;
        }

        var col = evt.GetChangedColumn();
        //  Process Callout
        var mField = tab.GetField(col);
        if (mField is not null
            && (!string.IsNullOrEmpty(mField.GetCallout()) || tab.HasDependants(mField.GetColumnName())))
        {
            var msg = tab.ProcessFieldChange(mField); //  Dependencies & Callout
            if (!string.IsNullOrEmpty(msg))
            {
                org.adempiere.webui.window.FDialog.error(windowNo, msg);
            }

            // Refresh the list on dependant fields
            foreach (var dependentField in tab.GetDependantFields(mField.GetColumnName()))
            {
                //  if the field has a lookup and the lookup is dynamic (contains this column name as variable)
                if (dependentField?.GetLookup() is Compiere.Model.Lookup.MLookup mLookup
                    && mLookup.GetValidation().Contains("@" + mField.GetColumnName() + "@", StringComparison.Ordinal))
                {
                    _ = mLookup.Refresh();
                }
            }
        }

        if (!uiCreated)
        {
            createUI();
        }

        dynamicDisplay(col);

        //  sync tree: the ZK treePanel is not ported
        if (listPanel is Component.GridPanel gridPanel && gridPanel.isVisible())
        {
            gridPanel.updateListIndex();
            gridPanel.dynamicDisplay(col);
        }

        if (includedPanel.Count > 0 && evt.GetChangedColumn() == -1)
        {
            foreach (var panel in includedPanel)
            {
                (panel.tabPanel as IADTabPanel)?.query(false, 0, 0);
            }
        }

        //	Horizontal
        if (horizontalIncludedPanel.Count > 0 && evt.GetChangedColumn() == -1)
        {
            foreach (var panel in horizontalIncludedPanel)
            {
                (panel.tabPanel as IADTabPanel)?.query(false, 0, 0);
            }
        }
    }

    /// <summary><see cref="DataStatusListener"/> explicit member (Java <c>dataStatusChanged(DataStatusEvent)</c>).</summary>
    void DataStatusListener.DataStatusChanged(DataStatusEvent e) => dataStatusChanged(e);

    /// <summary>Java <c>vetoableChange(PropertyChangeEvent e)</c>: on GridTable.PROPERTY (row save) asks for confirmation
    /// when auto-commit is off or a commit warning exists; a denied save vetoes the change.</summary>
    public void vetoableChange(Compiere.Util.PropertyChangeEvent evt)
    {
        //  Save Confirmation dialog    MTable-RowSave
        if (evt.PropertyName == Compiere.Model.GridTable.PROPERTY)
        {
            //  throw new PropertyVetoException will call this listener again to revert to old value
            if (m_vetoActive)
            {
                //	ignore
                m_vetoActive = false;
                return;
            }

            var tab = m_gridTab;
            if (tab is not null
                && (!Compiere.Util.Env.IsAutoCommit(Compiere.Util.Env.GetCtx()) || (tab.GetCommitWarning()?.Length ?? 0) > 0))
            {
                if (!org.adempiere.webui.window.FDialog.ask(getWindowNo(), this, "SaveChanges?", tab.GetCommitWarning()))
                {
                    m_vetoActive = true;
                    throw new Compiere.Util.PropertyVetoException("UserDeniedSave", evt);
                }
            }
        }
    }
}
