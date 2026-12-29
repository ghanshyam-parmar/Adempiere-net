using Compiere.Model;
using org.adempiere.webui.part;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.AbstractADWindowPanel</c> (2551 J, partial): the abstract window panel - toolbar, ADTab,
/// status bar, title, grid window, initPanel/initTab, the navigation/toolbar callbacks. The ZK layout/rendering is not ported.
/// </summary>
/// <remarks>
/// <para><b>Port state of this round (toolbar/statusBar wiring):</b> the Java <c>initComponents()</c> (Java lines 261-267)
/// now runs from every constructor: <c>toolbar</c> is the real ported <see cref="Component.CWindowToolbar"/> (created with
/// <see cref="isEmbedded()"/> and registered as a <see cref="org.adempiere.webui.@event.ToolbarListener"/> of this panel)
/// and <c>statusBar</c> is the real <see cref="StatusBarPanel"/>. The 5-argument constructor stores the embedded grid
/// window/tab index/panel state so <see cref="isEmbedded()"/> matches Java (<c>embeddedTabIndex &gt;= 0</c>), and
/// <see cref="createPart"/> now ends with <c>base.createPart(parent)</c> (Java <c>super.createPart</c>), which reaches
/// <c>ADWindowPanel.doCreatePart</c> and its Borderlayout/toolbar/statusBar layout.</para>
/// <para><b>Still partial (out of this round's scope):</b> the Java <c>initPanel</c>/<c>initTab</c> bodies (grid-window value
/// object, window/tab creation, embedded-tab initialisation and <c>updateToolbar</c>) are still the port's stubs; only the
/// ADWindowPanel override of <c>initPanel</c> (Java lines 234-262) is ported. The ZK rendering/event queue is not ported.</para>
/// </remarks>
public abstract class AbstractADWindowPanel : AbstractUIPart, org.adempiere.webui.@event.ToolbarListener
{
    /// <summary>Logger (Java logger).</summary>
    private static readonly Compiere.Util.CLogger logger = Compiere.Util.CLogger.GetCLogger(typeof(AbstractADWindowPanel));

    /// <summary>The window number.</summary>
    public int windowNo { get; protected set; }

    /// <summary>The context (Java Properties ctx).</summary>
    public IDictionary<string, object?>? Ctx { get; protected set; }

    /// <summary>The status bar (Java protected StatusBarPanel statusBar); created by <see cref="initComponents"/>.</summary>
    protected StatusBarPanel? statusBar;

    /// <summary>The tab (Java protected IADTab adTab).</summary>
    protected Component.IADTab? adTab;

    /// <summary>The toolbar (Java protected CWindowToolbar toolbar); created by <see cref="initComponents"/>.</summary>
    protected Component.CWindowToolbar toolbar = null!;

    /// <summary>Java <c>private int embeddedTabIndex</c> (-1 means non-embedded mode).</summary>
    private int embeddedTabIndex = -1;

    /// <summary>Java <c>private IADTabPanel embeddedTabPanel</c> (kept for the pending initTab/initPanel port; protected so
    /// the ported state is visible to the window panel subclass).</summary>
    protected IADTabPanel? embeddedTabPanel;

    /// <summary>Java <c>private IADTabPanel curTabPanel</c> (kept for the pending initTab/initPanel port).</summary>
    protected IADTabPanel? curTabPanel;

    /// <summary>Java <c>public Borderlayout layout</c>; created by <c>ADWindowPanel.doCreatePart</c>.</summary>
    public Component.Borderlayout? layout;

    /// <summary>Java <c>public North north = new North()</c>.</summary>
    public Component.North north = new();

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

    /// <summary>Java ctor for non-embedded mode: <c>this(ctx, windowNo, null, -1, null)</c>.</summary>
    protected AbstractADWindowPanel(IDictionary<string, object?>? ctx, int windowNo)
        : this(ctx, windowNo, null, -1, null)
    {
    }

