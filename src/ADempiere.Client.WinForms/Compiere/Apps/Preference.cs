using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Db.Core;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Print;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Customize dialog: look &amp; feel, auto-commit/auto-new, connection profile, trace level and file, printer, date, charset,
/// the application context dump and the error/trace buffer. Port of <c>org.compiere.apps.Preference</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CDialog</c> → the ported <see cref="CDialog"/>; the Java <c>Frame</c> owner is a <see cref="Form"/>.</item>
/// <item><c>BorderLayout</c>/<c>GridBagLayout</c>/<c>GridLayout</c>/<c>FlowLayout</c> have no WinForms counterpart: the centre
/// tab pane and the south area are docked, every Java grid is a <see cref="TableLayoutPanel"/> with the same row/column
/// coordinates (<see cref="GridBagConstraints"/> → <see cref="TableLayoutPanel"/>), and the trailing <c>FlowLayout</c> is a
/// <see cref="FlowLayoutPanel"/> with <see cref="FlowDirection.RightToLeft"/> (the arrangement the ported
/// <see cref="ConfirmPanel"/> uses; its children are added in reverse so the visual order matches Java).</item>
/// <item><c>JTabbedPane</c> → <see cref="CTabbedPane"/>; <c>tabPane.add(comp, title)</c> →
/// <see cref="CTabbedPane.InsertTab"/>, <c>setTitleAt</c> → <see cref="CTabbedPane.SetTitleAt"/>.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/> (the ported pane is its own viewport);
/// <c>getViewport().add(x)</c> → <see cref="CScrollPane.GetViewport"/>.</item>
/// <item><c>JList</c> → <see cref="ListBox"/> (the substitute the ported <c>PLAFEditorPanel</c>/<c>DeleteSelection</c> use);
/// <c>ListSelectionListener.valueChanged</c> → <see cref="ValueChanged"/> wired to
/// <see cref="ListBox.SelectedIndexChanged"/>; <c>getValueIsAdjusting()</c> has no WinForms counterpart and is dropped
/// (WinForms raises one event per selection); <c>setSelectionMode(SINGLE_INTERVAL_SELECTION)</c> →
/// <see cref="SelectionMode.One"/>; <c>setFixedCellWidth(30)</c> has no counterpart and is omitted.</item>
/// <item><c>JCheckBox</c> → <see cref="CCheckBox"/>, <c>JToggleButton</c> → <see cref="CToggleButton"/> (a check box in Java
/// too); <c>setSelected/isSelected</c> → <see cref="CheckBox.Checked"/>; <c>CCheckBox.setBorder(emptyBorder)</c> — a
/// WinForms check box carries no border, so the 2/2/2/0 insets become <see cref="Control.Margin"/>.</item>
/// <item><c>setToolTipText</c> on a <see cref="CCheckBox"/>: the ported check box has no tooltip text (WinForms needs a
/// <see cref="ToolTip"/> provider), so the Java tooltips of the ten preference check boxes are registered through
/// <see cref="m_checkBoxToolTips"/> with <see cref="ToolTip.SetToolTip"/>; <see cref="CLabel"/> keeps its own
/// <c>ToolTipText</c> property.</item>
/// <item><c>lTrace.setRequestFocusEnabled(false)</c> has no counterpart: a WinForms <see cref="Label"/> is never focusable,
/// so the Java request is a no-op and is not carried.</item>
/// <item><c>CTextArea</c> → the ported <see cref="CTextArea"/>; <c>setBorder(createLoweredBevelBorder())</c> → the inner text
/// box' <see cref="BorderStyle.Fixed3D"/> (a lowered bevel); <c>SystemColor.info</c> → <see cref="SystemColors.Info"/>.</item>
/// <item><c>VTable</c> + <c>DefaultTableModel</c> → <see cref="MiniTable"/> (itself a <see cref="CTable"/>): the model is
/// unbound in WinForms, so the columns and rows are added explicitly and <c>table.autoSize()</c> →
/// <see cref="MiniTable.AutoSize()"/>. <c>setCellSelectionEnabled(true)</c> →
/// <see cref="DataGridViewSelectionMode.CellSelect"/>.</item>
/// <item><c>JFileChooser</c> → <see cref="SaveFileDialog"/>; <c>FileWriter</c> → <see cref="File.WriteAllText(string,string)"/>.
/// </item>
/// <item><c>CLogMgt.LEVELS</c> is not declared by the ported <see cref="CLogMgt"/>, so <see cref="GetLevels"/> reproduces the
/// Java array (<c>OFF, SEVERE, WARNING, INFO, CONFIG, FINE, FINER, FINEST, ALL</c>) over <see cref="LogLevel"/>;
/// <c>Level.getName()</c> is stored through <see cref="LogLevel.ToString()"/>, which the port's
/// <c>Adempiere.ParseLevel</c> reads back case-insensitively (Java's names are the upper-case form of the same names).</item>
/// <item><c>CLogMgt.getInfo(null)</c> is not declared by the ported <see cref="CLogMgt"/>; <see cref="GetLogInfo"/> rebuilds
/// the same block from the ported sources (<see cref="DB.GetDatabaseInfo"/>, <see cref="CConnection.GetDbUid"/>, the context
/// names, <see cref="Compiere.Adempiere"/>'s version/home/framework/OS strings, <see cref="MClient"/> and the
/// <see cref="Env"/> language helpers). The apps-server line, the jar-manifest entries and the <c>Runtime</c> heap triplet are
/// replaced as documented in that method.</item>
/// <item><c>Env.isAutoCommit/isAutoNew/setAutoCommit/setAutoNew</c> are not declared by the ported <see cref="Env"/>, so
/// <see cref="IsAutoCommit"/>, <see cref="IsAutoNew"/>, <see cref="SetAutoCommit"/> and <see cref="SetAutoNew"/> reproduce the
/// Java bodies over <see cref="Env.GetContext(IDictionary{string,object?},string?)"/> /
/// <see cref="Env.SetContext(IDictionary{string,object?},string?,string?)"/> (Java stores the plain <c>AutoCommit</c>/
/// <c>AutoNew</c> context keys, which is what these helpers do).</item>
/// <item><c>Env.getEntireContext(ctx)</c> (not ported) → <see cref="GetEntireContext"/>: the Java <c>"key == value"</c> array
/// built from the context dictionary.</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c> (not ported) → <see cref="GetContextAsDate"/>, the same private substitute
/// the ported <c>VAllocation</c>/<c>BankTransfer</c> use; Java falls back to "now" on an unparsable value, the port returns
/// <see langword="null"/> so the date field stays empty (documented deviation).</item>
/// <item><c>Ini.getAvailableCharsets()/getCharset()</c> and <c>Ini.P_CHARSET</c> are not declared by the ported
/// <see cref="Ini"/>, so <see cref="GetAvailableCharsets"/>/<see cref="GetCharsetName"/> read the <see cref="Encoding"/>
/// catalogue and the <c>Charset</c> property key (<see cref="Charset_Property"/>) directly — Java's <c>Charset.toString()</c>
/// is the canonical encoding name, which is what the combo box shows.</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> is not in the ported <see cref="AEnv"/> (it only centres on the
/// screen): <see cref="PositionCenterWindow"/> is the Java body over <see cref="Screen.WorkingArea"/>, the same local helper
/// the ported <c>AChat</c>/<c>Attachment</c> use. Java's <c>pack()</c> inside it has no counterpart, so the dialog client
/// area is sized explicitly from the Java preferred sizes. The dialog is then shown with
/// <see cref="AEnv.ShowCenterScreen"/> exactly as Java's <c>AEnv.actionPerformed("Preference")</c> does.</item>
/// <item><c>ADialog.info(0, this, "RoleInfo", detail)</c>: the ported <see cref="ADialog"/> declares only the three-argument
/// form, so the detail is appended to the translated message (the substitution the ported <c>AExport</c> documents).</item>
/// <item><c>AEnv.updateUI()</c> is not in the ported <see cref="AEnv"/>; the look-and-feel change is propagated with
/// <see cref="AdempierePLAF.UpdateUI"/> on the dialog (the ported entry point). <c>UIManager.getLookAndFeel() instanceof
/// MetalLookAndFeel</c> → <c>is Compiere.Plaf.CompiereLookAndFeel</c>; <c>MetalLookAndFeel.getCurrentTheme()</c> →
/// <c>CompiereLookAndFeel.GetCurrentTheme()</c>.</item>
/// <item><c>Ini.P_A_COMMIT</c>/<c>Ini.P_A_NEW</c> are named <see cref="Ini.P_AUTO_COMMIT"/>/<see cref="Ini.P_AUTO_NEW"/> in the
/// port (same property text); <c>Ini.P_SINGLE_INSTANCE_PER_WINDOW</c> and <c>Ini.P_CHARSET</c> are not declared, so
/// <see cref="SingleInstancePerWindow_Property"/>/<see cref="Charset_Property"/> carry their Java values.</item>
/// <item>Java's <c>implements ActionListener, ListSelectionListener</c> → <see cref="ActionPerformed"/><c>(string, Control?)</c>
/// plus <see cref="ValueChanged"/>; the source-identity tests (<c>e.getSource() == bErrorsOnly</c>, …) use
/// <see cref="object.ReferenceEquals"/>. The confirm panel's buttons are wired explicitly with
/// <see cref="ConfirmPanel.WireButton"/> because the ported panel registers listeners but does not connect its buttons.</item>
/// <item>Java's <c>setShowAcct</c>/<c>setShowTrl</c>/<c>setShowAdvanced</c> context values are <c>"Y"/"N"</c> strings produced
/// by <c>String.valueOf(boolean)</c>; the port writes the port's <c>Y</c>/<c>N</c> flag convention instead (the same value
/// the surrounding code reads).</item>
/// </list>
/// <para>All Java members are ported: the serial version, the constructor, every control field, <c>jbInit</c>,
/// <c>valueChanged</c>, <c>actionPerformed</c>, <c>load</c>, <c>cmd_save</c>, <c>cmd_displayErrors</c>,
/// <c>cmd_errorReset</c>, <c>cmd_errorEMail</c> and <c>cmd_errorSave</c>. The class has no nested type.</para>
/// </remarks>
public sealed class Preference : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -8923143271736597338L;

    /// <summary>
    /// Property key of the single-instance-per-window preference (Java <c>Ini.P_SINGLE_INSTANCE_PER_WINDOW</c>; the ported
    /// <see cref="Ini"/> does not declare it).
    /// </summary>
    private const string SingleInstancePerWindow_Property = "SingleInstancePerWindow";

    /// <summary>
    /// Property key of the import/export charset (Java <c>Ini.P_CHARSET</c>; the ported <see cref="Ini"/> does not declare
    /// it).
    /// </summary>
    private const string Charset_Property = "Charset";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Preference));

    private readonly CPanel m_panel = new();
    private readonly CTabbedPane m_tabPane = new();
    private readonly CPanel m_customizePane = new();
    private readonly CPanel m_contextPane = new();
    private readonly CCheckBox m_autoCommit = new();
    private readonly CCheckBox m_autoNew = new();
    private readonly CCheckBox m_printPreview = new();
    private readonly CCheckBox m_validateConnectionOnStartup = new();
    private readonly CCheckBox m_singleInstancePerWindow = new();
    private readonly CCheckBox m_openWindowMaximized = new();
    private readonly CPanel m_southPanel = new();
    private readonly ListBox m_infoList = new();
    private readonly CScrollPane m_contextListScrollPane;
    private readonly CPanel m_contextSouthPanel = new();
    private readonly CTextArea m_contextHeader = new(4, 15);
    private readonly CTextArea m_contextDetail = new(4, 35);
    private readonly CTextArea m_infoArea = new(5, 30);
    private readonly StatusBar m_statusBar = new();
    private readonly ConfirmPanel m_confirm = new(true);
    private readonly CComboBox m_traceLevel;
    private readonly CLabel m_traceLabel = new();
    private readonly CCheckBox m_traceFile = new();
    private readonly CCheckBox m_autoLogin = new();
    private readonly CCheckBox m_adempiereSys = new();
    private readonly CCheckBox m_logMigrationScript = new();
    private readonly CCheckBox m_storePassword = new();
    private readonly CCheckBox m_showTrl = new();
    private readonly CCheckBox m_showAcct = new();
    private readonly CCheckBox m_showAdvanced = new();
    private readonly CCheckBox m_cacheWindow = new();
    private readonly CLabel m_lPrinter = new();
    private readonly CPrinter m_fPrinter = new();
    private readonly CLabel m_lDate = new();
    private readonly VDate m_fDate = new();
    private readonly CComboBox m_connectionProfile;
    private readonly CLabel m_connectionProfileLabel = new();
    private readonly CPanel m_errorPane = new();
    private readonly CScrollPane m_errorScrollPane = new();
    private readonly MiniTable m_errorTable = new();
    private readonly FlowLayoutPanel m_errorPanel = new() { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true };
    private readonly CToggleButton m_bErrorsOnly = new(Msg.GetMsg(Env.GetCtx(), "ErrorsOnly"));
    private readonly CButton m_bErrorReset = new(Msg.GetMsg(Env.GetCtx(), "Reset"));
    private readonly CButton m_bErrorEMail = new(Msg.GetMsg(Env.GetCtx(), "SendEMail"));
    private readonly CButton m_bErrorSave = new(Msg.GetMsg(Env.GetCtx(), "SaveFile"));
    private readonly CButton m_bRoleInfo = new(Msg.Translate(Env.GetCtx(), "AD_Role_ID"));
    private readonly CLabel m_lCharset = new();
    private readonly CComboBox m_fCharset;
    private readonly CPanel m_configPanel = new();
    private readonly PLAFEditorPanel m_plafEditor = new();

    /// <summary>
    /// Tooltip provider of the preference check boxes: the ported <see cref="CCheckBox"/> has no <c>ToolTipText</c> (WinForms
    /// needs a <see cref="ToolTip"/> provider), so the Java tooltips are registered through it.
    /// </summary>
    private readonly ToolTip m_checkBoxToolTips = new();

    /// <summary>
    /// Creates and shows the preference dialog (Java <c>Preference(Frame, int)</c>).
    /// </summary>
    /// <param name="frame">the owner frame, or <see langword="null"/>.</param>
    /// <param name="windowNo">the window number the dialog was opened from.</param>
    public Preference(Form? frame, int windowNo)
        : base(frame, Msg.GetMsg(Env.GetCtx(), "Preference"), true)
    {
        Log.Config("Preference");
        //	The Java field initialisers that call the gaps: CLogMgt.LEVELS and Ini.getAvailableCharsets() are local
        //	substitutes, so the two combo boxes are built here instead of in the field initialiser.
        m_traceLevel = new CComboBox(GetLevels().Cast<object?>().ToArray());
        m_fCharset = new CComboBox(GetAvailableCharsets().Cast<object?>().ToArray());
        m_connectionProfile = new CComboBox(CConnection.CONNECTIONProfiles);
        m_contextListScrollPane = new CScrollPane(m_infoList);
        try
        {
            JbInit();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, ex.Message);
        }

        Load();

        //
        var status = new StringBuilder("#");
        status.Append(Env.GetCtx().Count).Append(" - ")
            .Append(Msg.Translate(Env.GetCtx(), "AD_Window_ID"))
            .Append('=').Append(windowNo);
        m_statusBar.SetStatusLine(status.ToString());
        m_statusBar.SetStatusDB("");
        PositionCenterWindow(frame, this);
        //	Java's AEnv.actionPerformed("Preference") shows the dialog this way right after the constructor.
        AEnv.ShowCenterScreen(this);
    }

    /// <summary>
    /// Static layout of the dialog pages and the south area (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_traceLabel.Text = Msg.GetMsg(Env.GetCtx(), "TraceLevel", true);
        m_traceLabel.ToolTipText = Msg.GetMsg(Env.GetCtx(), "TraceLevel", false);
        m_traceFile.Text = Msg.GetMsg(Env.GetCtx(), "TraceFile", true);
        m_checkBoxToolTips.SetToolTip(m_traceFile, Msg.GetMsg(Env.GetCtx(), "TraceFile", false));

        m_autoCommit.Text = Msg.GetMsg(Env.GetCtx(), "AutoCommit", true);
        m_checkBoxToolTips.SetToolTip(m_autoCommit, Msg.GetMsg(Env.GetCtx(), "AutoCommit", false));
        m_autoNew.Text = Msg.GetMsg(Env.GetCtx(), "AutoNew", true);
        m_checkBoxToolTips.SetToolTip(m_autoNew, Msg.GetMsg(Env.GetCtx(), "AutoNew", false));
        m_adempiereSys.Text = Msg.GetMsg(Env.GetCtx(), "AdempiereSys", true);
        m_checkBoxToolTips.SetToolTip(m_adempiereSys, Msg.GetMsg(Env.GetCtx(), "AdempiereSys", false));
        m_logMigrationScript.Text = Msg.GetMsg(Env.GetCtx(), "LogMigrationScript", true);
        m_checkBoxToolTips.SetToolTip(m_logMigrationScript, Msg.GetMsg(Env.GetCtx(), "LogMigrationScript", false));
        m_printPreview.Text = Msg.GetMsg(Env.GetCtx(), "AlwaysPrintPreview", true);
        m_checkBoxToolTips.SetToolTip(m_printPreview, Msg.GetMsg(Env.GetCtx(), "AlwaysPrintPreview", false));
        m_validateConnectionOnStartup.Text = Msg.GetMsg(Env.GetCtx(), "ValidateConnectionOnStartup", true);
        m_checkBoxToolTips.SetToolTip(m_validateConnectionOnStartup, Msg.GetMsg(Env.GetCtx(), "ValidateConnectionOnStartup", false));
        m_singleInstancePerWindow.Text = Msg.GetMsg(Env.GetCtx(), "SingleInstancePerWindow", true);
        m_checkBoxToolTips.SetToolTip(m_singleInstancePerWindow, Msg.GetMsg(Env.GetCtx(), "SingleInstancePerWindow", false));
        m_openWindowMaximized.Text = Msg.GetMsg(Env.GetCtx(), "OpenWindowMaximized", true);
        m_checkBoxToolTips.SetToolTip(m_openWindowMaximized, Msg.GetMsg(Env.GetCtx(), "OpenWindowMaximized", false));
        m_autoLogin.Text = Msg.GetMsg(Env.GetCtx(), "AutoLogin", true);
        m_checkBoxToolTips.SetToolTip(m_autoLogin, Msg.GetMsg(Env.GetCtx(), "AutoLogin", false));
        m_storePassword.Text = Msg.GetMsg(Env.GetCtx(), "StorePassword", true);
        m_checkBoxToolTips.SetToolTip(m_storePassword, Msg.GetMsg(Env.GetCtx(), "StorePassword", false));
        m_showTrl.Text = Msg.GetMsg(Env.GetCtx(), "ShowTrlTab", true);
        m_checkBoxToolTips.SetToolTip(m_showTrl, Msg.GetMsg(Env.GetCtx(), "ShowTrlTab", false));
        m_showAcct.Text = Msg.GetMsg(Env.GetCtx(), "ShowAcctTab", true);
        m_checkBoxToolTips.SetToolTip(m_showAcct, Msg.GetMsg(Env.GetCtx(), "ShowAcctTab", false));
        m_showAdvanced.Text = Msg.GetMsg(Env.GetCtx(), "ShowAdvancedTab", true);
        m_checkBoxToolTips.SetToolTip(m_showAdvanced, Msg.GetMsg(Env.GetCtx(), "ShowAdvancedTab", false));
        m_connectionProfileLabel.Text = Msg.GetElement(Env.GetCtx(), "ConnectionProfile");
        m_cacheWindow.Text = Msg.GetMsg(Env.GetCtx(), "CacheWindow", true);
        m_checkBoxToolTips.SetToolTip(m_cacheWindow, Msg.GetMsg(Env.GetCtx(), "CacheWindow", false));
        m_lPrinter.Text = Msg.GetMsg(Env.GetCtx(), "Printer");
        m_lDate.Text = Msg.GetMsg(Env.GetCtx(), "Date");
        m_infoArea.SetReadWrite(false);
        //	Charset:
        m_lCharset.Text = Msg.GetMsg(Env.GetCtx(), "Charset", true);
        m_lCharset.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Charset", false);

        //	Java (Preference.java:252-254, 399): getContentPane().add(panel); panel's BorderLayout holds tabPane CENTER and
        //	southPanel SOUTH. The ported BorderLayout replaces the dock order, so the south band can never collapse.
        m_panel.Dock = DockStyle.Fill;
        Controls.Add(m_panel);
        var panelLayout = new Compiere.Swing.Layout.BorderLayout();
        m_panel.SetLayout(panelLayout);
        panelLayout.Add(m_panel, m_tabPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        panelLayout.Add(m_panel, m_southPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);

        //	Customize page.
        m_customizePane.Dock = DockStyle.Fill;
        m_tabPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Preference"), null, m_customizePane, null, m_tabPane.TabCount);
        m_customizePane.SetBorder(BorderFactory.CreateEmptyBorder(5, 5, 5, 5));
        //	Java: customizePane.setLayout(customizeLayout) — a GridBagLayout; its rows are the titled groups, stacked vertically.
        var customizeHost = new CPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        var customizeLayout = new Compiere.Swing.Layout.BoxLayout(Compiere.Swing.Layout.BoxLayout.Y_AXIS);
        customizeHost.SetLayout(customizeLayout);
        m_customizePane.Controls.Add(customizeHost);

        //	Java: Border insetBorder = createEmptyBorder(2,2,2,0) — a check box has no border, so it becomes the margin.
        var insetBorder = new Padding(2, 2, 2, 0);
        var row = 0;
        if (MSystem.IsSwingRememberPasswordAllowed())
        {
            var loginPanel = AddTitledPanel(customizeHost, customizeLayout, Msg.GetMsg(Env.GetCtx(), "Login"));
            var (loginHost, loginLayout) = CreateGrid(1, 2);
            loginPanel.Controls.Add(loginHost);
            m_autoLogin.Margin = insetBorder;
            m_storePassword.Margin = insetBorder;
            loginLayout.Add(loginHost, m_autoLogin);
            loginLayout.Add(loginHost, m_storePassword);
        }

        _ = row++;
        var windowPanel = AddTitledPanel(customizeHost, customizeLayout, Msg.GetMsg(Env.GetCtx(), "Window"));
        var (windowHost, windowLayout) = CreateGrid(4, 2);
        windowPanel.Controls.Add(windowHost);
        AddCheckBox(windowHost, windowLayout, m_showAcct, insetBorder);
        AddCheckBox(windowHost, windowLayout, m_showTrl, insetBorder);
        AddCheckBox(windowHost, windowLayout, m_showAdvanced, insetBorder);
        AddCheckBox(windowHost, windowLayout, m_autoCommit, insetBorder);
        AddCheckBox(windowHost, windowLayout, m_autoNew, insetBorder);
        AddCheckBox(windowHost, windowLayout, m_cacheWindow, insetBorder);
        AddCheckBox(windowHost, windowLayout, m_openWindowMaximized, insetBorder);
        AddCheckBox(windowHost, windowLayout, m_singleInstancePerWindow, insetBorder);

        var connPanel = AddTitledPanel(customizeHost, customizeLayout, Msg.GetMsg(Env.GetCtx(), "Connection"));
        //	Java: the group is a GridBagLayout — label column 0 (EAST), field column 1 (WEST/HORIZONTAL), the check box spanning both.
        var connLayout = new Compiere.Swing.Layout.GridBagLayout();
        connPanel.SetLayout(connLayout);
        AddPreferenceRow(connLayout, connPanel, m_connectionProfileLabel, m_connectionProfile, 0);
        connLayout.Add(connPanel, m_validateConnectionOnStartup, new Compiere.Swing.Layout.GridBagConstraints(0, 1, 2, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(5), 0, 0));

        var tracePanel = AddTitledPanel(customizeHost, customizeLayout, Msg.GetMsg(Env.GetCtx(), "TraceInfo"));
        var traceLayout = new Compiere.Swing.Layout.GridBagLayout();
        tracePanel.SetLayout(traceLayout);
        AddPreferenceRow(traceLayout, tracePanel, m_traceLabel, m_traceLevel, 0);
        traceLayout.Add(tracePanel, m_traceFile, new Compiere.Swing.Layout.GridBagConstraints(0, 1, 2, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(5), 0, 0));

        var printPanel = AddTitledPanel(customizeHost, customizeLayout, Msg.GetMsg(Env.GetCtx(), "Printing"));
        var printLayout = new Compiere.Swing.Layout.GridBagLayout();
        printPanel.SetLayout(printLayout);
        AddPreferenceRow(printLayout, printPanel, m_lPrinter, m_fPrinter, 0);
        printLayout.Add(printPanel, m_printPreview, new Compiere.Swing.Layout.GridBagConstraints(0, 1, 2, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(5), 0, 0));

        //	Java: otherPanel (GridLayout) with datePanel (FlowLayout LEFT), adempiereSys and logMigrationScript.
        var otherPanel = AddPanel(customizeHost, customizeLayout);
        otherPanel.SetBorder(BorderFactory.CreateEmptyBorder());
        var (otherHost, otherLayout) = CreateGrid(1, 3);
        otherPanel.Controls.Add(otherHost);
        var datePanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Margin = insetBorder,
        };
        datePanel.Controls.Add(m_lDate);
        datePanel.Controls.Add(m_fDate);
        otherLayout.Add(otherHost, datePanel);
        m_adempiereSys.Margin = insetBorder;
        otherLayout.Add(otherHost, m_adempiereSys);
        m_logMigrationScript.Margin = insetBorder;
        otherLayout.Add(otherHost, m_logMigrationScript);

        //	Charset.
        var charsetPanel = AddPanel(customizeHost, customizeLayout);
        charsetPanel.SetBorder(BorderFactory.CreateEmptyBorder());
        var charsetLayout = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            Dock = DockStyle.Fill,
            AutoSize = true,
        };
        charsetPanel.Controls.Add(charsetLayout);
        charsetLayout.Controls.Add(m_lCharset);
        charsetLayout.Controls.Add(m_fCharset);

        //	Theme page.
        var themePanel = new CPanel { Dock = DockStyle.Fill };
        m_tabPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "UITheme", true), null, themePanel, null, m_tabPane.TabCount);
        var (themeHost, themeLayout) = CreateGrid(1, 1);
        themePanel.Controls.Add(themeHost);
        m_plafEditor.Dock = DockStyle.Fill;
        themeLayout.Add(themeHost, m_plafEditor);

        //	Info page.
        m_configPanel.Dock = DockStyle.Fill;
        m_tabPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Info"), null, m_configPanel, null, m_tabPane.TabCount);
        m_infoArea.Dock = DockStyle.Fill;
        m_configPanel.Controls.Add(m_infoArea);
        var configSouth = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Bottom,
            AutoSize = true,
        };
        configSouth.Controls.Add(m_bRoleInfo);
        m_configPanel.Controls.Add(configSouth);

        //	Context page.
        m_contextPane.Dock = DockStyle.Fill;
        m_tabPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Context"), null, m_contextPane, null, m_tabPane.TabCount);
        //	Java (Preference.java:366-372): contextPane is a BorderLayout — the context list CENTER, contextSouthPanel SOUTH;
        //	contextSouthPanel is a BorderLayout with the header WEST and the detail CENTER.
        var contextLayout = new Compiere.Swing.Layout.BorderLayout();
        m_contextPane.SetLayout(contextLayout);
        contextLayout.Add(m_contextPane, m_contextListScrollPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        contextLayout.Add(m_contextPane, m_contextSouthPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //	Java: contextListScrollPane.setPreferredSize(new Dimension(200,300)).
        m_contextListScrollPane.MinimumSize = new Size(200, 300);
        m_infoList.SelectionMode = SelectionMode.One;
        m_infoList.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        m_infoList.SelectedIndexChanged += (_, _) => ValueChanged();
        var contextSouthLayout = new Compiere.Swing.Layout.BorderLayout();
        m_contextSouthPanel.SetLayout(contextSouthLayout);
        contextSouthLayout.Add(m_contextSouthPanel, m_contextHeader, Compiere.Swing.Layout.BorderLayout.WEST);
        contextSouthLayout.Add(m_contextSouthPanel, m_contextDetail, Compiere.Swing.Layout.BorderLayout.CENTER);
        m_contextDetail.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground();
        m_contextDetail.SetReadWrite(false);
        m_contextDetail.SetLineWrap(true);
        m_contextDetail.SetWrapStyleWord(true);
        //	Java: createLoweredBevelBorder() — on the inner text box, which is the control that owns the border.
        m_contextDetail.GetTextArea().BorderStyle = BorderStyle.Fixed3D;
        m_contextSouthPanel.Controls.Add(m_contextDetail);
        m_contextHeader.Dock = DockStyle.Left;
        m_contextHeader.Width = 160;
        m_contextHeader.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground();
        m_contextHeader.SetReadWrite(false);
        m_contextHeader.SetLineWrap(true);
        m_contextHeader.SetWrapStyleWord(true);
        m_contextHeader.GetTextArea().BorderStyle = BorderStyle.Fixed3D;
        m_contextSouthPanel.Controls.Add(m_contextHeader);

        //	Error pane.
        m_errorPane.Dock = DockStyle.Fill;
        m_tabPane.InsertTab("Errors", null, m_errorPane, null, m_tabPane.TabCount);
        m_errorScrollPane.Dock = DockStyle.Fill;
        m_errorPane.Controls.Add(m_errorScrollPane);
        //	Java: errorScrollPane.getViewport().add(errorTable) — the ported pane is its own viewport.
        m_errorScrollPane.GetViewport().Controls.Add(m_errorTable);
        m_errorTable.Dock = DockStyle.Fill;
        m_errorPanel.Controls.Add(m_bErrorSave);
        m_errorPanel.Controls.Add(m_bErrorEMail);
        m_errorPanel.Controls.Add(m_bErrorReset);
        m_errorPanel.Controls.Add(m_bErrorsOnly);
        m_errorPane.Controls.Add(m_errorPanel);

        //	Java (Preference.java:399-402): southPanel(southLayout) — confirm CENTER, statusBar SOUTH; panel.add(southPanel, SOUTH).
        var southLayout = new Compiere.Swing.Layout.BorderLayout();
        m_southPanel.SetLayout(southLayout);
        southLayout.Add(m_southPanel, m_confirm, Compiere.Swing.Layout.BorderLayout.CENTER);
        southLayout.Add(m_southPanel, m_statusBar, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //
        m_bRoleInfo.Click += (_, _) => ActionPerformed(string.Empty, m_bRoleInfo);
        m_confirm.AddActionListener(ActionPerformed);
        //	The ported ConfirmPanel registers the listener but does not connect its buttons (Java's addActionListener did).
        m_confirm.WireButton(m_confirm.GetOKButton(), ConfirmPanel.A_OK);
        m_confirm.WireButton(m_confirm.GetCancelButton(), ConfirmPanel.A_CANCEL);

        //	Java: pack() happens in AEnv.positionCenterWindow, which has no counterpart: size the client area from the Java
        //	preferred sizes (the 200x300 context list plus the pages) and the confirm/status bar.
        ClientSize = new Size(640, 620);
        MinimumSize = new Size(560, 480);
    }

    /// <summary>
    /// Adds a titled panel row to the customize page (the Java <c>createTitledBorder</c> panels of the
    /// <c>GridBagLayout</c>).
    /// </summary>
    /// <param name="host">the customize page's host panel.</param>
    /// <param name="layout">the customize page's ported BoxLayout.</param>
    /// <param name="title">the border title.</param>
    /// <returns>the created panel.</returns>
    private static CPanel AddTitledPanel(CPanel host, Compiere.Swing.Layout.BoxLayout layout, string? title)
    {
        var panel = new CPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        panel.SetBorder(BorderFactory.CreateTitledBorder(title));
        layout.Add(host, panel);
        return panel;
    }

    /// <summary>Adds an untitled auto-sized row to the customize page.</summary>
    /// <param name="layout">the group's ported GridBagLayout.</param>
    /// <param name="host">the group panel.</param>
    /// <param name="label">the label (column 0, EAST).</param>
    /// <param name="field">the field (column 1, WEST/HORIZONTAL).</param>
    /// <param name="row">the grid row.</param>
    private static void AddPreferenceRow(Compiere.Swing.Layout.GridBagLayout layout, CPanel host, Control label, Control field, int row)
    {
        layout.Add(host, label, new Compiere.Swing.Layout.GridBagConstraints(0, row, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE, new Padding(5), 0, 0));
        layout.Add(host, field, new Compiere.Swing.Layout.GridBagConstraints(1, row, 1, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(5), 0, 0));
    }

    /// <summary>Adds an untitled auto-sized row to the customize page.</summary>
    /// <param name="host">the customize page's host panel.</param>
    /// <param name="layout">the customize page's ported BoxLayout.</param>
    /// <returns>the created panel.</returns>
    private static CPanel AddPanel(CPanel host, Compiere.Swing.Layout.BoxLayout layout)
    {
        var panel = new CPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        layout.Add(host, panel);
        return panel;
    }

    /// <summary>Creates the host panel and the ported <c>GridLayout</c> of a preference group (Java's <c>new CPanel(new GridLayout(..))</c>).</summary>
    /// <param name="rows">the row count.</param>
    /// <param name="columns">the column count.</param>
    /// <returns>the host panel and its layout; cells are appended in reading order, exactly as Java's GridLayout fills them.</returns>
    private static (CPanel Host, Compiere.Swing.Layout.GridLayout Layout) CreateGrid(int rows, int columns)
    {
        var host = new CPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        var layout = new Compiere.Swing.Layout.GridLayout(rows, columns);
        host.SetLayout(layout);
        return (host, layout);
    }

    /// <summary>Adds a check box to the next cell of a preference group and applies the Java inset border as its margin.</summary>
    /// <param name="host">the group's host panel.</param>
    /// <param name="layout">the group's ported GridLayout.</param>
    /// <param name="checkBox">the check box.</param>
    /// <param name="inset">the Java empty-border insets.</param>
    private static void AddCheckBox(CPanel host, Compiere.Swing.Layout.GridLayout layout, CCheckBox checkBox, Padding inset)
    {
        checkBox.Margin = inset;
        layout.Add(host, checkBox);
    }

    /// <summary>
    /// List selection listener: shows the selected context entry in the header/detail fields (Java <c>valueChanged</c>).
    /// </summary>
    public void ValueChanged()
    {
        if (m_infoList.SelectedItem is not string value)
        {
            return;
        }

        var pos = value.IndexOf("==", StringComparison.Ordinal);
        if (pos == -1)
        {
            m_contextHeader.SetText(string.Empty);
            m_contextDetail.SetText(value);
        }
        else
        {
            m_contextHeader.SetText(value[..pos].Replace('|', '\n'));
            m_contextDetail.SetText(value[(pos + 3)..]);
        }
    }

    /// <summary>Handles the confirm panel and the page buttons (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }
        else if (actionCommand == ConfirmPanel.A_OK)
        {
            CmdSave();
        }
        //
        else if (ReferenceEquals(source, m_bErrorsOnly))
        {
            CmdDisplayErrors();
        }
        else if (ReferenceEquals(source, m_bErrorReset))
        {
            CmdErrorReset();
        }
        else if (ReferenceEquals(source, m_bErrorEMail))
        {
            CmdErrorEMail();
        }
        else if (ReferenceEquals(source, m_bErrorSave))
        {
            CmdErrorSave();
        }
        //
        else if (ReferenceEquals(source, m_bRoleInfo))
        {
            //	Java: ADialog.info(0, this, "RoleInfo", MRole.getDefault().toStringX(Env.getCtx())) — the ported ADialog has
            //	only the three-argument form, so the detail is appended to the translated message.
            var detail = MRole.GetDefault().ToStringX(Env.GetCtx());
            ADialog.Info(0, this, ComposeMessage("RoleInfo", detail));
        }
    }

    /// <summary>
    /// Loads the settings and the context (Java <c>load</c>).
    /// </summary>
    /// <remarks>The Java name is kept; <c>new</c> is required because <see cref="Form"/> already declares a
    /// <see cref="Form.Load"/> event.</remarks>
    private new void Load()
    {
        Log.Config("");
        m_infoArea.SetText(GetLogInfo());
        m_infoArea.SetCaretPosition(0);

        //	--	Load Settings	--
        //	AutoCommit
        m_autoCommit.Checked = IsAutoCommit(Env.GetCtx());
        m_autoNew.Checked = IsAutoNew(Env.GetCtx());
        //	AdempiereSys
        m_adempiereSys.Checked = Ini.IsPropertyBool(Ini.P_ADEMPIERESYS);
        //	LogMigrationScript
        m_logMigrationScript.Checked = Ini.IsPropertyBool(Ini.P_LOGMIGRATIONSCRIPT);
        if (Env.GetAD_Client_ID(Env.GetCtx()) > 20)
        {
            m_adempiereSys.Checked = false;
            m_adempiereSys.Enabled = false;
            if (Env.GetAD_User_ID(Env.GetCtx()) > 100)
            {
                //	disable log migration scripts on clients non-GW for non-SuperUser
                m_logMigrationScript.Checked = false;
                m_logMigrationScript.Enabled = false;
            }
        }

        if (MSystem.IsSwingRememberPasswordAllowed())
        {
            //	AutoLogin
            m_autoLogin.Checked = Ini.IsPropertyBool(Ini.P_A_LOGIN);
            //	Save Password
            m_storePassword.Checked = Ini.IsPropertyBool(Ini.P_STORE_PWD);
        }
        else
        {
            m_autoLogin.Checked = false;
            m_storePassword.Checked = false;
        }

        //	Show Acct Tab
        if (MRole.GetDefault().IsShowAcct == "Y")
        {
            m_showAcct.Checked = Ini.IsPropertyBool(Ini.P_SHOW_ACCT);
        }
        else
        {
            m_showAcct.Checked = false;
            m_showAcct.SetReadWrite(false);
        }

        //	Show Trl/Advanced Tab
        m_showTrl.Checked = Ini.IsPropertyBool(Ini.P_SHOW_TRL);
        m_showAdvanced.Checked = Ini.IsPropertyBool(Ini.P_SHOW_ADVANCED);

        //	Connection Profile
        var user = MUser.Get(Env.GetCtx());
        var cp = user.ConnectionProfile;
        if (cp is null)
        {
            cp = MRole.GetDefault().ConnectionProfile;
        }

        if (cp is not null)
        {
            CConnection.Get().SetConnectionProfile(cp);
            m_connectionProfile.SetReadWrite(false);
        }

        m_connectionProfile.SetSelectedItem(CConnection.Get().GetConnectionProfilePair());
        m_cacheWindow.Checked = Ini.IsCacheWindow();

        //	Print Preview
        m_printPreview.Checked = Ini.IsPropertyBool(Ini.P_PRINTPREVIEW);

        //	Validate Connection on Startup
        m_validateConnectionOnStartup.Checked = Ini.IsPropertyBool(Ini.P_VALIDATE_CONNECTION_ON_STARTUP);

        //	Single Instance per Window
        m_singleInstancePerWindow.Checked = Ini.IsPropertyBool(SingleInstancePerWindow_Property);

        //	Open Window Maximized
        m_openWindowMaximized.Checked = Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED);

        //	TraceLevel
        m_traceLevel.SetSelectedItem(CLogMgt.GetLevel());
        m_traceFile.Checked = Ini.IsPropertyBool(Ini.P_TRACEFILE);
        //	Printer
        m_fPrinter.SetValue(Env.GetContext(Env.GetCtx(), "#Printer"));
        //	Date
        m_fDate.SetValue(GetContextAsDate(Env.GetCtx(), "#Date"));
        //	Charset
        m_fCharset.SetSelectedItem(GetCharsetName());

        //	--	Load and sort Context	--
        var context = GetEntireContext(Env.GetCtx());
        Array.Sort(context, StringComparer.Ordinal);
        m_infoList.BeginUpdate();
        m_infoList.Items.Clear();
        m_infoList.Items.AddRange(context);
        m_infoList.EndUpdate();

        //	Load Errors
        m_bErrorsOnly.Checked = true;
        //	Java: errorTable.setCellSelectionEnabled(true).
        m_errorTable.SelectionMode = DataGridViewSelectionMode.CellSelect;
        CmdDisplayErrors();
        //
        m_bErrorsOnly.Click += (_, _) => ActionPerformed(string.Empty, m_bErrorsOnly);
        m_bErrorReset.Click += (_, _) => ActionPerformed(string.Empty, m_bErrorReset);
        m_bErrorSave.Click += (_, _) => ActionPerformed(string.Empty, m_bErrorSave);
        m_bErrorEMail.Click += (_, _) => ActionPerformed(string.Empty, m_bErrorEMail);
    }

    /// <summary>
    /// Saves the settings and closes the dialog (Java <c>cmd_save</c>).
    /// </summary>
    private void CmdSave()
    {
        Log.Config("");
        //	UI
        //	AutoCommit
        Ini.SetProperty(Ini.P_AUTO_COMMIT, m_autoCommit.Checked);
        SetAutoCommit(Env.GetCtx(), m_autoCommit.Checked);
        Ini.SetProperty(Ini.P_AUTO_NEW, m_autoNew.Checked);
        SetAutoNew(Env.GetCtx(), m_autoNew.Checked);
        //	AdempiereSys
        Ini.SetProperty(Ini.P_ADEMPIERESYS, m_adempiereSys.Checked);
        //	LogMigrationScript
        Ini.SetProperty(Ini.P_LOGMIGRATIONSCRIPT, m_logMigrationScript.Checked);
        if (MSystem.IsSwingRememberPasswordAllowed())
        {
            //	AutoLogin
            Ini.SetProperty(Ini.P_A_LOGIN, m_autoLogin.Checked);
            //	Save Password
            Ini.SetProperty(Ini.P_STORE_PWD, m_storePassword.Checked);
        }
        else
        {
            Ini.SetProperty(Ini.P_A_LOGIN, false);
            Ini.SetProperty(Ini.P_STORE_PWD, false);
        }

        //	Show Acct Tab
        Ini.SetProperty(Ini.P_SHOW_ACCT, m_showAcct.Checked);
        Env.SetContext(Env.GetCtx(), "#ShowAcct", m_showAcct.Checked ? "Y" : "N");
        //	Show Trl Tab
        Ini.SetProperty(Ini.P_SHOW_TRL, m_showTrl.Checked);
        Env.SetContext(Env.GetCtx(), "#ShowTrl", m_showTrl.Checked ? "Y" : "N");
        //	Show Advanced Tab
        Ini.SetProperty(Ini.P_SHOW_ADVANCED, m_showAdvanced.Checked);
        Env.SetContext(Env.GetCtx(), "#ShowAdvanced", m_showAdvanced.Checked ? "Y" : "N");

        //	ConnectionProfile
        var ppNew = m_connectionProfile.SelectedItem as ValueNamePair;
        //	Java dereferences the selection; the port keeps the current profile when nothing is selected (documented).
        var cpNew = ppNew?.Value ?? CConnection.Get().GetConnectionProfile();
        var cpOld = CConnection.Get().GetConnectionProfile();
        CConnection.Get().SetConnectionProfile(cpNew);
        if (!string.Equals(cpNew, cpOld, StringComparison.Ordinal)
            && (string.Equals(cpNew, CConnection.PROFILE_WAN, StringComparison.Ordinal)
                || string.Equals(cpOld, CConnection.PROFILE_WAN, StringComparison.Ordinal)))
        {
            ADialog.Info(0, this, "ConnectionProfileChange");
        }

        Ini.SetProperty(Ini.P_CACHE_WINDOW, m_cacheWindow.Checked);

        //	Print Preview
        Ini.SetProperty(Ini.P_PRINTPREVIEW, m_printPreview.Checked);
        //	Validate Connection on Startup
        Ini.SetProperty(Ini.P_VALIDATE_CONNECTION_ON_STARTUP, m_validateConnectionOnStartup.Checked);
        //	Single Instance per Window
        Ini.SetProperty(SingleInstancePerWindow_Property, m_singleInstancePerWindow.Checked);
        //	Open Window Maximized
        Ini.SetProperty(Ini.P_OPEN_WINDOW_MAXIMIZED, m_openWindowMaximized.Checked);
        //	TraceLevel/File
        var level = m_traceLevel.SelectedItem is LogLevel selectedLevel ? selectedLevel : CLogMgt.GetLevel();
        CLogMgt.SetLevel(level);
        Ini.SetProperty(Ini.P_TRACELEVEL, level.ToString());
        Ini.SetProperty(Ini.P_TRACEFILE, m_traceFile.Checked);
        //	Printer
        var printer = m_fPrinter.SelectedItem as string;
        Env.SetContext(Env.GetCtx(), "#Printer", printer);
        Ini.SetProperty(Ini.P_PRINTER, printer);
        //	Date (remove seconds)
        if (m_fDate.GetTimestamp() is { } ts)
        {
            //	Java stores the java.sql.Timestamp in the context; the ported Env.SetContext has only string/int overloads, and
            //	Java's own Env.getContext renders the Timestamp with its JDBC text form, so the same text is written here.
            Env.GetCtx()["#Date"] = ts.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        //	Charset
        var charset = m_fCharset.SelectedItem as string ?? GetCharsetName();
        Ini.SetProperty(Charset_Property, charset);

        //	UI
        var laf = m_plafEditor.GetSelectedLook();
        var theme = m_plafEditor.GetSelectedTheme();
        if (laf is not null)
        {
            var clazz = laf.Value;
            var currentLaf = UIManager.GetLookAndFeel().GetType().FullName;
            if (!string.IsNullOrEmpty(clazz) && !string.Equals(currentLaf, clazz, StringComparison.Ordinal))
            {
                //	laf changed
                AdempierePLAF.SetPLAF(laf, theme, true);
                UpdateUIAfterPlafChange();
            }
            else if (UIManager.GetLookAndFeel() is Compiere.Plaf.CompiereLookAndFeel)
            {
                var currentTheme = Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme();
                var themeClass = currentTheme.GetType().FullName;
                var sTheme = theme?.Value;
                if (!string.IsNullOrEmpty(sTheme) && !string.Equals(sTheme, themeClass, StringComparison.Ordinal))
                {
                    var plaf = new ValueNamePair(UIManager.GetLookAndFeel().GetType().FullName,
                        UIManager.GetLookAndFeel().GetName());
                    AdempierePLAF.SetPLAF(plaf, theme, true);
                    UpdateUIAfterPlafChange();
                }
            }
        }

        Ini.SaveProperties(Ini.IsClient());
        Dispose();
    }

    /// <summary>
    /// Repaints the dialog after a look-and-feel change (Java <c>AEnv.updateUI()</c>, which the ported <see cref="AEnv"/>
    /// does not declare; <see cref="AdempierePLAF.UpdateUI"/> is the ported entry point).
    /// </summary>
    private void UpdateUIAfterPlafChange() => AdempierePLAF.UpdateUI(this);

    /// <summary>
    /// (Re)displays the errors (Java <c>cmd_displayErrors</c>).
    /// </summary>
    private void CmdDisplayErrors()
    {
        var buffer = CLogErrorBuffer.Get(true) ?? new CLogErrorBuffer();
        var data = buffer.GetLogData(m_bErrorsOnly.Checked);
        var columnNames = buffer.GetColumnNames(Env.GetCtx());

        //	Java: new DefaultTableModel(data, columnNames); errorTable.setModel(model) — an unbound WinForms grid is filled
        //	with the same columns and rows.
        m_errorTable.Columns.Clear();
        m_errorTable.Rows.Clear();
        foreach (var columnName in columnNames)
        {
            _ = m_errorTable.Columns.Add(columnName, columnName);
        }

        foreach (var line in data)
        {
            var values = new object?[line.Count];
            for (var index = 0; index < values.Length; index++)
            {
                values[index] = line[index];
            }

            _ = m_errorTable.Rows.Add(values);
        }

        //
        if (m_bErrorsOnly.Checked)
        {
            m_tabPane.SetTitleAt(4, Msg.GetMsg(Env.GetCtx(), "Errors") + " (" + data.Count + ")");
        }
        else
        {
            m_tabPane.SetTitleAt(4, Msg.GetMsg(Env.GetCtx(), "TraceInfo") + " (" + data.Count + ")");
        }

        m_errorTable.AutoSize();
    }

    /// <summary>
    /// Resets the errors (Java <c>cmd_errorReset</c>).
    /// </summary>
    private void CmdErrorReset()
    {
        (CLogErrorBuffer.Get(true) ?? new CLogErrorBuffer()).ResetBuffer(m_bErrorsOnly.Checked);
        CmdDisplayErrors();
    }

    /// <summary>
    /// E-mails the errors (Java <c>cmd_errorEMail</c>).
    /// </summary>
    private void CmdErrorEMail()
    {
        var info = (CLogErrorBuffer.Get(true) ?? new CLogErrorBuffer())
            .GetErrorInfo(Env.GetCtx(), m_bErrorsOnly.Checked);
        _ = new EMailDialog(this, "EMail Trace", MUser.Get(Env.GetCtx()), string.Empty,	//	to
            "Adempiere Trace Info", info, null);
    }

    /// <summary>
    /// Saves the errors to a file (Java <c>cmd_errorSave</c>).
    /// </summary>
    private void CmdErrorSave()
    {
        using var chooser = new SaveFileDialog
        {
            Title = "Adempiere Trace File",
            FileName = "traceInfo.log",
            Filter = "Log files (*.log)|*.log|All files (*.*)|*.*",
            CheckFileExists = false,
        };
        if (chooser.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var info = (CLogErrorBuffer.Get(true) ?? new CLogErrorBuffer())
                .GetErrorInfo(Env.GetCtx(), m_bErrorsOnly.Checked);
            File.WriteAllText(chooser.FileName, info);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, string.Empty, ex);
        }
    }

    /// <summary>
    /// Builds a message with its detail appended (substitute for the four-argument <c>ADialog.info</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail text.</param>
    /// <returns>the composed message.</returns>
    private static string ComposeMessage(string adMessage, string? detail)
        => Msg.GetMsg(Env.GetCtx(), adMessage) + Environment.NewLine + (detail ?? string.Empty);

    /// <summary>
    /// Positions a window centred over its parent (Java <c>AEnv.positionCenterWindow</c>; the ported <see cref="AEnv"/> only
    /// centres on the screen, so the Java body is reproduced here).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to position.</param>
    private static void PositionCenterWindow(Form? parent, Form window)
    {
        if (parent is null)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        //	Java: screen size less the screen insets (task bar and other adornments) — the working area.
        var screen = Screen.FromControl(window).WorkingArea;

        var size = window.Size;
        //	Fit on screen.
        if (size.Height > screen.Height)
        {
            size.Height = screen.Height;
        }

        if (size.Width > screen.Width)
        {
            size.Width = screen.Width;
        }

        window.Size = size;

        //	Centre in parent.
        var parentBounds = parent.Bounds;
        //	Parent is in the upper left corner.
        if (parentBounds.X == parentBounds.Y && parentBounds.X == 0)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        //	Find middle.
        var x = parentBounds.X + ((parentBounds.Width - size.Width) / 2);
        if (x < 0)
        {
            x = 0;
        }

        var y = parentBounds.Y + ((parentBounds.Height - size.Height) / 2);
        if (y < 0)
        {
            y = 0;
        }

        //	Is it on Screen?
        if (x + size.Width > screen.Width)
        {
            x = screen.Width - size.Width;
        }

        if (y + size.Height > screen.Height)
        {
            y = screen.Height - size.Height;
        }

        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(screen.X + x, screen.Y + y);
    }

    /// <summary>
    /// Reproduces <c>CLogMgt.LEVELS</c>, which the ported <see cref="CLogMgt"/> does not declare: <c>OFF, SEVERE, WARNING,
    /// INFO, CONFIG, FINE, FINER, FINEST, ALL</c> in Java's order.
    /// </summary>
    /// <returns>the levels.</returns>
    private static LogLevel[] GetLevels() =>
    [
        LogLevel.Off,
        LogLevel.Severe,
        LogLevel.Warning,
        LogLevel.Info,
        LogLevel.Config,
        LogLevel.Fine,
        LogLevel.Finer,
        LogLevel.Finest,
        LogLevel.All,
    ];

    /// <summary>
    /// Reproduces <c>CLogMgt.getInfo(null)</c>, which the ported <see cref="CLogMgt"/> does not declare.
    /// </summary>
    /// <remarks>
    /// The Java block is rebuilt from the ported sources. Substitutions: the apps-server line (<c>getServerInfo</c>) has no
    /// ported counterpart because the client connects to PostgreSQL directly, so the connection host is reported instead;
    /// the manifest (jar) attributes are not available and are replaced by
    /// <see cref="Compiere.Adempiere.GetImplementationVendor"/>/<see cref="Compiere.Adempiere.GetImplementationVersion"/>;
    /// <c>java.io.tmpdir</c> → <see cref="Path.GetTempPath"/>; <c>Runtime.maxMemory/totalMemory/freeMemory</c> →
    /// <see cref="GC.GetGCMemoryInfo"/>/<see cref="GC.GetTotalMemory(bool)"/> (the documented closest .NET equivalent);
    /// <c>Thread.activeCount()</c> → the process' thread count.
    /// </remarks>
    /// <returns>the information text.</returns>
    private static string GetLogInfo()
    {
        var ctx = Env.GetCtx();
        var nl = Environment.NewLine;
        var info = new StringBuilder();
        void Line(string name, string? value) => info.Append(GetMsg(name)).Append(" = ").Append(value).Append(nl);

        Line("Host", CConnection.Get().GetAppsHost() + " - " + DB.GetDatabaseInfo());
        Line("Database", DB.GetDatabaseInfo());
        Line("Schema", CConnection.Get().GetDbUid());
        //
        Line("AD_User_ID", Env.GetContext(ctx, "#AD_User_Name"));
        Line("AD_Role_ID", Env.GetContext(ctx, "#AD_Role_Name"));
        //
        Line("AD_Client_ID", Env.GetContext(ctx, "#AD_Client_Name"));
        Line("AD_Org_ID", Env.GetContext(ctx, "#AD_Org_Name"));
        //
        Line("Date", Env.GetContext(ctx, "#Date"));
        Line("Printer", Env.GetContext(ctx, "#Printer"));
        //
        info.Append(GetMsg("ImplementationVendor")).Append(" = ")
            .Append(Compiere.Adempiere.GetImplementationVendor()).Append(nl);
        info.Append(GetMsg("ImplementationVersion")).Append(" = ")
            .Append(Compiere.Adempiere.GetImplementationVersion()).Append(nl);
        //
        info.Append("AdempiereHome = ").Append(Compiere.Adempiere.GetAdempiereHome()).Append(nl);
        info.Append("AdempiereProperties = ").Append(Ini.GetFileName(Ini.IsClient())).Append(nl);
        info.Append(Env.GetLanguage(ctx)).Append(nl);
        var client = MClient.Get(ctx);
        info.Append(client).Append(nl);
        Line("IsMultiLingualDocument", Env.IsMultiLingualDocument(ctx).ToString());
        info.Append("BaseLanguage = ").Append(Env.IsBaseLanguage(ctx, "AD_Window"))
            .Append('/').Append(Env.IsBaseLanguage(ctx, "C_UOM")).Append(nl);
        info.Append(Compiere.Adempiere.GetJavaInfo()).Append(nl);
        info.Append("java.io.tmpdir=").Append(Path.GetTempPath()).Append(nl);
        info.Append(Compiere.Adempiere.GetOSInfo()).Append(nl);

        //	Report memory info (Java: Runtime.maxMemory/totalMemory/freeMemory).
        var gcInfo = GC.GetGCMemoryInfo();
        var allocated = GC.GetTotalMemory(false);
        info.Append("Max Heap = ").Append(FormatMemoryInfo(gcInfo.TotalAvailableMemoryBytes)).Append(nl);
        info.Append("Allocated Heap = ").Append(FormatMemoryInfo(allocated)).Append(nl);
        info.Append("Free Heap = ")
            .Append(FormatMemoryInfo(Math.Max(0, gcInfo.TotalAvailableMemoryBytes - allocated))).Append(nl);
        //
        info.Append("Active Threads = ").Append(GetActiveThreads());
        return info.ToString();
    }

    /// <summary>Returns the running thread count of the process (Java <c>Thread.activeCount()</c>).</summary>
    /// <returns>the count.</returns>
    private static int GetActiveThreads()
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        return process.Threads.Count;
    }

    /// <summary>Translates a label of the information block (Java <c>CLogMgt.getMsg</c>).</summary>
    /// <param name="message">the message key.</param>
    /// <returns>the translated text, or the key when not connected.</returns>
    private static string GetMsg(string message)
        => DB.IsConnected() ? Msg.Translate(Env.GetCtx(), message) : message;

    /// <summary>Formats a byte count the way Java's <c>CLogMgt.formatMemoryInfo</c> does.</summary>
    /// <param name="amount">the amount in bytes.</param>
    /// <returns>the formatted amount.</returns>
    private static string FormatMemoryInfo(long amount)
    {
        var size = amount / 1024;
        string unit;
        if (size > 1024)
        {
            size /= 1024;
            unit = "M";
        }
        else
        {
            unit = "K";
        }

        return size + unit;
    }

    /// <summary>Whether the application is in auto-commit mode (Java <c>Env.isAutoCommit</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <returns><see langword="true"/> when the <c>AutoCommit</c> context value is <c>Y</c>.</returns>
    private static bool IsAutoCommit(IDictionary<string, object?>? ctx)
        => Env.GetContext(ctx, "AutoCommit") == "Y";

    /// <summary>Sets the auto-commit flag (Java <c>Env.setAutoCommit</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="autoCommit">the flag.</param>
    private static void SetAutoCommit(IDictionary<string, object?>? ctx, bool autoCommit)
        => Env.SetContext(ctx, "AutoCommit", autoCommit ? "Y" : "N");

    /// <summary>Whether the application creates new records automatically (Java <c>Env.isAutoNew</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <returns><see langword="true"/> when the <c>AutoNew</c> context value is <c>Y</c>.</returns>
    private static bool IsAutoNew(IDictionary<string, object?>? ctx)
        => Env.GetContext(ctx, "AutoNew") == "Y";

    /// <summary>Sets the auto-new flag (Java <c>Env.setAutoNew</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="autoNew">the flag.</param>
    private static void SetAutoNew(IDictionary<string, object?>? ctx, bool autoNew)
        => Env.SetContext(ctx, "AutoNew", autoNew ? "Y" : "N");

    /// <summary>
    /// Returns the whole context as <c>key == value</c> strings (Java <c>Env.getEntireContext</c>, which the ported
    /// <see cref="Env"/> does not declare).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <returns>one line per context entry.</returns>
    private static string[] GetEntireContext(IDictionary<string, object?> ctx)
    {
        var list = new string[ctx.Count];
        var index = 0;
        foreach (var entry in ctx)
        {
            list[index++] = entry.Key + " == " + entry.Value;
        }

        return list;
    }

    /// <summary>
    /// Reads a context value as a date (substitute for the unported <c>Env.getContextAsDate</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the parsed date, or <see langword="null"/> when the value is absent or unparsable.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?>? ctx, string context)
    {
        var value = Env.GetContext(ctx, context);
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    /// <summary>
    /// The encoding names available to the runtime (substitute for the unported <c>Ini.getAvailableCharsets</c>): Java's
    /// <c>Charset.toString()</c> — what the combo box renders — is the canonical encoding name.
    /// </summary>
    /// <returns>the encoding names, ordered.</returns>
    private static string[] GetAvailableCharsets()
        => Encoding.GetEncodings()
            .Select(encoding => encoding.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

    /// <summary>
    /// The configured charset name (substitute for the unported <c>Ini.getCharset</c>): the <c>Charset</c> property, falling
    /// back to the runtime's default encoding as Java falls back to <c>Charset.defaultCharset()</c>.
    /// </summary>
    /// <returns>the encoding name.</returns>
    private static string GetCharsetName()
    {
        var name = Ini.GetProperty(Charset_Property);
        if (string.IsNullOrEmpty(name))
        {
            return Encoding.Default.WebName;
        }

        try
        {
            return Encoding.GetEncoding(name).WebName;
        }
        catch (ArgumentException)
        {
            return Encoding.Default.WebName;
        }
    }
}
