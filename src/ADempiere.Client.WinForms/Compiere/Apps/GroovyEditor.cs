using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Groovy script editor: the script text, the OK/Cancel buttons, the Process (syntax check) button, the help button and
/// the result row. Port of <c>org.compiere.apps.GroovyEditor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented gap - Groovy runtime.</b> Java's Process button parses the script with an embedded Groovy
/// interpreter (<c>new GroovyShell().parse(editor.getTextEditor().getText())</c>). There is no Groovy runtime for .NET and
/// this port references no scripting engine, so the parse cannot run. Following the precedent set by
/// <see cref="Scriptlet"/> for BeanShell: everything that does not need the interpreter is ported unchanged, the Process
/// button and its handler are kept, and the handler reproduces Java's own error path - the missing runtime is logged,
/// reported through <see cref="ADialog.Error"/> as <c>ScriptError</c>, and named in the result field. It neither does
/// nothing silently nor throws at the caller. Java's success branch ("No syntax errors detected.") is unreachable in this
/// port and is therefore not reproduced.</para>
/// <para><b>Documented gap - Help.</b> Java opens
/// <c>new Help(this, Msg.getMsg(Env.getCtx(), "ScriptHelp"), getClass().getResource("Script.html"))</c>. The ported
/// <c>org.compiere.apps.Help</c> window needs the unported <c>OnlineHelp</c> help system (and <c>Script.html</c> is not
/// part of the port), so the Help button keeps its place and shows the help text in a message box together with a note
/// that the help window is not available yet. That is an honest placeholder, not a re-implementation of <c>Help</c>.</para>
/// <para><b>Self-showing constructor.</b> As in Java the constructor ends with <c>AEnv.showCenterScreen(this)</c> followed
/// by <c>toFront()</c>, so it returns while the dialog is open. Note the difference that comes with WinForms: Java's
/// <c>setVisible(true)</c> on a <i>modal</i> dialog blocks until the user closes it, while the ported
/// <see cref="AEnv.ShowCenterScreen"/> only makes the form visible, so the constructor (and <see cref="GetScript"/>, and
/// <see cref="Start"/>) return the script the dialog was opened with. The port keeps Java's call instead of changing the
/// constructor contract; a caller that needs the blocking behaviour has to show the editor with <c>ShowDialog</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Frame</c> → <see cref="Form"/>; Java's <c>super(owner)</c> + <c>setTitle(title)</c> + <c>setModal(owner !=
/// null)</c> become the <see cref="CDialog"/> constructor <c>(Form?, string?, bool)</c>, i.e.
/// <c>base(owner, title, owner is not null)</c>; <see cref="CDialog.ModalMode"/> keeps the Java modal flag.</item>
/// <item><c>JFrame.DISPOSE_ON_CLOSE</c> → already the behaviour of a WinForms form, so nothing to port (see
/// <see cref="CDialog"/>).</item>
/// <item><c>groovy.ui.ConsoleTextEditor</c> → <see cref="CTextArea"/>. The Groovy UI class ships with the absent Groovy
/// runtime; it is a wrapper whose text component (<c>groovy.ui.text.TextEditor</c>) is a <c>JTextArea</c> subclass, and
/// this dialog only reaches that component through <c>getTextEditor()</c>. Its <c>setText/getText</c> become
/// <see cref="CTextArea.SetText"/>/<see cref="CTextArea.GetText"/> on the ported text area.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; Java's <c>getViewport().add(editor, null)</c> is
/// <c>Controls.Add(editor)</c> because the ported viewport <i>is</i> the scrollable panel. <c>setBorder(TitledBorder)</c>
/// has no counterpart on <see cref="CScrollPane"/> (it is a plain <see cref="Panel"/>), so the titled border is applied
/// through the port's own border support (<c>BorderSupport</c>), which is exactly what the ported
/// <see cref="CPanel.SetBorder"/> does internally.</item>
/// <item><c>JTextArea</c> → <see cref="CTextArea"/> (see its remarks: no tab size on the WinForms text box) and
/// <c>JTextField</c> → <see cref="CTextField"/> (<c>setEditable(false)</c> → <see cref="TextBoxBase.ReadOnly"/>,
/// <c>setBackground(Color.lightGray)</c> → <see cref="Control.BackColor"/> = <see cref="Color.LightGray"/>; the read-only
/// state is set before the colour so the ported field's own state colouring does not overwrite it).</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JButton</c> → <see cref="CButton"/> created by the
/// <see cref="ConfirmPanel"/> factories, which keep the Java action commands and shortcuts.</item>
/// <item><c>BorderLayout</c>, <c>FlowLayout</c> and <c>GridBagLayout</c> (and their receiver fields
/// <c>borderLayout1</c>, <c>southLayout</c>, <c>okLayout</c>, <c>resultLayout</c>) → WinForms layout: the dialog content is
/// docked (bottom button row + filling editor) and the result row is a four-column
/// <see cref="TableLayoutPanel"/> (Process | label | stretching result field | Help). The layout-manager fields are not
/// ported because the port has no layout-manager type; their arrangement is reproduced by the control tree.</item>
/// <item><c>setPreferredSize(new Dimension(500, 500))</c> on the editor pane → the dialog's initial
/// <see cref="Form.ClientSize"/> (the pane fills the dialog), 500 wide plus the height of the button row.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>; Java compares
/// <c>e.getSource()</c> with its button fields, so the port passes the sending control and compares it the same way.</item>
/// <item><c>ADialog.error(WindowNo, Component, AD_Message, Object)</c> → the ported three-argument
/// <see cref="ADialog.Error(int, IWin32Window, string)"/> plus the logged exception, because the ported
/// <see cref="ADialog"/> has no parameterised overload.</item>
/// <item><c>toFront()</c> → <see cref="Form.Activate"/>.</item>
/// <item><c>m_owner</c> is kept although Java never reads it (it is assigned in the constructor only); the port reads it
/// once so the compiler does not report an assigned-but-unread field.</item>
/// </list>
/// </remarks>
public class GroovyEditor : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2941209813417292930L;

    /// <summary>
    /// Result text shown when the absent Groovy runtime prevents the action. Port-only member: Java has no such string
    /// because its interpreter answers instead (see the class remarks).
    /// </summary>
    private const string ScriptRuntimeUnavailable =
        "Groovy runtime is not available in this port - script not parsed";

    /// <summary>Owner frame (Java <c>m_owner</c>; Java never reads it).</summary>
    private readonly Form? m_owner;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(GroovyEditor));

    /// <summary>The script (Java <c>m_script</c>); starts as the empty script, the value <c>setScript</c> installs.</summary>
    private string m_script = string.Empty;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>Original script, restored by Cancel (Java <c>m_origScript</c>).</summary>
    private string m_origScript = string.Empty;

    private readonly CPanel mainPanel = new();
    private readonly CScrollPane editorPane = new();
    private readonly CTextArea editor = new();

    /// <summary>The editor's titled border (Java <c>titledBorder2</c>), created in <see cref="JbInit"/>.</summary>
    private TitledBorder? titledBorder2;

    private readonly CPanel southPanel = new();
    private readonly FlowLayoutPanel okPanel = new();
    private readonly CButton bOK = ConfirmPanel.CreateOKButton(true);
    private readonly CButton bCancel = ConfirmPanel.CreateCancelButton(true);
    private readonly TableLayoutPanel resultPanel = new();
    private readonly CButton bProcess = ConfirmPanel.CreateProcessButton(true);
    private readonly CButton bHelp = ConfirmPanel.CreateHelpButton(true);
    private readonly CLabel lResult = new();
    private readonly CTextField fResult = new();

    /// <summary>Creates the editor with the standard script title (Java <c>GroovyEditor()</c>).</summary>
    public GroovyEditor()
        : this(Msg.GetMsg(Env.GetCtx(), "Script"), null, 0)
    {
    }

    /// <summary>Creates the editor with the standard title and an owner (Java <c>GroovyEditor(Frame)</c>).</summary>
    /// <param name="owner">the owner frame, or <see langword="null"/>.</param>
    public GroovyEditor(Form? owner)
        : this(owner, Msg.GetMsg(Env.GetCtx(), "Script"), null, 0)
    {
    }

    /// <summary>Creates the editor without an owner (Java <c>GroovyEditor(String, String, int)</c>).</summary>
    /// <param name="title">the dialog title.</param>
    /// <param name="script">the script, or <see langword="null"/>.</param>
    /// <param name="windowNo">the window number, 0 to create a new one.</param>
    public GroovyEditor(string? title, string? script, int windowNo)
        : this(null, title, script, windowNo)
    {
    }

    /// <summary>Creates the editor and shows it (Java <c>GroovyEditor(Frame, String, String, int)</c>).</summary>
    /// <param name="owner">the owner frame, or <see langword="null"/> (kept modeless, as in Java).</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="script">the script, or <see langword="null"/> for an empty one.</param>
    /// <param name="windowNo">the window number, 0 to create a new one.</param>
    public GroovyEditor(Form? owner, string? title, string? script, int windowNo)
        : base(owner, title, owner is not null)
    {
        m_owner = owner;
        m_WindowNo = windowNo;
        if (m_WindowNo == 0)
        {
            m_WindowNo = Env.CreateWindowNo(this);
        }

        log.Info("Window=" + m_WindowNo);
        try
        {
            JbInit();
            SetScript(script);
            DynInit();
            //	Java: AEnv.showCenterScreen(this) then toFront(); the constructor returns while the dialog is open.
            AEnv.ShowCenterScreen(this);
            Activate();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "", ex);
        }

        _ = m_owner;	//	Java keeps the owner in this field although it never reads it.
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>). Java declares it as <c>throws Exception</c>; C# has no checked exceptions, so
    /// the constructor keeps the try/catch instead.
    /// </summary>
    private void JbInit()
    {
        //	Java: this.setDefaultCloseOperation(JFrame.DISPOSE_ON_CLOSE) - a closed WinForms form is disposed already.
        titledBorder2 = new TitledBorder(
            BorderFactory.CreateEtchedBorder(),
            Msg.GetMsg(Env.GetCtx(), "ScriptEditor"));

        bOK.Click += (_, _) => ActionPerformed(bOK);
        bCancel.Click += (_, _) => ActionPerformed(bCancel);
        bProcess.Click += (_, _) => ActionPerformed(bProcess);
        bHelp.Click += (_, _) => ActionPerformed(bHelp);

        //	Center: the editor pane with its titled border (Java: editorPane.setBorder + viewport.add(editor)).
        ApplyBorder(editorPane, titledBorder2);
        editor.Dock = DockStyle.Fill;
        editorPane.Dock = DockStyle.Fill;
        editorPane.Controls.Add(editor);

        //	Result row: Process | label | stretching result field | Help.
        lResult.Text = Msg.GetMsg(Env.GetCtx(), "ScriptResult");
        lResult.TextAlign = ContentAlignment.MiddleRight;
        fResult.ReadOnly = true;
        fResult.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();
        fResult.Text = string.Empty;

        resultPanel.ColumnCount = 4;
        resultPanel.RowCount = 1;
        resultPanel.Dock = DockStyle.Fill;
        resultPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        resultPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        resultPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        resultPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        resultPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        bProcess.Margin = new Padding(5);
        lResult.Margin = new Padding(5);
        fResult.Margin = new Padding(5);
        fResult.Dock = DockStyle.Fill;
        bHelp.Margin = new Padding(5);
        resultPanel.Controls.Add(bProcess, 0, 0);
        resultPanel.Controls.Add(lResult, 1, 0);
        resultPanel.Controls.Add(fResult, 2, 0);
        resultPanel.Controls.Add(bHelp, 3, 0);

        //	OK/Cancel on the right (Java FlowLayout adds bCancel then bOK).
        okPanel.FlowDirection = FlowDirection.LeftToRight;
        okPanel.WrapContents = false;
        okPanel.AutoSize = true;
        okPanel.Dock = DockStyle.Right;
        okPanel.BackColor = Color.Transparent;
        okPanel.Controls.Add(bCancel);
        okPanel.Controls.Add(bOK);

        southPanel.Dock = DockStyle.Bottom;
        southPanel.Height = 44;
        southPanel.Controls.Add(resultPanel);
        southPanel.Controls.Add(okPanel);

        //	Dialog content (Java: getContentPane().add(mainPanel)).
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(editorPane);
        mainPanel.Controls.Add(southPanel);
        Controls.Add(mainPanel);

        //	Java: editorPane.setPreferredSize(new Dimension(500, 500)) - the pane fills the dialog.
        ClientSize = new Size(500, 544);
    }

    /// <summary>Sets the script (Java <c>setScript</c>).</summary>
    /// <param name="script">the script; <see langword="null"/> becomes the empty script.</param>
    public void SetScript(string? script)
    {
        if (script is null)
        {
            m_script = string.Empty;
        }
        else
        {
            m_script = script;
        }

        //
        m_origScript = m_script;
        //	Java: editor.getTextEditor().setText(m_script) - the Groovy ConsoleTextEditor wraps a JTextArea.
        editor.SetText(m_script);
    }

    /// <summary>Dynamic initialization (Java <c>dynInit</c>): empty in Java and therefore empty here.</summary>
    private void DynInit()
    {
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>). Java compares <c>e.getSource()</c> with the button
    /// fields, so the source control is passed in and compared the same way. The Help branch is documented in the class
    /// remarks: the ported <c>Help</c>/<c>OnlineHelp</c> window is not available yet, so the help text is shown instead.
    /// </summary>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        if (ReferenceEquals(source, bOK))
        {
            m_script = editor.GetText();
            Dispose();
        }
        else if (ReferenceEquals(source, bCancel))
        {
            m_script = m_origScript;
            Dispose();
        }
        else if (ReferenceEquals(source, bProcess))
        {
            ActionProcess();
        }
        else if (ReferenceEquals(source, bHelp))
        {
            //	Java: new Help(this, Msg.getMsg(ctx, "ScriptHelp"), getResource("Script.html")).setVisible(true).
            //	The ported Help needs the unported OnlineHelp system, so the help text is shown directly (documented gap).
            MessageBox.Show(
                this,
                Msg.GetMsg(Env.GetCtx(), "ScriptHelp") + Environment.NewLine + Environment.NewLine +
                "The Help / OnlineHelp window is not available in this port yet.",
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    /// <summary>
    /// Processes the script (Java <c>actionProcess</c>): the administrator check, then Java's syntax check with
    /// <c>new GroovyShell().parse(...)</c>.
    /// </summary>
    /// <remarks>
    /// The Groovy runtime does not exist for .NET, so the parse cannot run and the handler takes Java's own error path
    /// (logged, shown through <see cref="ADialog.Error"/>, reported in the result field). See the class remarks; the
    /// success branch of Java's parser check is unreachable in this port.
    /// </remarks>
    private void ActionProcess()
    {
        var user = MUser.Get(Env.GetCtx());
        if (!user.IsAdministrator())
        {
            fResult.Text = "Not Administrator";
            return;
        }

        //
        //	GAP: Java: GroovyShell sh = new GroovyShell(); sh.parse(editor.getTextEditor().getText());
        var e = new NotSupportedException(ScriptRuntimeUnavailable);
        log.Log(LogLevel.Severe, "", e);
        ADialog.Error(m_WindowNo, this, "ScriptError");
        fResult.Text = ScriptRuntimeUnavailable;	//	Java: "Syntax errors detected."
    }

    /// <summary>
    /// Starts the editor and returns the edited script (Java <c>start(Frame, String, String, boolean, int)</c>).
    /// </summary>
    /// <param name="owner">the owner frame, or <see langword="null"/>.</param>
    /// <param name="header">the title.</param>
    /// <param name="script">the script, or <see langword="null"/>.</param>
    /// <param name="editable">ignored, as in Java.</param>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the edited script.</returns>
    public static string Start(Form? owner, string? header, string? script, bool editable, int windowNo)
    {
        var se = new GroovyEditor(owner, header, script, windowNo);
        return se.GetScript();
    }

    /// <summary>The script (Java <c>getScript</c>).</summary>
    /// <returns>the script.</returns>
    public string GetScript() => m_script;

    /// <summary>
    /// Applies a Swing border to a control that has no <c>SetBorder</c> of its own: the ported
    /// <see cref="CScrollPane"/> is a plain <see cref="Panel"/>, while Java calls
    /// <c>editorPane.setBorder(titledBorder)</c>. The insets become the control's padding and the border is painted in the
    /// control's <c>Paint</c> handler through the port's border support - exactly what <see cref="CPanel.SetBorder"/> does
    /// for the panels that do expose it.
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    private static void ApplyBorder(Control control, Border? border)
    {
        BorderSupport.Attach(control, () => border);
        BorderSupport.Apply(control, border);
    }
}
