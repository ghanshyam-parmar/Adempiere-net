using Component = org.adempiere.webui.component;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;

namespace org.adempiere.webui.apps.form;

/// <summary>Port of <c>org.adempiere.webui.apps.form.WGenForm</c> (438 J): the generate form. Wraps the ported
/// <see cref="Compiere.Apps.Forms.GenForm"/> model (selection table, save selection, generate/process, print) in an ADForm:
/// initForm builds the selection/generate tabs, dynInit configures the mini table, generate/runProcess/unlockUI run the
/// process and generateComplete shows its summary, onAfterProcess/onPrint print the resulting records.</summary>
public class WGenForm : ADForm, WTableModelListener
{
    /// <summary>Java static CLogger log.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WGenForm));

    private readonly Compiere.Apps.Forms.GenForm genForm;

    /// <summary>Java Tabbox tabbedPane.</summary>
    private Component.Tabbox tabbedPane = new();

    /// <summary>Java Grid selNorthPanel (the parameter panel).</summary>
    private Component.Grid selNorthPanel = new();

    /// <summary>Java ConfirmPanel confirmPanelSel (selection tab: Ok/Cancel).</summary>
    private Component.ConfirmPanel confirmPanelSel = new(true);

    /// <summary>Java ConfirmPanel confirmPanelGen (generate tab: Ok only).</summary>
    private Component.ConfirmPanel confirmPanelGen = new(false);

    /// <summary>Java StatusBarPanel statusBar.</summary>
    private StatusBarPanel statusBar = new();

    /// <summary>Java Html info content (the ZK Html component is not ported; the markup text is kept).</summary>
    private string? infoContent;

    /// <summary>Java WListbox miniTable.</summary>
    private Component.WListbox miniTable = new();

    /// <summary>Java int[] m_ids: the generated record ids to print.</summary>
    private int[]? m_ids;

    /// <summary>Java ctor: stores the GenForm model.</summary>
    public WGenForm(Compiere.Apps.Forms.GenForm genForm)
    {
        log.Info("");
        this.genForm = genForm;
    }

    /// <summary>Java <c>initForm()</c>: runs the ZK init and the dynamic init (the ZK borderlayout/tab build-up is
    /// substituted by the port's Tabbox/stand-ins).</summary>
    protected override void initForm()
    {
        try
        {
            zkInit();
            dynInit();
        }
        catch (Exception ex)
        {
            log.Severe("init: " + ex.Message);
        }
    }

    /// <summary>Java <c>zkInit()</c>: builds the selection and generate tabs and registers the confirm-panel and tab
    /// listeners (the ZK tab/panel layout is substituted by the port's Tabbox).</summary>
    private void zkInit()
    {
        var selectTab = new Component.Tab(Msg.GetMsg(Env.GetCtx(), "Select"));
        var generateTab = new Component.Tab(Msg.GetMsg(Env.GetCtx(), "Generate"));
        tabbedPane.appendChild(selectTab);
        tabbedPane.appendChild(generateTab);

        confirmPanelSel.addActionListener("onClick", this);
        confirmPanelGen.addActionListener("onClick", this);
    }

    /// <summary>Java <c>dynInit()</c>: configures the mini table's columns through the GenForm model, registers the table
    /// model listener and the tab listener, and clears the status DB line.</summary>
    public void dynInit()
    {
        genForm.ConfigureMiniTable(miniTable);
        if (miniTable.getModel() is Component.ListModelTable<object?> model)
        {
            model.addTableModelListener(this);
        }

        //	Info
        statusBar.setStatusDB(" ");
        //	Tabbed Pane Listener
        tabbedPane.addEventListener("onSelect", this);
    }

    /// <summary>Java <c>postQueryEvent()</c>: shows the busy message and triggers the query execution asynchronously (the
    /// ZK echo event is substituted by a direct <see cref="onExecuteQuery"/> call).</summary>
    public void postQueryEvent()
    {
        onExecuteQuery();
    }

    /// <summary>Java <c>onExecuteQuery()</c>: runs the GenForm query.</summary>
    public void onExecuteQuery()
    {
        genForm.ExecuteQuery();
    }

    /// <summary>Java <c>onEvent(Event e)</c>: a Cancel action disposes the form; a tab selection sets the GenForm's
    /// selection-active flag (index 0); any other action validates the GenForm. The ZK Event target is substituted by the
    /// event argument: the action id string or the Tab.</summary>
    public override void onEvent(object? e)
    {
        var targetId = e switch
        {
            string s => s,
            Component.Tab tab => tab.Label,
            Component.ConfirmPanel cp => cp.getId(),
            _ => null,
        };
        switch (e)
        {
            case Component.Tab:
                var index = tabbedPane.getSelectedIndex();
                genForm.SetSelectionActive(index == 0);
                return;
            case string id when id == Component.ConfirmPanel.A_CANCEL:
                dispose();
                return;
        }

        _ = targetId;
        genForm.Validate();
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent e)</c>: counts the rows whose IDColumn (column 0) is selected and
    /// shows the count in the status DB line.</summary>
    public void tableChanged(WTableModelEvent e)
    {
        var rowsSelected = 0;
        var rows = miniTable.getRowCount();
        for (var i = 0; i < rows; i++)
        {
            if (miniTable.getValueAt(i, 0) is IDColumn id && id.IsSelected())
            {
                rowsSelected++;
            }
        }

        statusBar.setStatusDB(" " + rowsSelected + " ");
    }

    /// <summary>Java <c>saveSelection()</c>: delegates the selection save to the GenForm model.</summary>
    public void saveSelection()
    {
        genForm.SaveSelection(miniTable);
    }

