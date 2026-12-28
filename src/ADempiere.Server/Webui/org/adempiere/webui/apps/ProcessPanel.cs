using Adempiere.Controller;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Print;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.ProcessPanel</c> (Java 744 lines): the process-parameter panel. It extends the
/// shared <see cref="Compiere.Apps.ProcessController"/> (loads the <c>AD_Process_Para</c> fields, creates their editors
/// and saves/validates the parameters) and lays the editors out in a ZK grid (description message on North, parameter
/// grid in Center, saved-parameter combo / print-format combo / OK-Cancel-Delete buttons on South).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Div</c> is the port's <see cref="Panel"/> (it already carries <c>setAlign</c>); ZK's <c>Html</c> is
/// the private nested <see cref="Html"/> stand-in (a <see cref="Panel"/> that keeps its content string).</item>
/// <item><c>Events.ON_CHANGE</c>/<c>Events.ON_CANCEL</c> are the ZK event names "onChange"/"onCancel"; the buttons are
/// wired through the port's <c>addEventListener("onClick", this)</c>.</item>
/// <item><c>ProcessCtl</c> (the client process runner, WinForms only) is replaced by
/// <see cref="Compiere.Process.ServerProcessCtl"/>, which runs the same <c>AD_PInstance</c> and now calls the parent's
/// <c>LockUI</c>/<c>UnlockUI</c> as Java's <c>ProcessCtl</c> does.</item>
/// <item><c>Clients.response(new AuEcho(parent.getParentContainer(), "runProcess", null))</c> (the ZK echo that calls
/// <c>runProcess</c> on the server) has no ZK event queue in the port: <see cref="process(string?)"/> calls
/// <see cref="runProcess"/> directly (through the parent dialog when there is one).</item>
/// <item><c>BusyDialog.setPage(((Window) parent.getParentContainer()).getPage())</c> is not representable (the port has
/// no ZK <c>Page</c>); <see cref="BusyDialog.doHighlighted"/> records the highlight request.</item>
/// <item>Avoids Java's potential null dereferences where the port stays safe: <c>parent</c> may be
/// <see langword="null"/> (the two-argument constructor used by the browser), and <c>getLabel()</c> /
/// <c>getEditor()</c> may be <see langword="null"/>.</item>
/// </list>
/// </remarks>
public class ProcessPanel : ProcessController, ASyncProcess
{
    /// <summary>The description-div style (Java <c>MESSAGE_DIV_STYLE</c>).</summary>
    private const string MESSAGE_DIV_STYLE = "max-height: 120px; overflow: auto";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ProcessPanel));

    /// <summary>The panel width (Java <c>width</c>).</summary>
    private readonly string width;

    /// <summary>Layout columns used so far (Java <c>cols</c>).</summary>
    private int cols;

    /// <summary>The label separators of the range editors (Java <c>m_separators</c>; <see langword="null"/> for single
    /// fields).</summary>
    private readonly List<Label?> m_separators = [];

    /// <summary>The parameter rows (Java <c>rows</c>).</summary>
    private Rows? rows;

    /// <summary>The current row (Java <c>currentRow</c>).</summary>
    private Row? currentRow;

    /// <summary>Java <c>qtyRow</c>.</summary>
    public int qtyRow { get; set; }

    /// <summary>The center region of the border layout (Java <c>centerPanel</c>).</summary>
    private Center? centerPanel;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private Panel? mainPanel;

    /// <summary>Whether the UI is locked (Java <c>isLocked</c>).</summary>
    public bool isLocked { get; private set; }

    /// <summary>The main border layout (Java <c>mainLayout</c>).</summary>
    private Borderlayout? mainLayout;

    /// <summary>The message div (Java <c>messageDiv</c>).</summary>
    private Panel? messageDiv;

    /// <summary>The message region (Java <c>messagePanel</c>).</summary>
    private North? messagePanel;

    /// <summary>The parameter grid (Java <c>parameterPanel</c>).</summary>
    private Grid? parameterPanel;

    /// <summary>The description message (Java <c>message</c>).</summary>
    private Html? message;

    /// <summary>The OK button (Java <c>bOK</c>).</summary>
    private Button? bOK;

    /// <summary>The Cancel button (Java <c>bCancel</c>).</summary>
    private Button? bCancel;

    /// <summary>The parent dialog (Java <c>parent</c>, IZKProcessDialog).</summary>
    public IZKProcessDialog? parent { get; set; }

    /// <summary>The busy dialog shown while the process runs (Java <c>progressWindow</c>).</summary>
    private BusyDialog? progressWindow;

    /// <summary>The saved-parameter combo (Java <c>fSavedName</c>).</summary>
    public Combobox fSavedName { get; } = new();

    /// <summary>The Delete button (Java <c>bDelete</c>).</summary>
    private Button bDelete = new(Msg.GetMsg(Env.GetCtx(), "delete"));

    /// <summary>The "Saved Parameter" label (Java <c>lSaved</c>).</summary>
    private readonly Label lSaved = new(Msg.GetMsg(Env.GetCtx(), "SavedParameter"));

    /// <summary>The print-format editor (Java <c>fPrintFormat</c>).</summary>
    private WTableDirEditor? fPrintFormat;

    /// <summary>The report-type combo (Java <c>fReportType</c>).</summary>
    private readonly Combobox fReportType = new();

    /// <summary>The "Print Format" label (Java <c>lPrintFormat</c>).</summary>
    private readonly Label lPrintFormat = new(Msg.GetMsg(Env.GetCtx(), "PrintFormat"));

    /// <summary>The "Report Type" label (Java <c>lReportType</c>).</summary>
    private readonly Label lReportType = new(Msg.GetMsg(Env.GetCtx(), "ReportType"));

    /// <summary>The process info (Java <c>processInfo</c> field of the controller).</summary>
    public ProcessInfo? processInfo => GetProcessInfo();

    /// <summary>Java ctor (Java <c>ProcessPanel(int WindowNo, ProcessInfo pi)</c>).</summary>
    public ProcessPanel(int windowNo, ProcessInfo pi)
        : this(null, windowNo, pi, "100%")
    {
    }

    /// <summary>Java ctor (Java <c>ProcessPanel(IZKProcessDialog parent, int WindowNo, ProcessInfo pi, String width)</c>).
    /// </summary>
    public ProcessPanel(IZKProcessDialog? parent, int windowNo, ProcessInfo pi, string width)
        : this(windowNo, pi, width, COLUMNS_1)
    {
        this.parent = parent;
    }

    /// <summary>Java ctor (Java <c>ProcessPanel(int WindowNo, ProcessInfo pi, String width, int columns)</c>).</summary>
    public ProcessPanel(int windowNo, ProcessInfo pi, string width, int columns)
        : base(windowNo, pi, columns)
    {
        this.width = width;
    }

    /// <summary>Java <c>initComponents()</c>: builds the message region, the parameter grid and the confirm buttons.
    /// </summary>
    public override void InitComponents()
    {
        m_separators.Clear();
        rows = new Rows();

        mainPanel = new Panel();
        parameterPanel = GridFactory.newGridLayout();
        parameterPanel.setInnerWidth(width);

        //  Setup columns.
        var columns = new Columns();
        parameterPanel.appendChild(columns);
        var colN = GetColumns() * 2;
        if (colN != 0)
        {
            var percent = 99 / colN;
            for (var i = 0; i < colN; i++)
            {
                var col = new Column();
                col.setWidth((i == 0 ? percent / 2 : percent) + "%");
                columns.appendChild(col);
            }
        }

        //  Add rows.
        parameterPanel.appendChild(rows);

        mainLayout = new Borderlayout();
        mainLayout.setStyle("border: none;");

        //  Message panel.
        if (IsShowDescription())
        {
            messageDiv = new Panel();
            message = new Html();
            messageDiv.appendChild(message);
            messageDiv.setStyle(MESSAGE_DIV_STYLE);
            messagePanel = new North();
            messagePanel.appendChild(messageDiv);
            messagePanel.setAutoscroll(true);
            messagePanel.setSplittable(true);
            messagePanel.setStyle("border: none;");
            mainLayout.appendChild(messagePanel);
        }

        //  Parameter panel.
        centerPanel = new Center();
        mainLayout.appendChild(centerPanel);
        centerPanel.appendChild(parameterPanel);
        centerPanel.setFlex(false);
        centerPanel.setStyle("border: none; overflow-y:auto;width:98%");

        //  Buttons panel.
        if (IsShowButtons())
        {
            var southRowPanel = GridFactory.newGridLayout();
            var southRows = southRowPanel.newRows();
            var row = southRows.newRow();
            var hBox = new Hbox();
            hBox.appendChild(lSaved);
            hBox.appendChild(fSavedName);

            var confParaPanel = new Panel();
            confParaPanel.setAlign("right");

            //  BR [ 300 ].
            try
            {
                //  Set OK.
                var action = new WAppsAction(ConfirmPanel.A_OK, null, ConfirmPanel.A_OK);
                bOK = action.getButton();
                //  Set to Cancel.
                action = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL);
                bCancel = action.getButton();
                //  Set Delete.
                action = new WAppsAction(ConfirmPanel.A_DELETE, null, ConfirmPanel.A_DELETE);
                bDelete = action.getButton() ?? bDelete;
                //  Add listener.
                bOK?.addEventListener("onClick", this);
                bCancel?.addEventListener("onClick", this);
                //  Add to panel.
                if (bCancel is not null)
                {
                    confParaPanel.appendChild(bCancel);
                }

                if (bOK is not null)
                {
                    confParaPanel.appendChild(bOK);
                }
            }
            catch (Exception e)
            {
                log.Severe("Error loading Buttons " + e.Message);
            }

            bDelete.setEnabled(false);
            bDelete.setImage("/images/Delete16.png");
            bDelete.setSclass("action-button");
            bDelete.addActionListener(this);
            hBox.appendChild(bDelete);

            if (IsReport())
            {
                var lookup = ListPrintFormat();
                fPrintFormat = new WTableDirEditor("AD_PrintFormat_ID", false, false, true, lookup);
                var roleCurrent = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
                var m_isAllowHTMLView = roleCurrent.Allow_HTML_View == "Y";
                var m_isAllowXLSView = roleCurrent.Allow_XLS_View == "Y";
                var typeSelection = MSysConfig.GetValue("ZK_REPORT_TABLE_OUTPUT_TYPE", Env.GetAD_Client_ID(Env.GetCtx()));
                var selectionIndex = 0;
                if (typeSelection is not null && "HTML".Equals(typeSelection))
                {
                    selectionIndex = 3;
                }

                fReportType.removeAllItems();
                fReportType.appendItem("PDF", "P");
                if ("PDF".Equals(typeSelection))
                {
                    selectionIndex = 0;
                }

                fReportType.appendItem("CSV", "C");
                if ("CSV".Equals(typeSelection))
                {
                    selectionIndex = 1;
                }

                if (m_isAllowXLSView)
                {
                    fReportType.appendItem("Excel", "X");
                    if ("XLS".Equals(typeSelection))
                    {
                        selectionIndex = 2;
                    }

                    fReportType.appendItem("XLSX", "XX");
                    if ("XLSX".Equals(typeSelection))
                    {
                        selectionIndex = 3;
                    }
                }

                if (m_isAllowHTMLView)
                {
                    fReportType.appendItem("HTML", "H");
                }

                if ("HTML".Equals(typeSelection))
                {
                    selectionIndex = 4;
                }

                fReportType.setSelectedIndex(selectionIndex);

                hBox.appendChild(lPrintFormat);
                hBox.appendChild(fPrintFormat.getComponent());
                hBox.appendChild(lReportType);
                hBox.appendChild(fReportType);
            }

            row.appendChild(hBox);
            row.appendChild(confParaPanel);

            var south = new South();
            south.appendChild(southRowPanel);
            //  Add to main panel.
            mainLayout.appendChild(south);
        }

        //  Set text.
        if (IsShowDescription())
        {
            message?.setContent(GetTextMsg());
        }

        mainPanel.appendChild(mainLayout);

        mainPanel.setWidth("100%");
        parameterPanel.setWidth("97%");
        mainPanel.invalidate();
        mainPanel.setStyle("height:100%");
        mainPanel.invalidate();

        loadQuerySaved();
        fSavedName.addEventListener("onChange", this);

        mainPanel.addEventListener("onCancel", this);
    }

    /// <summary>Java <c>getPanel()</c>: the main panel.</summary>
    public Panel? getPanel() => mainPanel;

    /// <summary>Java <c>dispose()</c>: releases the controller, clears the separators, detaches the main panel and
    /// disposes the parent dialog.</summary>
    public override void Dispose()
    {
        base.Dispose();
        m_separators.Clear();
        mainPanel?.detach();
        parent?.dispose();
    }

    /// <summary>Java camelCase alias of <see cref="Dispose"/> (the panel's public API used by the dialogs).</summary>
    public void dispose() => Dispose();

    /// <summary>Java <c>createEditor(GridField)</c>: WebEditorFactory.getEditor(field, false).</summary>
    public override CEditor CreateEditor(GridField field) => WebEditorFactory.getEditor(field, false);

    /// <summary>Java <c>formatEditor(CEditor, CEditor)</c>: places the label and editor (and the " - " separator plus the
    /// second editor of a range) into the parameter grid, starting a new row when needed.</summary>
    public override void FormatEditor(CEditor editor1, CEditor? editor2)
    {
        var editor = editor1 as WEditor;
        var editorTo = editor2 as WEditor;

        configColumns(editor, editorTo);

        if (editor is null)
        {
            return;
        }

        //  FR [ 1061 ].
        qtyRow++;
        //  Stretch component to fill grid cell.
        editor.fillHorizontal();
        //  Setup editor context menu.
        var popupMenu = editor.getPopupMenu();
        if (popupMenu is not null)
        {
            popupMenu.addMenuListener(editor as ContextMenuListener);
            mainPanel?.appendChild(popupMenu);
        }

        var div = new Panel();
        div.setAlign("right");

        var label = editor.getLabel();
        if (label is not null)
        {
            div.appendChild(label);
            if (label.Decorator is not null)
            {
                div.appendChild(label.Decorator);
            }
        }

        currentRow!.appendChild(div);
        //  Add child.
        cols += 2;

        Hbox box;
        if (editorTo is not null)
        {
            box = new Hbox();
            box.appendChild(editor.getComponent());
        }
        else
        {
            currentRow.appendChild(editor.getComponent());
            m_separators.Add(null);
            return;
        }

        //  The 2nd range editor.
        editorTo.fillHorizontal();
        //  Setup editor context menu.
        popupMenu = editorTo.getPopupMenu();
        if (popupMenu is not null)
        {
            popupMenu.addMenuListener(editorTo as ContextMenuListener);
            mainPanel?.appendChild(popupMenu);
        }

        var separator = new Label(" - ");
        m_separators.Add(separator);
        box.appendChild(separator);
        box.appendChild(editorTo.getComponent());
        //  Add.
        currentRow.appendChild(box);
    }

    /// <summary>Java <c>configColumns(WEditor, WEditor)</c>: starts a new row when the editors do not fit.</summary>
    private void configColumns(WEditor? editor, WEditor? editorTo)
    {
        var maxToAdd = GetColumns() * 2;
        var columnsToAdd = GetColumns();
        //  For To field.
        if (editorTo is not null)
        {
            columnsToAdd += 2;
        }

        //  Verify if is new row or not.
        if (cols + columnsToAdd > maxToAdd || currentRow is null)
        {
            cols = 0;
            currentRow = new Row();
            rows!.appendChild(currentRow);
        }

        _ = editor;
    }

    /// <summary>Java <c>setComponentVisibility(int, Boolean, Boolean)</c>.</summary>
    public override void SetComponentVisibility(int index, bool visible, bool isRange)
    {
        var editor = GetEditor(index) as WEditor;
        var editorTo = GetEditorTo(index) as WEditor;
        if (editor is null)
        {
            return;
        }

        if (visible)
        {
            if (!editor.isVisible())
            {
                editor.setVisible(true);  // Also makes the label visible.
                if (isRange && editorTo is not null)
                {
                    if (index < m_separators.Count)
                    {
                        m_separators[index]?.setVisible(true);
                    }

                    editorTo.setVisible(true);
                }
            }
        }
        else if (editor.isVisible())
        {
            editor.setVisible(false);  // Also hides the label.
            if (isRange && editorTo is not null)
            {
                if (index < m_separators.Count)
                {
                    m_separators[index]?.setText("");
                }

                editorTo.setVisible(false);
            }
        }
    }

    /// <summary>Java <c>getComboItem(String saveName)</c>: the saved-parameter combo item with the label.</summary>
    public ComboItem? getComboItem(string? saveName)
    {
        if (saveName is null)
        {
            return null;
        }

        foreach (var item in fSavedName.Items)
        {
            if (item is not null && saveName.Equals(item.getLabel()))
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Java <c>loadQuerySaved()</c>: fills the saved-parameter combo from <c>AD_PInstance</c>.</summary>
    private void loadQuerySaved()
    {
        //  User query.
        var savedParams = GetSavedInstances(true);
        fSavedName.removeAllItems();
        if (savedParams is not null)
        {
            foreach (var instance in savedParams)
            {
                fSavedName.appendItem(instance.Name ?? string.Empty);
            }
        }

        fSavedName.setValue("");
    }

    /// <summary>Java <c>lockUI(ProcessInfo)</c> (ASyncProcess).</summary>
    public void lockUI(ProcessInfo pi)
    {
        if (isLocked)
        {
            return;
        }

        //  Validate parent.
        if (parent?.getParentProcess() is ASyncProcess parentProcess)
        {
            parentProcess.LockUI(pi);
        }
    }

    /// <summary>Java <c>unlockUI(ProcessInfo)</c> (ASyncProcess): hides the busy dialog, opens the result and closes the
    /// dialog for a successful report.</summary>
    public void unlockUI(ProcessInfo pi)
    {
        isLocked = false;
        if (parent?.getParentProcess() is ASyncProcess parentProcess)
        {
            hideBusyDialog();
            if (parent.isEmbedded())
            {
                dispose();
            }

            parentProcess.UnlockUI(pi);
            return;
        }

        //  Avoid close dialog when a report is executed.
        if ((IsReport() && pi.IsError()) || !IsReport())
        {
            if (progressWindow is not null)
            {
                //  Move message div to center to give more space to display potentially very long log info.
                parameterPanel?.detach();
                centerPanel?.removeChild(parameterPanel);
                centerPanel?.setStyle("overflow-y:auto");
                var messageHtml = new Html(GetLogInfo(false));
                centerPanel?.appendChild(messageHtml);
                centerPanel?.setAutoscroll(true);
                parent?.validateScreen();
            }
        }

        hideBusyDialog();
        //  Show result.
        OpenResult();
        //  Hide.
        if (IsReport() && !pi.IsError())
        {
            dispose();
        }
    }

    /// <summary>Java <c>isUILocked()</c>.</summary>
    public bool isUILocked() => isLocked;

    //  ---- ASyncProcess (Compiere.Util.ASyncProcess, Java compiere.util.ASyncProcess) ----

    /// <inheritdoc />
    public void LockUI(ProcessInfo pi) => lockUI(pi);

    /// <inheritdoc />
    public void UnlockUI(ProcessInfo pi) => unlockUI(pi);

    /// <inheritdoc />
    bool ASyncProcess.IsUILocked() => isUILocked();

    /// <inheritdoc />
    public void ExecuteASync(ProcessInfo pi) => executeASync(pi);

    /// <summary>Java <c>executeASync(ProcessInfo)</c> - empty in Java.</summary>
    public void executeASync(ProcessInfo pi)
    {
        _ = pi;
    }

    /// <summary>Java <c>executeASync(ProcessInfo)</c> for callers that pass an untyped process info.</summary>
    public void executeASync(object? pi)
    {
        if (pi is ProcessInfo info)
        {
            executeASync(info);
        }
    }

    /// <summary>Java <c>init()</c>: initialises the controller (load, editors, components, formatting, defaults).</summary>
    public void init() => _ = Init();

    /// <summary>Java <c>runProcess()</c>: runs the process through the server process controller.</summary>
    public void runProcess()
    {
        GetProcessInfo().SetPrintPreview(true);

        //  #1926: let the process know the interface is ZK so exports are located correctly.
        GetProcessInfo().SetInterfaceType(ProcessInfo.INTERFACE_TYPE_ZK);

        var worker = new ServerProcessCtl(this, GetProcessInfo(), null);
        worker.Run();
    }

    /// <summary>Java <c>process()</c>: saves the parameters and runs the process.</summary>
    public void process() => process(null);

    /// <summary>Java <c>process(String saveName)</c>: saves the parameters; when valid, shows the busy dialog and runs
    /// <see cref="runProcess"/> (Java posts an <c>AuEcho</c> that invokes it on the server).</summary>
    public void process(string? saveName)
    {
        if (saveOrUpdateParameters(saveName) is null)
        {
            showBusyDialog();
            if (parent is not null)
            {
                parent.runProcess();
            }
            else
            {
                //  The browser creates the panel without a dialog and executes it through this panel: run directly.
                runProcess();
            }
        }
    }

    /// <summary>Java <c>afterInit()</c>: starts automatically when the process allows it, otherwise loads the saved
    /// parameters and focuses OK.</summary>
    public override void AfterInit()
    {
        //  BR [ 265 ].
        ValidateAutoStart();

        if (!IsAutoStart())
        {
            loadQuerySaved();
            //  #1975: focus OK so Enter runs the process (bOK may be null without buttons, e.g. the smart browser).
            bOK?.setFocus(true);
        }
        else if (parent?.getParentProcess() is null)
        {
            //  Java: Events.postEvent("onClick", bOK, null). The port has no ZK event queue: invoke the OK handler.
            if (bOK is not null)
            {
                onEvent(new ZkEvent("onClick", bOK, null));
            }
        }
    }

    /// <summary>Java <c>afterInit()</c> alias of <see cref="AfterInit"/>.</summary>
    public void afterInit() => AfterInit();

    /// <summary>Java <c>saveOrUpdateParameters(String saveName)</c>: updates the selected saved instance, or saves the
    /// parameters as a new/unnamed instance; reports errors via FDialog.</summary>
    private string? saveOrUpdateParameters(string? saveName)
    {
        string? saveError;
        var lastRun = ("** " + Msg.GetMsg(Env.GetCtx(), "LastRun") + " **").Equals(saveName);
        if (fSavedName is not null && !lastRun)
        {
            if (fSavedName.getSelectedIndex() > -1)
            {
                saveError = UpdateInstance(saveName);
                if (saveError is not null)
                {
                    FDialog.error(GetWindowNo(), getPanel(), "Error", saveError);
                }
            }
            else
            {
                saveError = SaveParameters(saveName);
                if (saveError is not null)
                {
                    FDialog.error(GetWindowNo(), getPanel(), "Error", saveError);
                }
            }
        }
        else
        {
            saveError = SaveParameters();
        }

        return saveError;
    }

    /// <summary>Java <c>showBusyDialog()</c>: shows the "processing" dialog.</summary>
    private void showBusyDialog()
    {
        progressWindow = new BusyDialog();
        //  Java: progressWindow.setPage(((Window) parent.getParentContainer()).getPage()); the port has no ZK Page.
        progressWindow.doHighlighted();
    }

    /// <summary>Java <c>hideBusyDialog()</c>: detaches and disposes the busy dialog.</summary>
    private void hideBusyDialog()
    {
        if (progressWindow is not null)
        {
            progressWindow.detach();
            progressWindow.dispose();
            progressWindow = null;
        }
    }

    /// <summary>Java <c>saveParameters()</c>: validates + saves; reports a "FillMandatory" error through FDialog.</summary>
    public override string? SaveParameters()
    {
        var validError = base.SaveParameters();
        if (validError is not null)
        {
            FDialog.error(GetWindowNo(), getPanel(), "FillMandatory", validError);
        }

        return validError;
    }

    /// <summary>Java <c>validateParameters()</c>: validates the fields; reports a "FillMandatory" error through FDialog.
    /// </summary>
    public override string? ValidateParameters()
    {
        var validError = base.ValidateParameters();
        if (validError is not null)
        {
            FDialog.error(GetWindowNo(), getPanel(), "FillMandatory", validError);
        }

        return validError;
    }

    /// <summary>Java camelCase alias of <see cref="ValidateParameters"/>.</summary>
    public string? validateParameters() => ValidateParameters();

    /// <summary>Java camelCase alias of <see cref="SaveParameters()"/>.</summary>
    public string? saveParameters() => SaveParameters();

    /// <summary>Java <c>getQtyRow()</c>.</summary>
    public int getQtyRow() => qtyRow;

    /// <summary>Java <c>onEvent(Event)</c>: the OK / Cancel / Delete / saved-parameter-combo events.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;
        string? saveName = null;
        var lastRun = false;
        if (fSavedName.getRawText() is not null)
        {
            saveName = fSavedName.getRawText();
            lastRun = ("** " + Msg.GetMsg(Env.GetCtx(), "LastRun") + " **").Equals(saveName);
        }

        //  Ok.
        if (ReferenceEquals(target, bOK))
        {
            SetIsOkPressed(true);
            if (IsOnlyPanel())
            {
                //  Check if saving parameters is complete.
                if (saveOrUpdateParameters(saveName) is null)
                {
                    //  Save parameters.
                    dispose();
                }
            }
            else if (IsProcessed())
            {
                dispose();
            }
            else
            {
                //  Print format on report para.
                if (fReportType.getSelectedItem()?.getValue() is { } reportType)
                {
                    GetProcessInfo().SetReportType(reportType.ToString());
                }

                if (fPrintFormat?.getValue() is { } printFormatValue)
                {
                    var format = MPrintFormat.Get(Env.GetCtx(), Convert.ToInt32(printFormatValue), false);
                    if (format is not null)
                    {
                        if (Ini.IsClient())
                        {
                            GetProcessInfo().SetTransientObject(format);
                        }
                        else
                        {
                            GetProcessInfo().SetSerializableObject(format);
                        }
                    }
                }

                //  BR [ 265 ].
                process(saveName);
            }
        }
        else if (ReferenceEquals(target, bCancel) || evt?.getName() == "onCancel")
        {
            dispose();
        }
        else if (ReferenceEquals(target, bDelete) && fSavedName is not null && !lastRun)
        {
            var selected = fSavedName.getSelectedItem();
            if (selected is not null)
            {
                DeleteInstance(selected.getLabel());
            }

            //  #1975: focus stays with the save parameters field.
            loadQuerySaved();
        }
        else if (ReferenceEquals(target, fSavedName))
        {
            //  Load saved parameters.
            LoadParameters(saveName);
            var enabled = !Util.IsEmpty(saveName);
            bDelete.setEnabled(enabled && fSavedName!.getSelectedIndex() > -1 && !lastRun);
            //  #1975: focus OK so Enter runs the process.
            bOK?.setFocus(true);
        }
    }

    /// <summary>Java <c>openResult(MQuery query)</c>: zooms to the query.</summary>
    public override void OpenResult(MQuery query) => AEnv.zoom(query);

    /// <summary>Java <c>openResult(MQuery query)</c> with a nullable query (the port's AEnv.zoom accepts null).</summary>
    public void openResult(MQuery? query)
    {
        if (query is not null)
        {
            AEnv.zoom(query);
        }
    }

    /// <summary>Java ZK <c>Html</c> stand-in: a panel that keeps its HTML content string.</summary>
    private sealed class Html : Panel
    {
        /// <summary>Java <c>Html()</c>.</summary>
        public Html()
        {
        }

        /// <summary>Java <c>Html(String html)</c>.</summary>
        public Html(string? content)
        {
            Content = content;
        }

        /// <summary>The HTML content (Java <c>getContent()</c>/<c>setContent(String)</c>).</summary>
        public string? Content { get; private set; }

        /// <summary>Java <c>setContent(String)</c>.</summary>
        public void setContent(string? content) => Content = content;

        /// <summary>Java <c>getContent()</c>.</summary>
        public string? getContent() => Content;
    }
}
