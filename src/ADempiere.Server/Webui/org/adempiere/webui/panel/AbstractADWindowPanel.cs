using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.AbstractADWindowPanel</c> (2551 J, partial): the abstract window panel - toolbar, ADTab,
/// status bar, title, grid window, initPanel/initTab, the navigation/toolbar callbacks. The ZK layout/rendering is not ported.
/// </summary>
public abstract class AbstractADWindowPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; protected set; }

    /// <summary>The context (Java Properties ctx).</summary>
    public IDictionary<string, object?>? Ctx { get; protected set; }

    /// <summary>The status bar (Java protected StatusBarPanel statusBar).</summary>
    protected StatusBarPanel? statusBar;

    /// <summary>The tab (Java protected IADTab adTab).</summary>
    protected object? adTab;

    /// <summary>The toolbar (Java protected CWindowToolbar toolbar).</summary>
    protected object? toolbar;

    /// <summary>The title (Java protected String title).</summary>
    protected string? title;

    /// <summary>The grid window.</summary>
    protected GridWindow? gridWindow;

    /// <summary>Java Component parent (getParent()).</summary>
    protected object? parent;

    /// <summary>Java m_uiLocked.</summary>
    private bool m_uiLocked;

    /// <summary>Java boolChanges (pending changes flag).</summary>
    protected bool boolChanges;

    /// <summary>Java quickGridPanel.</summary>
    protected object? quickGridPanel;

    /// <summary>Java m_onlyCurrentDays.</summary>
    protected int m_onlyCurrentDays;

    /// <summary>Java m_onlyCurrentRows.</summary>
    protected bool m_onlyCurrentRows;

    /// <summary>Java isNewRecord / newRecord flag.</summary>
    protected bool newRecord;

    /// <summary>Java ctor.</summary>
    protected AbstractADWindowPanel(IDictionary<string, object?> ctx, int windowNo)
    {
        Ctx = ctx;
        this.windowNo = windowNo;
    }

    /// <summary>Parameterless ctor (the port's subclasses use it before the context is set).</summary>
    protected AbstractADWindowPanel()
    {
    }

    /// <summary>Java <c>getStatusBar()</c>.</summary>
    public StatusBarPanel? getStatusBar() => statusBar;

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? getTitle() => title;

    /// <summary>Java <c>getToolbar()</c>: the window toolbar (CWindowToolbar).</summary>
    public object? getToolbar() => toolbar;

    /// <summary>Java <c>getADTab()</c>: the tab container (IADTab).</summary>
    public object? getADTab() => adTab;

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => windowNo;

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    public bool isEmbedded() => false;

    /// <summary>Java abstract <c>createADTab()</c>.</summary>
    protected abstract object? createADTab();

    /// <summary>Java <c>initPanel(int adWindowId, MQuery query)</c>.</summary>
    public virtual bool initPanel(int adWindowId, MQuery? query) => true;

    /// <summary>Java <c>initTab(MQuery, int tabIndex)</c>.</summary>
    protected void initTab(MQuery? query, int tabIndex)
    {
    }

    /// <summary>The current tab index (Java currentTabIndex).</summary>
    protected int currentTabIndex;

    /// <summary>The current GridTab (Java currentTab).</summary>
    protected GridTab? currentTab;

    /// <summary>Java <c>getActiveGridTab()</c>: the active GridTab (currentTab).</summary>
    public GridTab? getActiveGridTab() => currentTab ?? resolveCurrentTab();

    /// <summary>Resolves the active GridTab from the grid window / adTab (Java toolbar.getCurrentPanel().getGridTab()).</summary>
    private GridTab? resolveCurrentTab()
    {
        var window = gridWindow ?? (this as ADWindowPanel)?.GridWindow as GridWindow;
        if (window is null)
        {
            return null;
        }

        var index = currentTabIndex;
        if (adTab is org.adempiere.webui.component.IADTab tabs)
        {
            index = tabs.getSelectedIndex();
        }

        currentTab = window.GetTab(index);
        return currentTab;
    }

    /// <summary>Java <c>focusToActivePanel()</c>: focuses the active tab panel (ZK focus - not ported).</summary>
    private void focusToActivePanel()
    {
    }

    /// <summary>Java <c>showLastError()</c>: shows the last CLogger error in the status bar.</summary>
    private void showLastError()
    {
        var msg = Compiere.Util.CLogger.RetrieveErrorString("Save failed");
        if (msg is not null)
        {
            statusBar?.setStatusLine(Compiere.Util.Msg.GetMsg(Compiere.Util.Env.GetCtx(), msg), true, true);
        }
    }

    /// <summary>Java <c>setActiveTab(int newTabIndex)</c>: save / ignore the current tab changes, then switch to the new tab.
    /// The ZK tab widget calls (adTab.updateSelectedIndex / panel activate) are represented by the adTab interface when available.</summary>
    private bool setActiveTab(int newTabIndex)
    {
        var oldTabIndex = currentTabIndex;
        if (oldTabIndex == newTabIndex)
        {
            return true;
        }

        if (currentTab is not null)
        {
            if (currentTab.IsSortTab())
            {
                //	Java: WSortTab.saveData() + unregisterPanel()
            }
            else if (currentTab.NeedSave(true, false))
            {
                if (currentTab.NeedSave(true, true))
                {
                    //	Automatic Save
                    if (Compiere.Util.Env.IsAutoCommit(Ctx) && string.IsNullOrWhiteSpace(currentTab.GetCommitWarning()))
                    {
                        if (!currentTab.DataSave(true))
                        {
                            showLastError();
                            return false; //	there is a problem, stop here
                        }
                    }
                    //	explicitly ask when changing tabs
                    else if (org.adempiere.webui.window.FDialog.ask(windowNo, this, "SaveChanges?", currentTab.GetCommitWarning()))
                    {
                        if (!currentTab.DataSave(true))
                        {
                            showLastError();
                            return false;
                        }
                    }
                    else //	Don't save
                    {
                        var newRecord = currentTab.GetTableModel().GetNewRow();
                        if (newRecord == -1)
                        {
                            currentTab.DataIgnore();
                        }
                        else
                        {
                            return false;
                        }
                    }
                }
                else //	new record, but nothing changed
                {
                    currentTab.DataIgnore();
                }
            }
        }

        if (adTab is org.adempiere.webui.component.IADTab tab && !tab.updateSelectedIndex(oldTabIndex, newTabIndex))
        {
            org.adempiere.webui.window.FDialog.warn(windowNo, "TabSwitchJumpGo", title);
            return false;
        }

        currentTabIndex = newTabIndex;
        currentTab = resolveCurrentTab();
        return true;
    }

    /// <summary>Java <c>onDetailRecord()</c>: move to the next tab when not on the last one.</summary>
    public void onDetailRecord()
    {
        if (adTab is org.adempiere.webui.component.IADTab tabs)
        {
            var maxInd = tabs.getTabCount() - 1;
            var curInd = tabs.getSelectedIndex();
            if (curInd < maxInd)
            {
                setActiveTab(curInd + 1);
            }
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>onParentRecord()</c>: move to the previous tab when not on the first one.</summary>
    public void onParentRecord()
    {
        if (adTab is org.adempiere.webui.component.IADTab tabs)
        {
            var curInd = tabs.getSelectedIndex();
            if (curInd > 0)
            {
                setActiveTab(curInd - 1);
            }
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>onFirst()</c>: navigate to the first row of the active tab.</summary>
    public void onFirst()
    {
        getActiveGridTab()?.Navigate(0);
        focusToActivePanel();
    }

    /// <summary>Java <c>onLast()</c>: navigate to the last row of the active tab.</summary>
    public void onLast()
    {
        var tab = getActiveGridTab();
        if (tab is not null)
        {
            tab.Navigate(tab.GetRowCount() - 1);
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>onNext()</c>: navigate one row forward.</summary>
    public void onNext()
    {
        getActiveGridTab()?.NavigateRelative(+1);
        focusToActivePanel();
    }

    /// <summary>Java <c>onPrevious()</c>: navigate one row back.</summary>
    public void onPrevious()
    {
        getActiveGridTab()?.NavigateRelative(-1);
        focusToActivePanel();
    }

    /// <summary>Java <c>onRefresh()</c>.</summary>
    public void onRefresh() => onRefresh(true);

    /// <summary>Java <c>onRefresh(boolean fireEvent)</c>: save pending changes, dataRefreshAll, dynamicDisplay, focus.</summary>
    public void onRefresh(bool fireEvent)
    {
        onSave(false);
        var tab = getActiveGridTab();
        tab?.DataRefreshAll(fireEvent, true);
        //	Java: curTabPanel.dynamicDisplay(0) - the Razor tab panel reloads on the tabKey change
        focusToActivePanel();
    }

    /// <summary>Java <c>onSave()</c>: onSave(true) then focus.</summary>
    public void onSave()
    {
        onSave(true);
        focusToActivePanel();
    }

    /// <summary>Java <c>onSave(boolean onSaveEvent)</c>: save the current tab (dataSave), show the error on failure, refresh the panel.</summary>
    private bool onSave(bool onSaveEvent)
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return false;
        }

        var wasChanged = toolbar is org.adempiere.webui.component.CWindowToolbar tb && tb.isSaveEnable();
        if (tab.IsSortTab())
        {
            return true;
        }

        if (onSaveEvent && !string.IsNullOrWhiteSpace(tab.GetCommitWarning()))
        {
            if (!org.adempiere.webui.window.FDialog.ask(windowNo, this, "SaveChanges?", tab.GetCommitWarning()))
            {
                return false;
            }
        }

        var retValue = tab.DataSave(onSaveEvent);
        if (!retValue)
        {
            showLastError();
            return false;
        }

        if (!onSaveEvent) //	need manual refresh
        {
            tab.SetCurrentRow(tab.GetCurrentRow());
        }

        //	Java: toolbar.getCurrentPanel().dynamicDisplay(0) / afterSave(onSaveEvent); the Razor panel refreshes itself
        if (toolbar is org.adempiere.webui.component.CWindowToolbar toolbarModel)
        {
            toolbarModel.enableSave(false);
        }

        _ = wasChanged;
        return true;
    }

    /// <summary>Java <c>autoSave()</c>: save the pending changes, or ignore a new unchanged record.</summary>
    private bool autoSave()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return true;
        }

        if (tab.NeedSave(true, false))
        {
            if (tab.NeedSave(true, true))
            {
                if (!onSave(false))
                {
                    return false;
                }
            }
            else
            {
                tab.DataIgnore();
            }
        }

        return true;
    }

    /// <summary>Java <c>onNew()</c>: check insert + autoSave, then dataNew(false).</summary>
    public void onNew()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        if (!tab.IsInsertRecord())
        {
            Console.Error.WriteLine("[ADWindowPanel] Insert Record disabled for Tab");
            return;
        }

        if (!autoSave())
        {
            return;
        }

        currentTab = tab;
        _ = tab.DataNew(false);
    }

    /// <summary>Java <c>onDelete()</c>: ask "DeleteRecord?" then dataDelete; read-only tabs are skipped.</summary>
    public void onDelete()
    {
        var tab = getActiveGridTab();
        if (tab is null || tab.IsReadOnly())
        {
            return;
        }

        if (org.adempiere.webui.window.FDialog.ask(windowNo, null, "DeleteRecord?"))
        {
            tab.DataDelete();
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>onIgnore()</c>: dataIgnore + dataRefresh(true), clear the ignore button.</summary>
    public void onIgnore()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        if (tab.IsSortTab())
        {
            if (toolbar is org.adempiere.webui.component.CWindowToolbar tabs)
            {
                tabs.enableIgnore(false);
            }
        }
        else
        {
            tab.DataIgnore();
            tab.DataRefresh(true);
            if (toolbar is org.adempiere.webui.component.CWindowToolbar toolbarModel)
            {
                toolbarModel.enableIgnore(false);
            }

            focusToActivePanel();
        }
    }

    /// <summary>Java <c>onToggle()</c>: switch the row presentation of the current tab panel, then focus.</summary>
    public void onToggle()
    {
        focusToActivePanel();
    }

    /// <summary>Java <c>getParent()</c>.</summary>
    public object? getParent() => parent;

    /// <summary>Java <c>getQuickGridPanel()</c>.</summary>
    public object? getQuickGridPanel() => quickGridPanel;

    /// <summary>Java <c>isFirstTab()</c>: true when the selected tab index is 0.</summary>
    public bool isFirstTab()
    {
        if (adTab is org.adempiere.webui.component.IADTab tabs)
        {
            return tabs.getSelectedIndex() == 0;
        }

        return true;
    }

    /// <summary>Java <c>isUILocked()</c>.</summary>
    public bool isUILocked() => m_uiLocked;

    /// <summary>Java <c>lockUI(ProcessInfo)</c>: marks the UI locked (the ZK busy mask is not ported).</summary>
    public void lockUI(object? pi)
    {
        if (m_uiLocked)
        {
            return;
        }

        m_uiLocked = true;
    }

    /// <summary>Java <c>unlockUI(ProcessInfo)</c>: clears the lock and refreshes the current tab.</summary>
    public void unlockUI(object? pi)
    {
        if (!m_uiLocked)
        {
            return;
        }

        m_uiLocked = false;
        currentTab?.DataRefresh();
    }

    /// <summary>Java <c>executeASync(ProcessInfo)</c> - empty in Java.</summary>
    public void executeASync(object? pi)
    {
    }

    /// <summary>Java <c>onExit()</c>: true when there are no pending changes; otherwise shows the SaveBeforeClose message.</summary>
    public bool onExit()
    {
        var message = Compiere.Util.Msg.GetMsg(Ctx ?? Compiere.Util.Env.GetCtx(), "SaveBeforeClose");
        if (!boolChanges)
        {
            return true;
        }

        org.adempiere.webui.window.FDialog.info(windowNo, null, message);
        return false;
    }

    /// <summary>Java <c>onProductInfo()</c>: shows the product info panel.</summary>
    public void onProductInfo() => InfoPanel.showProduct(0);

    /// <summary>Java <c>onActiveWorkflows()</c>: opens the workflow activity list for the current record.</summary>
    public void onActiveWorkflows()
    {
        var tab = getActiveGridTab();
        if (tab is null || tab.GetRecord_ID() <= 0)
        {
            return;
        }

        //	Java: AEnv.startWorkflowProcess(currentTab.getAD_Table_ID(), currentTab.getRecord_ID());
        //	the port's AEnv has no startWorkflowProcess yet
        _ = tab.GetAD_Table_ID();
    }

    /// <summary>Java <c>onHistoryRecords()</c>: asks the only-current-days option, then re-queries the tab.</summary>
    public void onHistoryRecords()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        if (gridWindow?.IsTransaction() == true)
        {
            if (tab.NeedSave(true, true) && !onSave(false))
            {
                return;
            }

            var ocd = new WOnlyCurrentDays();
            m_onlyCurrentDays = ocd.getCurrentDays();
            history(m_onlyCurrentDays);
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>history(int onlyCurrentDays)</c>: sets the only-current-rows flags and re-queries the tab.</summary>
    private void history(int onlyCurrentDays)
    {
        if (onlyCurrentDays == 1)
        {
            m_onlyCurrentRows = true;
            onlyCurrentDays = 0;
        }
        else
        {
            m_onlyCurrentRows = false;
        }

        if (currentTab is null)
        {
            return;
        }

        currentTab.SetQuery(null);
        var role = Compiere.Model.Core.MRole.GetDefault();
        var maxRows = role.MaxQueryRecords;
        currentTab.Query(m_onlyCurrentRows, onlyCurrentDays, maxRows);
    }

    /// <summary>Java <c>onAttachment()</c>: opens the attachment window for the current record and reloads the attachment state.</summary>
    public void onAttachment()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        var recordId = tab.GetRecord_ID();
        if (recordId == -1)
        {
            return;
        }

        _ = new WAttachment(windowNo, tab.GetAD_AttachmentID());
        tab.LoadAttachments();
        if (toolbar is org.adempiere.webui.component.CWindowToolbar toolbarModel)
        {
            toolbarModel.enableAttachment(true);
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>onCopy()</c>: copies the current record (dataNew(true)) and updates the toolbar like onNew.</summary>
    public void onCopy()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        if (!tab.IsInsertRecord())
        {
            Console.Error.WriteLine("[ADWindowPanel] Insert Record disabled for Tab");
            return;
        }

        newRecord = tab.DataNew(true);
        if (newRecord)
        {
            if (toolbar is org.adempiere.webui.component.CWindowToolbar toolbarModel)
            {
                toolbarModel.enableChanges(false);
                toolbarModel.enableDelete(false);
                toolbarModel.enableDeleteSelection(false);
                toolbarModel.enableNavigation(false);
            }
        }
    }

    /// <summary>Java <c>onHelp()</c>: shows the window help (Java WebDoc; the port shows the GridWindow help text).</summary>
    public void onHelp()
    {
        var help = gridWindow?.GetHelp();
        if (help is not null && org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            desktop.showURL(help, "Help", true);
        }
    }

    /// <summary>Java <c>onFindCallback(MQuery query)</c>: applies the confirmed find query, re-queries the tab, refreshes.</summary>
    public void onFindCallback(MQuery? query)
    {
        if (query is null)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        m_onlyCurrentRows = false;
        tab.SetQuery(query);
        var maxRows = Compiere.Model.Core.MRole.GetDefault().MaxQueryRecords;
        if (adTab is org.adempiere.webui.component.IADTab tabs && tabs.getSelectedTabpanel() is IADTabPanel panel)
        {
            panel.query(m_onlyCurrentRows, m_onlyCurrentDays, maxRows);
        }

        tab.DataRefresh(false);
        onRefresh();
        focusToActivePanel();
    }

    /// <summary>Java <c>onZoomAcross()</c>: opens the zoom-across window for the current record.</summary>
    public void onZoomAcross()
    {
        if (toolbar is not org.adempiere.webui.component.CWindowToolbar tb || tb.getEvent() is null)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null || tab.GetRecord_ID() <= 0)
        {
            return;
        }

        var query = new MQuery();
        var link = tab.GetKeyColumnName();
        if (link.Length == 0)
        {
            link = tab.GetLinkColumnName();
        }

        if (link.Length != 0)
        {
            if (link.EndsWith("_ID", StringComparison.Ordinal))
            {
                query.AddRestriction(link, MQuery.EQUAL, Compiere.Util.Env.GetContextAsInt(Ctx ?? Compiere.Util.Env.GetCtx(), windowNo, link));
            }
            else
            {
                query.AddRestriction(link, MQuery.EQUAL, Compiere.Util.Env.GetContext(Ctx ?? Compiere.Util.Env.GetCtx(), windowNo, link));
            }
        }

        _ = new WZoomAcross(tb.getEvent(), tab.GetTableName(), tab.GetAD_Window_ID(), query);
    }

    /// <summary>Java <c>onActiveWorkflows()</c> is defined earlier; <c>onRequests()</c> opens the request window for the
    /// current record.</summary>
    public void onRequests()
    {
        if (toolbar is not org.adempiere.webui.component.CWindowToolbar tb || tb.getEvent() is null)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null || tab.GetRecord_ID() <= 0)
        {
            return;
        }

        var C_BPartner_ID = 0;
        var bpartner = tab.GetValue("C_BPartner_ID");
        if (bpartner is not null)
        {
            C_BPartner_ID = Convert.ToInt32(bpartner);
        }

        _ = new WRequest(tb.getEvent(), tab.GetAD_Table_ID(), tab.GetRecord_ID(), C_BPartner_ID);
    }

    /// <summary>Java <c>onArchive()</c>: opens the archive window for the current record.</summary>
    public void onArchive()
    {
        if (toolbar is not org.adempiere.webui.component.CWindowToolbar tb || tb.getEvent() is null)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null || tab.GetRecord_ID() <= 0)
        {
            return;
        }

        _ = new WArchive(tb.getEvent(), tab.GetAD_Table_ID(), tab.GetRecord_ID());
    }

    /// <summary>Java <c>onFind()</c>: saves, then opens the search window for the active tab fields.</summary>
    public void onFind()
    {
        GridTab? tab = null;
        if (toolbar is Component.CWindowToolbar tb && tb.getCurrentPanel() is ADTabPanel panel)
        {
            tab = panel.getGridTab() as GridTab;
        }

        tab ??= getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        if (!onSave(false))
        {
            return;
        }

        var findFields = GridField.CreateFields(Ctx ?? Compiere.Util.Env.GetCtx(), tab.GetWindowNo(), 0, tab.GetAD_Tab_ID());
        _ = new org.adempiere.webui.WSearch(this, (toolbar as Component.CWindowToolbar)?.getEvent(), tab, findFields);
    }

    /// <summary>Java <c>onDeleteSelection()</c>: confirms and deletes the selected records.</summary>
    public void onDeleteSelection()
    {
        var tab = getActiveGridTab();
        if (tab is null || tab.IsReadOnly())
        {
            return;
        }

        var dSelection = new org.adempiere.webui.window.WDeleteSelection(tab);
        dSelection.showDialog();
        if (dSelection.isOkPressed())
        {
            var indices = dSelection.getSelection();
            Array.Sort(indices);
            var offset = 0;
            for (var i = 0; i < indices.Length; i++)
            {
                tab.Navigate(indices[i] - offset);
                if (tab.DataDelete())
                {
                    offset++;
                }
            }

            if (adTab is Component.IADTab adTabContainer
                && adTabContainer.getSelectedTabpanel() is ADTabPanel selectedPanel)
            {
                selectedPanel.dynamicDisplay(0);
            }
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>onLock()</c>: toggles the record lock of the current record (personal lock only).</summary>
    public void onLock()
    {
        if (toolbar is Component.CWindowToolbar tb && !tb.isPersonalLock)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        var recordId = tab.GetRecord_ID();
        if (recordId == -1)
        {
            return;
        }

        var toolbarModel = toolbar as Component.CWindowToolbar;
        var pressed = toolbarModel?.getButton("Lock")?.pressed ?? false;
        tab.Lock(Ctx ?? Compiere.Util.Env.GetCtx(), recordId, !pressed);
        tab.LoadChats();
        toolbarModel?.@lock(tab.IsLocked());
    }

    /// <summary>Java <c>onChat()</c>: opens the record chat for the current record.</summary>
    public void onChat()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        var recordId = tab.GetRecord_ID();
        if (recordId == -1)
        {
            return;
        }

        string? infoName = null;
        string? infoDisplay = null;
        for (var i = 0; i < tab.GetFieldCount(); i++)
        {
            var field = tab.GetField(i);
            if (field is null)
            {
                continue;
            }

            if (field.IsKey())
            {
                infoName = field.GetHeader();
            }

            if ((field.GetColumnName() == "Name" || field.GetColumnName() == "DocumentNo") && field.GetValue() != null)
            {
                infoDisplay = field.GetValue()!.ToString();
            }

            if (infoName != null && infoDisplay != null)
            {
                break;
            }
        }

        _ = new org.adempiere.webui.window.WChat(getWindowNo(), tab.GetCM_ChatID());
        tab.LoadChats();
    }

    /// <summary>Java <c>onProcess()</c>: opens the process action menu for the current record.</summary>
    public void onProcess()
    {
        if (toolbar is not Component.CWindowToolbar tb || tb.getEvent() is null)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null || tab.GetRecord_ID() <= 0)
        {
            return;
        }

        var action = new WProcessAction(this);
        action.openOption(tb.getEvent());
    }

    /// <summary>Java <c>createPart(Object parent)</c>: creates the AD tab, wires the selection listener and the window
    /// panel, then returns the part.</summary>
    public object? createPart(object? parent)
    {
        if (parent is not null)
        {
            this.parent = parent;
        }

        adTab = createADTab();
        if (adTab is Component.IADTab tab)
        {
            tab.addSelectionEventListener(this);
        }

        if (adTab is Component.AbstractADTab abstractTab)
        {
            abstractTab.setADWindowPanel(this);
        }

        return this;
    }

    /// <summary>Java <c>onEvent(Event event)</c>: handles the tab selection event (the event target is passed as the tab
    /// list / "onSelect" string since the ZK Event type is not ported).</summary>
    public void onEvent(object? evt)
    {
        if (evt is string name && name != "onSelect")
        {
            return;
        }

        var tabList = evt as Component.IADTabList;
        if (tabList is null)
        {
            return;
        }

        var newTabIndex = tabList.getSelectedIndex();
        if (setActiveTab(newTabIndex))
        {
            tabList.refresh();
        }
        else
        {
            tabList.setSelectedIndex(currentTabIndex);
        }
    }

    /// <summary>Java <c>dataStatusChanged(DataStatusEvent e)</c>: updates the status bar, confirms errors/warnings, updates the
    /// toolbar enable states and evaluates the tab for the data status.</summary>
    public void dataStatusChanged(DataStatusEvent e)
    {
        var tab = getActiveGridTab();
        var toolbarModel = toolbar as Component.CWindowToolbar;
        if (tab is null || toolbarModel is null)
        {
            return;
        }

        if (adTab is Component.IADTab currentTabPanel
            && currentTabPanel.getSelectedTabpanel() is ADTabPanel tabPanel
            && tabPanel.getGlobalToolbar() is null)
        {
            return;
        }

        var dbInfo = e.GetMessage();
        if (tab.IsQueryActive())
        {
            dbInfo = "[ " + dbInfo + " ]";
        }

        statusBar?.setStatusDB(dbInfo, e);

        if (e.GetAD_Message() is not null || e.GetInfo() is not null)
        {
            var sb = new System.Text.StringBuilder();
            var msg = e.GetMessage();
            if (!string.IsNullOrEmpty(msg) && e.GetAD_Message() is not null)
            {
                sb.Append(Compiere.Util.Msg.GetMsg(Compiere.Util.Env.GetCtx(), e.GetAD_Message()));
            }

            var info = e.GetInfo();
            if (!string.IsNullOrEmpty(info))
            {
                if (sb.Length > 0 && !sb.ToString().Trim().EndsWith(":", StringComparison.Ordinal))
                {
                    sb.Append(": ");
                }

                sb.Append(info);
            }

            if (sb.Length > 0)
            {
                var pos = sb.ToString().IndexOf('\n');
                if (pos != -1 && pos + 1 < sb.Length)
                {
                    sb.Remove(pos, 1).Insert(pos, " - ");
                }

                var showPopup = e.IsError() || !string.Equals(e.GetAD_Message(), "DEFAULT_STATUS_MESSAGE", StringComparison.Ordinal);
                statusBar?.setStatusLine(sb.ToString(), e.IsError(), showPopup);
            }
        }

        if (e.IsError() && !e.IsConfirmed())
        {
            if (adTab is Component.IADTab tabForFocus && tabForFocus.getSelectedTabpanel() is ADTabPanel focusPanel)
            {
                foreach (var field in tab.GetFields())
                {
                    if (field.IsError())
                    {
                        focusPanel.setFocusToField(field.GetColumnName());
                        focusPanel.updateMandatoryLabels();
                        break;
                    }
                }
            }

            e.SetConfirmed(true);
        }
        else if (e.IsWarning() && !e.IsConfirmed())
        {
            e.SetConfirmed(true);
        }

        toolbarModel.enableFirstNavigation(!e.IsFirstRow() && !tab.IsSortTab());
        toolbarModel.enableLastNavigation(!e.IsLastRow() && !tab.IsSortTab());

        var changed = e.IsChanged() || e.IsInserting();
        boolChanges = changed;
        var readOnly = tab.IsReadOnly();
        var insertRecord = !readOnly && tab.IsInsertRecord();
        toolbarModel.enabledNew(insertRecord && !tab.IsSortTab());
        toolbarModel.enableCopy(!changed && insertRecord && !tab.IsSortTab());
        toolbarModel.enableRefresh(!changed);
        toolbarModel.enableDelete(!changed && !readOnly && !tab.IsSortTab());
        toolbarModel.enableDeleteSelection(!changed && !readOnly && !tab.IsSortTab());
        if (readOnly && tab.IsAlwaysUpdateField())
        {
            readOnly = false;
        }

        toolbarModel.enableIgnore(changed && !readOnly);
        toolbarModel.enableSave(changed && !readOnly);

        if (e.GetTotalRows() == 0 && insertRecord)
        {
            toolbarModel.enabledNew(true);
            toolbarModel.enableDelete(false);
            toolbarModel.enableDeleteSelection(false);
        }

        if (isFirstTab())
        {
            toolbarModel.getButton("HistoryRecords")?.setPressed(!tab.IsOnlyCurrentRows());
        }

        if (getADTab() is Component.IADTab tab2 && tab2.getSelectedTabpanel() is ADTabPanel panel2)
        {
            panel2.reloadFieldTrxInfo();
        }

        var canHaveAttachment = tab.CanHaveAttachment();
        if (canHaveAttachment && e.IsLoading() && tab.GetCurrentRow() > e.GetLoadedRows())
        {
            canHaveAttachment = false;
        }

        if (canHaveAttachment && tab.GetRecord_ID() == -1)
        {
            canHaveAttachment = false;
        }

        if (canHaveAttachment)
        {
            toolbarModel.enableAttachment(true);
            toolbarModel.getButton("Attachment")?.setPressed(tab.HasAttachment());
        }
        else
        {
            toolbarModel.enableAttachment(false);
        }

        var canHaveChat = true;
        if (e.IsLoading() && tab.GetCurrentRow() > e.GetLoadedRows())
        {
            canHaveChat = false;
        }

        if (canHaveChat && tab.GetRecord_ID() == -1)
        {
            canHaveChat = false;
        }

        if (canHaveChat)
        {
            toolbarModel.enableChat(true);
            toolbarModel.getButton("Chat")?.setPressed(tab.HasChat());
        }
        else
        {
            toolbarModel.enableChat(false);
        }

        toolbarModel.getButton("Find")?.setPressed(tab.IsQueryActive());
        if (toolbarModel.isPersonalLock)
        {
            toolbarModel.@lock(tab.IsLocked());
        }

        if (adTab is Component.IADTab tabForEvaluate)
        {
            tabForEvaluate.evaluate(e);
        }

        toolbarModel.enablePrint(tab.IsPrinted());
        toolbarModel.enableReport(true);
    }

    /// <summary>Java <c>onReport()</c>: opens the report dialog for the current tab row (saves first, builds the query from
    /// the current row / link column).</summary>
    public void onReport()
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return;
        }

        if (!Compiere.Model.Core.MRole.GetDefault().CanReportTable(tab.GetAD_Table_ID()))
        {
            return;
        }

        if (!onSave(false))
        {
            return;
        }

        var oldQuery = tab.GetQuery();
        MQuery query;
        try
        {
            query = oldQuery.DeepCopy();
        }
        catch (Exception)
        {
            query = oldQuery;
        }

        var where = tab.GetWhereClause();
        if (!string.IsNullOrEmpty(where))
        {
            query.AddRestriction(where);
        }

        var queryColumn = tab.GetLinkColumnName();
        if (string.IsNullOrEmpty(queryColumn))
        {
            queryColumn = tab.GetKeyColumnName();
        }

        string? infoName = null;
        string? infoDisplay = null;
        for (var i = 0; i < tab.GetFieldCount(); i++)
        {
            var field = tab.GetField(i);
            if (field is null)
            {
                continue;
            }

            if (field.IsKey())
            {
                infoName = field.GetHeader();
            }

            if ((field.GetColumnName() == "Name" || field.GetColumnName() == "DocumentNo") && field.GetValue() != null)
            {
                infoDisplay = field.GetValue()!.ToString();
            }

            if (infoName != null && infoDisplay != null)
            {
                break;
            }
        }

        var ctx = Ctx ?? Compiere.Util.Env.GetCtx();
        var gridPanel = (toolbar as Component.CWindowToolbar)?.getCurrentPanel() as ADTabPanel;
        if ((!string.IsNullOrEmpty(queryColumn) && query.GetRestrictionCount() == 0)
            || (!string.IsNullOrEmpty(queryColumn) && gridPanel is not null && !gridPanel.isGridView())
            || (!string.IsNullOrEmpty(queryColumn) && tab.GetRowCount() == 1))
        {
            if (queryColumn.EndsWith("_ID", StringComparison.Ordinal))
            {
                query = new MQuery(tab.GetTableName());
                query.AddRestriction(queryColumn, MQuery.EQUAL,
                    Compiere.Util.Env.GetContextAsInt(ctx, windowNo, queryColumn), infoName, infoDisplay);
            }
            else
            {
                query.AddRestriction(queryColumn, MQuery.EQUAL,
                    Compiere.Util.Env.GetContext(ctx, windowNo, queryColumn), infoName, infoDisplay);
            }
        }

        _ = new org.adempiere.webui.apps.WReport(tab.GetAD_Table_ID(), query,
            (toolbar as Component.CWindowToolbar)?.getEvent(), windowNo, tab.GetWhereClause() ?? string.Empty);
    }
}
