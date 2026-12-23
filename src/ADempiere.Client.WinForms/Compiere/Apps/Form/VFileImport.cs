using System.Text;
using Adempiere.Controller;
using Compiere.Apps;
using Compiere.Impexp;
using Compiere.Model.Core;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Fixed-length file import form: the charset/file selection, the import-format picker, the raw-data preview, the parsed
/// record preview and the import action. Port of <c>org.compiere.apps.form.VFileImport</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>FileImportController</c> and implements <c>FormPanel</c> and <c>ActionListener</c>; the port
/// extends <see cref="FileImportController"/>, implements <see cref="FormPanel"/> and maps the actions to
/// <see cref="ActionPerformed(string, Control?)"/>. The controller's abstract render hooks are the Java
/// <c>setBusy</c>/<c>clearView</c>/<c>clearPreview</c>/<c>fillView</c>/<c>addLine</c>/<c>fillInfoView</c> overrides.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JTextField</c> →
/// <see cref="CTextField"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JComboBox</c> → <see cref="CComboBox"/>;
/// <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JTextArea</c> → <see cref="CTextArea"/>;
/// <c>BorderFactory.createEtchedBorder()</c> → <see cref="BorderFactory.CreateEtchedBorder()"/> with
/// <see cref="CPanel.SetBorder"/>; the default <c>FlowLayout</c> of the north panel → a
/// <see cref="FlowLayoutPanel"/>.</item>
/// <item><c>GridBagLayout</c>/<c>Insets</c> of the preview → a <see cref="TableLayoutPanel"/> with one column per
/// import-format row (two rows: the column labels and the parsed values).</item>
/// <item><c>JFileChooser</c> → <see cref="OpenFileDialog"/> with the same directory, single selection and dialog title;
/// <c>frame.getContainer()</c> → <see cref="FormFrame.GetContainer"/> as the dialog owner.</item>
/// <item><c>java.nio.charset.Charset</c> → <see cref="Encoding"/>. The ported <see cref="Ini"/> declares neither
/// <c>getCharset()</c> nor <c>getAvailableCharsets()</c> (the same gap the ported <c>NaturalAccountMap</c>/<c>ImpFormat</c>
/// record), so the initial charset is <see cref="Encoding.UTF8"/> and the selectable ones are
/// <see cref="Encoding.GetEncodings"/> de-duplicated by <see cref="Encoding.WebName"/>, shown through the private
/// <see cref="CharsetItem"/> (Java displayed <c>Charset.toString()</c>, i.e. the charset name).</item>
/// <item>Reloading after a charset change re-opens the selected file: the ported
/// <see cref="FileImportController.Cmd_reloadFile(Stream)"/> disposes the reader (and so the stream) where Java kept it
/// open, so a plain <c>Cmd_reloadFile()</c> would read a closed stream. The form therefore remembers the chosen
/// <see cref="FileInfo"/> and re-reads it with the new encoding.</item>
/// <item><c>org.compiere.apps.SwingWorker</c> (the anonymous inner class of the OK action) → the private
/// <see cref="ProcessWorker"/> subclass of the ported <see cref="SwingWorker"/>; the work is the same
/// <c>cmd_processData</c> and the returned value is <see langword="true"/>.</item>
/// <item><c>loadData = (CButton)action.getButton()</c> where the action is
/// <c>new AppsAction(ConfirmPanel.A_PROCESS, null, text)</c> → the ported <see cref="AppsAction"/> with
/// <see cref="AppsAction.GetButton"/> and <see cref="AppsAction.SetDelegate"/>; the process action command is delivered
/// through the delegate.</item>
/// <item><c>ADialog.error(WindowNo, parent, AD_Message, msg)</c> (and the three-argument form) is not declared by the
/// ported <see cref="ADialog"/>; the private <see cref="Error"/> helper folds the detail into the translated text, as
/// the ported <c>AExport</c> documents.</item>
/// <item><c>setCaretPosition(0)</c> on a text field has no counterpart on the ported <see cref="CTextField"/>;
/// <see cref="TextBoxBase.SelectionStart"/>/<see cref="TextBoxBase.SelectionLength"/> place the caret at the start of the
/// parsed value.</item>
/// <item>Java's <c>private static final String s_none</c> duplicates the controller constant; the port uses the inherited
/// <see cref="FileImportController.s_none"/>.</item>
/// <item>Java's <c>mainPanel</c> is never added to the frame (only used for the background colour); the port keeps it for
/// the same paint call.</item>
/// <item>Java's <c>dispose()</c> is ported as <see cref="Dispose"/> (the class is not a <see cref="Control"/>, so the name
/// is free) and satisfies the <see cref="FormPanel"/> contract.</item>
/// </list>
/// <para>The class has no constant beyond the Java <c>s_none</c>/<c>MAX_SHOWN_LINES</c> pair (both inherited from the
/// controller) and no other nested type than the port-only <see cref="CharsetItem"/> and <see cref="ProcessWorker"/>.</para>
/// </remarks>
public class VFileImport : FileImportController, FormPanel
{
    /// <summary>The hosting frame (Java <c>frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The preview column labels (Java <c>m_labels</c>).</summary>
    private CLabel[]? m_labels;