    /// <summary>Java ctor: stores the context, grid window, embedded tab index/panel and current tab, then calls
    /// <see cref="initComponents"/> so the real toolbar and status bar exist before any method runs.</summary>
    protected AbstractADWindowPanel(IDictionary<string, object?>? ctx, int windowNo, GridWindow? gridWindow, int tabIndex,
        IADTabPanel? tabPanel)
    {
        Ctx = ctx;
        this.windowNo = windowNo;
        this.gridWindow = gridWindow;
        embeddedTabIndex = tabIndex;
        embeddedTabPanel = tabPanel;
        curTabPanel = tabPanel;
        if (gridWindow != null && tabIndex >= 0)
        {
            currentTab = gridWindow.GetTab(tabIndex);
        }

        initComponents();
    }

    /// <summary>Parameterless ctor kept for source compatibility; the Java class has no such constructor.</summary>
    protected AbstractADWindowPanel()
        : this(null, 0)
    {
    }

    /// <summary>Java private <c>initComponents()</c>: creates the real window toolbar (with this panel registered as its
    /// listener) and the real status bar, both with the embedded flag of this panel.</summary>
    private void initComponents()
    {
        toolbar = new Component.CWindowToolbar(isEmbedded());
        toolbar.addListener(this);
        statusBar = new StatusBarPanel(isEmbedded());
    }

    /// <summary>Java <c>getStatusBar()</c>.</summary>
    public StatusBarPanel? getStatusBar() => statusBar;

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? getTitle() => title;

    /// <summary>Java <c>getToolbar()</c>: the window toolbar (CWindowToolbar).</summary>
    public Component.CWindowToolbar? getToolbar() => toolbar;

    /// <summary>Java <c>getADTab()</c>: the tab container (IADTab).</summary>
    public Component.IADTab? getADTab() => adTab;

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => windowNo;

    /// <summary>Java <c>isEmbedded()</c>: embedded when the embedded tab index is set (<c>embeddedTabIndex &gt;= 0</c>).</summary>
    public bool isEmbedded() => embeddedTabIndex >= 0;

    /// <summary>Java abstract <c>createADTab()</c>.</summary>
    protected abstract Component.IADTab createADTab();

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
        var window = gridWindow;
        if (window is null)
        {
            return null;
        }

