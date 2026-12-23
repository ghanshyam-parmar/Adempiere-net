using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Print;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;
using Adempiere.Plaf;

namespace Compiere.Apps.Forms;

/// <summary>
/// Generic "generate" form panel: a select tab (parameter panel, mini table and confirm panel) and a generate tab (result
/// text and confirm panel), driving a <see cref="GenForm"/> implementation. Port of
/// <c>org.compiere.apps.form.VGenPanel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>ActionListener</c>, <c>ChangeListener</c>, <c>TableModelListener</c> and
/// <c>ASyncProcess</c>. The port extends <see cref="CPanel"/>, implements <see cref="ASyncProcess"/> and exposes the listener
/// callbacks as methods (<see cref="ActionPerformed"/>, <see cref="StateChanged"/>, <see cref="TableChanged"/>) wired to the
/// WinForms events.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>; <c>JTabbedPane.add(panel, title)</c> → a
/// <see cref="TabPage"/> on the ported <see cref="CTabbedPane"/> (WinForms tabs own their page).</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/> with the mini table in its viewport; <c>JTextPane</c> →
/// <see cref="CTextPane"/> (plain-text mode: the ported pane does not render HTML, documented by that class).</item>
/// <item><c>ActionListener</c> on the two confirm panels → <see cref="ConfirmPanel.AddActionListener"/> with the ported
/// <see cref="AppsAction.ActionListenerHandler"/> delegate, whose action commands are the Java ones
/// (<c>ConfirmPanel.A_OK</c>/<c>A_CANCEL</c>).</item>
/// <item><c>ChangeListener</c> of the tabbed pane → <see cref="TabControl.SelectedIndexChanged"/>; the Java
/// <c>tableChanged(TableModelEvent)</c> listener registered on the mini table's model → <see
/// cref="MiniTable.CellValueChanged"/> (the ported <see cref="MiniTable"/> has no <c>TableModel</c>, so the event source is the
/// grid itself; <see cref="TableChanged(EventArgs?)"/> keeps the Java signature).</item>
/// <item><c>miniTable.editingStopped(ChangeEvent)</c> → <see cref="MiniTable.StopEditor"/>.</item>
/// <item><c>miniTable.setRowSelectionAllowed(true)</c> has no call in the port: the ported <see cref="MiniTable"/> is always in
/// full-row selection mode (documented by that class).</item>
/// <item><c>ReportCtl.startDocumentPrint(type, recordId, this, windowNo, directPrint)</c> → the ported
/// <see cref="ReportCtl.StartDocumentPrint(int,int,ASyncProcess?,int,bool)"/> with the same arguments.</item>
/// <item><c>new Viewer(m_frame.getGraphicsConfiguration(), re)</c> → the ported <see cref="Viewer"/> with the same
/// configuration argument (<see cref="FormFrame.GetGraphicsConfiguration"/>) and report engine. The Java viewer constructor
/// shows and owns its window (<c>AEnv.showCenterScreen(this)</c>), so the port neither shows nor disposes it here.</item>
/// <item><c>ADialogDialog.A_CANCEL</c>/<c>getReturnCode()</c> → the ported <see cref="ADialogDialog"/> constants and
/// <see cref="ADialogDialog.GetReturnCode"/>.</item>
/// <item><c>JOptionPane.QUESTION_MESSAGE</c> → <see cref="ADialogDialog.QuestionMessage"/>.</item>
/// <item>The Java logger is created for <c>VInOutGen.class</c> (a copy-paste in Java); the port logs under
/// <see cref="VGenPanel"/>.</item>
/// <item>Java's 4-argument <c>ADialog.error</c> → <see cref="ShowError"/>, which folds the detail into the translated
/// message (the same substitution <c>VCreateFromPanel</c> documents).</item>
/// </list>
/// <para>The class has one constant (the Java <c>serialVersionUID</c>) and no nested type.</para>
/// </remarks>
public class VGenPanel : CPanel, ASyncProcess
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8154208229173738517L;

    /// <summary>Logger (Java <c>log</c>; see the type remarks for the Java logger category).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VGenPanel));

    /// <summary>The form model (Java <c>genForm</c>).</summary>
    private readonly GenForm genForm;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The tabbed pane (Java <c>tabbedPane</c>).</summary>
    private readonly CTabbedPane m_tabbedPane = new();

    /// <summary>The select tab (Java <c>selPanel</c>).</summary>
    private readonly CPanel m_selPanel = new();

    /// <summary>The parameter panel of the select tab (Java <c>selNorthPanel</c>).</summary>
    private readonly CPanel m_selNorthPanel = new();

    /// <summary>The select confirm panel (Java <c>confirmPanelSel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanelSel = new(true);

    /// <summary>The generate confirm panel (Java <c>confirmPanelGen</c>).</summary>
    private readonly ConfirmPanel m_confirmPanelGen = new(false, true, false, false, false, false, true);

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>The generate tab (Java <c>genPanel</c>).</summary>
    private readonly CPanel m_genPanel = new();

    /// <summary>The result text pane (Java <c>info</c>).</summary>
    private readonly CTextPane m_info = new();

    /// <summary>The scroll pane of the mini table (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane m_scrollPane = new();

    /// <summary>The selection table (Java <c>miniTable</c>).</summary>
    private readonly MiniTable m_miniTable = new();

    /// <summary>
    /// Creates the panel (Java <c>VGenPanel(GenForm, int, FormFrame)</c>).
    /// </summary>
    /// <param name="genForm">the form model.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public VGenPanel(GenForm genForm, int WindowNo, FormFrame frame)
    {
        log.Info("");
        this.genForm = genForm;
        m_WindowNo = WindowNo;
        m_frame = frame;

        try
        {
            JbInit();
            DynInit();
            var content = frame.GetContentPane();
            if (content is not null)
            {
                content.Controls.Add(m_tabbedPane);
                content.Controls.Add(m_statusBar);
            }
        }
        catch (Exception ex)
        {
            log.Severe("init - " + ex);
        }
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(this);
        //
        m_selPanel.Dock = DockStyle.Fill;
        m_selPanel.Name = "selPanel";
        //
        var selNorthPanelLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        m_selNorthPanel.Dock = DockStyle.Top;
        m_selNorthPanel.AutoSize = true;
        m_selNorthPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_selNorthPanel.Controls.Add(selNorthPanelLayout);

        var selPage = new TabPage(Msg.GetMsg(Env.GetCtx(), "Select"));
        selPage.Controls.Add(m_selPanel);
        m_tabbedPane.TabPages.Add(selPage);
        var genPage = new TabPage(Msg.GetMsg(Env.GetCtx(), "Generate"));
        genPage.Controls.Add(m_genPanel);
        m_tabbedPane.TabPages.Add(genPage);
        m_tabbedPane.Dock = DockStyle.Fill;

        m_selPanel.Controls.Add(m_scrollPane);
        m_selPanel.Controls.Add(m_confirmPanelSel);
        m_selPanel.Controls.Add(m_selNorthPanel);
        m_confirmPanelSel.Dock = DockStyle.Bottom;
        m_scrollPane.Dock = DockStyle.Fill;
        m_scrollPane.GetViewport().Controls.Add(m_miniTable);
        m_miniTable.Dock = DockStyle.Fill;
        m_confirmPanelSel.AddActionListener(OnActionPerformed);
        //
        m_genPanel.Dock = DockStyle.Fill;
        m_genPanel.Controls.Add(m_info);
        m_genPanel.Enabled = false;
        m_info.Dock = DockStyle.Fill;
        m_info.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        m_info.SetReadWrite(false);
        m_genPanel.Controls.Add(m_confirmPanelGen);
        m_confirmPanelGen.Dock = DockStyle.Bottom;
        m_confirmPanelGen.AddActionListener(OnActionPerformed);
        //
        m_statusBar.Dock = DockStyle.Bottom;
    }

    /// <summary>
    /// Loads the mini table and the listeners (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        genForm.ConfigureMiniTable(m_miniTable);

        //	Java: miniTable.setRowSelectionAllowed(true) — the ported grid is always full-row selection.
        //	Java: miniTable.getModel().addTableModelListener(this) — the port subscribes to the grid's cell changes.
        m_miniTable.CellValueChanged += (_, _) => TableChanged(null);
        //	Info
        m_statusBar.SetStatusDB(" ");
        //	Tabbed Pane Listener
        m_tabbedPane.SelectedIndexChanged += (_, _) => StateChanged();
    }

    /// <summary>Releases the panel and its window (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
        base.Dispose(disposing);
    }

    /// <summary>
    /// Handles the confirm panel actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        log.Info("Cmd=" + actionCommand);
        //
        if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
            return;
        }

        try
        {
            genForm.Validate();
        }
        catch (Exception ex)
        {
            ShowError("Error", ex.Message);
        }
    }

    /// <summary>
    /// Called when the selected tab changes (Java <c>stateChanged</c>): the selection is active on the select tab.
    /// </summary>
    public void StateChanged()
    {
        var index = m_tabbedPane.SelectedIndex;
        genForm.SetSelectionActive(index == 0);
    }

    /// <summary>
    /// Updates the status line with the number of checked rows (Java <c>tableChanged</c>).
    /// </summary>
    /// <param name="e">the change event; unused (Java inspected only the event type).</param>
    public void TableChanged(EventArgs? e)
    {
        _ = e;
        var rowsSelected = 0;
        var rows = m_miniTable.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            var id = m_miniTable.GetValueAt(i, 0) as IDColumn;	//  ID in column 0
            if (id is not null && id.IsSelected())
            {
                rowsSelected++;
            }
        }

        m_statusBar.SetStatusDB(" " + rowsSelected + " ");
    }

    /// <summary>
    /// Saves the user's selection through the form model (Java <c>saveSelection</c>).
    /// </summary>
    public void SaveSelection()
    {
        //  ID selection may be pending
        m_miniTable.StopEditor(true);
        genForm.SaveSelection(m_miniTable);
    }

    /// <summary>
    /// Runs the form's generate process (Java <c>generate</c>).
    /// </summary>
    public void Generate()
    {
        m_info.GetTextPane().Text = genForm.Generate() ?? string.Empty;
        var worker = new ProcessCtl(this, Env.GetWindowNo(this), genForm.GetProcessInfo()!, genForm.GetTrx());
        worker.Start();
    }

    /// <summary>
    /// Completes the generate process: shows the summary and prints the generated records (Java <c>generateComplete</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void GenerateComplete(ProcessInfo pi)
    {
        //  Switch Tabs
        m_tabbedPane.SelectedIndex = 1;

        var iText = new System.Text.StringBuilder();
        iText.Append("<b>").Append(pi.GetSummary())
            .Append("</b><br>(")
            .Append(Msg.GetMsg(Env.GetCtx(), genForm.GetTitle()))
            //  Shipments are generated depending on the Delivery Rule selection in the Order
            .Append(")<br>")
            .Append(pi.GetLogInfo(true));
        m_info.GetTextPane().Text = iText.ToString();

        //	Get results
        var ids = pi.GetIDs();
        if (ids is null || ids.Length == 0)
        {
            return;
        }

        log.Config("PrintItems=" + ids.Length);

        m_confirmPanelGen.GetOKButton().Enabled = false;
        //	OK to print
        if (ADialog.Ask(m_WindowNo, this, genForm.GetAskPrintMsg()))
        {
            Cursor = Cursors.WaitCursor;
            var retValue = ADialogDialog.A_CANCEL;	//	see also ProcessDialog.printShipments/Invoices
            do
            {
                //	Loop through all items
                foreach (var Record_ID in ids)
                {
                    if (genForm.GetPrintFormat() is not null)
                    {
                        var format = genForm.GetPrintFormat()!;
                        var table = MTable.Get(Env.GetCtx(), format.AD_Table_ID)!;
                        var query = new MQuery(table.GetTableName());
                        query.AddRestriction(table.GetTableName() + "_ID", MQuery.EQUAL, Record_ID);
                        //	Engine
                        //	Java: table.getAD_Table_ID() — the generated property is getter-only and MTable exposes
                        //	GetTable_ID() (Java's getTable_ID()).
                        var printInfo = new PrintInfo(table.GetTableName(), table.GetTable_ID(), Record_ID);
                        var re = new ReportEngine(Env.GetCtx(), format, query, printInfo);
                        re.Print();
                        //	Java: new Viewer(m_frame.getGraphicsConfiguration(), re) — the ported viewer shows itself.
                        _ = new Viewer(m_frame?.GetGraphicsConfiguration(), re);
                    }
                    else
                    {
                        ReportCtl.StartDocumentPrint(genForm.GetReportEngineType(), Record_ID, this,
                            Env.GetWindowNo(this), true);
                    }
                }

                //	Yamel Senih 2015-11-23 FR [ 114 ] Add support to dynamic create from
                var d = new ADialogDialog(m_frame?.GetCFrame(),
                    Env.GetHeader(Env.GetCtx(), m_WindowNo),
                    Msg.GetMsg(Env.GetCtx(), "PrintoutOK?"),
                    ADialogDialog.QuestionMessage);
                //	End Yamel Senih
                retValue = d.GetReturnCode();
            }
            while (retValue == ADialogDialog.A_CANCEL);

            Cursor = Cursors.Default;
        }	//	OK to print

        //
        m_confirmPanelGen.GetOKButton().Enabled = true;
    }

    /// <summary>
    /// Locks the UI while a process runs (Java <c>lockUI</c>).
    /// </summary>
    /// <param name="pi">the process info (unused).</param>
    public void LockUI(ProcessInfo pi)
    {
        _ = pi;
        Cursor = Cursors.WaitCursor;
        Enabled = false;
    }

    /// <summary>
    /// Unlocks the UI when the process is done and shows the result (Java <c>unlockUI</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        Enabled = true;
        Cursor = Cursors.Default;
        //
        GenerateComplete(pi);
    }

    /// <summary>
    /// Whether the UI is locked (Java <c>isUILocked</c>): Java returned <c>isEnabled()</c>.
    /// </summary>
    /// <returns><see langword="true"/> while the panel is enabled.</returns>
    public bool IsUILocked() => Enabled;

    /// <summary>
    /// Executes the process asynchronously — empty in Java (Java <c>executeASync</c>).
    /// </summary>
    /// <param name="pi">the process info (unused).</param>
    public void ExecuteASync(ProcessInfo pi) => _ = pi;

    /// <summary>
    /// The panel the concrete form adds its parameters to (Java <c>getParameterPanel</c>).
    /// </summary>
    /// <returns>the parameter panel.</returns>
    public CPanel GetParameterPanel() => m_selNorthPanel;

    /// <summary>
    /// The selection table (Java <c>getMiniTable</c>).
    /// </summary>
    /// <returns>the mini table.</returns>
    public MiniTable GetMiniTable() => m_miniTable;

    /// <summary>
    /// The status bar (Java <c>getStatusBar</c>).
    /// </summary>
    /// <returns>the status bar.</returns>
    public StatusBar GetStatusBar() => m_statusBar;

    /// <summary>
    /// The confirm panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }

    /// <summary>
    /// Shows an error dialog with a detail (substitute for the unported 4-argument <c>ADialog.error</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    private void ShowError(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(m_WindowNo, this, text);
    }
}