    /// <summary>Java <c>generate()</c>: stores the GenForm's generated HTML in the info area, locks the UI and runs the
    /// process (the ZK AuEcho async event is substituted by a direct <see cref="runProcess"/> call).</summary>
    public void generate()
    {
        infoContent = genForm.Generate();

        lockUI();
        runProcess();
    }

    /// <summary>Java <c>runProcess()</c>: runs the GenForm's process and then unlocks the UI. Java uses the WinForms-only
    /// ProcessCtl worker; the port runs the same ProcessInfo through the ported ProcessPanel (ProcessModalDialog's
    /// auto-start path).</summary>
    public void runProcess()
    {
        try
        {
            var dialog = new org.adempiere.webui.apps.ProcessModalDialog(this, getWindowNo(), genForm.GetProcessInfo(),
                true);
            _ = dialog.isValidDialog();
        }
        finally
        {
            unlockUI();
        }
    }

    /// <summary>Java private <c>generateComplete()</c>: switches to the Generate tab, shows the process summary and log
    /// in the info area and, when the process returned record ids, remembers them and asks to print (the ZK AuEcho for
    /// onAfterProcess is substituted by a direct call).</summary>
    private void generateComplete()
    {
        //  Switch Tabs
        tabbedPane.setSelectedIndex(1);

        var pi = genForm.GetProcessInfo();
        var iText = new System.Text.StringBuilder();
        iText.Append("<b>").Append(pi?.GetSummary())
            .Append("</b><br>(")
            .Append(Msg.GetMsg(Env.GetCtx(), genForm.GetTitle()))
            .Append(")<br>")
            .Append(pi?.GetLogInfo(true));
        infoContent = iText.ToString();

        //	Get results
        var ids = pi?.GetIDs();
        if (ids is null || ids.Length == 0)
        {
            return;
        }

        log.Config("PrintItems=" + ids.Length);

        m_ids = ids;
        onAfterProcess();
    }

    /// <summary>Java <c>onAfterProcess()</c>: asks whether to print the generated records and prints when confirmed.</summary>
    public void onAfterProcess()
    {
        //	OK to print
        if (org.adempiere.webui.window.FDialog.ask(getWindowNo(), this, genForm.GetAskPrintMsg()))
        {
            onPrint();
        }
    }

    /// <summary>Java <c>onPrint()</c>: builds the PDF of every generated record (through the GenForm print format when
    /// set, else ReportEngine.get by report engine type), merges the PDFs into one when there are several and shows the
    /// PDF viewer window in the desktop center.</summary>
    public void onPrint()
    {
        if (m_ids is null)
        {
            return;
        }

        var pdfList = new List<FileInfo>();
        foreach (var recordId in m_ids)
        {
            ReportEngine? re;
            if (genForm.GetPrintFormat() is not null)
            {
                var format = genForm.GetPrintFormat()!;
                var table = Compiere.Model.MTable.Get(Env.GetCtx(), format.AD_Table_ID);
                var query = new Compiere.Model.MQuery(table?.GetTableName());
                query.AddRestriction((table?.GetTableName() ?? string.Empty) + "_ID", Compiere.Model.MQuery.EQUAL,
                    recordId);
                //	Engine
                var info = new PrintInfo(table?.GetTableName(), table?.Get_Table_ID() ?? 0, recordId);
                re = new ReportEngine(Env.GetCtx(), format, query, info);
            }
            else
            {
                re = ReportEngine.Get(Env.GetCtx(), genForm.GetReportEngineType(), recordId);
            }

            if (re?.GetPDF() is { } pdf)
            {
                pdfList.Add(pdf);
            }
        }

        var desktop = SessionManager.getAppDesktop() as org.adempiere.webui.desktop.IDesktop;
        if (pdfList.Count > 1)
        {
            try
            {
                var outFile = new FileInfo(Path.Combine(Path.GetTempPath(),
                    genForm.GetType().Name + Guid.NewGuid().ToString("N") + ".pdf"));
                org.adempiere.webui.apps.AEnv.mergePdf(pdfList, outFile);

                var win = new org.adempiere.webui.window.SimplePDFViewer(getFormName(),
                    new FileStream(outFile.FullName, FileMode.Open, FileAccess.Read));
                desktop?.showWindow(win, "center");
            }
            catch (Exception e)
            {
                log.Severe(e.Message);
            }
        }
        else if (pdfList.Count > 0)
        {
            try
            {
                var win = new org.adempiere.webui.window.SimplePDFViewer(getFormName(),
                    new FileStream(pdfList[0].FullName, FileMode.Open, FileAccess.Read));
                desktop?.showWindow(win, "center");
            }
            catch (Exception e)
            {
                log.Severe(e.Message);
            }
        }
    }

    /// <summary>Java <c>lockUI()</c>: shows the busy dialog (the ZK highlighted BusyDialog is not ported; a BusyDialog
    /// stand-in is created).</summary>
    public void lockUI()
    {
        _ = new org.adempiere.webui.apps.BusyDialog();
    }

    /// <summary>Java <c>unlockUI()</c>: completes the generate step.</summary>
    public void unlockUI()
    {
        generateComplete();
    }

    /// <summary>Java <c>dispose()</c>: closes the active desktop window.</summary>
    public new void dispose()
    {
        if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Java <c>getParameterPanel()</c>: the selection parameter grid.</summary>
    public Component.Grid getParameterPanel() => selNorthPanel;

    /// <summary>Java <c>getMiniTable()</c>: the selection table.</summary>
    public Component.WListbox getMiniTable() => miniTable;

    /// <summary>Java <c>getStatusBar()</c>: the status bar.</summary>
    public StatusBarPanel getStatusBar() => statusBar;
}