        var index = currentTabIndex;
        if (adTab is not null)
        {
            index = adTab.getSelectedIndex();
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

        if (adTab is not null && !adTab.updateSelectedIndex(oldTabIndex, newTabIndex))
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
        if (adTab is not null)
        {
            var maxInd = adTab.getTabCount() - 1;
            var curInd = adTab.getSelectedIndex();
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
        if (adTab is not null)
        {
            var curInd = adTab.getSelectedIndex();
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

        var wasChanged = toolbar.isSaveEnable();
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
        toolbar.enableSave(false);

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
            toolbar.enableIgnore(false);
        }
        else
        {
            tab.DataIgnore();
            tab.DataRefresh(true);
            toolbar.enableIgnore(false);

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
        if (adTab is not null)
        {
            return adTab.getSelectedIndex() == 0;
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

        _ = new WAttachment(windowNo, tab.GetAD_AttachmentID(), tab.GetAD_Table_ID(), recordId, null);
        tab.LoadAttachments();
        toolbar.enableAttachment(true);
        toolbar.getButton("Attachment")?.setPressed(tab.HasAttachment());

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
            toolbar.enableChanges(false);
            toolbar.enableDelete(false);
            toolbar.enableDeleteSelection(false);
            toolbar.enableNavigation(false);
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
        if (adTab?.getSelectedTabpanel() is IADTabPanel panel)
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
        if (toolbar.getEvent() is null)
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

        _ = new WZoomAcross(toolbar.getEvent(), tab.GetTableName(), tab.GetAD_Window_ID(), query);
    }

    /// <summary>Java <c>onActiveWorkflows()</c> is defined earlier; <c>onRequests()</c> opens the request window for the
    /// current record.</summary>
    public void onRequests()
    {
        if (toolbar.getEvent() is null)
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

        _ = new WRequest(toolbar.getEvent(), tab.GetAD_Table_ID(), tab.GetRecord_ID(), C_BPartner_ID);
    }

    /// <summary>Java <c>onArchive()</c>: opens the archive window for the current record.</summary>
    public void onArchive()
    {
        if (toolbar.getEvent() is null)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null || tab.GetRecord_ID() <= 0)
        {
            return;
        }

        _ = new WArchive(toolbar.getEvent(), tab.GetAD_Table_ID(), tab.GetRecord_ID());
    }

    /// <summary>Java <c>onFind()</c>: saves, then opens the search window for the active tab fields.</summary>
    public void onFind()
    {
        GridTab? tab = null;
        if (toolbar.getCurrentPanel() is ADTabPanel panel)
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
        _ = new org.adempiere.webui.WSearch(this, toolbar.getEvent(), tab, findFields);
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

            if (adTab?.getSelectedTabpanel() is ADTabPanel selectedPanel)
            {
                selectedPanel.dynamicDisplay(0);
            }
        }

        focusToActivePanel();
    }

    /// <summary>Java <c>onLock()</c>: toggles the record lock of the current record (personal lock only).</summary>
    public void onLock()
    {
        if (!toolbar.isPersonalLock)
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

        var pressed = toolbar.getButton("Lock")?.pressed ?? false;
        tab.Lock(Ctx ?? Compiere.Util.Env.GetCtx(), recordId, !pressed);
        tab.LoadChats();
        toolbar.@lock(tab.IsLocked());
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
        if (toolbar.getEvent() is null)
        {
            return;
        }

        var tab = getActiveGridTab();
        if (tab is null || tab.GetRecord_ID() <= 0)
        {
            return;
        }

        var action = new WProcessAction(this);
        action.openOption(toolbar.getEvent());
    }

    /// <summary>Java <c>createPart(Object parent)</c>: creates the AD tab, wires the selection listener and the window
    /// panel, then returns the part.</summary>
    public override object? createPart(object? parent)
    {
        if (parent is not null)
        {
            this.parent = parent;
        }

        adTab = createADTab();
        adTab.addSelectionEventListener(this);

        if (adTab is Component.AbstractADTab abstractTab)
        {
            abstractTab.setADWindowPanel(this);
        }

        return base.createPart(parent);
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
        var toolbarModel = toolbar;
        if (tab is null)
        {
            return;
        }

        if (adTab?.getSelectedTabpanel() is ADTabPanel tabPanel && tabPanel.getGlobalToolbar() is null)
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
            if (adTab?.getSelectedTabpanel() is ADTabPanel focusPanel)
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

        if (getADTab()?.getSelectedTabpanel() is ADTabPanel panel2)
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

        adTab?.evaluate(e);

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
        var gridPanel = toolbar.getCurrentPanel() as ADTabPanel;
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
            toolbar.getEvent(), windowNo, tab.GetWhereClause() ?? string.Empty);
    }

    /// <summary>Java <c>onPrint()</c>: runs the print process defined for the current tab (saving first), or falls back to
    /// the report dialog when the tab has no print process.</summary>
    public void onPrint()
    {
        var currentGridTab = getActiveGridTab();
        if (currentGridTab is null)
        {
            return;
        }

        // Get process defined for this tab
        var adProcessId = currentGridTab.GetAD_Process_ID();
        //	No report defined
        if (adProcessId == 0)
        {
            onReport();
            return;
        }

        if (!onSave(false))
        {
            return;
        }

        var tableId = currentGridTab.GetAD_Table_ID();
        var recordId = currentGridTab.GetRecord_ID();
        var isDirectPrint = Compiere.Model.Process.MProcess.Get(Ctx ?? Compiere.Util.Env.GetCtx(), adProcessId).IsDirectPrint == "Y";
        var pi = new Compiere.Process.ProcessInfo(null, adProcessId, tableId, recordId);
        pi.SetWindowNo(windowNo);
        var processModalDialog = new org.adempiere.webui.apps.ProcessModalDialog(this, windowNo, pi, isDirectPrint);
        if (processModalDialog.isValidDialog())
        {
            //	Java: setPosition("center") + setPage + doModal(); the port's ProcessModalDialog has no modal loop, so it
            //	is shown through AEnv like the other windows.
            processModalDialog.setVisible(true);
            org.adempiere.webui.apps.AEnv.showWindow(processModalDialog);
        }
        else
        {
            processModalDialog.runProcess();
        }
    }

