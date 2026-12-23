using Compiere.Model.Core;
using Compiere.Print;
using Compiere.Model.Process;
using Adempiere.Core.Domains.Models;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// The Swing view of a process parameter panel: it renders the fields as a two-dimensional editor grid with labels and
/// range separators, hosts the OK/Cancel/Print buttons, the saved-parameter selector and — for reports — the print-format
/// and report-type selectors, and displays the process log when the run finishes. Port of
/// <c>org.compiere.apps.ProcessPanel</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → WinForms docking (<see cref="Control.Dock"/>); <c>FlowLayout</c> →
/// <see cref="FlowLayoutPanel"/>; <c>GridLayout</c> → the nested panels keep the same grouping.
/// <c>Box.createHorizontalStrut(12)</c> → a 12 px spacer panel. The Java <c>getPreferredSize</c> overrides of
/// <c>mainPanel</c>/<c>message</c>/<c>messagePane</c> (Swing sizing hacks) become <see cref="Control.MinimumSize"/> and
/// the maximum size of the scroll pane.</item>
/// <item><c>ALayout</c>/<c>ALayoutConstraint</c> → the ported <see cref="ALayout"/>/<see cref="ALayoutConstraint"/>, added
/// through <see cref="ALayout.AddLayoutComponent(Control, object?)"/>; the centre panel is created with
/// <c>new CPanel(new ALayout())</c>.</item>
/// <item><c>JEditorPane</c> (the HTML message/log) → the ported <see cref="CTextPane"/>: WinForms has no HTML editor pane,
/// so the markup Java renders (bold description, paragraphs, coloured summary) is shown as text. The text itself is built
/// by <see cref="ProcessController.GetTextMsg"/> / <see cref="ProcessController.GetLogInfo"/> exactly as in Java.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JComboBox</c> → <see cref="CComboBox"/>;
/// <c>CComboBoxEditable</c> → <see cref="CComboBoxEditable"/>; <c>VLookup</c> → the ported
/// <see cref="Compiere.Apps.Search.VLookup"/>.</item>
/// <item><c>ActionListener</c> → the handler <see cref="HandleAction"/> wired to the buttons'
/// <see cref="Control.Click"/> events and to <see cref="ConfirmPanel.AddActionListener"/>; the Java
/// <c>e.getSource()</c> identity tests become the <c>source</c> parameter.</item>
/// <item><c>ADialog.error(windowNo, comp, "Msg", detail)</c>: the ported <see cref="ADialog"/> has the three-argument
/// <see cref="ADialog.Error"/>/<see cref="ADialog.Warn"/> only, so the detail is composed with
/// <see cref="Msg.GetMsg(IDictionary{string,object}, string, object?[])"/> and passed as the message — the same text the
/// Java dialog showed. <c>ADialog.ask</c> maps to <see cref="ADialog.Ask"/>.</item>
/// <item><c>ReportCtl.startDocumentPrint(type, recordId, this, windowNo, true)</c> → the ported
/// <see cref="ServerReportCtl.StartDocumentPrint(int, MPrintFormat?, int, string?, ProcessInfo?)"/>; the client
/// <c>ReportCtl</c> (print/queue/preview routing and the report viewer) is not ported, so the document print starts through
/// the server controller with the default print format, and the parent/window/preview arguments have no counterpart.</item>
/// <item><c>AEnv.zoom(MQuery)</c> is not part of the ported <c>AEnv</c> (that file is outside this batch), so
/// <see cref="OpenResult(MQuery)"/> carries a local <see cref="Zoom"/> that reproduces Java's body: resolve
/// <c>AD_Window_ID</c>/<c>PO_Window_ID</c> from <c>AD_Table</c>, pick the PO window when the record is not an SO
/// transaction, open the window with the query and show it. The table name is passed separately because the ported
/// <see cref="MQuery"/> keeps its table name private.</item>
/// <item><c>Env.getWindow(windowNo)</c> (the owner form of the dialog loops) → <see cref="Control.FindForm"/> of the panel
/// (<see cref="GetPanel"/>), because the ported <c>Env</c> does not keep a window-number→window map and
/// <see cref="ProcessController"/> is a controller, not a <see cref="Control"/>.</item>
/// <item><c>bOK.doClick()</c> → <see cref="Button.PerformClick"/>; <c>setEnabled</c> → <see cref="Control.Enabled"/>;
/// <c>mainPanel.validate()</c> → <see cref="Control.PerformLayout()"/>.</item>
/// <item><c>editorTo.setVisible(...)</c> in <see cref="SetComponentVisibility"/> → <see cref="Control.Visible"/> through a
/// <see cref="Control"/> cast: <see cref="VEditor"/> is a contract without window members, while every editor is a WinForms
/// control (the substitution the <c>CEditor</c> remarks document).</item>
/// <item><c>instance.getAD_PInstance_ID()</c> → the generated <see cref="MPInstance.AD_PInstance_ID"/> property;
/// <c>Util.isEmpty(...)</c> → <c>Compiere.Util.Util.IsEmpty</c> (the bare <c>Util</c> would bind to the namespace).</item>
/// </list>
/// <para>All Java members are ported: the three constructors, <c>initComponents</c>, <c>afterInit</c>, <c>setResult</c>,
/// <c>getPanel</c>, <c>createEditor</c>, <c>formatEditor</c>, <c>configColumns</c>, <c>dynamicDisplay</c>,
/// <c>setComponentVisibility</c>, <c>saveParameters</c>, <c>getDefaultButton</c>, <c>lockUI</c>/<c>unlockUI</c>/
/// <c>isUILocked</c>/<c>executeASync</c>, <c>dispose</c>, <c>actionPerformed</c>, <c>saveOrUpdateParameters</c>,
/// <c>afterProcessTask</c>, <c>printShipments</c>, <c>loadQuerySaved</c>, <c>printInvoices</c>,
/// <c>validateParameters</c> and <c>openResult</c>.</para>
/// </remarks>
public class ProcessPanel : ProcessController, ASyncProcess
{
    /// <summary>The separator width used to size the parameter grid rows (Java <c>SEPARATOR</c>).</summary>
    private const int SEPARATOR = 25;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ProcessPanel));

    /// <summary>Layout column cursor (Java <c>cols</c>).</summary>
    private int m_cols;

    /// <summary>Layout row cursor (Java <c>row</c>).</summary>
    private int m_row;

    /// <summary>The record ids returned by the process (Java <c>ids</c>).</summary>
    private int[]? m_ids;

    /// <summary>The owning dialog (Java <c>parent</c>).</summary>
    private readonly IProcessDialog? m_parent;

    /// <summary>Range separators by editor index (Java <c>m_separators</c>).</summary>
    private readonly List<CLabel?> m_separators = [];

    /// <summary>Centre panel that holds the editors (Java <c>centerPanel</c>).</summary>
    private CPanel m_centerPanel = null!;

    /// <summary>The editor layout (Java <c>centerPanel</c>'s <c>ALayout</c>).</summary>
    private ALayout m_centerLayout = null!;

    /// <summary>Scroll pane around the centre panel (Java <c>parameterScrollPane</c>).</summary>
    private CScrollPane m_parameterScrollPane = null!;

    /// <summary>South panel (Java <c>southPanel</c>).</summary>
    private CPanel m_southPanel = null!;

    /// <summary>Left half of the south panel (Java <c>leftPanel</c>).</summary>
    private FlowLayoutPanel m_leftPanel = null!;

    /// <summary>Right half of the south panel (Java <c>rightPanel</c>).</summary>
    private FlowLayoutPanel m_rightPanel = null!;

    /// <summary>OK button (Java <c>bOK</c>).</summary>
    private CButton m_bOK = null!;

    /// <summary>Cancel button (Java <c>bCancel</c>).</summary>
    private CButton m_bCancel = null!;

    /// <summary>Print-screen button (Java <c>bPrint</c>).</summary>
    private CButton m_bPrint = null!;

    /// <summary>Saved-parameter selector (Java <c>fSavedName</c>).</summary>
    private CComboBoxEditable m_fSavedName = null!;

    /// <summary>Delete-saved-parameter button (Java <c>bDelete</c>).</summary>
    private CButton m_bDelete = null!;

    /// <summary>Saved-parameter label (Java <c>lSaved</c>).</summary>
    private CLabel m_lSaved = null!;

    /// <summary>Print format lookup (Java <c>fPrintFormat</c>).</summary>
    private Compiere.Apps.Search.VLookup? m_fPrintFormat;

    /// <summary>Report type selector (Java <c>fReportType</c>).</summary>
    private readonly CComboBox m_fReportType = new();

    /// <summary>Print format label (Java <c>lPrintFormat</c>).</summary>
    private readonly CLabel m_lPrintFormat = new(Msg.GetMsg(Env.GetCtx(), "PrintFormat"));

    /// <summary>Report type label (Java <c>lReportType</c>).</summary>
    private readonly CLabel m_lReportType = new(Msg.GetMsg(Env.GetCtx(), "ReportType"));

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new() { MinimumSize = new Size(500, 100), Dock = DockStyle.Fill };

    /// <summary>HTML message / process log (Java <c>message</c>).</summary>
    private readonly CTextPane m_message = new();

    /// <summary>Scroll pane around the message (Java <c>messagePane</c>).</summary>
    private CScrollPane m_messagePane = null!;

    /// <summary>Whether the UI is locked by a running process (Java <c>isLocked</c>).</summary>
    private bool m_isLocked;

    /// <summary>Narrowest label width seen (Java <c>labelMinWidth</c>).</summary>
    private int m_labelMinWidth;

    /// <summary>Narrowest editor width seen (Java <c>fieldMinWidth</c>).</summary>
    private int m_fieldMinWidth;

    /// <summary>Creates the panel with the one-column layout (Java <c>ProcessPanel(int, ProcessInfo)</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    public ProcessPanel(int windowNo, ProcessInfo pi)
        : base(windowNo, pi)
    {
    }

    /// <summary>Creates the panel with a column count (Java <c>ProcessPanel(int, ProcessInfo, int)</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    /// <param name="column">the column count.</param>
    public ProcessPanel(int windowNo, ProcessInfo pi, int column)
        : base(windowNo, pi, column)
    {
    }

    /// <summary>Creates the panel for a dialog (Java <c>ProcessPanel(IProcessDialog, int, ProcessInfo, int)</c>).</summary>
    /// <param name="parent">the owning dialog.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    /// <param name="column">the column count.</param>
    public ProcessPanel(IProcessDialog? parent, int windowNo, ProcessInfo pi, int column)
        : base(windowNo, pi, column)
    {
        m_parent = parent;
    }

    /// <summary>Builds the panel's display structure (Java <c>initComponents</c>).</summary>
    public override void InitComponents()
    {
        m_centerLayout = new ALayout();
        m_centerPanel = new CPanel(m_centerLayout);
        m_parameterScrollPane = new CScrollPane(m_centerPanel) { Dock = DockStyle.Fill };

        //	Buttons
        m_southPanel = new CPanel { Dock = DockStyle.Bottom, Height = 36 };
        m_leftPanel = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        m_rightPanel = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        m_bOK = ConfirmPanel.CreateOKButton(true);
        m_bCancel = ConfirmPanel.CreateCancelButton(true);
        m_bPrint = ConfirmPanel.CreatePrintButton(true);

        //	FR [ 299 ]
        m_fSavedName = new CComboBoxEditable { Width = 160 };
        m_bDelete = ConfirmPanel.CreateDeleteButton(true);

        m_lSaved = new CLabel(Msg.GetMsg(Env.GetCtx(), "SavedParameter"));
        m_bDelete.Click += (_, _) => HandleAction(m_bDelete);
        m_bOK.Click += (_, _) => HandleAction(m_bOK);
        m_bCancel.Click += (_, _) => HandleAction(m_bCancel);
        m_bPrint.Click += (_, _) => HandleAction(m_bPrint);

        m_southPanel.Controls.Add(m_rightPanel);
        m_southPanel.Controls.Add(m_leftPanel);
        m_leftPanel.Controls.Add(m_lSaved);
        m_leftPanel.Controls.Add(m_fSavedName);
        m_leftPanel.Controls.Add(m_bDelete);
        m_rightPanel.Controls.Add(m_bPrint);
        m_rightPanel.Controls.Add(m_bCancel);
        m_rightPanel.Controls.Add(m_bOK);

        //	Editors
        m_messagePane = new CScrollPane(m_message) { Dock = DockStyle.Top, Height = 120, MaximumSize = new Size(600, 300) };
        m_message.SetContentType("text/html");
        m_message.SetEditable(false);
        m_message.SetBackground(false);
        m_message.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();

        if (IsShowDescription())
        {
            m_mainPanel.Controls.Add(m_messagePane);
        }

        m_parameterScrollPane.AutoScroll = true;

        m_mainPanel.Controls.Add(m_parameterScrollPane);
        if (IsShowDescription() || IsShowButtons())
        {
            m_messagePane.BringToFront();
        }

        //	FR [ 299 ]
        m_fSavedName.SetEditable(true);
        m_fSavedName.SetReadWrite(true);
        m_fSavedName.SelectedIndexChanged += (_, _) => HandleAction(m_fSavedName);

        //	Add buttons
        if (IsShowButtons())
        {
            if (IsReport())
            {
                var lookup = ListPrintFormat();
                if (lookup is not null)
                {
                    m_fPrintFormat = new Compiere.Apps.Search.VLookup("AD_PrintFormat_ID", false, false, true, lookup)
                    {
                        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground(),
                    };
                    //	Java: fPrintFormat.addActionListener(this) — the ported VLookup exposes an EventHandler list.
                    m_fPrintFormat.AddActionListener((_, _) => HandleAction(m_fPrintFormat));
                }

                var role = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
                var isAllowHtmlView = role.Allow_HTML_View == "Y";
                var isAllowXlsView = role.Allow_XLS_View == "Y";
                var type = MSysConfig.GetValue("ZK_REPORT_TABLE_OUTPUT_TYPE", Env.GetAD_Client_ID(Env.GetCtx()));
                if (type == "XLS")
                {
                    type = "X";
                }

                if (type == "XLSX")
                {
                    type = "XX";
                }

                if (type == "HTML")
                {
                    type = "H";
                }

                ValueNamePair? selection = null;
                m_fReportType.Items.Clear();
                var pdf = new ValueNamePair("P", "PDF");
                _ = m_fReportType.Items.Add(pdf);
                if (pdf.Value == type)
                {
                    selection = pdf;
                }

                if (isAllowXlsView)
                {
                    var excel = new ValueNamePair("X", "Excel");
                    var xlsx = new ValueNamePair("XX", "XLSX");
                    _ = m_fReportType.Items.Add(excel);
                    _ = m_fReportType.Items.Add(xlsx);
                    if (excel.Value == type || type == "X")
                    {
                        selection = excel;
                    }

                    if (xlsx.Value == type)
                    {
                        selection = xlsx;
                    }
                }

                if (isAllowHtmlView)
                {
                    var html = new ValueNamePair("H", "HTML");
                    _ = m_fReportType.Items.Add(html);
                    if (html.Value == type)
                    {
                        selection = html;
                    }
                }

                if (selection is not null)
                {
                    m_fReportType.SelectedItem = selection;
                }
                else
                {
                    m_fReportType.SelectedIndex = 0;
                }

                m_leftPanel.Controls.Add(m_lPrintFormat);
                if (m_fPrintFormat is not null)
                {
                    m_leftPanel.Controls.Add(m_fPrintFormat);
                }

                m_leftPanel.Controls.Add(m_lReportType);
                m_leftPanel.Controls.Add(m_fReportType);
            }

            m_mainPanel.Controls.Add(m_southPanel);
        }

        //	Set text
        m_message.SetText(GetTextMsg());
    }

    /// <summary>Runs the post-init step: auto-start or load the saved parameter sets (Java <c>afterInit</c>).</summary>
    public override void AfterInit()
    {
        //	BR [ 265 ]
        ValidateAutoStart();
        m_mainPanel.PerformLayout();

        //	If is auto start
        if (IsAutoStart())
        {
            m_bOK.PerformClick();
        }
        else
        {
            LoadQuerySaved();
        }

        m_fSavedName.SelectedIndexChanged += (_, _) => HandleAction(m_fSavedName);
    }

    /// <summary>Appends the process result to the message (Java <c>setResult</c>).</summary>
    /// <param name="textMsg">the text to append.</param>
    public void SetResult(string? textMsg)
    {
        var currentText = new System.Text.StringBuilder(GetTextMsg());
        currentText.Append(textMsg);
        m_message.SetText(currentText.ToString());
        m_message.SetCaretPosition(m_message.GetText().Length);	//	scroll down
    }

    /// <summary>The main panel (Java <c>getPanel</c>).</summary>
    /// <returns>the panel.</returns>
    public CPanel GetPanel() => m_mainPanel;

    /// <summary>Creates the editor of a field (Java <c>createEditor</c>).</summary>
    /// <param name="field">the field.</param>
    /// <returns>the editor.</returns>
    public override CEditor CreateEditor(GridField field) => VEditorFactory.GetEditor(field, false)!;

    /// <summary>
    /// Adds the label/editor (and range separator/editor) of a field to the grid (Java <c>formatEditor</c>).
    /// </summary>
    /// <param name="editor1">the editor.</param>
    /// <param name="editor2">the "To" editor, or <see langword="null"/>.</param>
    public override void FormatEditor(CEditor editor1, CEditor? editor2)
    {
        Log.Fine("");

        if (editor1 is not VEditor editor)
        {
            return;
        }

        var editorTo = editor2 as VEditor;
        ConfigColumns(editor, editorTo);

        //	Create the label.
        var label = VEditorFactory.GetLabel(editor.GetField());
        if (label is null)
        {
            AddToGrid(new Panel { Width = 12, Height = 1 });	//	left gap
        }
        else
        {
            var currentWidth = label.PreferredSize.Width;
            m_labelMinWidth = Math.Max(currentWidth, m_labelMinWidth);
            AddToGrid(label);
        }

        var component = (Control)editor;
        m_fieldMinWidth = Math.Max(component.PreferredSize.Width, m_fieldMinWidth);
        AddToGrid(component);

        //	To
        if (editorTo is null)
        {
            m_separators.Add(null);
            return;
        }

        var dash = new CLabel(" - ");
        AddToGrid(dash);
        m_separators.Add(dash);
        AddToGrid((Control)editorTo);
    }

    /// <summary>Adds a control at the current grid position (Java <c>centerPanel.add(comp, new ALayoutConstraint(row, cols++))</c>).</summary>
    /// <param name="component">the control.</param>
    private void AddToGrid(Control component)
    {
        m_centerPanel.Controls.Add(component);
        m_centerLayout.AddLayoutComponent(component, new ALayoutConstraint(m_row, m_cols++));
    }

    /// <summary>Moves to the next grid row when the current one is full (Java <c>configColumns</c>).</summary>
    /// <param name="editor">the editor.</param>
    /// <param name="editorTo">the "To" editor, or <see langword="null"/>.</param>
    private void ConfigColumns(VEditor editor, VEditor? editorTo)
    {
        _ = editor;
        var maxToAdd = GetColumns() * 2;
        var columnsToAdd = GetColumns();

        //	for the "To" field
        if (editorTo is not null)
        {
            columnsToAdd += 2;
        }

        if (m_cols + columnsToAdd > maxToAdd)
        {
            m_cols = 0;
            m_row++;
        }
    }

    /// <summary>Applies the field defaults and sizes the parameter grid (Java <c>dynamicDisplay</c>).</summary>
    protected override void DynamicDisplay()
    {
        m_centerPanel.MinimumSize =
            new Size(m_labelMinWidth + m_fieldMinWidth + SEPARATOR, (m_row + 1) * SEPARATOR);
        base.DynamicDisplay();
    }

    /// <summary>Shows or hides the label/editor pair of a field (Java <c>setComponentVisibility</c>).</summary>
    /// <param name="index">the editor index.</param>
    /// <param name="visible">whether it is visible.</param>
    /// <param name="isRange">whether the editor is a range.</param>
    public override void SetComponentVisibility(int index, bool visible, bool isRange)
    {
        if (index < 0 || index >= GetFieldSize())
        {
            return;
        }

        var editor = GetEditor(index) as VEditor;
        var editorTo = GetEditorTo(index) as VEditor;
        if (editor?.GetField() is not { } field)
        {
            return;
        }

        foreach (Control comp in m_centerPanel.Controls)
        {
            if (!string.Equals(field.GetColumnName(), comp.Name, StringComparison.Ordinal))
            {
                continue;
            }

            if (visible)
            {
                if (!comp.Visible)
                {
                    comp.Visible = true;
                    //	FR [ 349 ]
                    if (isRange && editorTo is not null)
                    {
                        SetSeparatorVisible(index, true, " - ");
                        //	Java: editorTo.setVisible(true) — VEditor has no Visible member; every editor is a WinForms
                        //	control, so the property is used through the Control cast (see CEditor remarks).
                        ((Control)editorTo).Visible = true;
                    }
                }
            }
            else if (comp.Visible)
            {
                comp.Visible = false;
                if (isRange && editorTo is not null)
                {
                    SetSeparatorVisible(index, false, string.Empty);
                    //	Java: editorTo.setVisible(false) — see the note above.
                    ((Control)editorTo).Visible = false;
                }
            }
        }
    }

    /// <summary>Shows or hides the range separator of an editor index (helper of <see cref="SetComponentVisibility"/>).</summary>
    /// <param name="index">the editor index.</param>
    /// <param name="visible">whether the separator is visible.</param>
    /// <param name="text">the separator text.</param>
    private void SetSeparatorVisible(int index, bool visible, string text)
    {
        if (index >= m_separators.Count || m_separators[index] is not { } separator)
        {
            return;
        }

        separator.Text = text;
        separator.Visible = visible;
    }

    /// <summary>Validates and saves the parameters, reporting the validation error (Java <c>saveParameters</c>).</summary>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public override string? SaveParameters()
    {
        var validError = base.SaveParameters();
        if (validError is not null)
        {
            ADialog.Error(GetWindowNo(), GetPanel().FindForm(), Msg.GetMsg(Env.GetCtx(), "FillMandatory", [validError]));
        }

        return validError;
    }

    /// <summary>The window's default button (Java <c>getDefaultButton</c>).</summary>
    /// <returns>the OK button.</returns>
    public CButton GetDefaultButton() => m_bOK;

    /// <summary>Locks the panel while the process runs (Java <c>lockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi)
    {
        _ = pi;
        m_isLocked = true;
        m_bOK.Text = string.Empty;
        m_bOK.Enabled = false;
        m_mainPanel.Enabled = false;
    }

    /// <summary>Unlocks the panel and shows the process log (Java <c>unlockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        SetResult(GetLogInfo(false));
        m_ids = pi.GetIDs();

        m_bOK.Enabled = true;
        m_mainPanel.Enabled = true;
        m_isLocked = false;

        //	No longer needed — hide to give more space to the log.
        m_mainPanel.Controls.Remove(m_messagePane);
        m_mainPanel.Controls.Remove(m_parameterScrollPane);
        m_mainPanel.Controls.Remove(m_southPanel);
        m_mainPanel.Controls.Add(m_messagePane);
        m_messagePane.Dock = DockStyle.Fill;
        m_mainPanel.Controls.Add(m_southPanel);
        m_southPanel.Dock = DockStyle.Bottom;

        //	Validate the screen.
        m_parent?.ValidateScreen();
        m_parent?.ShowCenterScreen();

        AfterProcessTask();

        //	Close automatically.
        if (IsReport() && !pi.IsError())
        {
            Dispose();
        }

        //	If the process is a silent one and no errors occurred, close the dialog.
        if (GetShowHelp() == "S")
        {
            Dispose();
        }
    }

    /// <summary>Disposes the panel and, when embedded, its dialog (Java <c>dispose</c>).</summary>
    public override void Dispose()
    {
        base.Dispose();
        m_parent?.Dispose();
    }

    /// <summary>Whether the UI is locked (Java <c>isUILocked</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsUILocked() => m_isLocked;

    /// <summary>Executes the process asynchronously (Java <c>executeASync</c>; the worker does the work).</summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi)
    {
        _ = pi;
        Log.Config("-");
    }

    /// <summary>Handles a click on the OK, Cancel, Print, saved-name or delete controls (Java <c>actionPerformed</c>).</summary>
    /// <param name="source">the control that raised the event.</param>
    private void HandleAction(object? source)
    {
        //	FR [ 299 ]
        string? saveName = null;
        var lastRun = false;
        var pp = m_fSavedName.SelectedItem;
        if (pp is not null)
        {
            saveName = pp.ToString();
            lastRun = "** " + Msg.GetMsg(Env.GetCtx(), "LastRun") + " **" == saveName;
        }

        if (ReferenceEquals(source, m_bOK))
        {
            SetIsOkPressed(true);
            if (IsOnlyPanel())
            {
                //	Check if saving the parameters is complete.
                if (SaveOrUpdateParameters(saveName) is null)
                {
                    Dispose();
                }
            }
            else if (IsProcessed())
            {
                Dispose();
            }
            else
            {
                //	Print format on report parameter.
                if (m_fReportType.SelectedItem is ValueNamePair reportType && reportType.Value is not null)
                {
                    GetProcessInfo().SetReportType(reportType.Value.ToString());
                }

                if (m_fPrintFormat?.GetValue() is int printFormatId)
                {
                    var format = new MPrintFormat(Env.GetCtx(), printFormatId, null);
                    if (Ini.IsClient())
                    {
                        GetProcessInfo().SetTransientObject(format);
                    }
                    else
                    {
                        GetProcessInfo().SetSerializableObject(format);
                    }
                }

                //	BR [ 265 ]
                if (ValidateParameters() is null)
                {
                    if (SaveOrUpdateParameters(saveName) is null)
                    {
                        _ = ProcessCtl.Process(m_parent?.GetParentProcess(), GetWindowNo(), this, GetProcessInfo(), null);
                    }

                    if (m_parent?.IsEmbedded() == true)
                    {
                        Dispose();
                    }
                }
            }
        }
        else if (ReferenceEquals(source, m_bCancel))
        {
            Dispose();
        }
        else if (ReferenceEquals(source, m_bPrint))
        {
            m_parent?.PrintScreen();
        }
        else if (ReferenceEquals(source, m_fSavedName))
        {
            //	Load saved parameters.
            _ = LoadParameters(saveName);
            var enabled = !Compiere.Util.Util.IsEmpty(saveName);
            m_bDelete.Enabled = enabled && m_fSavedName.Items.Count > 1;
        }
        else if (ReferenceEquals(source, m_bDelete) && !lastRun)
        {
            if (m_fSavedName.SelectedItem is not null)
            {
                _ = DeleteInstance(saveName);
            }

            LoadQuerySaved();
        }
    }

    /// <summary>Saves or updates the parameters under a saved name (Java <c>saveOrUpdateParameters</c>).</summary>
    /// <param name="saveName">the saved name.</param>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    private string? SaveOrUpdateParameters(string? saveName)
    {
        string? saveError = null;
        var lastRun = "** " + Msg.GetMsg(Env.GetCtx(), "LastRun") + " **" == saveName;
        if (!lastRun)
        {
            if (m_fSavedName.SelectedIndex > -1)
            {
                saveError = UpdateInstance(saveName);
                if (saveError is not null)
                {
                    ADialog.Error(GetWindowNo(), GetPanel().FindForm(), Msg.GetMsg(Env.GetCtx(), "Error", [saveError]));
                }
            }
            else
            {
                saveError = SaveParameters(saveName);
                if (saveError is not null)
                {
                    ADialog.Error(GetWindowNo(), GetPanel().FindForm(), Msg.GetMsg(Env.GetCtx(), "Error", [saveError]));
                }
            }
        }

        return saveError;
    }

    /// <summary>Prints the invoices/shipments the process produced and opens the result (Java <c>afterProcessTask</c>).</summary>
    private void AfterProcessTask()
    {
        //	Something to do? (hard-coded process ids, as in Java)
        if (m_ids is not null && m_ids.Length > 0)
        {
            Log.Config("");
            if (GetProcessInfo().GetAD_Process_ID() == 119)
            {
                PrintInvoices();
            }
            else if (GetProcessInfo().GetAD_Process_ID() == 118)
            {
                PrintShipments();
            }
        }

        //	Show result.
        OpenResult();
    }

    /// <summary>Prints the shipments of the process result (Java <c>printShipments</c>).</summary>
    private void PrintShipments()
    {
        if (m_ids is null)
        {
            return;
        }

        if (!ADialog.Ask(GetWindowNo(), GetPanel().FindForm(), "PrintShipments"))
        {
            return;
        }

        var messageText = new System.Text.StringBuilder();
        messageText.Append("<p>").Append(Msg.GetMsg(Env.GetCtx(), "PrintShipments")).Append("</p>");
        SetResult(messageText.ToString());

        var retValue = ADialogDialog.A_CANCEL;
        do
        {
            //	Loop through all items.
            foreach (var M_InOut_ID in m_ids)
            {
                _ = ServerReportCtl.StartDocumentPrint(ReportEngine.SHIPMENT, null, M_InOut_ID, null, GetProcessInfo());
            }

            var d = new ADialogDialog(GetPanel().FindForm(),
                Env.GetHeader(Env.GetCtx(), GetWindowNo()),
                Msg.GetMsg(Env.GetCtx(), "PrintoutOK?"),
                ADialogDialog.QuestionMessage);
            retValue = d.GetReturnCode();
        }
        while (retValue == ADialogDialog.A_CANCEL);
    }

    /// <summary>Loads the saved parameter sets into the selector (Java <c>loadQuerySaved</c>).</summary>
    private void LoadQuerySaved()
    {
        //	User query.
        var savedParams = GetSavedInstances(true);
        m_fSavedName.Items.Clear();
        m_fSavedName.SetValue(string.Empty);
        foreach (var instance in savedParams ?? [])
        {
            _ = m_fSavedName.Items.Add(new KeyNamePair(instance.AD_PInstance_ID, instance.Name));
        }

        m_fSavedName.SelectedIndex = -1;
    }

    /// <summary>Prints the invoices of the process result (Java <c>printInvoices</c>).</summary>
    private void PrintInvoices()
    {
        if (m_ids is null)
        {
            return;
        }

        if (!ADialog.Ask(GetWindowNo(), GetPanel().FindForm(), "PrintInvoices"))
        {
            return;
        }

        var messageText = new System.Text.StringBuilder();
        messageText.Append("<p>").Append(Msg.GetMsg(Env.GetCtx(), "PrintInvoices")).Append("</p>");
        SetResult(messageText.ToString());

        var retValue = ADialogDialog.A_CANCEL;
        do
        {
            //	Loop through all items.
            foreach (var AD_Invoice_ID in m_ids)
            {
                _ = ServerReportCtl.StartDocumentPrint(ReportEngine.INVOICE, null, AD_Invoice_ID, null, GetProcessInfo());
            }

            var d = new ADialogDialog(GetPanel().FindForm(),
                Env.GetHeader(Env.GetCtx(), GetWindowNo()),
                Msg.GetMsg(Env.GetCtx(), "PrintoutOK?"),
                ADialogDialog.QuestionMessage);
            retValue = d.GetReturnCode();
        }
        while (retValue == ADialogDialog.A_CANCEL);
    }

    /// <summary>Validates the parameters and reports the missing mandatory fields (Java <c>validateParameters</c>).</summary>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public override string? ValidateParameters()
    {
        var validError = base.ValidateParameters();
        if (validError is not null)
        {
            ADialog.Error(GetWindowNo(), GetPanel().FindForm(), Msg.GetMsg(Env.GetCtx(), "FillMandatory", [validError]));
        }

        return validError;
    }

    /// <summary>Opens the query result in its window (Java <c>openResult(MQuery)</c> → <c>AEnv.zoom</c>).</summary>
    /// <param name="query">the query.</param>
    public override void OpenResult(MQuery query) => Zoom(GetResultTableName(), query);

    /// <summary>
    /// Local reproduction of the unported <c>AEnv.zoom(MQuery)</c>: resolve the window of the table, prefer the PO window
    /// when the record is not an SO transaction, open it with the query and show it.
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="query">the query.</param>
    private static void Zoom(string? tableName, MQuery? query)
    {
        if (Compiere.Util.Util.IsEmpty(tableName) || query is null)
        {
            return;
        }

        var adWindowId = DB.GetSQLValue(null,
            "SELECT AD_Window_ID FROM AD_Table WHERE TableName=?", tableName);
        var poWindowId = DB.GetSQLValue(null,
            "SELECT PO_Window_ID FROM AD_Table WHERE TableName=?", tableName);

        //	Nothing to zoom to.
        if (adWindowId == 0)
        {
            return;
        }

        //	PO Zoom?
        if (poWindowId != 0)
        {
            var isSoTrx = IsSoTrx(tableName!, query.GetWhereClause(false));
            if (!isSoTrx)
            {
                adWindowId = poWindowId;
            }
        }

        var window = new AWindow();
        if (!window.InitWindow(adWindowId, query))
        {
            return;
        }

        AEnv.AddToWindowManager(window);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            AEnv.ShowMaximized(window);
        }
        else
        {
            AEnv.ShowCenterScreen(window);
        }
    }

    /// <summary>
    /// Local reproduction of the unported <c>DB.isSOTrx(tableName, whereClause)</c>: a table without an <c>IsSOTrx</c>
    /// column counts as an SO transaction.
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="whereClause">the restriction.</param>
    /// <returns>the flag.</returns>
    private static bool IsSoTrx(string tableName, string? whereClause)
    {
        var hasColumn = DB.GetSQLValue(null,
            "SELECT COUNT(*) FROM AD_Column c"
            + " INNER JOIN AD_Table t ON (t.AD_Table_ID=c.AD_Table_ID)"
            + " WHERE t.TableName=? AND c.ColumnName='IsSOTrx'", tableName);
        if (hasColumn <= 0)
        {
            return true;
        }

        var sql = "SELECT IsSOTrx FROM " + tableName
            + (string.IsNullOrEmpty(whereClause) ? string.Empty : " WHERE " + whereClause);
        try
        {
            return DB.GetSQLValueStringEx(null, sql) != "N";
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
            return true;
        }
    }
}
