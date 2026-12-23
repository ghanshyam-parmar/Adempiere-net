using System.Globalization;
using System.Text;
using Adempiere.Model;
using Compiere.Acct;
using Compiere.Grid;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;
using Eevolution.Form;

namespace Compiere.Apps;

/// <summary>
/// The command half of <see cref="APanel"/>: the action listener, every <c>cmd_*</c> command, the process-button action
/// and the model-level helpers that replace the unported per-tab <c>GridController</c> calls.
/// </summary>
/// <remarks>
/// <para>This is a partial of <see cref="APanel"/> so the Java class stays one entity in the port, exactly as the other
/// split classes of this port do. The documented substitutions of the class are on <see cref="APanel"/>; the ones that
/// only concern a command are repeated next to it.</para>
/// </remarks>
public partial class APanel
{
    /// <summary>
    /// The action listener of the window (Java <c>actionPerformed(ActionEvent)</c>): runs the window command named by the
    /// action command, after saving/validating the current record where Java did.
    /// </summary>
    /// <param name="actionCommand">the action command (Java <c>e.getActionCommand()</c>).</param>
    /// <param name="source">the control that raised it (Java <c>e.getSource()</c>), or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (actionCommand is null)
        {
            return;
        }

        Log.Info(actionCommand + " - " + Control.ModifierKeys);
        //	Java: the event carries the modifiers; a WinForms click does not, so the current modifier state is used.
        if (m_disposing || IsUILocked())
        {
            return;
        }

        m_lastModifiers = Control.ModifierKeys;
        var cmd = actionCommand;

        //	Do ScreenShot without busy.
        if (cmd == "ScreenShot")
        {
            _ = AEnv.ActionPerformed(cmd, m_curWindowNo, this);
            return;
        }

        //	Problem: double click detection - can't disable the button as clicking the button may change its status.
        if (cmd != aShowAllWindow.GetName())
        {
            SetBusy(true, true);
        }

        //	Command buttons.
        if (source is VButton vButton)
        {
            SetStatusLine(ProcessButtonCallout(vButton), true);
            ActionButton(vButton);
            SetBusy(false, true);
            return;
        }

        try
        {
            //	File.
            if (cmd == aReport.GetName())
            {
                CmdReport();
            }
            else if (cmd == aPrint.GetName())
            {
                CmdPrint();
            }
            else if (cmd == aPrintPreview.GetName())
            {
                CmdPrint(true);
            }
            else if (aExport is not null && cmd == aExport.GetName())
            {
                CmdExport();
            }
            else if (cmd == aEnd.GetName())
            {
                CmdEnd(false);
            }
            else if (cmd == aExit.GetName())
            {
                CmdEnd(true);
            }
            //	Edit.
            else if (cmd == aNew.GetName())
            {
                CmdNew(false);
            }
            else if (cmd == SaveAction.GetName())
            {
                _ = CmdSave(true);
            }
            else if (cmd == aCopy.GetName())
            {
                CmdNew(true);
            }
            else if (cmd == aDelete.GetName())
            {
                CmdDelete();
            }
            else if (cmd == aDeleteSelection.GetName())
            {
                CmdDeleteSelection();
            }
            else if (cmd == IgnoreAction.GetName())
            {
                CmdIgnore();
            }
            else if (cmd == aRefresh.GetName())
            {
                CmdRefresh();
            }
            else if (cmd == aFind.GetName())
            {
                CmdFind();
            }
            else if (m_isPersonalLock && cmd == LockAction?.GetName())
            {
                CmdLock();
            }
            //	View.
            else if (cmd == aAttachment.GetName())
            {
                CmdAttachment();
            }
            else if (cmd == aChat.GetName())
            {
                CmdChat();
            }
            else if (cmd == aHistory.GetName())
            {
                CmdHistory();
            }
            else if (cmd == aMulti.GetName())
            {
                SwitchRowPresentation();
            }
            //	Go.
            else if (cmd == aHome.GetName())
            {
                //	Show the main menu - teo_sarca [ 1706409, 1707221 ].
                SetBusy(false, false);
                if (AEnv.GetAMenu() is { } mainMenu)
                {
                    AEnv.ShowWindow(mainMenu);
                }

                return;
            }
            else if (cmd == aFirst.GetName())
            {	/* CmdSave(false); */
                RemoveGridEditor();
                AcceptEditorChanges();
                _ = currentTab?.Navigate(0);
            }
            else if (cmd == aSwitchLinesUpAction.GetName())
            {
                //	Up-key + shift.
                RemoveGridEditor();
                if (currentTab is not null)
                {
                    currentTab.SwitchRows(currentTab.GetCurrentRow(), currentTab.GetCurrentRow() - 1,
                        GetSortColumn(), IsSortAscending());
                }

                GetCurrentGrid()?.Focus();
            }
            else if (cmd == aPrevious.GetName())
            {	/* CmdSave(false); */
                //	Up-image + shift.
                RemoveGridEditor();
                AcceptEditorChanges();
                if (currentTab is not null)
                {
                    if ((m_lastModifiers & Keys.Shift) != 0)
                    {
                        currentTab.SwitchRows(currentTab.GetCurrentRow(), currentTab.GetCurrentRow() - 1,
                            GetSortColumn(), IsSortAscending());
                    }
                    else
                    {
                        _ = currentTab.NavigateRelative(-1);
                    }
                }
            }
            else if (cmd == aSwitchLinesDownAction.GetName())
            {
                //	Down-key + shift.
                RemoveGridEditor();
                if (currentTab is not null)
                {
                    currentTab.SwitchRows(currentTab.GetCurrentRow(), currentTab.GetCurrentRow() + 1,
                        GetSortColumn(), IsSortAscending());
                }

                GetCurrentGrid()?.Focus();
            }
            else if (cmd == aNext.GetName())
            {	/* CmdSave(false); */
                //	Down-image + shift.
                RemoveGridEditor();
                AcceptEditorChanges();
                if (currentTab is not null)
                {
                    if ((m_lastModifiers & Keys.Shift) != 0)
                    {
                        currentTab.SwitchRows(currentTab.GetCurrentRow(), currentTab.GetCurrentRow() + 1,
                            GetSortColumn(), IsSortAscending());
                    }
                    else
                    {
                        _ = currentTab.NavigateRelative(+1);
                    }
                }
            }
            else if (cmd == aLast.GetName())
            {	/* CmdSave(false); */
                RemoveGridEditor();
                AcceptEditorChanges();
                if (currentTab is not null)
                {
                    _ = currentTab.Navigate(currentTab.GetRowCount() - 1);
                }
            }
            else if (cmd == aParent.GetName())
            {
                CmdParent();
            }
            else if (cmd == aDetail.GetName())
            {
                CmdDetail();
            }
            else if (cmd == aZoomAcross.GetName())
            {
                CmdZoomAcross();
            }
            else if (cmd == aRequest.GetName())
            {
                CmdRequest();
            }
            else if (cmd == aArchive.GetName())
            {
                CmdArchive();
            }
            //	Tools.
            else if (aWorkflow is not null && cmd == aWorkflow.GetName())
            {
                if (currentTab is not null && currentTab.GetRecord_ID() > 0)
                {
                    //	Java: both branches of the if/else call the same helper.
                    StartWorkflowProcess(currentTab.GetAD_Table_ID(), currentTab.GetRecord_ID());
                }
            }
            else if (aWinSize is not null && cmd == aWinSize.GetName())
            {
                CmdWinSize();
            }
            //	Help.
            else if (cmd == aHelp.GetName())
            {
                CmdHelp();
            }
            //	General commands (environment).
            else if (cmd == aLogout.GetName())
            {
                CmdLogout();
            }
            else if (cmd == aShowAllWindow.GetName())
            {
                //	Java: m_WindowMenu.expose() - the ported frame shows all its documents (see the type remarks).
                AEnv.GetAMenu()?.ShowAllDocuments();
            }
            else if (!AEnv.ActionPerformed(cmd, m_curWindowNo, this))
            {
                Log.Severe("No action for: " + cmd);
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, cmd, exception);
            var msg = exception.Message;
            if (msg.Length == 0)
            {
                msg = exception.ToString();
            }

            msg = Msg.ParseTranslation(ctx, msg);
            Error(GetWindowNo(), this, "Error", msg);
        }