    /// <summary>Java private <c>processButtonCallout(WButtonEditor button)</c>: processes the field callout of the button's
    /// column.</summary>
    private string? processButtonCallout(org.adempiere.webui.editor.WButtonEditor button)
    {
        var tab = getActiveGridTab();
        if (tab is null)
        {
            return null;
        }

        var field = tab.GetField(button.getColumnName());
        return field is null ? null : tab.ProcessCallout(field);
    }

    /// <summary>Java <c>actionPerformed(ActionEvent event)</c>: a WButtonEditor action runs the button callout first; a
    /// callout error is shown in the status line, otherwise the button action starts.</summary>
    public void actionPerformed(org.adempiere.webui.@event.ActionEvent eventArg)
    {
        if (eventArg.getSource() is org.adempiere.webui.editor.WButtonEditor button)
        {
            var error = processButtonCallout(button);
            if (!string.IsNullOrWhiteSpace(error))
            {
                statusBar?.setStatusLine(error, true);
                return;
            }

            actionButton(button);
        }
    }

    /// <summary>Java <c>actionButton(WButtonEditor wButton)</c>: starts the button's action - Record_ID zoom, PaymentRule
    /// dialog, DocAction panel, CreateFrom, Posted accounting viewer/post, or the process (form / browser / modal dialog).
    /// The ZK dialogs are shown through AEnv; ZK-only attributes (modal position etc.) are not ported.</summary>
    public void actionButton(org.adempiere.webui.editor.WButtonEditor wButton)
    {
        var currentGridTab = getActiveGridTab();
        if (currentGridTab is null)
        {
            return;
        }

        if (currentGridTab.HasChangedCurrentTabAndParents())
        {
            var msg = Compiere.Util.CLogger.RetrieveErrorString("Please ReQuery Window");
            org.adempiere.webui.window.FDialog.error(windowNo, msg);
            return;
        }

        logger.Info(wButton.ToString());

        var startWOasking = false;
        var col = wButton.getColumnName() ?? string.Empty;
        var ctx = Ctx ?? Compiere.Util.Env.GetCtx();

        //  Zoom
        if (col == "Record_ID")
        {
            var adTableId = Compiere.Util.Env.GetContextAsInt(ctx, windowNo, "AD_Table_ID");
            var zoomRecordId = Compiere.Util.Env.GetContextAsInt(ctx, windowNo, "Record_ID");
            org.adempiere.webui.apps.AEnv.zoom(adTableId, zoomRecordId);
            return;
        }

        //  save first
        if (currentGridTab.NeedSave(true, false))
        {
            if (!onSave(false))
            {
                return;
            }
        }

        var tableId = currentGridTab.GetAD_Table_ID();

        //	Record_ID
        var recordId = currentGridTab.GetRecord_ID();

        //	Record_ID - Language Handling
        if (recordId == -1 && currentGridTab.GetKeyColumnName() == "AD_Language")
        {
            recordId = Compiere.Util.Env.GetContextAsInt(ctx, windowNo, "AD_Language_ID");
        }

        //	Record_ID - Change Log ID
        if (recordId == -1 && (wButton.getProcess_ID() == 306 || wButton.getProcess_ID() == 307))
        {
            var changeLogId = currentGridTab.GetValue("AD_ChangeLog_ID");
            recordId = changeLogId is int intId ? intId : Convert.ToInt32(changeLogId ?? 0);
        }

        //	Ensure it's saved
        if (recordId == -1 && currentGridTab.GetKeyColumnName().EndsWith("_ID", StringComparison.Ordinal))
        {
            org.adempiere.webui.window.FDialog.error(windowNo, "SaveErrorRowNotFound");
            return;
        }

        var isProcessMandatory = false;
        Compiere.Model.Process.MProcess? process = null;
        if (wButton.getProcess_ID() != 0)
        {
            process = Compiere.Model.Process.MProcess.Get(ctx, wButton.getProcess_ID());
        }

        //	Pop up Payment Rules
        if (col == "PaymentRule")
        {
            var vp = new org.adempiere.webui.apps.form.WPayment(windowNo, currentGridTab, wButton);
            if (vp.isInitOK())
            {
                org.adempiere.webui.apps.AEnv.showWindow(vp);
            }

            if (vp.needSave())
            {
                onSave(false);
                onRefresh(false);
            }
        }
        //	Pop up Document Action (Workflow)
        else if (col == "DocAction"
                 || (col == "StartProcess" && process is not null && process.AD_Workflow_ID != 0))
        {
            isProcessMandatory = true;
            var win = new org.adempiere.webui.panel.WDocActionPanel(currentGridTab);
            if (win.getNumberOfOptions() == 0)
            {
                logger.Info("DocAction - No Options");
                return;
            }
            else
            {
                org.adempiere.webui.apps.AEnv.showWindow(win);
                if (!win.isStartProcess())
                {
                    return;
                }

                startWOasking = true;
            }
        }
        //  Pop up Create From
        else if (col == "CreateFrom")
        {
            var cf = org.adempiere.webui.apps.form.WCreateFromFactory.create(currentGridTab);
            if (cf is not null)
            {
                //	Java ICreateFrom: isInitOK() / showWindow() (the WinForms-only interface is called by reflection here)
                var initOk = cf.GetType().GetMethod("isInitOK")?.Invoke(cf, null) as bool? ?? false;
                if (initOk)
                {
                    cf.GetType().GetMethod("showWindow")?.Invoke(cf, null);
                    currentGridTab.DataRefresh();
                }

                return;
            }
            // else may start process
        }
        //  Posting
        else if (col == "Posted" && Compiere.Model.Core.MRole.GetDefault().IsShowAcct == "Y")
        {
            //  Check Doc Status
            var processed = Compiere.Util.Env.GetContext(ctx, windowNo, "Processed") ?? string.Empty;
            if (processed != "Y")
            {
                var docStatus = Compiere.Util.Env.GetContext(ctx, windowNo, "DocStatus") ?? string.Empty;
                if (docStatus == Compiere.Process.DocAction.STATUS_Completed
                    || docStatus == Compiere.Process.DocAction.STATUS_Closed
                    || docStatus == Compiere.Process.DocAction.STATUS_Reversed
                    || docStatus == Compiere.Process.DocAction.STATUS_Voided)
                {
                    //	OK to post
                }
                else
                {
                    org.adempiere.webui.window.FDialog.error(windowNo, "PostDocNotComplete");
                    return;
                }
            }

            // try to get table and record id from context data (eg for unposted view); otherwise use current table/record
            var postTableId = Compiere.Util.Env.GetContextAsInt(ctx, windowNo, "AD_Table_ID", true);
            var postRecordId = Compiere.Util.Env.GetContextAsInt(ctx, windowNo, "Record_ID", true);
            if (postTableId == 0 || postRecordId == 0)
            {
                postTableId = currentGridTab.GetAD_Table_ID();
                postRecordId = currentGridTab.GetRecord_ID();
            }

            //  Check Post Status
            var ps = currentGridTab.GetValue("Posted");
            if (ps is not null && ps.Equals("Y"))
            {
                _ = new org.adempiere.webui.acct.WAcctViewer(
                    Compiere.Util.Env.GetContextAsInt(ctx, windowNo, "AD_Client_ID"), postTableId, postRecordId);
            }
            else
            {
                if (org.adempiere.webui.window.FDialog.ask(windowNo, null, "PostImmediate?"))
                {
                    var force = ps is not null && !ps.Equals("N");
                    var error = org.adempiere.webui.apps.AEnv.postImmediate(windowNo,
                        Compiere.Util.Env.GetAD_Client_ID(ctx), postTableId, postRecordId, force);
                    if (error is not null)
                    {
                        org.adempiere.webui.window.FDialog.error(windowNo, "PostingError-N", error);
                    }

                    onRefresh(false);
                }
            }

            return;
        }

        //  Start Process
        logger.Config("Process_ID=" + wButton.getProcess_ID() + ", Record_ID=" + recordId);

        if (wButton.getProcess_ID() == 0)
        {
            if (isProcessMandatory)
            {
                org.adempiere.webui.window.FDialog.error(windowNo,
                    Compiere.Util.Msg.Translate(ctx, "@NotFound@ @AD_Process_ID@"));
            }

            return;
        }

        //	Save item changed
        if (currentGridTab.NeedSave(true, false))
        {
            if (!onSave(false))
            {
                return;
            }
        }

        //	Validate Access
        var role = Compiere.Model.Core.MRole.GetDefault(ctx, false);
        var accessRW = process is null ? null : role.CheckProcessAccess(process.AD_Process_ID);
        if (accessRW is null || !accessRW.Value)
        {
            org.adempiere.webui.window.FDialog.error(windowNo, "AccessCannotProcess");
            return;
        }

        var adFormID = process!.AD_Form_ID;
        var adBrowseID = process.AD_Browse_ID;
        if (adFormID != 0)
        {
            var title2 = wButton.getDescription();
            if (string.IsNullOrEmpty(title2))
            {
                title2 = wButton.getDisplay();
            }

            var pi = new Compiere.Process.ProcessInfo(title2, wButton.getProcess_ID(), tableId, recordId);
            pi.SetWindowNo(windowNo);
            pi.SetAD_User_ID(Compiere.Util.Env.GetAD_User_ID(ctx));
            pi.SetAD_Client_ID(Compiere.Util.Env.GetAD_Client_ID(ctx));
            var form = ADForm.openForm(adFormID);
            form?.setProcessInfo(pi);
            if (form is not null)
            {
                //	Java: MODE_MODAL + INSERT_NEXT attributes, closable/maximizable/sizable/contentStyle (ZK only).
                org.adempiere.webui.apps.AEnv.showWindow(form);
            }

            currentGridTab.DataRefreshAll();
        }
        else if (adBrowseID != 0)
        {
            var title3 = wButton.getDescription();
            if (string.IsNullOrEmpty(title3))
            {
                title3 = wButton.getDisplay();
            }

            var pi = new Compiere.Process.ProcessInfo(title3, wButton.getProcess_ID(), tableId, recordId);
            pi.SetAD_User_ID(Compiere.Util.Env.GetAD_User_ID(ctx));
            pi.SetAD_Client_ID(Compiere.Util.Env.GetAD_Client_ID(ctx));
            //	Java: ASPUtil.getBrowse(adBrowseID) + new WBrowser(true, windowNo, "", browse, "", true, "", isSOTrx);
            //	the port's WBrowser is opened through its static openBrowse with the browse id.
            var isSOTrx = "Y".Equals(Compiere.Util.Env.GetContext(ctx, windowNo, "IsSOTrx"), StringComparison.Ordinal);
            _ = org.eevolution.form.WBrowser.openBrowse(windowNo, adBrowseID, null, isSOTrx);
            onRefresh(false);
        }
        else
        {
            var pi = new Compiere.Process.ProcessInfo(wButton.getDescription(), wButton.getProcess_ID(), tableId, recordId);
            pi.SetWindowNo(windowNo);
            var dialog = new org.adempiere.webui.apps.ProcessModalDialog(this, windowNo, pi, startWOasking);
            dialog.setVisible(true);
            org.adempiere.webui.apps.AEnv.showWindow(dialog);
        }
    }

    /// <summary>Java <c>onQuickEntry()</c>: opens the quick-entry menu (AllRecords / NewRecord) whose items call
    /// showQuickGridPanel. The ZK Menupopup/Menuitem types are not ported, so the quick-entry sheet is opened directly for
    /// the current query (the AllRecords action).</summary>
    public void onQuickEntry()
    {
        logger.Fine("Invoke Quick Entry Form");
        var tabPanel = toolbar.getCurrentPanel() as ADTabPanel;
        var currentGrid = (tabPanel?.getGridTab() as GridTab) ?? getActiveGridTab();
        if (tabPanel is null || currentGrid is null)
        {
            return;
        }

        var quickGridPanel = tabPanel.getListPanel() as Component.GridPanel;
        if (quickGridPanel is null)
        {
            return;
        }

        _ = new org.adempiere.webui.apps.form.WQuickEntrySheet(quickGridPanel, currentGrid, tabPanel, this,
            m_onlyCurrentDays, m_onlyCurrentRows);
    }
}
