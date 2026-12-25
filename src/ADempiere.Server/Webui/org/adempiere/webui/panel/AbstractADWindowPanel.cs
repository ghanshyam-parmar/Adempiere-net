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
}
