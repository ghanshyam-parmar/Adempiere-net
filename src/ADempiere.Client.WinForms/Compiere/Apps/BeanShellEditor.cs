using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// BeanShell script editor: the script text, the variables the script will see, the OK/Cancel buttons, the Process and
/// Validate buttons and the result rows. Port of <c>org.compiere.apps.BeanShellEditor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented gap - BeanShell runtime.</b> Java evaluates the script with an embedded BeanShell interpreter
/// (<c>Scriptlet.execute()</c>) and validates it with <c>bsh.Parser</c> (<c>Scriptlet.validate()</c>). There is no
/// BeanShell for .NET and this port references no scripting engine, so neither can run. The port follows the policy its
/// <see cref="Scriptlet"/> port already documents (that class reproduces Java's own failure path from
/// <see cref="Scriptlet.Execute"/> and deliberately omits <c>validate()</c>): everything that does not need the
/// interpreter is ported unchanged, both buttons and their handlers are kept, and each handler reproduces Java's own error
/// path - the missing runtime is logged, reported through <see cref="ADialog.Error"/> as <c>ScriptError</c>, and named in
/// the result field. Nothing is silently skipped and nothing is thrown at the caller. Java's success branches ("No syntax
/// errors detected.", the result read-back) are unreachable in this port and are therefore not reproduced.</para>
/// <para><b>Documented gap - Help.</b> Java opens
/// <c>new Help(this, Msg.getMsg(Env.getCtx(), "ScriptHelp"), getClass().getResource("Script.html"))</c>. The ported
/// <c>org.compiere.apps.Help</c> window needs the unported <c>OnlineHelp</c> help system (and <c>Script.html</c> is not
/// part of the port), so the Help button keeps its place and shows the help text in a message box together with a note
/// that the help window is not available yet. That is an honest placeholder, not a re-implementation of <c>Help</c>.</para>
/// <para><b>Self-showing constructor.</b> As in Java the constructor ends with <c>AEnv.showCenterScreen(this)</c> followed
/// by <c>toFront()</c>, so it returns while the dialog is open. Note the difference that comes with WinForms: Java's
/// <c>setVisible(true)</c> on a <i>modal</i> dialog blocks until the user closes it, while the ported
/// <see cref="AEnv.ShowCenterScreen"/> only makes the form visible, so the constructor returns (and the caller reads the
/// <see cref="Scriptlet"/> it passed in) before the user has edited anything. The port keeps Java's call instead of
/// changing the constructor contract; a caller that needs the blocking behaviour has to show the editor with
/// <c>ShowDialog</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Frame</c> → <see cref="Form"/>; Java's <c>super(owner)</c> + <c>setTitle(title)</c> + <c>setModal(owner !=
/// null)</c> become the <see cref="CDialog"/> constructor <c>(Form?, string?, bool)</c>, i.e.
/// <c>base(owner, title, owner is not null)</c>; <see cref="CDialog.ModalMode"/> keeps the Java modal flag.</item>
/// <item><c>JFrame.DISPOSE_ON_CLOSE</c> → already the behaviour of a WinForms form, so nothing to port (see
/// <see cref="CDialog"/>).</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; Java's <c>getViewport().add(editor, null)</c> /
/// <c>getViewport().add(variables, null)</c> become <c>Controls.Add(...)</c> because the ported viewport <i>is</i> the
/// scrollable panel. <c>setBorder(TitledBorder)</c> has no counterpart on <see cref="CScrollPane"/> (it is a plain
/// <see cref="Panel"/>), so both titled borders are applied through the port's own border support
/// (<c>BorderSupport</c>), which is exactly what the ported <see cref="CPanel.SetBorder"/> does internally.</item>
/// <item><c>JTextArea</c> → <see cref="CTextArea"/>; <c>setLineWrap</c>/<c>setWrapStyleWord</c> map to
/// <see cref="CTextArea.SetLineWrap"/>/<see cref="CTextArea.SetWrapStyleWord"/>. <c>setTabSize(4)</c> has no counterpart
/// on the ported text area (its WinForms text box has no tab-size setting) and is recorded here as the one editor setting
/// the port cannot carry.</item>
/// <item><c>JTextPane</c> → <see cref="CTextPane"/>; <c>setEditable(false)</c> →
/// <see cref="CTextPane.SetEditable"/> and <c>setContentType("text/html")</c> →
/// <see cref="CTextPane.SetContentType"/>. The ported <see cref="CTextPane"/> is a rich text box that does not render
/// HTML, so the Java-generated markup of the variable list is shown as text (see the <see cref="CTextPane"/> remarks, which
/// document the same gap for the class itself).</item>
/// <item><c>JSplitPane</c> → <see cref="SplitContainer"/> with <see cref="SplitContainer.Orientation"/> =
/// <see cref="Orientation.Vertical"/> (Java's default <c>HORIZONTAL_SPLIT</c> is a left/right pair);
/// <c>setLeftComponent</c>/<c>setRightComponent</c> → <see cref="SplitContainer.Panel1"/>/<see cref="SplitContainer.Panel2"/>
/// and <c>setDividerLocation(350)</c> → <see cref="SplitContainer.SplitterDistance"/>.</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/> (<c>setEditable(false)</c> → <see cref="TextBoxBase.ReadOnly"/>,
/// <c>setBackground(Color.lightGray)</c> → <see cref="Control.BackColor"/> = <see cref="Color.LightGray"/>; the read-only
/// state is set before the colour so the ported field's own state colouring does not overwrite it).</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JButton</c> → <see cref="CButton"/> created by the
/// <see cref="ConfirmPanel"/> factories (the Validate button is Java's custom action button with the text
/// <c>"Validate"</c>).</item>
/// <item><c>BorderLayout</c>, <c>FlowLayout</c> and <c>GridBagLayout</c> (and their receiver fields
/// <c>borderLayout1</c>, <c>southLayout</c>, <c>northLayout</c>, <c>okLayout</c>, <c>resultLayout</c>,
/// <c>resultVariableLayout</c>) → WinForms layout: top result-variable row with the Help button on its right, bottom
/// button row, filling split pane, and two <see cref="TableLayoutPanel"/> result rows. The layout-manager fields are not
/// ported because the port has no layout-manager type; their arrangement is reproduced by the control tree, and the
/// BorderLayout rows get explicit heights (40/44) which is what Swing derives from their preferred heights.</item>
/// <item><c>setPreferredSize(new Dimension(500, 500))</c> on the split pane → the split pane's initial
/// <see cref="Control.Size"/> plus the dialog's initial <see cref="Form.ClientSize"/>.</item>
/// <item><c>HashMap&lt;String,Object&gt;</c> of <c>Scriptlet.getEnvironment</c> → the ported
/// <see cref="IDictionary{TKey,TValue}"/>; <c>keySet().toArray(pp)</c> → <see cref="IDictionary{TKey,TValue}.Keys"/> +
/// <see cref="ICollection{T}.CopyTo"/>; <see cref="Array.Sort(T[], IComparer{T})"/> with
/// <see cref="StringComparer.Ordinal"/> keeps Java's <c>Arrays.sort</c> (UTF-16 code unit) order.</item>
/// <item><c>value instanceof Timestamp</c> in <c>getColor</c> → <see cref="DateTime"/>, the type the ported
/// <see cref="Scriptlet"/> stores timestamp context values as.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>; Java compares
/// <c>e.getSource()</c> with its button fields, so the port passes the sending control and compares it the same way.</item>
/// <item><c>ADialog.error(WindowNo, Component, AD_Message, Object)</c> → the ported three-argument
/// <see cref="ADialog.Error(int, IWin32Window, string)"/> plus the logged exception, because the ported
/// <see cref="ADialog"/> has no parameterised overload.</item>
/// <item><c>toFront()</c> → <see cref="Form.Activate"/>.</item>
/// <item><c>m_owner</c> is kept although Java never reads it (it is assigned in the constructor only); the port reads it
/// once so the compiler does not report an assigned-but-unread field.</item>
/// <item><c>m_script</c> is non-nullable and starts as <c>null!</c>: Java leaves the field <see langword="null"/> until
/// <c>setScript</c> runs (which every constructor does), and the annotation only keeps the C# nullable checker quiet.</item>
/// </list>
/// </remarks>
public class BeanShellEditor : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -5134274235147001140L;

    /// <summary>
    /// Result text shown when the absent BeanShell runtime prevents the process action. Port-only member: Java has no such
    /// string because its interpreter answers instead (see the class remarks).
    /// </summary>
    private const string ScriptRuntimeUnavailable =
        "BeanShell runtime is not available in this port - script not executed";

    /// <summary>
    /// Result text shown when the absent BeanShell runtime prevents the validation action. Port-only member, see
    /// <see cref="ScriptRuntimeUnavailable"/>.
    /// </summary>
    private const string ValidationRuntimeUnavailable =
        "BeanShell runtime is not available in this port - script not validated";

    /// <summary>Owner frame (Java <c>m_owner</c>; Java never reads it).</summary>
    private readonly Form? m_owner;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(BeanShellEditor));

    /// <summary>The script (Java <c>m_script</c>); Java leaves it <see langword="null"/> until <c>setScript</c> runs.</summary>
    private Scriptlet m_script = null!;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>Original script, restored by Cancel (Java <c>m_origScript</c>).</summary>
    private string m_origScript = string.Empty;

    private readonly CPanel mainPanel = new();
    private readonly CScrollPane editorPane = new();
    private readonly CTextArea editor = new();
    private readonly CScrollPane variablesPane = new();
    private readonly CTextPane variables = new();

    /// <summary>The variables pane's titled border (Java <c>titledBorder1</c>), created in <see cref="JbInit"/>.</summary>
    private TitledBorder? titledBorder1;

    /// <summary>The editor pane's titled border (Java <c>titledBorder2</c>), created in <see cref="JbInit"/>.</summary>
    private TitledBorder? titledBorder2;

    private readonly CPanel northPanel = new();
    private readonly CPanel southPanel = new();
    private readonly FlowLayoutPanel okPanel = new();
    private readonly CButton bOK = ConfirmPanel.CreateOKButton(true);
    private readonly CButton bCancel = ConfirmPanel.CreateCancelButton(true);
    private readonly TableLayoutPanel resultPanel = new();
    private readonly CButton bProcess = ConfirmPanel.CreateProcessButton(true);
    private readonly CButton bValidate = ConfirmPanel.CreateCustomizeButton("Validate");
    private readonly CLabel lResult = new();
    private readonly CTextField fResult = new();
    private readonly TableLayoutPanel resultVariablePanel = new();
    private readonly CLabel lResultVariable = new();
    private readonly CTextField fResultVariable = new();
    private readonly FlowLayoutPanel helpPanel = new();
    private readonly CButton bHelp = ConfirmPanel.CreateHelpButton(true);
    private readonly SplitContainer centerPane = new();

    /// <summary>Creates the editor with the standard script title (Java <c>BeanShellEditor()</c>).</summary>
    public BeanShellEditor()
        : this(Msg.GetMsg(Env.GetCtx(), "Script"), null, 0)
    {
    }

    /// <summary>Creates the editor with the standard title and an owner (Java <c>BeanShellEditor(Frame)</c>).</summary>
    /// <param name="owner">the owner frame, or <see langword="null"/>.</param>
    public BeanShellEditor(Form? owner)
        : this(owner, Msg.GetMsg(Env.GetCtx(), "Script"), null, 0)
    {
    }

    /// <summary>Creates the editor without an owner (Java <c>BeanShellEditor(String, Scriptlet, int)</c>).</summary>
    /// <param name="title">the dialog title.</param>
    /// <param name="script">the script, or <see langword="null"/> for a new one.</param>
    /// <param name="windowNo">the window number, 0 to create a new one.</param>
    public BeanShellEditor(string? title, Scriptlet? script, int windowNo)
        : this(null, title, script, windowNo)
    {
    }

    /// <summary>Creates the editor and shows it (Java <c>BeanShellEditor(Frame, String, Scriptlet, int)</c>).</summary>
    /// <param name="owner">the owner frame, or <see langword="null"/> (kept modeless, as in Java).</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="script">the script, or <see langword="null"/> for a new one.</param>
    /// <param name="windowNo">the window number, 0 to create a new one.</param>
    public BeanShellEditor(Form? owner, string? title, Scriptlet? script, int windowNo)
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
        titledBorder1 = new TitledBorder(
            BorderFactory.CreateEtchedBorder(),
            Msg.GetMsg(Env.GetCtx(), "ScriptVariables"));
        titledBorder2 = new TitledBorder(
            BorderFactory.CreateEtchedBorder(),
            Msg.GetMsg(Env.GetCtx(), "ScriptEditor"));

        editor.SetLineWrap(true);
        //	Java: editor.setTabSize(4) - no counterpart on the ported CTextArea/TextBox (documented in the class remarks).
        editor.SetWrapStyleWord(true);

        bOK.Click += (_, _) => ActionPerformed(bOK);
        bCancel.Click += (_, _) => ActionPerformed(bCancel);
        bHelp.Click += (_, _) => ActionPerformed(bHelp);
        bProcess.Click += (_, _) => ActionPerformed(bProcess);
        bValidate.Click += (_, _) => ActionPerformed(bValidate);

        variables.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();
        variables.SetEditable(false);
        variables.SetContentType("text/html");

        //	Center: script editor (left) and variables (right) in a split pane.
        ApplyBorder(variablesPane, titledBorder1);
        ApplyBorder(editorPane, titledBorder2);
        editor.Dock = DockStyle.Fill;
        editorPane.Dock = DockStyle.Fill;
        editorPane.Controls.Add(editor);
        variables.Dock = DockStyle.Fill;
        variablesPane.Dock = DockStyle.Fill;
        variablesPane.Controls.Add(variables);

        //	Java: new Dimension(500, 500) preferred size, then the divider at 350.
        centerPane.Size = new Size(500, 500);
        centerPane.Orientation = Orientation.Vertical;	//	Java: JSplitPane.HORIZONTAL_SPLIT (left/right)
        centerPane.Panel1.Controls.Add(editorPane);
        centerPane.Panel2.Controls.Add(variablesPane);
        centerPane.SplitterDistance = 350;
        centerPane.Dock = DockStyle.Fill;

        //	North row: result variable | Help (Java resultVariablePanel CENTER + helpPanel EAST).
        lResultVariable.Text = Msg.GetMsg(Env.GetCtx(), "ScriptResultVariable");
        fResultVariable.ReadOnly = true;
        fResultVariable.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();

        resultVariablePanel.ColumnCount = 2;
        resultVariablePanel.RowCount = 1;
        resultVariablePanel.Dock = DockStyle.Fill;
        resultVariablePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        resultVariablePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        resultVariablePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        lResultVariable.Margin = new Padding(5);
        fResultVariable.Margin = new Padding(5);
        fResultVariable.Dock = DockStyle.Fill;
        resultVariablePanel.Controls.Add(lResultVariable, 0, 0);
        resultVariablePanel.Controls.Add(fResultVariable, 1, 0);

        helpPanel.FlowDirection = FlowDirection.LeftToRight;
        helpPanel.WrapContents = false;
        helpPanel.AutoSize = true;
        helpPanel.Dock = DockStyle.Right;
        helpPanel.BackColor = Color.Transparent;
        helpPanel.Controls.Add(bHelp);

        northPanel.Dock = DockStyle.Top;
        northPanel.Height = 40;
        northPanel.Controls.Add(resultVariablePanel);
        northPanel.Controls.Add(helpPanel);

        //	South row: Validate | Process | label | stretching result field.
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
        resultPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        resultPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        resultPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        bValidate.Margin = new Padding(5);
        bProcess.Margin = new Padding(5);
        lResult.Margin = new Padding(5);
        fResult.Margin = new Padding(5);
        fResult.Dock = DockStyle.Fill;
        resultPanel.Controls.Add(bValidate, 0, 0);
        resultPanel.Controls.Add(bProcess, 1, 0);
        resultPanel.Controls.Add(lResult, 2, 0);
        resultPanel.Controls.Add(fResult, 3, 0);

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
        mainPanel.Controls.Add(centerPane);
        mainPanel.Controls.Add(southPanel);
        mainPanel.Controls.Add(northPanel);
        Controls.Add(mainPanel);

        //	Java: centerPane.setPreferredSize(new Dimension(500, 500)) plus the two BorderLayout rows.
        ClientSize = new Size(500, 584);
    }

    /// <summary>Sets the script and shows its variables (Java <c>setScript</c>).</summary>
    /// <param name="script">the script, or <see langword="null"/> to start from <c>";"</c>.</param>
    public void SetScript(Scriptlet? script)
    {
        if (script is null)
        {
            m_script = new Scriptlet(Scriptlet.VARIABLE, ";", Env.GetCtx(), m_WindowNo);
        }
        else
        {
            m_script = script;
        }

        //
        fResultVariable.Text = m_script.GetVariable();
        m_origScript = m_script.GetScript();
        editor.SetText(m_script.GetScript());
        //
        var sb = new StringBuilder("<HTML><BODY>");
        var ctx = m_script.GetEnvironment();
        var pp = new string[ctx.Count];
        ctx.Keys.CopyTo(pp, 0);
        Array.Sort(pp, StringComparer.Ordinal);	//	Java: Arrays.sort(pp)
        foreach (var key in pp)
        {
            ctx.TryGetValue(key, out var value);
            sb.Append("<font color=").Append('"').Append(GetColor(value)).Append('"').Append(">")
                .Append(key)
                .Append(" (")
                .Append(value)
                .Append(")</font><br>");
        }

        sb.Append("</BODY></HTML>");
        variables.SetText(sb.ToString());
        variables.SetCaretPosition(0);
    }

    /// <summary>Gets the HTML colour code for a variable value (Java <c>getColor</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>the HTML colour code.</returns>
    private string GetColor(object? value)
    {
        if (value is string)
        {
            return "#009900";	//  "green";
        }
        else if (value is int)
        {
            return "#0000FF";	//  "blue";
        }
        else if (value is double)
        {
            return "#00FFFF";	//  "cyan";
        }
        else if (value is DateTime)
        {
            return "#FF00FF";	//  "magenta";
        }
        else if (value is bool)
        {
            return "#FF9900";	//  "orange";
        }

        return "#FF0000";	//  "red";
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
            m_script.SetScript(editor.GetText());
            Dispose();
        }
        else if (ReferenceEquals(source, bCancel))
        {
            m_script.SetScript(m_origScript);
            Dispose();
        }
        else if (ReferenceEquals(source, bProcess))
        {
            ActionProcess();
        }
        else if (ReferenceEquals(source, bValidate))
        {
            ActionValidate();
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
    /// Processes the script (Java <c>actionProcess</c>): the administrator check, then
    /// <c>m_script.setScript(...)</c> and <c>m_script.execute()</c>.
    /// </summary>
    /// <remarks>
    /// The ported <see cref="Scriptlet.Execute"/> already reproduces Java's own failure path for the absent BeanShell
    /// interpreter (it returns the gap exception), so the handler keeps Java's flow and error reporting. Java's result
    /// read-back cannot produce a value here; its empty-string result is replaced with the message naming the missing
    /// runtime (see the class remarks).
    /// </remarks>
    private void ActionProcess()
    {
        /*	Example (kept from Java):
            import org.compiere.util.DB;
            import java.sql.*;
            PreparedStatement pstmt = DB.prepareStatement("select Name, Password from AD_User where Name like 'Super%'");
            ResultSet rs = pstmt.executeQuery();
            if (rs.next())
            {
                result = rs.getString("Name") + "; password= " + rs.getString("Password");
            }
        */
        var user = MUser.Get(Env.GetCtx());
        if (!user.IsAdministrator())
        {
            fResult.Text = "Not Administrator";
            return;
        }

        //
        m_script.SetScript(editor.GetText());
        var e = m_script.Execute();
        if (e is not null)
        {
            log.Log(LogLevel.Severe, "", e);
            ADialog.Error(m_WindowNo, this, "ScriptError");
        }

        var result = m_script.GetResult(false);
        //	Java: fResult.setText(result == null ? "" : result.toString()). A null result here always means "the
        //	interpreter is missing", so the port names the gap instead of leaving the field empty.
        fResult.Text = result is null ? ScriptRuntimeUnavailable : result.ToString()!;
    }

    /// <summary>
    /// Validates the script (Java <c>actionValidate</c>): the administrator check, then <c>m_script.validate()</c>.
    /// </summary>
    /// <remarks>
    /// The ported <see cref="Scriptlet"/> deliberately omits <c>validate()</c> because it only wraps <c>bsh.Parser</c>, so
    /// the syntax check cannot run: the handler reproduces Java's <c>ParseException</c> path (log,
    /// <see cref="ADialog.Error"/>, result text) with the missing-runtime exception instead of doing nothing. Java's
    /// success branch is unreachable in this port and is therefore not reproduced.
    /// </remarks>
    private void ActionValidate()
    {
        var user = MUser.Get(Env.GetCtx());
        if (!user.IsAdministrator())
        {
            fResult.Text = "Not Administrator";
            return;
        }

        //
        m_script.SetScript(editor.GetText());
        //	GAP: Java: try { m_script.validate(); } catch (ParseException e1) { e = e1; }
        var e = new NotSupportedException(ValidationRuntimeUnavailable);
        log.Log(LogLevel.Severe, "", e);
        ADialog.Error(m_WindowNo, this, "ScriptError");
        fResult.Text = ValidationRuntimeUnavailable;	//	Java: "Syntax errors detected."
    }

    /// <summary>
    /// Applies a Swing border to a control that has no <c>SetBorder</c> of its own: the ported
    /// <see cref="CScrollPane"/> is a plain <see cref="Panel"/>, while Java calls <c>setBorder(titledBorder)</c> on the two
    /// scroll panes. The insets become the control's padding and the border is painted in the control's <c>Paint</c> handler
    /// through the port's border support - exactly what <see cref="CPanel.SetBorder"/> does for the panels that do expose
    /// it.
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    private static void ApplyBorder(Control control, Border? border)
    {
        BorderSupport.Attach(control, () => border);
        BorderSupport.Apply(control, border);
    }
}