        //
        _ = m_curWinTab?.Focus();
        SetBusy(false, true);
    }

    /// <summary>Logs out (Java <c>cmd_logout</c>): the main menu frame performs the logout.</summary>
    private void CmdLogout()
    {
        if (AEnv.GetAMenu() is { } menu)
        {
            menu.Logout();
        }
    }

    /// <summary>
    /// Processes the callout of a button field (Java <c>processButtonCallout</c>).
    /// </summary>
    /// <param name="button">the button.</param>
    /// <returns>the error message, or <c>""</c>.</returns>
    private string ProcessButtonCallout(VButton button)
    {
        if (currentTab is null)
        {
            return "";
        }

        var field = currentTab.GetField(button.GetColumnName());
        return field is null ? "" : currentTab.ProcessCallout(field);
    }

    /// <summary>
    /// Creates a new record (Java <c>cmd_new</c>).
    /// </summary>
    /// <param name="copy">whether the current record is copied.</param>
    private void CmdNew(bool copy)
    {
        Log.Config("copy=" + copy);
        if (currentTab is null)
        {
            return;
        }

        if (!currentTab.IsInsertRecord())
        {
            Log.Warning("Insert Record disabled for Tab");
            return;
        }

        StopEditor(true);
        AcceptEditorChanges();

        //	BF [ 2799362 ] attempt to save if the save action is enabled.
        if (IsActionEnabled(SaveAction))
        {
            //	Automatic save.
            if (IsAutoCommit(ctx))
            {
                if (!CmdSave(true))
                {
                    return;
                }
            }
            //	Explicitly ask when changing tabs.
            else if (Ask(GetWindowNo(), this, "SaveChanges?", currentTab.GetCommitWarning()))
            {	//	yes we want to save
                if (!CmdSave(true))
                {
                    return;
                }
            }
            else	//	Don't save
            {
                currentTab.DataIgnore();
            }
        }

        if (copy && currentTab.GetCurrentRow() < 0)
        {
            copy = false;
        }

        _ = currentTab.DataNew(copy);
        DynamicDisplay(0);
    }

    /// <summary>Confirms and deletes the current record (Java <c>cmd_delete</c>).</summary>
    private void CmdDelete()
    {
        if (currentTab is null || currentTab.IsReadOnly())
        {
            return;
        }

        var selection = GetSelectedRowIndices();

        if (selection.Length <= 1)
        {
            var keyID = currentTab.GetRecord_ID();
            if (Ask(GetWindowNo(), this, "DeleteRecord?", null))
            {
                if (currentTab.DataDelete())
                {
                    RowChanged(false, keyID);
                    DynamicDisplay(0);
                }
            }
        }
        else
        {
            //	FR [ 564 ]: delete only the selection.
            CmdDeleteSelection([.. selection]);
        }
    }

    /// <summary>Shows the list to select one or more records to delete (Java <c>cmd_deleteSelection</c>).</summary>
    private void CmdDeleteSelection() => CmdDeleteSelection(null);

    /// <summary>Shows the list to select one or more records to delete (Java <c>cmd_deleteSelection(List)</c>).</summary>
    /// <param name="selectionIndex">the preselected rows, or <see langword="null"/>.</param>
    private void CmdDeleteSelection(List<int>? selectionIndex)
    {
        if (currentTab is null || currentTab.IsReadOnly())
        {
            return;
        }

        var dSelection = new DeleteSelection(FindForm(), currentTab, selectionIndex);
        dSelection.ShowDialog();
        //	Verify selection.
        if (dSelection.IsOkPressed())
        {
            Log.Fine("ok");
            var indices = dSelection.GetSelection() ?? [];
            var offset = 0;
            foreach (var index in indices)
            {
                _ = currentTab.Navigate(index - offset);
                var keyID = currentTab.GetRecord_ID();
                if (currentTab.DataDelete())
                {
                    RowChanged(false, keyID);
                    offset++;
                }
            }

            //	Refresh.
            DynamicDisplay(0);
        }
        else
        {
            Log.Fine("cancel");
        }
    }

    /// <summary>
    /// Saves the current record if required (Java <c>cmd_save</c>): asks for confirmation when the tab has a commit
    /// warning, saves through the tab, reports the last error and refreshes the display.
    /// </summary>
    /// <param name="manualCmd">whether the save was invoked manually (i.e. forced).</param>
    /// <returns><see langword="true"/> when saved.</returns>
    public bool CmdSave(bool manualCmd)
    {
        if (currentAPanelTab is not null)
        {
            manualCmd = false;
        }

        Log.Config("Manual=" + manualCmd);
        m_errorDisplayed = false;
        StopEditor(true);
        AcceptEditorChanges();
        //	Was changed.
        var wasChanged = IsActionEnabled(SaveAction);
        //
        if (currentAPanelTab is not null)
        {
            currentAPanelTab.SaveData();
            SetActionEnabled(SaveAction, false);	//	set explicitly
        }

        if (currentTab is null)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(currentTab.GetCommitWarning()) && currentTab.NeedSave(true, false))
        {
            if (!Ask(GetWindowNo(), this, "SaveChanges?", currentTab.GetCommitWarning()))
            {
                return false;
            }
        }

        //	Manually initiated.
        var retValue = currentTab.DataSave(manualCmd);
        //	If there is no previous error.
        if (manualCmd && !retValue && !m_errorDisplayed)
        {
            ShowLastError();
        }

        if (retValue)
        {
            RowChanged(true, currentTab.GetRecord_ID());
        }

        if (manualCmd)
        {
            DynamicDisplay(0);
            if (!isNested && m_window is not null)
            {
                m_window.Text = GetTitle();
            }
        }

        //	BEGIN - [FR 1953734].
        if (m_curGC is not null && m_curGC.IsDetailGrid() && retValue)
        {
            m_curGC.GetGCParent()?.RefreshMTab(m_curGC);
        }
        //	END - [FR 1953734].
        //	Add to recent item.
        if (wasChanged)
        {
            AddToRecentItems();
        }

        return retValue;
    }

    /// <summary>Shows the last error of the logger in a dialog and on the status line (Java <c>showLastError</c>).</summary>
    private void ShowLastError()
    {
        //	Java: CLogger.retrieveErrorString(null) - the ported helper takes a non-null default, so the error is read the
        //	same way the Java helper reads it.
        var msg = CLogger.RetrieveError()?.Name;
        if (!string.IsNullOrEmpty(msg))
        {
            Error(GetWindowNo(), this, null, msg);
        }
        else
        {
            Error(GetWindowNo(), this, "SaveIgnored", null);
        }

        SetStatusLine(Msg.GetMsg(ctx, "SaveIgnored"), true);
    }

    /// <summary>Ignores the changes of the current record (Java <c>cmd_ignore</c>).</summary>
    private void CmdIgnore()
    {
        StopEditor(false);
        //	Ignore changes in APanelTab (e.g. VSortTab) - teo_sarca [ 1705429 ].
        currentAPanelTab?.LoadData();
        currentTab?.DataIgnore();
        DynamicDisplay(0);
    }

    /// <summary>Refreshes the current tab (Java <c>cmd_refresh</c>).</summary>
    private void CmdRefresh()
    {
        _ = CmdSave(false);
        currentTab?.DataRefreshAll();
        DynamicDisplay(0);
    }

    /// <summary>Prints the standard report of the tab (Java <c>cmd_report</c>).</summary>
    private void CmdReport()
    {
        Log.Info("");
        if (currentTab is null)
        {
            return;
        }

        if (!MRole.GetDefault().CanReportTable(currentTab.GetAD_Table_ID()))
        {
            Error(GetWindowNo(), this, "AccessCannotReport", null);
            return;
        }

        _ = CmdSave(false);

        //	Query.
        var query = new MQuery(currentTab.GetTableName());
        //	Link for detail records.
        var queryColumn = currentTab.GetLinkColumnName();
        //	Current row otherwise.
        if (queryColumn.Length == 0)
        {
            queryColumn = currentTab.GetKeyColumnName();
        }

        //	Find display.
        string? infoName = null;
        string? infoDisplay = null;
        for (var i = 0; i < currentTab.GetFieldCount(); i++)
        {
            var field = currentTab.GetField(i);
            if (field is null)
            {
                continue;
            }

            if (field.IsKey())
            {
                infoName = field.GetHeader();
            }

            if ((field.GetColumnName() == "Name" || field.GetColumnName() == "DocumentNo") && field.GetValue() is { } value)
            {
                infoDisplay = value.ToString();
            }

            if (infoName is not null && infoDisplay is not null)
            {
                break;
            }
        }

        if (queryColumn.Length != 0)
        {
            if (queryColumn.EndsWith("_ID", StringComparison.Ordinal))
            {
                query.AddRestriction(queryColumn, MQuery.EQUAL,
                    GetContextAsInt(ctx, m_curWindowNo, queryColumn), infoName, infoDisplay);
            }
            else
            {
                query.AddRestriction(queryColumn, MQuery.EQUAL,
                    Env.GetContext(ctx, m_curWindowNo, queryColumn), infoName, infoDisplay);
            }
        }

        _ = new AReport(currentTab.GetAD_Table_ID(), aReport.GetButton(), query, this, m_curWindowNo,
            currentTab.GetWhereExtended());
    }

    /// <summary>Opens the Zoom-Across menu of the current record (Java <c>cmd_zoomAcross</c>).</summary>
    private void CmdZoomAcross()
    {
        if (currentTab is null)
        {
            return;
        }

        var record_ID = currentTab.GetRecord_ID();
        Log.Info("ID=" + record_ID);
        if (record_ID <= 0)
        {
            return;
        }

        //	Query.
        var query = new MQuery();
        //	Current row.
        var link = currentTab.GetKeyColumnName();
        //	Link for detail records.
        if (link.Length == 0)
        {
            link = currentTab.GetLinkColumnName();
        }

        if (link.Length != 0)
        {
            if (link.EndsWith("_ID", StringComparison.Ordinal))
            {
                query.AddRestriction(link, MQuery.EQUAL, GetContextAsInt(ctx, m_curWindowNo, link));
            }
            else
            {
                query.AddRestriction(link, MQuery.EQUAL, Env.GetContext(ctx, m_curWindowNo, link));
            }
        }

        _ = new AZoomAcross(aZoomAcross.GetButton()!, currentTab.GetTableName() ?? "",
            currentTab.GetAD_Window_ID(), query);
    }

    /// <summary>Opens/views the request of the current record (Java <c>cmd_request</c>).</summary>
    private void CmdRequest()
    {
        if (currentTab is null)
        {
            return;
        }

        var record_ID = currentTab.GetRecord_ID();
        Log.Info("ID=" + record_ID);
        if (record_ID <= 0)
        {
            return;
        }

        var AD_Table_ID = currentTab.GetAD_Table_ID();
        var C_BPartner_ID = 0;
        if (currentTab.GetValue("C_BPartner_ID") is { } bPartner_ID)
        {
            C_BPartner_ID = bPartner_ID is int partnerId ? partnerId : 0;
        }

        _ = new ARequest(aRequest.GetButton()!, AD_Table_ID, record_ID, C_BPartner_ID);
    }

    /// <summary>Opens/views the archive of the current record (Java <c>cmd_archive</c>).</summary>
    private void CmdArchive()
    {
        if (currentTab is null)
        {
            return;
        }

        var record_ID = currentTab.GetRecord_ID();
        Log.Info("ID=" + record_ID);
        if (record_ID <= 0)
        {
            return;
        }

        var AD_Table_ID = currentTab.GetAD_Table_ID();
        _ = new AArchive(aArchive.GetButton()!, AD_Table_ID, record_ID);
    }

    /// <summary>Prints the specific report, or the default report (Java <c>cmd_print()</c>).</summary>
    private void CmdPrint() => CmdPrint(false);

    /// <summary>Prints the specific report, or the default report (Java <c>cmd_print(boolean)</c>).</summary>
    /// <param name="printPreview">whether a preview is requested.</param>
    private void CmdPrint(bool printPreview)
    {
        if (currentTab is null)
        {
            return;
        }

        //	Get the process defined for this tab.
        var AD_Process_ID = currentTab.GetAD_Process_ID();
        Log.Info("ID=" + AD_Process_ID);

        //	No report defined.
        if (AD_Process_ID == 0)
        {
            CmdReport();
            return;
        }

        _ = CmdSave(false);
        //
        var table_ID = currentTab.GetAD_Table_ID();
        var record_ID = currentTab.GetRecord_ID();
        var pi = new ProcessInfo(GetTitle(), AD_Process_ID, table_ID, record_ID);
        pi.SetAD_User_ID(Env.GetAD_User_ID(ctx));
        pi.SetAD_Client_ID(Env.GetAD_Client_ID(ctx));
        pi.SetPrintPreview(printPreview);

        _ = ProcessCtl.Process(this, m_curWindowNo, pi, null);	//	calls LockUI, UnlockUI
        m_statusBar.SetStatusLine(pi.GetSummary(), pi.IsError());
    }

    /// <summary>Find - sets the query (Java <c>cmd_find</c>).</summary>
    private void CmdFind()
    {
        if (currentTab is null)
        {
            return;
        }

        _ = CmdSave(false);
        //	The ported ASearch accepts a null controller (only its re-query path needs one), which is the window case here.
        _ = new ASearch(aFind, FindForm(), m_curWindowNo, m_curGC!, currentTab, m_onlyCurrentDays);
    }

    /// <summary>Opens the attachment dialog of the current record (Java <c>cmd_attachment</c>).</summary>
    private void CmdAttachment()
    {
        if (currentTab is null)
        {
            return;
        }

        var record_ID = currentTab.GetRecord_ID();
        Log.Info("Record_ID=" + record_ID);
        if (record_ID == -1)	//	No key
        {
            SetActionEnabled(aAttachment, false);
            return;
        }

        _ = new Attachment(FindForm(), m_curWindowNo,
            currentTab.GetAD_AttachmentID(), currentTab.GetAD_Table_ID(), record_ID, null);
        //
        currentTab.LoadAttachments();	//	reload
        aAttachment.SetPressed(currentTab.HasAttachment());
    }

    /// <summary>Opens the chat of the current record (Java <c>cmd_chat</c>).</summary>
    private void CmdChat()
    {
        if (currentTab is null)
        {
            return;
        }

        var record_ID = currentTab.GetRecord_ID();
        Log.Info("Record_ID=" + record_ID);
        if (record_ID == -1)	//	No key
        {
            SetActionEnabled(aChat, false);
            return;
        }

        //	Find display.
        string? infoName = null;
        string? infoDisplay = null;
        for (var i = 0; i < currentTab.GetFieldCount(); i++)
        {
            var field = currentTab.GetField(i);
            if (field is null)
            {
                continue;
            }

            if (field.IsKey())
            {
                infoName = field.GetHeader();
            }

            if ((field.GetColumnName() == "Name" || field.GetColumnName() == "DocumentNo") && field.GetValue() is { } value)
            {
                infoDisplay = value.ToString();
            }

            if (infoName is not null && infoDisplay is not null)
            {
                break;
            }
        }

        var description = infoName + ": " + infoDisplay;
        //
        _ = new AChat(FindForm(), m_curWindowNo,
            currentTab.GetCM_ChatID(), currentTab.GetAD_Table_ID(), record_ID,
            description, null);
        //
        currentTab.LoadChats();	//	reload
        aChat.SetPressed(currentTab.HasChat());
    }

    /// <summary>Locks/unlocks the current record, or opens the record access dialog with Ctrl (Java <c>cmd_lock</c>).</summary>
    private void CmdLock()
    {
        Log.Info("Modifiers=" + m_lastModifiers);
        if (!m_isPersonalLock || currentTab is null)
        {
            return;
        }

        var record_ID = currentTab.GetRecord_ID();
        if (record_ID == -1)	//	No key
        {
            return;
        }

        //	Control pressed.
        if ((m_lastModifiers & Keys.Control) != 0)
        {
            _ = new RecordAccessDialog(FindForm(), currentTab.GetAD_Table_ID(), record_ID);
        }
        else
        {
            currentTab.Lock(Env.GetCtx(), record_ID, IsActionPressed(LockAction));
            currentTab.LoadAttachments();	//	reload
        }

        LockAction?.SetPressed(currentTab.IsLocked());
    }

    /// <summary>Toggles the history (only-current-days) filter (Java <c>cmd_history</c>).</summary>
    private void CmdHistory()
    {
        Log.Info("");
        if (currentTab is null || !(m_mainWindow?.IsTransaction() ?? false))
        {
            return;
        }

        if (currentTab.NeedSave(true, true) && !CmdSave(false))
        {
            return;
        }

        var point = new Point(0, aHistory.GetButton()?.Height ?? 0);
        var ocd = new VOnlyCurrentDays(FindForm(), point);
        if (!ocd.IsCancel())
        {
            m_onlyCurrentDays = ocd.GetCurrentDays();
            if (m_onlyCurrentDays == 1)	//	Day
            {
                m_onlyCurrentRows = true;
                m_onlyCurrentDays = 0;	//	no Created restriction
            }
            else
            {
                m_onlyCurrentRows = false;
            }

            //
            currentTab.SetQuery(null);	//	reset previous queries
            var role = MRole.GetDefault();
            var maxRows = role.MaxQueryRecords;
            //
            Log.Config("OnlyCurrent=" + m_onlyCurrentRows
                + ", Days=" + m_onlyCurrentDays
                + ", MaxRows=" + maxRows);
            QueryCurrentTab(m_onlyCurrentRows, m_onlyCurrentDays, maxRows);	//	auto-size
        }
        //	Restore the history button's pressed status.
        else if (IsFirstTab())
        {
            aHistory.SetPressed(!currentTab.IsOnlyCurrentRows());
        }
    }

    /// <summary>Shows the help of the window (Java <c>cmd_help</c>).</summary>
    private void CmdHelp()
    {
        Log.Info("");
        if (m_mainWindow is null)
        {
            return;
        }

        var hlp = new Help(FindForm(), GetTitle(), m_mainWindow);
        hlp.Show();
    }

    /// <summary>Closes this window after saving; optionally asks to exit the application (Java <c>cmd_end</c>).</summary>
    /// <param name="exit">whether to ask the user to exit the application.</param>
    private void CmdEnd(bool exit)
    {
        var exitSystem = false;
        if (!CmdSave(false))
        {
            return;
        }

        if (exit && Ask(GetWindowNo(), this, "ExitApplication?", null))
        {
            exitSystem = true;
        }

        //	Java: Env.getFrame(this).dispose() - calls this dispose.
        CloseHost();

        if (exitSystem)
        {
            AEnv.Exit(0);
        }
    }

    /// <summary>
    /// Closes the frame that hosts the panel (Java <c>Env.getFrame(this).dispose()</c>): the owning <see cref="AWindow"/>,
    /// or - because the port hosts application windows as documents of the main menu - the document tab of the panel.
    /// </summary>
    private void CloseHost()
    {
        if (Parent is TabPage hostPage)
        {
            if (hostPage.Parent is TabControl documents)
            {
                documents.TabPages.Remove(hostPage);
            }

            hostPage.Dispose();
            AEnv.GetAMenu()?.ShowAllDocuments();
            return;
        }

        FindForm()?.Dispose();
    }

    /// <summary>Sets the window size in the dictionary (Java <c>cmd_winSize</c>).</summary>
    private void CmdWinSize()
    {
        if (currentTab is null)
        {
            return;
        }

        var size = Size;
        //	Java sets the preferred size to null and packs the ancestor frame; a WinForms frame is sized by the user and the
        //	panel is docked, so a refused size only clears the stored one (the (0,0) Java stores) and re-lays out the frame.
        if (!Ask(GetWindowNo(), this, "WinSizeSet", "x=" + size.Width + " - y=" + size.Height))
        {
            MinimumSize = Size.Empty;
            size = Size.Empty;
            FindForm()?.PerformLayout();
        }

        //
        var win = new MWindow(ctx, currentTab.GetAD_Window_ID(), null);
        win.SetWindowSize(size.Width, size.Height);
        win.SaveEx();
    }

    /// <summary>Exports the current tab (Java <c>cmd_export</c>).</summary>
    private void CmdExport() => _ = new AExport(this);

    /// <summary>Navigates to the next enabled detail tab (Java <c>cmd_detail</c>).</summary>
    private void CmdDetail()
    {
        if (m_curWinTab is null)
        {
            return;
        }

        var index = m_curWinTab.SelectedIndex;
        if (index == m_curWinTab.TabPages.Count - 1)
        {
            return;
        }

        //	hengsin, bug [ 1637763 ]: skip the disabled tabs.
        RemoveGridEditor();
        AcceptEditorChanges();
        index++;
        while (index < m_curWinTab.TabPages.Count)
        {
            if (m_curWinTab.IsEnabledAt(index))
            {
                m_curWinTab.SetSelectedIndex(index);
                break;
            }

            index++;
        }
    }

    /// <summary>Navigates to the previous enabled parent tab (Java <c>cmd_parent</c>).</summary>
    private void CmdParent()
    {
        if (m_curWinTab is null)
        {
            return;
        }

        var index = m_curWinTab.SelectedIndex;
        if (index == 0)
        {
            return;
        }

        //	hengsin, bug [ 1637763 ]: skip the disabled tabs.
        RemoveGridEditor();
        AcceptEditorChanges();
        index--;
        while (index >= 0)
        {
            if (m_curWinTab.IsEnabledAt(index))
            {
                m_curWinTab.SetSelectedIndex(index);
                break;
            }

            index--;
        }
    }

    /// <summary>
    /// Starts a button process (Java <c>actionButton</c>): zoom, payment rule, document action, create-from, posting or
    /// process/form/browse start, after saving the tab and the included tabs.
    /// </summary>
    /// <param name="vButton">the button that was pressed.</param>
    protected void ActionButton(VButton vButton)
    {
        Log.Info(vButton.ToString());
        if (currentTab is null)
        {
            return;
        }

        if (currentTab.HasChangedCurrentTabAndParents())
        {
            var msg = CLogger.RetrieveErrorString("Please ReQuery Window");
            Error(GetWindowNo(), this, null, msg);
            return;
        }

        var startWOasking = false;
        var col = vButton.GetColumnName();

        //	Zoom.
        if (col == "Record_ID")
        {
            var AD_Table_ID = GetContextAsInt(ctx, m_curWindowNo, "AD_Table_ID");
            var Record_ID = GetContextAsInt(ctx, m_curWindowNo, "Record_ID");
            ZoomRecord(AD_Table_ID, Record_ID);
            return;
        }	//	Zoom

        //	Save first.
        if (currentTab.NeedSave(true, false))
        {
            if (!CmdSave(true))
            {
                return;
            }
        }

        //	Save the included tabs if necessary - teo_sarca BF [ 2876892 ].
        foreach (var includedTab in currentTab.GetIncludedTabs())
        {
            if (includedTab.NeedSave(true, false) && !includedTab.DataSave(true))
            {
                return;
            }
        }

        //
        var table_ID = currentTab.GetAD_Table_ID();
        //	Record_ID.
        var record_ID = currentTab.GetRecord_ID();
        //	Record_ID - language handling.
        if (record_ID == -1 && currentTab.GetKeyColumnName() == "AD_Language")
        {
            record_ID = GetContextAsInt(ctx, m_curWindowNo, "AD_Language_ID");
        }

        //	Record_ID - change log id.
        if (record_ID == -1 && (vButton.GetProcess_ID() == 306 || vButton.GetProcess_ID() == 307))
        {
            if (currentTab.GetValue("AD_ChangeLog_ID") is int changeLogId)
            {
                record_ID = changeLogId;
            }
        }

        //	Ensure it is saved.
        if (record_ID == -1 && currentTab.GetKeyColumnName().EndsWith("_ID", StringComparison.Ordinal))
        {
            Error(GetWindowNo(), this, "SaveErrorRowNotFound", null);
            return;
        }

        var isProcessMandatory = false;
        MProcess? process = null;
        if (vButton.GetProcess_ID() != 0)
        {
            process = MProcess.Get(ctx, vButton.GetProcess_ID());
        }

        //	Pop up payment rules.
        if (col == "PaymentRule")
        {
            var vp = new VPayment(m_curWindowNo, currentTab, vButton);
            if (vp.IsInitOK())	//	may not be allowed
            {
                vp.ShowDialog();
            }

            vp.Dispose();
            if (vp.NeedSave())
            {
                _ = CmdSave(false);
                CmdRefresh();
            }
        }	//	PaymentRule
        //	Pop up the document action (workflow).
        else if (col == "DocAction"
                 || (col == "StartProcess" && process is not null && process.AD_Workflow_ID != 0))
        {
            isProcessMandatory = true;
            var vda = new VDocAction(m_curWindowNo, currentTab, vButton, record_ID);
            //	Something to select from?
            if (vda.GetNumberOfOptions() == 0)
            {
                vda.Dispose();
                Log.Info("DocAction - No Options");
                return;
            }

            vda.ShowDialog();
            if (!vda.IsStartProcess())
            {
                vda.Dispose();
                return;
            }

            startWOasking = true;
            vda.Dispose();
        }	//	DocAction
        //	Pop up Create From.
        else if (col == "CreateFrom")
        {
            //	Run the form only if the button has no process defined - teo_sarca [ 1974354 ].
            if (vButton.GetProcess_ID() <= 0)
            {
                //	The ported ICreateFrom is marked [Obsolete] (Java deprecated it too); the branch is kept because the
                //	Java method is reachable and VCreateFromFactory is ported.
#pragma warning disable CS0618
                var cf = VCreateFromFactory.Create(currentTab);
#pragma warning restore CS0618
                if (cf is not null)
                {
#pragma warning disable CS0618
                    if (cf.IsInitOK())
                    {
                        cf.ShowWindow();
                        cf.CloseWindow();
                        currentTab.DataRefresh();
                    }
                    else
                    {
                        cf.CloseWindow();
                    }
#pragma warning restore CS0618
                    return;
                }

                //	else may start process
            }
        }	//	CreateFrom
        //	Posting.
        else if (col == "Posted" && MRole.GetDefault().IsShowAcct == "Y")
        {
            //	Check doc status.
            var processed = Env.GetContext(ctx, m_curWindowNo, "Processed");
            if (processed != "Y")
            {
                var docStatus = Env.GetContext(ctx, m_curWindowNo, "DocStatus");
                if (docStatus == DocAction.STATUS_Completed
                    || docStatus == DocAction.STATUS_Closed
                    || docStatus == DocAction.STATUS_Reversed
                    || docStatus == DocAction.STATUS_Voided)
                {
                    //	Nothing to do: the document may be posted.
                }
                else
                {
                    Error(GetWindowNo(), this, "PostDocNotComplete", null);
                    return;
                }
            }

            //	Try to get table and record id from the context data (e.g. for the unposted view), otherwise the current
            //	table/record.
            var tableId = GetContextAsInt(ctx, m_curWindowNo, "AD_Table_ID", true);
            var recordId = GetContextAsInt(ctx, m_curWindowNo, "Record_ID", true);
            if (tableId == 0 || recordId == 0)
            {
                tableId = currentTab.GetAD_Table_ID();
                recordId = currentTab.GetRecord_ID();
            }

            //	Check post status.
            var ps = currentTab.GetValue("Posted");
            if (ps is not null && ps.ToString() == "Y")
            {
                _ = new AcctViewer(GetContextAsInt(ctx, m_curWindowNo, "AD_Client_ID"), tableId, recordId);
            }
            else if (Ask(GetWindowNo(), this, "PostImmediate?", null))
            {
                var force = ps is not null && ps.ToString() != "N";	//	force when problems
                var error = PostImmediate(m_curWindowNo, Env.GetAD_Client_ID(ctx), tableId, recordId, force);
                if (error is not null)
                {
                    Error(GetWindowNo(), this, "PostingError-N", error);
                }

                CmdRefresh();
            }

            return;
        }	//	Posted

        /*
         *  Start process ----
         *  or invoke user form.
         */
        Log.Config("Process_ID=" + vButton.GetProcess_ID() + ", Record_ID=" + record_ID);
        if (vButton.GetProcess_ID() == 0)
        {
            if (isProcessMandatory)
            {
                Error(GetWindowNo(), this, null, Msg.ParseTranslation(ctx, "@NotFound@ @AD_Process_ID@"));
            }

            return;
        }

        //	Save the item changed.
        if (currentTab.NeedSave(true, false))
        {
            if (!CmdSave(true))
            {
                return;
            }
        }

        //	Validate access.
        if (process is null)
        {
            return;
        }

        var role = MRole.GetDefault(ctx, false);
        var accessRW = role.CheckProcessAccess(process.AD_Process_ID);
        if (accessRW is null || !accessRW.Value)
        {
            Error(GetWindowNo(), this, null, Msg.ParseTranslation(ctx, "@AccessCannotProcess@"));
            return;
        }

        //
        var form_ID = process.AD_Form_ID;
        if (form_ID != 0)
        {
            if (currentTab.NeedSave(true, false))
            {
                if (!CmdSave(true))
                {
                    return;
                }
            }

            //	Yamel Senih FR [ 114 ] 2015-11-23: create-from support through a form dialog.
            var ff = new Forms.FormFrame(GetWindowNo());
            var title = vButton.GetDescription();
            if (string.IsNullOrEmpty(title))
            {
                title = vButton.GetName();
            }

            var pi = new ProcessInfo(title, vButton.GetProcess_ID(), table_ID, record_ID);
            pi.SetAD_User_ID(Env.GetAD_User_ID(ctx));
            pi.SetAD_Client_ID(Env.GetAD_Client_ID(ctx));
            ff.SetProcessInfo(pi);
            _ = ff.OpenForm(form_ID);
            ff.Pack();
            if (ff.GetWindow() is { } formWindow)
            {
                AEnv.ShowCenterScreen(formWindow);
            }

            //	Refresh.
            currentTab.DataRefresh();
            return;
        }

        var browse_ID = process.AD_Browse_ID;
        if (browse_ID != 0)
        {
            if (currentTab.NeedSave(true, false))
            {
                if (!CmdSave(true))
                {
                    return;
                }
            }

            var title = vButton.GetDescription();
            if (string.IsNullOrEmpty(title))
            {
                title = vButton.GetName();
            }

            var pi = new ProcessInfo(title, vButton.GetProcess_ID(), table_ID, record_ID);
            pi.SetAD_User_ID(Env.GetAD_User_ID(ctx));
            pi.SetAD_Client_ID(Env.GetAD_Client_ID(ctx));
            var ff = new Forms.FormFrame(GetWindowNo());
            ff.SetProcessInfo(pi);
            var browse = new MBrowse(ctx, browse_ID, null);
            _ = new VBrowser(ff, true, GetWindowNo(), "", browse, "", true, "", Env.IsSOTrx(ctx));
            ff.Pack();
            if (ff.GetWindow() is { } browseWindow)
            {
                AEnv.ShowCenterScreen(browseWindow);
            }

            //	Refresh.
            currentTab.DataRefresh();
            return;
        }
        else
        {
            var dialog = new ProcessModalDialog(ctx, FindForm(), Env.GetHeader(ctx, m_curWindowNo),
                this, m_curWindowNo, vButton.GetProcess_ID(), table_ID,
                record_ID, startWOasking);
            //	FR [ 265 ] / BR [ 323 ].
            if (!startWOasking && !dialog.IsAutoStart())
            {
                dialog.Validate();
                dialog.ValidateScreen();
                dialog.PerformLayout();
                AEnv.ShowCenterScreen(dialog);
            }
        }
    }

    /// <summary>The selected row indices of the current grid, sorted (Java <c>table.getSelectedRows()</c>).</summary>
    /// <returns>the indices.</returns>
    private int[] GetSelectedRowIndices()
    {
        var grid = GetCurrentGrid();
        if (grid is null)
        {
            return [];
        }

        var rows = new int[grid.SelectedRows.Count];
        for (var i = 0; i < rows.Length; i++)
        {
            rows[i] = grid.SelectedRows[i].Index;
        }

        Array.Sort(rows);
        return rows;
    }

    /// <summary>The sort column index of the current grid, or -1 (Java <c>table.getSortColumn()</c>).</summary>
    /// <returns>the column index.</returns>
    private int GetSortColumn() => GetCurrentGrid()?.SortedColumn?.Index ?? -1;

    /// <summary>Whether the current grid is sorted ascending (Java <c>table.isSortAscending()</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsSortAscending() => GetCurrentGrid()?.SortOrder != SortOrder.Descending;

    /// <summary>
    /// The current grid (Java <c>m_curGC.getTable()</c>): the nested controller's table, or the page of the selected tab
    /// when the window has no controller.
    /// </summary>
    /// <returns>the grid, or <see langword="null"/>.</returns>
    private VTable? GetCurrentGrid()
    {
        if (m_curGC?.GetTable() is { } controllerTable)
        {
            return controllerTable;
        }

        return (m_curWinTab as VTabbedPane)?.GetSelectedComponent() as VTable;
    }

    /// <summary>Removes the cell editor of the grid (Java <c>table.removeEditor()</c>; WinForms ends the edit).</summary>
    private void RemoveGridEditor() => GetCurrentGrid()?.EndEdit();

    /// <summary>
    /// Stops the cell editor (Java <c>GridController.stopEditor</c>); the window keeps the same behaviour on the grid
    /// itself, because it has no controller (see the <see cref="APanel"/> remarks).
    /// </summary>
    /// <param name="saveValue">whether the edited value is committed.</param>
    private void StopEditor(bool saveValue)
    {
        if (m_curGC is not null)
        {
            m_curGC.StopEditor(saveValue);
            return;
        }

        var grid = GetCurrentGrid();
        if (grid is null)
        {
            return;
        }

        if (saveValue)
        {
            grid.EndEdit();
        }
        else
        {
            _ = grid.CancelEdit();
        }
    }

    /// <summary>Accepts the editor changes (Java <c>GridController.acceptEditorChanges</c>).</summary>
    private void AcceptEditorChanges()
    {
        if (m_curGC is not null)
        {
            m_curGC.AcceptEditorChanges();
            return;
        }

        GetCurrentGrid()?.EndEdit();
    }

    /// <summary>
    /// Re-applies the display logic of the tab (Java <c>GridController.dynamicDisplay(col)</c>); the window refreshes the
    /// visible page of the pane instead, see the <see cref="APanel"/> remarks.
    /// </summary>
    /// <param name="col">the changed column, or 0.</param>
    private void DynamicDisplay(int col)
    {
        if (m_curGC is not null)
        {
            m_curGC.DynamicDisplay(col);
            return;
        }

        m_tabPanel?.DataRefresh();
    }

    /// <summary>Queries the current tab (Java <c>GridController.query(…)</c>).</summary>
    /// <param name="onlyCurrentRows">the only-current-rows flag.</param>
    /// <param name="onlyCurrentDays">the only-current-days filter.</param>
    /// <param name="maxRows">the maximum rows.</param>
    private void QueryCurrentTab(bool onlyCurrentRows, int onlyCurrentDays, int maxRows)
    {
        if (m_curGC is not null)
        {
            m_curGC.Query(onlyCurrentRows, onlyCurrentDays, maxRows);
            return;
        }

        currentTab?.Query(onlyCurrentRows, onlyCurrentDays, maxRows);
        m_tabPanel?.DataRefresh();
    }

    /// <summary>Whether the current tab is shown in single-row mode (Java <c>GridController.isSingleRow</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsSingleRow()
    {
        if (m_curGC is not null)
        {
            return m_curGC.IsSingleRow();
        }

        return currentTab?.IsSingleRow() ?? false;
    }

    /// <summary>
    /// Switches between the single-row form and the multi-row grid (Java <c>GridController.switchRowPresentation</c>).
    /// </summary>
    /// <remarks>
    /// Java swapped the panel/table inside the tab in place. The ported <see cref="VTabbedPane"/> builds the content of a
    /// page when the page becomes visible, so the port toggles the tab's single-row flag and re-selects the page (through
    /// a neighbouring page) to make the pane build the other presentation. That intermediate selection runs the normal
    /// tab-change handling, which saves a pending change the way a real tab switch does.
    /// </remarks>
    private void SwitchRowPresentation()
    {
        if (m_curGC is not null)
        {
            m_curGC.SwitchRowPresentation();
            return;
        }

        if (currentTab is not { } tab)
        {
            return;
        }

        tab.SetSingleRow(!tab.IsSingleRow());
        if (m_curWinTab is not null && m_curWinTab.TabPages.Count > 1)
        {
            var index = m_curWinTab.SelectedIndex;
            var other = index == 0 ? 1 : 0;
            m_curWinTab.SelectedIndex = other;
            m_curWinTab.SelectedIndex = index;
        }
        else
        {
            m_tabPanel?.DataRefresh();
        }
    }

    /// <summary>Notifies the controller that the record changed (Java <c>GridController.rowChanged</c>).</summary>
    /// <param name="save">whether the change was saved.</param>
    /// <param name="keyID">the record key.</param>
    private void RowChanged(bool save, int keyID) => m_curGC?.RowChanged(save, keyID);

    /// <summary>
    /// Zooms to a record (the private copy of <c>AEnv.zoom(AD_Table_ID, Record_ID)</c>, not ported): reads the table name
    /// and window ids from <c>AD_Table</c>, chooses the PO window for a non-SO document and opens the window on the
    /// record.
    /// </summary>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="Record_ID">the record id.</param>
    private void ZoomRecord(int AD_Table_ID, int Record_ID)
    {
        string? tableName = null;
        var adWindowId = 0;
        var poWindowId = 0;
        const string sql = "SELECT TableName, AD_Window_ID, PO_Window_ID FROM AD_Table WHERE AD_Table_ID=?";
        try
        {
            tableName = DB.GetSQLValueStringEx(null, sql, AD_Table_ID);
            adWindowId = DB.GetSQLValueEx(null, "SELECT AD_Window_ID FROM AD_Table WHERE AD_Table_ID=?", AD_Table_ID);
            poWindowId = DB.GetSQLValueEx(null, "SELECT PO_Window_ID FROM AD_Table WHERE AD_Table_ID=?", AD_Table_ID);
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, sql, exception);
        }

        //	Nothing to zoom to.
        if (tableName is null || adWindowId == 0)
        {
            return;
        }

        //	PO zoom?
        var isSOTrx = true;
        if (poWindowId != 0)
        {
            isSOTrx = IsSOTrxRecord(tableName, tableName + "_ID=" + Record_ID);
            if (!isSOTrx)
            {
                adWindowId = poWindowId;
            }
        }

        Log.Config(tableName + " - Record_ID=" + Record_ID + " (IsSOTrx=" + isSOTrx + ")");
        var frame = new AWindow();
        if (!frame.InitWindow(adWindowId, MQuery.GetEqualQuery(tableName + "_ID", Record_ID)))
        {
            return;
        }

        AEnv.AddToWindowManager(frame);
        AEnv.ShowCenterScreen(frame);
    }

    /// <summary>
    /// Reads the <c>IsSOTrx</c> flag of a record (the private copy of <c>DB.isSOTrx(TableName, whereClause)</c>, which the
    /// ported <see cref="DB"/> does not declare).
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="whereClause">the where clause.</param>
    /// <returns><see langword="true"/> when the record is a sales document.</returns>
    private static bool IsSOTrxRecord(string tableName, string whereClause)
    {
        try
        {
            return DB.GetSQLValueStringEx(null, "SELECT IsSOTrx FROM " + tableName + " WHERE " + whereClause) == "Y";
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Warning, "IsSOTrx of " + tableName, exception);
            return true;
        }
    }

    /// <summary>The id of the workflow-process window, cached (the private copy of the <c>AEnv</c> state Java exposes
    /// through <c>isWorkflowProcess</c> only).</summary>
    private static int s_workflowWindowID = -1;

    /// <summary>
    /// Starts the workflow-process window (the private copy of <c>AEnv.startWorkflowProcess(AD_Table_ID, Record_ID)</c>,
    /// which is not ported).
    /// </summary>
    /// <param name="AD_Table_ID">the optional table id.</param>
    /// <param name="Record_ID">the optional record id.</param>
    private void StartWorkflowProcess(int AD_Table_ID, int Record_ID)
    {
        var windowId = GetWorkflowWindowID();
        if (windowId == 0)
        {
            return;
        }

        MQuery? query = null;
        if (AD_Table_ID != 0 && Record_ID != 0)
        {
            query = new MQuery("AD_WF_Process");
            query.AddRestriction("AD_Table_ID", MQuery.EQUAL, AD_Table_ID);
            query.AddRestriction("Record_ID", MQuery.EQUAL, Record_ID);
        }

        var frame = new AWindow();
        if (!frame.InitWindow(windowId, query))
        {
            return;
        }

        AEnv.AddToWindowManager(frame);
        AEnv.ShowCenterScreen(frame);
    }

    /// <summary>Resolves and caches the workflow-process window id (Java <c>AEnv.s_workflow_Window_ID</c>).</summary>
    /// <returns>the window id, or 0.</returns>
    private static int GetWorkflowWindowID()
    {
        if (s_workflowWindowID != -1)
        {
            return s_workflowWindowID;
        }

        s_workflowWindowID = 0;
        if (!AEnv.IsWorkflowProcess())
        {
            return s_workflowWindowID;
        }

        var tableId = 645;	//	AD_WF_Process
        if (!MRole.GetDefault().IsTableAccess(tableId, true))	//	RO
        {
            tableId = 644;	//	AD_WF_Activity
        }

        s_workflowWindowID = DB.GetSQLValue(null, "SELECT AD_Window_ID FROM AD_Table WHERE AD_Table_ID=?", tableId);
        if (s_workflowWindowID == 0)
        {
            s_workflowWindowID = 297;	//	fallback, hardcoded as in Java
        }

        return s_workflowWindowID;
    }

    /// <summary>
    /// Posts a record immediately (the private copy of the unported <c>AEnv.postImmediate</c>): the ported
    /// <see cref="DocumentEngine.PostImmediate"/> performs the same posting.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="clientId">the client id.</param>
    /// <param name="tableId">the table id.</param>
    /// <param name="recordId">the record id.</param>
    /// <param name="force">whether to force the posting.</param>
    /// <returns>the error message, or <see langword="null"/>.</returns>
    private static string? PostImmediate(int windowNo, int clientId, int tableId, int recordId, bool force)
    {
        _ = windowNo;
        return DocumentEngine.PostImmediate(Env.GetCtx(), clientId, tableId, recordId, force, null);
    }

    /// <summary>
    /// Enables or disables an action (Java <c>Action.setEnabled</c>): the ported <see cref="AppsAction"/> has no enabled
    /// state, so the action's button and menu item - the two places a Swing action's state showed - are set; disabling the
    /// menu item also disables its shortcut.
    /// </summary>
    /// <param name="action">the action, or <see langword="null"/>.</param>
    /// <param name="enabled">the state.</param>
    private static void SetActionEnabled(AppsAction? action, bool enabled)
    {
        if (action is null)
        {
            return;
        }

        if (action.GetButton() is { } button)
        {
            button.Enabled = enabled;
        }

        if (action.GetMenuItem() is { } menuItem)
        {
            menuItem.Enabled = enabled;
        }
    }

    /// <summary>Whether an action is enabled (the port of Java <c>Action.isEnabled</c>, see <see cref="SetActionEnabled"/>).</summary>
    /// <param name="action">the action, or <see langword="null"/>.</param>
    /// <returns>the state.</returns>
    private static bool IsActionEnabled(AppsAction? action)
    {
        if (action is null)
        {
            return false;
        }

        if (action.GetButton() is { } button)
        {
            return button.Enabled;
        }

        return action.GetMenuItem()?.Enabled ?? false;
    }

    /// <summary>
    /// Whether a toggle action is pressed (Java <c>AbstractButton.isSelected</c>): the ported toggle button is a
    /// <see cref="CheckBox"/>.
    /// </summary>
    /// <param name="action">the action, or <see langword="null"/>.</param>
    /// <returns>the state.</returns>
    private static bool IsActionPressed(AppsAction? action)
    {
        if (action?.GetButton() is CheckBox checkBox)
        {
            return checkBox.Checked;
        }

        return action?.IsPressed() ?? false;
    }

    /// <summary>Composes the text of a four-argument dialog call (Java <c>ADialog.error/info/warn/ask(…, adMessage, info)</c>).</summary>
    /// <param name="adMessage">the message key, or <see langword="null"/>.</param>
    /// <param name="info">the additional info, or <see langword="null"/>.</param>
    /// <returns>the display text.</returns>
    private static string ComposeMessage(string? adMessage, string? info)
    {
        var message = string.IsNullOrEmpty(adMessage) ? "" : Msg.GetMsg(Env.GetCtx(), adMessage);
        if (string.IsNullOrEmpty(info))
        {
            return message;
        }

        return message.Length == 0 ? info : message + Environment.NewLine + info;
    }

    /// <summary>Shows an error with the Java four-argument signature (see <see cref="ComposeMessage"/>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="control">the parent control.</param>
    /// <param name="adMessage">the message key, or <see langword="null"/>.</param>
    /// <param name="info">the additional info, or <see langword="null"/>.</param>
    private static void Error(int windowNo, Control? control, string? adMessage, string? info)
        => ADialog.Error(windowNo, control, ComposeMessage(adMessage, info));

    /// <summary>Shows a warning with the Java four-argument signature (see <see cref="ComposeMessage"/>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="control">the parent control.</param>
    /// <param name="adMessage">the message key, or <see langword="null"/>.</param>
    /// <param name="info">the additional info, or <see langword="null"/>.</param>
    private static void Warn(int windowNo, Control? control, string? adMessage, string? info)
        => ADialog.Warn(windowNo, control, ComposeMessage(adMessage, info));

    /// <summary>Shows an information dialog with the Java four-argument signature (see <see cref="ComposeMessage"/>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="control">the parent control.</param>
    /// <param name="adMessage">the message key, or <see langword="null"/>.</param>
    /// <param name="info">the additional info, or <see langword="null"/>.</param>
    private static void InfoDialog(int windowNo, Control? control, string? adMessage, string? info)
        => ADialog.Info(windowNo, control, ComposeMessage(adMessage, info));

    /// <summary>Asks a question with the Java four-argument signature (see <see cref="ComposeMessage"/>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="control">the parent control.</param>
    /// <param name="adMessage">the message key, or <see langword="null"/>.</param>
    /// <param name="info">the additional info, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the user answered yes.</returns>
    private static bool Ask(int windowNo, Control? control, string? adMessage, string? info)
        => ADialog.Ask(windowNo, control, ComposeMessage(adMessage, info));

    /// <summary>
    /// Reads an integer window context value - the private copy of <c>Env.getContextAsInt(ctx, WindowNo, name)</c>, which
    /// the ported <see cref="Env"/> does not declare.
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the key.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
        => ParseInt(Env.GetContext(ctx, windowNo, context));

    /// <summary>
    /// Reads an integer context value, optionally only the window level - the private copy of
    /// <c>Env.getContextAsInt(ctx, WindowNo, name, onlyWindow)</c>.
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the key.</param>
    /// <param name="onlyWindow">whether only the window level is read.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context, bool onlyWindow)
        => ParseInt(Env.GetContext(ctx, windowNo, context, onlyWindow));

    /// <summary>Parses an integer context value (Java <c>Integer.parseInt</c> with 0 on failure).</summary>
    /// <param name="value">the text.</param>
    /// <returns>the value, or 0.</returns>
    private static int ParseInt(string? value)
        => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;

    /// <summary>
    /// Parses the <c>@variable@</c> tokens of a string against the context (temporary substitute for the unported
    /// <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="value">the string to parse.</param>
    /// <returns>the parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    /// <remarks>
    /// A behaviour-verbatim copy of the helper <c>Find</c> and <c>AcctViewerData</c> carry (Java's overload with
    /// <c>ignoreUnparsable = false</c>, the only variant this class uses), built on the ported
    /// <see cref="Env.GetContext"/> overloads. Delete it once <see cref="Env"/> gains <c>ParseContext</c>.
    /// </remarks>
    private static string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //	jobriant: an odd number of '@' is a mail address.
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();
        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            _ = outStr.Append(inStr[..i]);	//	up to @
            inStr = inStr[(i + 1)..];	//	from first @
            var j = inStr.IndexOf('@');	//	next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
                return "";	//	no second tag
            }

            var token = inStr[..j];
            var ctxInfo = Env.GetContext(ctx, windowNo, token, false);
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token);
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return "";	//	token not found (Java's ignoreUnparsable = false)
            }

            _ = outStr.Append(ctxInfo);
            inStr = inStr[(j + 1)..];	//	from second @
            i = inStr.IndexOf('@');
        }

        _ = outStr.Append(inStr);	//	add the rest of the string
        return outStr.ToString();
    }

    /// <summary>Whether the application is in auto-commit mode (the private copy of the unported <c>Env.isAutoCommit</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <returns><see langword="true"/> when the <c>AutoCommit</c> context value is <c>Y</c>.</returns>
    private static bool IsAutoCommit(IDictionary<string, object?>? ctx) => Env.GetContext(ctx, "AutoCommit") == "Y";

    /// <summary>Sets the auto-commit flag (the private copy of the unported <c>Env.setAutoCommit</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="autoCommit">the flag.</param>
    private static void SetAutoCommit(IDictionary<string, object?>? ctx, int windowNo, bool autoCommit)
        => Env.SetContext(ctx, windowNo, "AutoCommit", autoCommit ? "Y" : "N");

    /// <summary>Whether new records are created automatically (the private copy of the unported <c>Env.isAutoNew</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <returns><see langword="true"/> when the <c>AutoNew</c> context value is <c>Y</c>.</returns>
    private static bool IsAutoNew(IDictionary<string, object?>? ctx) => Env.GetContext(ctx, "AutoNew") == "Y";

    /// <summary>Sets the auto-new flag (the private copy of the unported <c>Env.setAutoNew</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="autoNew">the flag.</param>
    private static void SetAutoNew(IDictionary<string, object?>? ctx, int windowNo, bool autoNew)
        => Env.SetContext(ctx, windowNo, "AutoNew", autoNew ? "Y" : "N");
}