    /// <summary>The preview value fields (Java <c>m_fields</c>).</summary>
    private CTextField[]? m_fields;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VFileImport));

    /// <summary>The main panel (Java <c>mainPanel</c>; only painted in Java).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>The file/format toolbar (Java <c>northPanel</c>).</summary>
    private readonly CPanel m_northPanel = new();

    /// <summary>The file/format toolbar flow (the Java default <c>FlowLayout</c>).</summary>


    /// <summary>The file button (Java <c>bFile</c>).</summary>
    private readonly CButton m_bFile = new();

    /// <summary>The import-format combo (Java <c>pickFormat</c>).</summary>
    private readonly CComboBox m_pickFormat = new();

    /// <summary>The data area (Java <c>centerPanel</c>).</summary>
    private readonly CPanel m_centerPanel = new();

    /// <summary>The raw data scroll pane (Java <c>rawDataPane</c>).</summary>
    private readonly CScrollPane m_rawDataPane = new();

    /// <summary>The raw data text (Java <c>rawData</c>).</summary>
    private readonly CTextArea m_rawData = new();

    /// <summary>The preview scroll pane (Java <c>previewPane</c>).</summary>
    private readonly CScrollPane m_previewPane = new();

    /// <summary>The preview panel (Java <c>previewPanel</c>).</summary>
    private readonly CPanel m_previewPanel = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>The info label (Java <c>info</c>).</summary>
    private readonly CLabel m_info = new();

    /// <summary>The format label (Java <c>labelFormat</c>).</summary>
    private readonly CLabel m_labelFormat = new();

    /// <summary>The next button (Java <c>bNext</c>).</summary>
    private readonly CButton m_bNext = new();

    /// <summary>The previous button (Java <c>bPrevious</c>).</summary>
    private readonly CButton m_bPrevious = new();

    /// <summary>The record label (Java <c>record</c>).</summary>
    private readonly CLabel m_record = new();

    /// <summary>The "load from connection" button (Java <c>loadData</c>).</summary>
    private readonly CButton m_loadData;

    /// <summary>The charset combo (Java <c>fCharset</c>).</summary>
    private readonly CComboBox m_fCharset;

    /// <summary>
    /// Tooltip service of the charset combo (the port's replacement for <c>setToolTipText</c>: a WinForms control has no
    /// tooltip property, tooltips are shown through a <see cref="ToolTip"/> provider).
    /// </summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>The file the last load came from (port-only; see the type remarks).</summary>
    private FileInfo? m_file;

    /// <summary>
    /// Creates the form and the two combos that Java initialises from <c>Ini</c> (the ported <see cref="Ini"/> has no
    /// charset accessors, so the list comes from <see cref="Encoding.GetEncodings"/>).
    /// </summary>
    public VFileImport()
    {
        m_fCharset = new CComboBox(GetAvailableCharsets());
        var action = new AppsAction(ConfirmPanel.A_PROCESS, null, Msg.GetMsg(Env.GetCtx(), "ConnectToSource"));
        action.SetDelegate((actionCommand, source) => ActionPerformed(actionCommand, source));
        m_loadData = (CButton)action.GetButton()!;
    }

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        base.Init(WindowNo);
        log.Info(string.Empty);
        m_frame = frame;
        try
        {
            JbInit();
            DynInit();
            var content = frame.GetContentPane();
            if (content is not null)
            {
                //	Java (VFileImport.java:90-92): the frame content pane is a BorderLayout — northPanel NORTH, centerPanel CENTER,
                //	confirmPanel SOUTH. The port hosts it in the frame content panel with the ported BorderLayout.
                var rootPanel = new CPanel { Dock = DockStyle.Fill };
                var rootLayout = new Compiere.Swing.Layout.BorderLayout();
                rootPanel.SetLayout(rootLayout);
                content.Controls.Add(rootPanel);
                rootLayout.Add(rootPanel, m_northPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
                rootLayout.Add(rootPanel, m_centerPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
                rootLayout.Add(rootPanel, m_confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "init", e);
        }
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(m_mainPanel);
        m_bFile.Text = Msg.GetMsg(Env.GetCtx(), "FileImportFile");
        m_bFile.ToolTipText = Msg.GetMsg(Env.GetCtx(), "FileImportFileInfo");
        m_bFile.Click += (_, _) => ActionPerformed(string.Empty, m_bFile);
        m_toolTip.SetToolTip(m_fCharset, Msg.GetMsg(Env.GetCtx(), "Charset", false));
        m_info.Text = "   ";
        m_labelFormat.Text = Msg.Translate(Env.GetCtx(), "AD_ImpFormat_ID");
        //
        m_bNext.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Next");
        m_bNext.Padding = new Padding(2, 2, 2, 2);
        m_bNext.Text = ">";
        m_bNext.Click += (_, _) => ActionPerformed(string.Empty, m_bNext);
        m_record.Text = "------";
        m_bPrevious.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Previous");
        m_bPrevious.Padding = new Padding(2, 2, 2, 2);
        m_bPrevious.Text = "<";
        m_bPrevious.Click += (_, _) => ActionPerformed(string.Empty, m_bPrevious);
        //
        //	Java (VFileImport.java:157-165): northPanel hosts the controls in a FlowLayout.
        m_northPanel.SetBorder(BorderFactory.CreateEtchedBorder());
        var northFlowLayout = new Compiere.Swing.Layout.FlowLayout(Compiere.Swing.Layout.FlowLayout.LEFT);
        m_northPanel.SetLayout(northFlowLayout);
        northFlowLayout.Add(m_northPanel, m_bFile);
        northFlowLayout.Add(m_northPanel, m_fCharset);
        northFlowLayout.Add(m_northPanel, m_info);
        northFlowLayout.Add(m_northPanel, m_labelFormat);
        northFlowLayout.Add(m_northPanel, m_pickFormat);
        northFlowLayout.Add(m_northPanel, m_loadData);
        northFlowLayout.Add(m_northPanel, m_bPrevious);
        northFlowLayout.Add(m_northPanel, m_record);
        northFlowLayout.Add(m_northPanel, m_bNext);
        //
        //	Java (VFileImport.java:167+): centerPanel uses centerLayout — raw data CENTER, preview SOUTH.
        var centerLayout = new Compiere.Swing.Layout.BorderLayout();
        m_centerPanel.SetLayout(centerLayout);
        //	Java: rawData.setFont(new Font("Monospaced", 0, 10)) — set on the inner text box the panel shows.
        m_rawData.GetTextArea().Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	Java used Monospaced 10; the port uses the theme default
        m_rawData.SetColumns(80);
        m_rawData.SetRows(MAX_SHOWN_LINES);
        m_rawData.Dock = DockStyle.Fill;
        m_rawDataPane.Dock = DockStyle.Fill;
        m_rawDataPane.Controls.Add(m_rawData);
        m_previewPanel.AutoSize = true;
        m_previewPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_previewPanel.Dock = DockStyle.Fill;
        m_previewPane.Controls.Add(m_previewPanel);
        centerLayout.Add(m_centerPanel, m_rawDataPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        centerLayout.Add(m_centerPanel, m_previewPane, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //	Java: confirmPanel is the content pane's SOUTH band (added by Init).
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        m_loadData.Visible = false;
    }

    /// <summary>
    /// Dynamic initialisation: the import formats, the charsets and the listeners (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        //	Load Formats
        m_pickFormat.AddElement(FileImportController.s_none);
        var sql = MRole.GetDefault().AddAccessSQL("SELECT Name FROM AD_ImpFormat", "AD_ImpFormat",
            MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                m_pickFormat.AddElement(JdbcRead.GetString(rs, 0));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        m_pickFormat.SelectedIndex = 0;
        m_pickFormat.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, m_pickFormat);
        //
        var charset = GetIniCharset();
        SetCharset(charset);
        m_fCharset.SetSelectedItem(FindCharsetItem(charset));
        m_fCharset.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, m_fCharset);
        //
        m_confirmPanel.GetOKButton().Enabled = false;
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Handles the form actions (Java <c>actionPerformed</c>): the source identifies the controls, the action command the
    /// confirm-panel buttons.
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (source == m_bFile)
        {
            CmdLoadFile();
            FillView();
        }
        else if (source == m_fCharset)
        {
            SetCharset((m_fCharset.SelectedItem as CharsetItem)?.Encoding);
            //	Java: cmd_reloadFile() on the still-open stream; the port re-opens the selected file (see the remarks).
            if (m_file is not null)
            {
                Cmd_reloadFile(m_file.OpenRead());
            }

            SetRecordNo(GetRecordNo() - 1);
            CmdApplyFormat(true);
        }
        else if (source == m_pickFormat)
        {
            CmdLoadFormat();
            FillView();
        }
        else if (source == m_bNext)
        {
            CmdApplyFormat(true);
        }
        else if (source == m_bPrevious)
        {
            CmdApplyFormat(false);
        }
        else if (actionCommand == ConfirmPanel.A_OK)
        {
            SetBusy(true);
            //
            var worker = new ProcessWorker(this);
            worker.Start();
            //	when you need the result: worker.Get() blocks the UI
        }
        else if (actionCommand == ConfirmPanel.A_PROCESS)
        {
            //	Load from Connection
            ReadFromConnection();
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }

        //
        m_confirmPanel.GetOKButton().Enabled = GetDataSize() > 0 && GetRowCount() > 0;
    }

    /// <summary>
    /// Loads a file (Java <c>cmd_loadFile</c>).
    /// </summary>
    private void CmdLoadFile()
    {
        var directory = Path.Combine(global::Compiere.Adempiere.GetAdempiereHome(), "data", "import");
        log.Config(directory);
        //
        using var chooser = new OpenFileDialog
        {
            InitialDirectory = directory,
            CheckFileExists = true,
            Multiselect = false,
            Title = Msg.GetMsg(Env.GetCtx(), "FileImportFileInfo"),
        };
        if (chooser.ShowDialog(m_frame?.GetContainer()) != DialogResult.OK)
        {
            return;
        }

        var file = new FileInfo(chooser.FileName);
        log.Config(file.Name);
        m_file = file;
        m_bFile.Text = file.Name;
        try
        {
            Cmd_reloadFile(file.OpenRead());
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }
    }

    /// <summary>
    /// Loads the selected import format and builds the preview grid (Java <c>cmd_loadFormat</c>).
    /// </summary>
    private void CmdLoadFormat()
    {
        //	clear panel (Java: previewPanel.removeAll())
        m_previewPanel.Controls.Clear();
        m_labels = null;
        m_fields = null;
        //
        var formatName = m_pickFormat.SelectedItem?.ToString() ?? string.Empty;
        if (formatName == FileImportController.s_none)
        {
            return;
        }

        var error = LoadFormat(formatName);
        //
        if (error is not null)
        {
            Error(GetWindowNo(), m_frame?.GetContainer(), error, formatName);
            return;
        }

        //	pointers
        var size = GetRowCount();
        m_labels = new CLabel[size];
        m_fields = new CTextField[size];
        //	Java (VFileImport.java:175 + 318-328): previewPanel uses a GridBagLayout; the labels go into row 0 (CENTER/NONE, weight 1/1)
        //	and the editors into row 1 (CENTER/HORIZONTAL, weight 1/1), both with 2-point insets. The port uses the ported GridBagLayout.
        var previewLayout = new Compiere.Swing.Layout.GridBagLayout();
        m_previewPanel.SetLayout(previewLayout);
        for (var i = 0; i < size; i++)
        {
            var row = GetRow(i);
            if (row is null)
            {
                continue;
            }

            m_labels[i] = new CLabel(row.GetColumnName());
            previewLayout.Add(m_previewPanel, m_labels[i], new Compiere.Swing.Layout.GridBagConstraints(i, 0, 1, 1, 1.0, 1.0,
                Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.NONE,
                new Padding(2), 0, 0));
            //
            var length = row.GetEndNo() - row.GetStartNo();
            if (length <= 5)
            {
                length = 5;
            }
            else if (length > 20)
            {
                length = 20;
            }

            m_fields[i] = new CTextField(length);
            previewLayout.Add(m_previewPanel, m_fields[i], new Compiere.Swing.Layout.GridBagConstraints(i, 1, 1, 1, 1.0, 1.0,
                Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
                new Padding(2), 0, 0));
        }
        SetRecordNo(-1);
        //	Visible for load data from connection
        m_loadData.Visible = IsFromConnection();
        ClearPreview();
    }

    /// <summary>
    /// Applies the current import format to the previous/next record (Java <c>cmd_applyFormat</c>).
    /// </summary>
    /// <param name="next">whether to move forward.</param>
    private void CmdApplyFormat(bool next)
    {
        if (GetRowCount() == 0
            || GetDataSize() == 0)
        {
            return;
        }

        //	set position
        if (next)
        {
            AddRecordNo(1);
        }
        else
        {
            AddRecordNo(-1);
        }

        if (GetRecordNo() < 0)
        {
            SetRecordNo(0);
        }
        else if (GetRecordNo() >= GetDataSize())
        {
            SetRecordNo(GetDataSize() - 1);
        }

        m_record.Text = " " + (GetRecordNo() + 1) + " ";
        //	Line Info
        var lineInfo = ParseLine(GetRecordNo()); //	no label, trace, no ignore
        var size = GetRowCount();
        if (lineInfo.Length != size)
        {
            log.Log(LogLevel.Severe, "FormatElements=" + size + " != Fields=" + lineInfo.Length);
        }

        for (var i = 0; i < size; i++)
        {
            if (m_fields is null || m_fields[i] is null)
            {
                continue;
            }

            m_fields[i].Text = i < lineInfo.Length ? lineInfo[i] : string.Empty;
            //	Java: m_fields[i].setCaretPosition(0).
            m_fields[i].SelectionStart = 0;
            m_fields[i].SelectionLength = 0;
        }
    }

    /// <summary>
    /// Processes the loaded file and reports the result (Java <c>cmd_processData</c>).
    /// </summary>
    private void CmdProcessData()
    {
        string? infoMessage = null;
        try
        {
            infoMessage = Cmd_process();
            ClearView();
        }
        catch (Exception e)
        {
            Error(GetWindowNo(), m_frame?.GetContainer(), e.Message);
        }
        finally
        {
            SetBusy(false);
        }

        if (infoMessage is not null)
        {
            ADialog.Info(GetWindowNo(), m_frame?.GetContainer(),
                Msg.ParseTranslation(Env.GetCtx(), infoMessage));
        }
    }

    /// <summary>
    /// Locks the view while a load/import runs (Java <c>setBusy</c>).
    /// </summary>
    /// <param name="busy">whether the view is busy.</param>
    public override void SetBusy(bool busy)
    {
        if (m_frame is not null)
        {
            m_frame.SetCursor(busy ? Cursors.WaitCursor : Cursors.Default);
            m_frame.SetBusy(busy);
        }

        m_confirmPanel.SetEnabled(!busy);
    }

    /// <summary>
    /// Clears the raw data and the preview (Java <c>clearView</c>).
    /// </summary>
    public override void ClearView()
    {
        m_rawData.SetText(string.Empty);
        ClearPreview();
    }

    /// <summary>
    /// Fills the info line and re-lays the window (Java <c>fillView</c>).
    /// </summary>
    public override void FillView()
    {
        FillInfoView();
        m_frame?.GetContainer()?.Invalidate();
        m_frame?.Pack();
    }

    /// <summary>
    /// Appends one line to the raw data (Java <c>addLine</c>).
    /// </summary>
    /// <param name="line">the line text.</param>
    public override void AddLine(string line) => m_rawData.Append(line);

    /// <summary>
    /// Clears the record preview (Java <c>clearPreview</c>).
    /// </summary>
    public override void ClearPreview()
    {
        m_record.Text = "------";
        m_previewPanel.Invalidate();
        m_previewPanel.Refresh();
    }

    /// <summary>
    /// Fills the info line (Java <c>fillInfoView</c>).
    /// </summary>
    public override void FillInfoView()
    {
        m_info.Text = Msg.GetMsg(Env.GetCtx(), "Records") + "=" + GetDataSize()
            + ", " + Msg.GetMsg(Env.GetCtx(), "Length") + "=" + GetRecordLength(1) + "   ";
    }

    /// <summary>
    /// Shows an error with a translated message and a detail line (port of Java's four-argument
    /// <c>ADialog.error</c>, which the ported <see cref="ADialog"/> does not declare).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="parent">the parent window.</param>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail text, or <see langword="null"/>.</param>
    private static void Error(int windowNo, IWin32Window? parent, string adMessage, string? detail = null)
    {
        var text = adMessage.Length > 0 ? Msg.GetMsg(Env.GetCtx(), adMessage) : string.Empty;
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(windowNo, parent, text);
    }

    /// <summary>
    /// The charset the file is read with: the ported <see cref="Ini"/> has no <c>getCharset</c>, so the form starts with
    /// UTF-8 (the substitution the ported <c>ImpFormat</c>/<c>NaturalAccountMap</c> record).
    /// </summary>
    /// <returns>the encoding.</returns>
    private static Encoding GetIniCharset() => Encoding.UTF8;

    /// <summary>
    /// The charsets offered by the combo: <see cref="Encoding.GetEncodings"/> de-duplicated by
    /// <see cref="Encoding.WebName"/> (Java offered <c>Ini.getAvailableCharsets()</c>).
    /// </summary>
    /// <returns>the items.</returns>
    private static CharsetItem[] GetAvailableCharsets()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<CharsetItem>();
        foreach (var encodingInfo in Encoding.GetEncodings())
        {
            Encoding encoding;
            try
            {
                encoding = encodingInfo.GetEncoding();
            }
            catch (ArgumentException)
            {
                continue;
            }

            if (seen.Add(encoding.WebName))
            {
                items.Add(new CharsetItem(encoding));
            }
        }

        items.Sort(static (left, right) => string.Compare(left.Encoding.WebName, right.Encoding.WebName,
            StringComparison.OrdinalIgnoreCase));
        return [.. items];
    }

    /// <summary>
    /// The combo item of a charset (Java: the <c>Charset</c> itself in the list).
    /// </summary>
    /// <param name="encoding">the encoding.</param>
    /// <returns>the matching item, or <see langword="null"/>.</returns>
    private static CharsetItem? FindCharsetItem(Encoding? encoding)
        => encoding is null
            ? null
            : new CharsetItem(encoding);

    /// <summary>The confirm-panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control.</param>
    private void OnActionPerformed(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);

    /// <summary>
    /// One entry of the charset combo: an <see cref="Encoding"/> that displays its own name, like the Java
    /// <c>Charset.toString()</c> the combo showed.
    /// </summary>
    private sealed class CharsetItem
    {
        /// <summary>Creates the item.</summary>
        /// <param name="encoding">the encoding.</param>
        public CharsetItem(Encoding encoding)
        {
            Encoding = encoding;
        }

        /// <summary>The encoding.</summary>
        public Encoding Encoding { get; }

        /// <summary>The charset name (Java <c>Charset.toString()</c>).</summary>
        /// <returns>the name.</returns>
        public override string ToString() => Encoding.WebName;

        /// <summary>Compares the displayed names.</summary>
        /// <param name="obj">the other item.</param>
        /// <returns>whether both show the same charset.</returns>
        public override bool Equals(object? obj)
            => obj is CharsetItem other
                && string.Equals(Encoding.WebName, other.Encoding.WebName, StringComparison.OrdinalIgnoreCase);

        /// <summary>Hash of the displayed name.</summary>
        /// <returns>the hash.</returns>
        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Encoding.WebName);
    }

    /// <summary>
    /// The background worker of the OK action (Java's anonymous <c>SwingWorker</c>).
    /// </summary>
    private sealed class ProcessWorker : SwingWorker
    {
        /// <summary>The owning form.</summary>
        private readonly VFileImport m_owner;

        /// <summary>Creates the worker.</summary>
        /// <param name="owner">the owning form.</param>
        public ProcessWorker(VFileImport owner)
        {
            m_owner = owner;
        }

        /// <summary>Runs the import (Java <c>construct</c>).</summary>
        /// <returns><see langword="true"/> as in Java.</returns>
        public override object? Construct()
        {
            m_owner.CmdProcessData();
            return true;
        }
    }
}
