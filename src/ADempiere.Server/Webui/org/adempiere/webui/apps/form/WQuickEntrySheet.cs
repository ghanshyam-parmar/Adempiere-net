using System.Text;
using Adempiere.Exceptions;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps;
using org.adempiere.webui.panel;
using org.adempiere.webui.window;
using TrxType = Compiere.Util.Trx;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WQuickEntrySheet</c> (Java 420 lines): the quick-entry sheet window. It opens
/// a grid panel on the given quick grid tab (attached to the tab panel, quick-entry flag set, query executed with the
/// only-current-rows/days and role max-query-records bounds, own transaction), builds the layout (north grid, center
/// grid panel, south confirm panel with Delete/Save/Ignore buttons plus the status bar), creates a new row when the tab
/// is empty, and handles OK/Cancel/Ctrl+Q/Ctrl+Enter, Save (data save + toolbar afterSave + transaction commit),
/// Refresh, Ignore (rollback + data ignore + new line if empty), Delete (FDialog.ask + dataDelete/dataRefresh) and the
/// status-bar/data-status updates.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Grid</c>/<c>GridPanel</c>/<c>ADTabPanel</c>/<c>AbstractADWindowPanel</c>/<c>GridTab</c>/<c>Trx</c> → the
/// ported component/panel/model classes (<see cref="Component.GridPanel"/>, <see cref="ADTabPanel"/>,
/// <see cref="AbstractADWindowPanel"/>, <see cref="GridTab"/>, <see cref="Compiere.Util.Trx"/>).</item>
/// <item>The Java field initializers that call <c>selSouthPanel.createButton(...)</c> cannot run as C# field
/// initializers (instance member reference); the three buttons are created at the start of the constructor instead —
/// same order and same panel.</item>
/// <item><c>KeyEvent.getKeyCode()/isCtrlKey()</c> → the ported <see cref="Component.Keylistener"/>'s
/// <see cref="Component.Keylistener.KeyCode"/> with the ctrl-key dispatch implied by the "onCtrlKey" event (the ZK
/// KeyEvent type is not ported); the ctrl-key combinations are ^q and #enter as in Java.</item>
/// <item><c>event.getName()/getTarget()</c> → a <see cref="ZkEvent"/> (name + target) or the raw target component;
/// button targets are compared with <c>selSouthPanel.getButton(...)</c>.</item>
/// <item><c>gridTab.getMTable().getRowChanged()</c> → <see cref="GridTable.GetRowChanged"/>;
/// <c>getMaxQueryRecords()</c> → <see cref="MRole.MaxQueryRecords"/>;
/// <c>CLogger.retrieveErrorString(null)</c> → <see cref="CLogger.RetrieveErrorString(string)"/> with an empty
/// default; <c>trx.commit()/rollback()/close()</c> → <see cref="Trx.Commit()"/>/<see cref="Trx.Rollback()"/>/
/// <see cref="Trx.Close"/> with null guards where Java dereferences the nullable field.</item>
/// <item><c>super.dispose()</c> in <c>onEvent</c> → <c>base.dispose()</c> (the ported <see cref="Component.Window"/>
/// dispose marks the window disposed); the Java <c>dispose()</c> cleanup override is <see cref="dispose"/>.</item>
/// <item>The <c>gridTab.addDataStatusListener(tabPanel)</c> call works because the ported
/// <see cref="ADTabPanel"/> now implements <see cref="DataStatusListener"/> (explicit interface member forwarding to
/// <c>dataStatusChanged(object?)</c>).</item>
/// <item><c>getCurrentPanel().afterSave(true)</c> → the current toolbar panel is taken from the ported
/// <see cref="Component.CWindowToolbar.getCurrentPanel"/> and, when it is an <see cref="ADTabPanel"/>,
/// <see cref="ADTabPanel.afterSave(bool)"/> is called.</item>
/// </list>
/// </remarks>
public class WQuickEntrySheet : Component.Window, DataStatusListener
{
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WQuickEntrySheet));

    /// <summary>The quick-entry transaction (Java <c>public Trx trx</c>).</summary>
    public TrxType? trx = null;

    /// <summary>Port-compatibility alias for the Java <c>public Trx trx</c> field (the previous partial port exposed
    /// <c>Trx</c> as an object property).</summary>
    public object? Trx
    {
        get => trx;
        set => trx = value as TrxType;
    }

    private readonly Component.Borderlayout selPanel = new();

    private readonly Component.Grid selNorthPanel = Component.GridFactory.newGridLayout();

    private readonly Component.ConfirmPanel selSouthPanel = new(true, true, false, false, false, false);

    private readonly Component.Button bDelete;

    private readonly Component.Button bSave;

    private readonly Component.Button bIgnore;

    private Component.GridPanel? gridPanel;

    private GridTab? gridTab;

    private ADTabPanel? tabPanel;

    private AbstractADWindowPanel? abstractADWindowPanel;

    /// <summary>Store object of GridTab for Grid view form (Java <c>formGridTab</c>).</summary>
    private GridTab? formGridTab;

    private StatusBarPanel? statusBar = new StatusBarPanel();

    private readonly Component.Panel southPanel = new();

    /// <summary>^q^#enter.</summary>
    public const string CNTRL_KEYS = "^q^#enter";

    private const int KEYBOARD_KEY_RETURN = 13;

    private const int KEYBOARD_KEY_Q = 81;

    private Component.Keylistener? keyListener;

    /// <summary>
    /// Java <c>WQuickEntrySheet(GridPanel grid, GridTab gTab, ADTabPanel tPanel, AbstractADWindowPanel abstractPanel,
    /// int onlyCurrentDays, boolean onlyCurrentRows)</c>.
    /// </summary>
    public WQuickEntrySheet(Component.GridPanel grid, GridTab gTab, ADTabPanel tPanel,
        AbstractADWindowPanel abstractPanel, int onlyCurrentDays, bool onlyCurrentRows)
    {
        bDelete = selSouthPanel.createButton(Component.ConfirmPanel.A_DELETE);
        bSave = selSouthPanel.createButton(Component.ConfirmPanel.A_SAVE);
        bIgnore = selSouthPanel.createButton(Component.ConfirmPanel.A_IGNORE);

        gridPanel = grid;
        gridTab = gTab;
        tabPanel = tPanel;
        abstractADWindowPanel = abstractPanel;

        gridTab.AddDataStatusListener(this);
        gridTab.AddDataStatusListener(tabPanel);
        gridTab.EnableEvents();
        gridPanel.setADTabPanel(tPanel);
        gridPanel.setADWindowPanel(abstractADWindowPanel);
        gridPanel.addKeyListener();
        gridTab.SetQuickEntry(true);

        formGridTab = (GridTab)tabPanel.getGridTab()!;
        tabPanel.setGridTab(gridTab);
        tabPanel.query(onlyCurrentRows, onlyCurrentDays, MRole.GetDefault().MaxQueryRecords);
        //  statusBar = ;
        trx = TrxType.Get(TrxType.CreateTrxName("QuickEntry"), true);
        gridTab.GetMTable().SetTrxName(trx!.TrxName);

        gridPanel.init(gridTab);

        keyListener = new Component.Keylistener();
        appendChild(keyListener);
        keyListener.setCtrlKeys(CNTRL_KEYS);
        keyListener.addEventListener("onCtrlKey", this);

        initForm();
        setWidth("70%");
        setHeight("80%");
    }

    /// <summary>Port-compatibility overload (the previous partial port constructor); delegates with
    /// <c>onlyCurrentDays = 0</c>, <c>onlyCurrentRows = false</c>.</summary>
    public WQuickEntrySheet(object? grid, object? gTab, object? tPanel, object? abstractWindowPanel)
        : this((Component.GridPanel)grid!, (GridTab)gTab!, (ADTabPanel)tPanel!,
            (AbstractADWindowPanel)abstractWindowPanel!, 0, false)
    {
    }

    /// <summary>Java <c>initForm()</c>: builds the ZK layout, creates the initial row when the tab is empty and shows
    /// the sheet centered on screen.</summary>
    protected void initForm()
    {
        initZk();
        createNewRow();
        AEnv.showCenterScreen(this);
        //  gridPanel.refresh(gridTab);
    }

    /// <summary>Java private <c>createNewRow()</c>: if the grid tab has no rows, ignores pending data and creates a new
    /// line (or, when the tab cannot insert records, rolls back/closes the transaction, clears the table transaction,
    /// and throws <see cref="AdempiereException"/>).</summary>
    private void createNewRow()
    {
        var row = gridTab!.GetRowCount();
        if (row <= 0)
        {
            gridTab.DataIgnore();
            if (gridTab.IsInsertRecord())
            {
                gridPanel!.createNewLine();
            }
            else
            {
                //  gridPanel.setStatusLine("Cannot insert records on the tab.", true, true);
                //  gridPanel.dispose();
                //  SessionManager.closeTab(gridTab.getAD_Tab_ID());

                trx?.Rollback();
                trx?.Close();
                trx = null;
                gridTab.GetMTable().SetTrxName(null);

                throw new AdempiereException("Cannot insert records on the tab.");
            }
        }
    }

    /// <summary>Java private <c>initZk()</c>: builds the border layout (north grid, center grid panel, south confirm
    /// panel + separator + status bar), wires the buttons and key listener and sets the window title/size/position.</summary>
    private void initZk()
    {
        selPanel.setWidth("99%");
        selPanel.setHeight("99%");

        var north = new Component.North();
        north.setFlex(true);
        north.setStyle("border: none");
        north.appendChild(selNorthPanel);
        selPanel.appendChild(north);

        var center = new Component.Center();
        center.appendChild(gridPanel);
        center.setFlex(true);
        selPanel.appendChild(center);

        selSouthPanel.addActionListener(this);

        var south = new Component.South();
        south.appendChild(southPanel);
        southPanel.appendChild(selSouthPanel);
        selPanel.appendChild(south);

        bSave.setEnabled(!gridTab!.IsReadOnly());
        bDelete.setEnabled(!gridTab.IsReadOnly());
        bIgnore.setEnabled(!gridTab.IsReadOnly());

        bSave.addEventListener("onClick", this);
        bDelete.addEventListener("onClick", this);
        bIgnore.addEventListener("onClick", this);
        var keylistener = new Component.Keylistener();
        selSouthPanel.getButton(Component.ConfirmPanel.A_CANCEL)?.addEventListener("onCancel", this);
        appendChild(keylistener);
        selSouthPanel.addComponentsLeft(bSave);
        selSouthPanel.addComponentsLeft(bDelete);
        selSouthPanel.addComponentsLeft(bIgnore);

        southPanel.appendChild(new Component.Separator());
        statusBar = new StatusBarPanel();
        southPanel.appendChild(statusBar);

        setTitle(gridTab.GetName());
        setMaximizable(true);
        setMaximized(false);
        setClosable(true);
        appendChild(selPanel);
        setWidth("70%");
        setHeight("80%");
        setPosition("center");
    }

    /// <summary>Java <c>onEvent(Event event)</c>: handles the Ctrl+Enter (dispose) / Ctrl+Q (ignore) key combinations
    /// and the OK/Cancel/Save/Delete/Refresh/Ignore buttons.</summary>
    public void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var target = zkEvent?.getTarget() ?? eventArg;
        var eventName = zkEvent?.getName();

        var dispose = false;
        var isIgnore = false;
        if (eventName == "onCtrlKey" && ReferenceEquals(target, keyListener))
        {
            var code = keyListener?.KeyCode ?? 0;
            var isCtrl = true;  //  the ctrl-key event is dispatched by the listener's CtrlKeys
            if (code == KEYBOARD_KEY_RETURN && isCtrl)
            {
                dispose = true;
            }

            if (code == KEYBOARD_KEY_Q && isCtrl)
            {
                isIgnore = true;
            }
        }

        if (ReferenceEquals(target, selSouthPanel.getButton(Component.ConfirmPanel.A_OK)) || dispose)
        {
            base.dispose();
        }
        else if (ReferenceEquals(target, selSouthPanel.getButton(Component.ConfirmPanel.A_CANCEL)) || isIgnore)
        {
            base.dispose();
        }
        else if (ReferenceEquals(target, selSouthPanel.getButton(Component.ConfirmPanel.A_SAVE)))
        {
            onSave(true);
        }
        else if (ReferenceEquals(target, selSouthPanel.getButton(Component.ConfirmPanel.A_DELETE)))
        {
            onDelete();
        }
        else if (ReferenceEquals(target, selSouthPanel.getButton(Component.ConfirmPanel.A_REFRESH)))
        {
            onRefresh();
        }
        else if (ReferenceEquals(target, selSouthPanel.getButton(Component.ConfirmPanel.A_IGNORE)))
        {
            onIgnore();
        }
    }

    /// <summary>Java private <c>onSave(boolean isShowError)</c>: saves the changes when rows changed (error message to
    /// the status bar on failure), calls afterSave on the current toolbar panel, refreshes the save flag/toolbar and
    /// commits the quick-entry transaction.</summary>
    private bool onSave(bool isShowError)
    {
        _ = isShowError;
        var save = false;
        var rows = gridTab!.GetMTable().GetRowChanged();
        if (rows.Count > 0)
        {
            //  if (gridPanel.isNecessaryDataFill(rows.get(0), isShowError))
            //  {
            save = gridTab.DataSave(true);
            if (!save)
            {
                var msg = CLogger.RetrieveErrorString(string.Empty);
                if (msg != null)
                {
                    statusBar!.setStatusLine(Msg.GetMsg(Env.GetCtx(), msg), true, true);
                }
            }
        }

        if (abstractADWindowPanel!.getToolbar() is Component.CWindowToolbar toolbar
            && toolbar.getCurrentPanel() is ADTabPanel currentPanel)
        {
            currentPanel.afterSave(true);
        }

        save = gridTab.NeedSave(true, true);
        if (!gridTab.IsNew())
        {
            updateToolbar(true);
        }

        trx?.Commit();

        return save;
    }

    /// <summary>Java private <c>onRefresh()</c>: updates the list index of the grid panel.</summary>
    private void onRefresh()
    {
        gridPanel!.updateListIndex();
    }

    /// <summary>Java private <c>onIgnore()</c>: rolls back the transaction, ignores the pending data, creates a new line
    /// when the tab is empty, re-attaches the key listener, updates the list index and toolbar.</summary>
    private void onIgnore()
    {
        if (trx != null)
        {
            trx.Rollback();
        }

        //  gridPanel.setStatusLine("Changes rolled back", false, true);
        gridTab!.DataIgnore();
        if (gridTab.GetRowCount() <= 0)
        {
            gridPanel!.createNewLine();
        }

        gridPanel!.addKeyListener();
        gridPanel.updateListIndex();

        updateToolbar(true);
    }

    /// <summary>Java private <c>onDelete()</c>: asks "DeleteRecord?" and, when confirmed, deletes the current row and
    /// refreshes the data; creates a new line when the tab becomes empty and updates the list index.</summary>
    private void onDelete()
    {
        if (gridTab == null)
        {
            return;
        }

        if (gridTab.GetCurrentRow() >= 0)
        {
            var istrue = FDialog.ask(gridTab.GetWindowNo(), null, "DeleteRecord?");
            if (istrue)
            {
                gridTab.DataDelete();
                gridTab.DataRefresh(true);
                //  gridPanel.setStatusLine(count + " Record(s) deleted.", false, true);
            }

            //  if all records is deleted then it will show default with new record.
            if (gridTab.GetRowCount() <= 0)
            {
                gridPanel!.createNewLine();
            }

            gridPanel!.updateListIndex();
        }
    }

    /// <summary>Java <c>dispose()</c>: rolls back/ignores the quick-entry changes, clears the quick-entry flags on both
    /// grid tabs, removes the data-status listeners, restores the form grid tab, re-attaches the key listeners and
    /// rolls back/closes the transaction (clearing the table transaction name).</summary>
    public new void dispose()
    {
        onIgnore();

        gridTab!.SetQuickEntry(false);
        formGridTab!.SetQuickEntry(false);
        gridTab.RemoveDataStatusListener(this);
        gridTab.RemoveDataStatusListener(tabPanel!);
        ((GridTab)tabPanel!.getGridTab()!).SetQuickEntry(false);
        gridPanel!.addKeyListener();
        if (tabPanel.getListPanel() is Component.GridPanel listPanel)
        {
            listPanel.addKeyListener();
        }

        keyListener = null;

        tabPanel.setGridTab(formGridTab);
        //  abstractADWindowPanel.getADTab().getSelectedTabpanel().refresh();
        //  SessionManager.closeTab(gridTab.getAD_Tab_ID());

        trx?.Rollback();
        trx?.Close();
        trx = null;
        gridTab.GetMTable().SetTrxName(null);

        //  String tabInfo = abstractADWindowPanel.getToolbar().getQuickHrchyTabInfo();
        //  abstractADWindowPanel.setGridTab(formGridTab);
        //  if (tabInfo.length() > 0)
        //  {
        //      abstractADWindowPanel.getToolbar().setQuickHrchyTabInfo(tabInfo.substring(0, tabInfo.length() - 1));
        //      abstractADWindowPanel.onParentRecord();
        //  }
        //  abstractADWindowPanel.onRefreshFromQuickForm();
    }

    /// <summary>Java <c>dataStatusChanged(DataStatusEvent e)</c>: forwards the event to the window panel, updates the
    /// status DB line and status line (translated AD_Message + info, CR/NL replaced by " - "), confirms errors/warnings
    /// once (warnings also warn through FDialog) and updates the delete toolbar state from the new-record flag.</summary>
    public void dataStatusChanged(DataStatusEvent e)
    {
        abstractADWindowPanel!.dataStatusChanged(e);
        //
        log.Info(e.GetMessage());
        var dbInfo = e.GetMessage();
        if (gridTab != null && gridTab.IsQueryActive())
        {
            dbInfo = "[ " + dbInfo + " ]";
        }

        statusBar!.setStatusDB(dbInfo, e);

        //  Set Message / Info
        if (e.GetAD_Message() != null || e.GetInfo() != null)
        {
            var sb = new StringBuilder();
            var msg = e.GetMessage();
            if (msg != null && msg.Length > 0)
            {
                sb.Append(Msg.GetMsg(Env.GetCtx(), e.GetAD_Message()));
            }

            var info = e.GetInfo();
            if (info != null && info.Length > 0)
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
                if (pos != -1 && pos + 1 < sb.Length)  //  replace CR/NL
                {
                    sb.Replace("\n", " - ", pos, 1);
                }

                var showPopup = e.IsError()
                    || (e.GetAD_Message() != GridTab.DEFAULT_STATUS_MESSAGE && e.GetAD_Message() != GridTable.DATA_REFRESH_MESSAGE);
                statusBar.setStatusLine(sb.ToString(), e.IsError(), showPopup);
            }
        }

        //  Confirm Error
        if (e.IsError() && !e.IsConfirmed())
        {
            e.SetConfirmed(true);   //  show just once - if MTable.setCurrentRow is involved the status event is re-issued
        }

        //  Confirm Warning
        else if (e.IsWarning() && !e.IsConfirmed())
        {
            gridPanel!.addKeyListener();
            FDialog.warn(0, null, e.GetAD_Message(), e.GetInfo());

            e.SetConfirmed(true);   //  show just once - if MTable.setCurrentRow is involved the status event is re-issued
            //  (gridPanel).focusCurrentCol();
            gridPanel.addKeyListener();
        }

        if (gridTab!.IsNew())
        {
            updateToolbar(false);
        }
        else
        {
            updateToolbar(true);
        }
    }

    /// <summary>Java <c>updateToolbar(boolean enabled)</c>: enables/disables the delete button.</summary>
    public void updateToolbar(bool enabled)
    {
        bDelete.setEnabled(enabled);
    }

    /// <summary><see cref="DataStatusListener"/> explicit member (Java <c>dataStatusChanged(DataStatusEvent)</c>).
    /// </summary>
    void DataStatusListener.DataStatusChanged(DataStatusEvent e) => dataStatusChanged(e);
}
