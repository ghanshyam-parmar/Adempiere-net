using System.Text;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Editor for text (a text area) with an HTML view (a text pane), the "start editor" dialog of memo and long-text fields.
/// Port of <c>org.compiere.grid.ed.Editor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c> and implements <c>ChangeListener</c>, <c>ActionListener</c> and <c>KeyListener</c>;
/// the port derives from <see cref="CDialog"/> and keeps the same layout, the same File/Import/Export menu, the two tabs,
/// the status line with the UTF-8 byte count against the maximum size, and the static <see cref="StartEditor"/> factory
/// contract.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Frame</c> → <see cref="Form"/>; <c>JDialog</c>/<c>CDialog</c> → <see cref="Form"/>/<see cref="CDialog"/>;
/// Java's modal flag (<c>frame != null</c>) is the same expression here.</item>
/// <item><c>getContentPane().add(...)</c> → <see cref="Control.Controls"/>; the Swing content pane <i>is</i> the WinForms
/// form, so the indirection disappears. <c>BorderLayout</c> (CENTER/SOUTH) → <see cref="Control.Dock"/>, with the
/// fill content added before the edge panels (WinForms dock layout order), which makes Java's <c>panelLayout</c> field
/// unnecessary.</item>
/// <item><c>JTabbedPane</c> → the ported <see cref="CTabbedPane"/>; <c>add(component, title)</c> →
/// <see cref="CTabbedPane.InsertTab"/>; <c>addChangeListener</c> → <see cref="TabControl.SelectedIndexChanged"/>
/// (the Java <c>ChangeListener</c> callback <see cref="StateChanged"/>).</item>
/// <item><c>JTextArea</c> (inside a <c>JScrollPane</c>) → the ported <see cref="CTextArea"/> (a scrolling pane around a
/// multi-line text box); <c>setWrapStyleWord</c>/<c>setLineWrap</c> → <see cref="CTextArea.SetWrapStyleWord"/>/
/// <see cref="CTextArea.SetLineWrap"/>; <c>setEditable</c> → <see cref="CTextArea.SetEditable"/>;
/// <c>getText</c>/<c>setText</c> → <see cref="CTextArea.GetText"/>/<see cref="CTextArea.SetText"/>.</item>
/// <item><c>JTextPane</c> with <c>setContentType("text/html")</c> → the ported <see cref="CTextPane"/>, which keeps the
/// content type but hosts a rich text box: HTML is delivered as plain text (the documented gap of that class, repeated
/// here), so the HTML tab shows the markup unrendered.</item>
/// <item><c>setPreferredSize(new Dimension(300, 300))</c> → <see cref="Control.MinimumSize"/> (a WinForms control's
/// <see cref="Control.PreferredSize"/> is read-only) plus the dialog's <see cref="Form.ClientSize"/>; <c>pack()</c> /
/// layout → <see cref="Control.PerformLayout"/>.</item>
/// <item><c>setBackground(AdempierePLAF.getFieldBackground_Normal()/_Inactive())</c> →
/// <see cref="Control.BackColor"/> with <see cref="AdempierePLAF.GetFieldBackground_Normal"/>/
/// <see cref="AdempierePLAF.GetFieldBackground_Inactive"/> (the ported <see cref="CTextArea"/>/
/// <see cref="CTextPane"/> forward their background to the inner control, as the Swing components did).</item>
/// <item><c>JMenuBar</c> → <see cref="MenuStrip"/> (<see cref="Form.MainMenuStrip"/>); <c>JMenu</c> →
/// <see cref="ToolStripMenuItem"/>; <c>CMenuItem</c> → the ported <see cref="CMenuItem"/> (a
/// <see cref="ToolStripMenuItem"/>), so Java's <c>addActionListener(this)</c> on the menu items is the items'
/// <see cref="ToolStripItem.Click"/> event calling <see cref="ImportText"/>/<see cref="ExportText"/> directly.</item>
/// <item><c>ConfirmPanel</c>/<c>StatusBar</c> → the ported <see cref="ConfirmPanel"/> and <see cref="StatusBar"/>;
/// <c>confirmPanel.addActionListener(this)</c> → <see cref="ConfirmPanel.AddActionListener"/> plus
/// <see cref="ConfirmPanel.WireButton"/> for OK and Cancel (the ported panel does not wire its own buttons), and the Java
/// <c>e.getActionCommand().equals(ConfirmPanel.A_OK)</c> test becomes the handler's action-command parameter.</item>
/// <item><c>ActionListener</c>/<c>KeyListener</c> → <see cref="ActionPerformed"/>(<c>actionCommand</c>, <c>source</c>) (the
/// <see cref="AppsAction.ActionListenerHandler"/> shape the ported dialogs use) and the public
/// <see cref="KeyTyped"/>/<see cref="KeyPressed"/>/<see cref="KeyReleased"/> methods, with the text area's
/// <c>addKeyListener</c> wired to <see cref="KeyReleased"/> (Java's empty key-typed/key-pressed bodies stay empty).</item>
/// <item><c>JFileChooser</c> → <see cref="OpenFileDialog"/>/<see cref="SaveFileDialog"/> with the same dialog titles and
/// file-only selection; Java's <c>InputStreamReader</c>/<c>OutputStreamWriter</c> use the platform default charset, while
/// the port reads and writes UTF-8 — the same encoding the status line counts.</item>
/// <item><c>str.getBytes("UTF-8").length</c> → <see cref="Encoding.UTF8"/>'s <see cref="Encoding.GetByteCount(string)"/>
/// (the <c>UnsupportedEncodingException</c> cannot occur for UTF-8, so its catch block has no counterpart).</item>
/// <item><c>Toolkit.getDefaultToolkit().beep()</c> → <see cref="System.Media.SystemSounds.Beep"/>.<see
/// cref="System.Media.SystemSound.Play"/> (the port has no <c>Toolkit</c>; <c>ADialog.beep</c> is not declared by the
/// ported <see cref="ADialog"/> either).</item>
/// <item><c>setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE)</c> has no counterpart to set (see <see cref="CDialog"/>:
/// a WinForms form is disposed when it closes).</item>
/// <item><b>Missing members of ported types</b> (implemented locally, reported): <c>Env.getFrame(Container)</c> →
/// <see cref="Control.FindForm"/> with <see cref="Form.ActiveForm"/> as fallback (the substitute the port's other
/// dialogs use — <c>Env</c> declares no <c>getFrame</c>); <c>AEnv.showCenterWindow(Frame, Dialog)</c> → the private
/// <see cref="ShowCenterWindow"/> helper, which centres the dialog on its owner and shows it modally when Java created it
/// modal (<see cref="CDialog.ModalMode"/>) and non-modally otherwise.</item>
/// </list>
/// </remarks>
public class Editor : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; hidden from the base <see cref="CDialog"/> constant, as in
    /// Java, where each class declares its own).</summary>
    public new const long SerialVersionUid = -8314686583942866712L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(Editor));

    /// <summary>The edited text (Java <c>m_text</c>).</summary>
    private string? m_text;

    /// <summary>Maximum size in UTF-8 bytes, or 0 to ignore it (Java <c>m_maxSize</c>).</summary>
    private int m_maxSize;

    /// <summary>The content panel that holds the tabs and the confirm panel (Java <c>panel</c>).</summary>
    private readonly CPanel panel = new();

    /// <summary>The two tabs — text and HTML (Java <c>tabbedPane</c>).</summary>
    private readonly CTabbedPane tabbedPane = new();

    /// <summary>The editable text (Java <c>textArea</c>).</summary>
    private readonly CTextArea textArea = new();

    /// <summary>The read-only HTML view (Java <c>textPane</c>).</summary>
    private readonly CTextPane textPane = new();

    /// <summary>The menu bar (Java <c>menuBar</c>).</summary>
    private readonly MenuStrip menuBar = new();

    /// <summary>The File menu (Java <c>mFile</c>).</summary>
    private readonly ToolStripMenuItem mFile = new();

    /// <summary>The Import menu item (Java <c>mImport</c>).</summary>
    private readonly CMenuItem mImport = new();

    /// <summary>The Export menu item (Java <c>mExport</c>).</summary>
    private readonly CMenuItem mExport = new();

    /// <summary>The OK button bar (Java <c>confirmPanel</c>, created with <c>new ConfirmPanel()</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new();

    /// <summary>The status bar without the info line (Java <c>statusBar</c>, created with <c>new StatusBar(false)</c>).</summary>
    private readonly StatusBar statusBar = new(false);

    /// <summary>
    /// Shows the editor and returns the edited text (Java <c>startEditor(Container, String, String, boolean, int)</c>).
    /// </summary>
    /// <param name="jc">a control of the window that owns the editor (its form is used as the parent).</param>
    /// <param name="header">the dialog title; empty or <see langword="null"/> translates <c>Editor</c>.</param>
    /// <param name="text">the initial text.</param>
    /// <param name="editable">whether the text can be edited.</param>
    /// <param name="maxSize">the maximum size in bytes, or 0 to ignore it.</param>
    /// <returns>the edited text.</returns>
    public static string? StartEditor(Control? jc, string? header, string? text, bool editable, int maxSize)
    {
        //	Find frame — Java: Env.getFrame(jc); see the class remarks for the substitution.
        var frame = jc?.FindForm() ?? Form.ActiveForm;
        var hdr = header;
        if (string.IsNullOrEmpty(hdr))
        {
            hdr = Msg.GetMsg(Env.GetCtx(), "Editor");
        }

        //	Start it.
        var ed = new Editor(frame, hdr, text, editable, maxSize);
        ShowCenterWindow(frame, ed);
        return ed.GetText();
    }

    /// <summary>
    /// Minimum constructor: an editable, empty editor titled "Editor" (Java <c>Editor(Frame)</c>).
    /// </summary>
    /// <param name="frame">the parent frame.</param>
    public Editor(Form? frame)
        : this(frame, Msg.GetMsg(Env.GetCtx(), "Editor"), "", true, 0)
    {
    }

    /// <summary>
    /// Standard constructor (Java <c>Editor(Frame frame, String header, String text, boolean editable, int maxSize)</c>).
    /// The dialog is created modal when a parent frame is given, exactly as Java's
    /// <c>super(frame, header, frame != null)</c>.
    /// </summary>
    /// <param name="frame">the parent frame.</param>
    /// <param name="header">the dialog title.</param>
    /// <param name="text">the initial text.</param>
    /// <param name="editable">whether the text can be edited.</param>
    /// <param name="maxSize">the maximum size in bytes, or 0 to ignore it.</param>
    public Editor(Form? frame, string? header, string? text, bool editable, int maxSize)
        : base(frame, header, frame is not null)
    {
        try
        {
            m_maxSize = maxSize;
            JbInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "", ex);
        }

        //	Set Text
        m_text = text;
        textArea.SetText(m_text);
        textArea.SetEditable(editable);
        textArea.BackColor = editable
            ? AdempierePLAF.GetFieldBackground_Normal()
            : AdempierePLAF.GetFieldBackground_Inactive();
        textPane.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        UpdateStatusBar();
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        //	Menu bar (Java: this.setJMenuBar(menuBar)).
        menuBar.Name = "menuBar";
        MainMenuStrip = menuBar;

        //	Text tab.
        textArea.MinimumSize = new Size(300, 300); //	Java: new Dimension(300, 300)
        textArea.SetWrapStyleWord(true);
        textArea.SetLineWrap(true);
        textArea.AddKeyListener(OnTextAreaKeyDown);
        tabbedPane.InsertTab("Text", null, textArea, null, 0);

        //	HTML tab.
        textPane.SetContentType("text/html");
        textPane.SetEditable(false);
        tabbedPane.InsertTab("HTML", null, textPane, null, 1);

        //	Menu items.
        mFile.Text = "File";
        mImport.SetText("Import");
        mImport.Click += OnImportClick;
        mExport.SetText("Export");
        mExport.Click += OnExportClick;
        menuBar.Items.Add(mFile);
        mFile.DropDownItems.Add(mImport);
        mFile.DropDownItems.Add(mExport);

        //	Tab change (Java: tabbedPane.addChangeListener(this)).
        tabbedPane.SelectedIndexChanged += OnTabbedPaneSelectedIndexChanged;

        //	Center: the tabs; south: the OK bar (added after the fill child so it keeps its edge space).
        panel.Dock = DockStyle.Fill;
        Controls.Add(panel);
        tabbedPane.Dock = DockStyle.Fill;
        panel.Controls.Add(tabbedPane);
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        panel.Controls.Add(confirmPanel);

        //	South of the dialog: the status bar, and north: the menu bar (added after the fill child so they keep their
        //	edge space — WinForms dock layout order).
        statusBar.Dock = DockStyle.Bottom;
        Controls.Add(statusBar);
        menuBar.Dock = DockStyle.Top;
        Controls.Add(menuBar);

        //	Java: pack() — a WinForms dialog has no preferred-size pass, so it is sized from the text area's minimum size.
        ClientSize = new Size(
            textArea.MinimumSize.Width,
            textArea.MinimumSize.Height
            + Math.Max(confirmPanel.Height, 32)
            + Math.Max(statusBar.Height, 24)
            + Math.Max(menuBar.Height, 24));
        PerformLayout();

        UpdateStatusBar();
    }

    /// <summary>
    /// Handles the OK/Cancel buttons (Java <c>actionPerformed</c>). The menu entries are wired directly to
    /// <see cref="ImportText"/>/<see cref="ExportText"/>, so the Java <c>e.getSource() == mImport</c> tests have no
    /// separate branch here.
    /// </summary>
    /// <param name="actionCommand">the action command (<see cref="ConfirmPanel.A_OK"/>/<see cref="ConfirmPanel.A_CANCEL"/>).</param>
    /// <param name="source">the button that raised it.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_OK)
        {
            m_text = textArea.GetText();
            log.Fine("OK - length=" + (m_text?.Length ?? 0));
            Dispose();
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Updates the status bar with the character count (as the DB status) and the UTF-8 byte count against the maximum size
    /// (Java <c>updateStatusBar</c>).
    /// </summary>
    private void UpdateStatusBar()
    {
        var str = textArea.GetText();
        var length = str.Length;
        statusBar.SetStatusDB(length);
        var size = length;
        //	Java: str.getBytes("UTF-8").length — UTF-8 always exists, so Java's catch of
        //	UnsupportedEncodingException has no counterpart.
        size = Encoding.UTF8.GetByteCount(str);

        if (m_maxSize == 0)
        {
            statusBar.SetStatusLine(size.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        else if (size < m_maxSize)
        {
            statusBar.SetStatusLine(size + " < " + m_maxSize, false);
        }
        else if (size == m_maxSize)
        {
            statusBar.SetStatusLine(size + " = " + m_maxSize, false);
        }
        else
        {
            statusBar.SetStatusLine(size + " > " + m_maxSize, true);
            System.Media.SystemSounds.Beep.Play();
        }
    }

    /// <summary>
    /// The edited text (Java <c>getText</c>): the initial text until OK is pressed.
    /// </summary>
    /// <returns>the text.</returns>
    public string? GetText() => m_text;

    /// <summary>
    /// Imports a text file into the text area (Java <c>importText</c>).
    /// </summary>
    private void ImportText()
    {
        using var dialog = new OpenFileDialog
        {
            Title = Msg.GetMsg(Env.GetCtx(), "ImportText"),
            CheckFileExists = true,
            CheckPathExists = true,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var builder = new StringBuilder();
        try
        {
            using var reader = new StreamReader(dialog.FileName, Encoding.UTF8);
            var buffer = new char[1024];
            int count;
            while ((count = reader.Read(buffer, 0, buffer.Length)) > 0)
            {
                _ = builder.Append(buffer, 0, count);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, e.Message);
            return;
        }

        textArea.SetText(builder.ToString());
        UpdateStatusBar();
    }

    /// <summary>
    /// Exports the text area to a text file (Java <c>exportText</c>).
    /// </summary>
    private void ExportText()
    {
        using var dialog = new SaveFileDialog
        {
            Title = Msg.GetMsg(Env.GetCtx(), "ExportText"),
            OverwritePrompt = true,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            using var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(false));
            writer.Write(textArea.GetText());
            writer.Flush();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, e.Message);
        }
    }

    /// <summary>
    /// Shows the text in the HTML pane when the HTML tab is selected (Java <c>stateChanged</c>).
    /// </summary>
    /// <param name="e">the change event.</param>
    public void StateChanged(EventArgs e)
    {
        _ = e;
        if (tabbedPane.SelectedIndex == 1) //	switch to HTML
        {
            textPane.SetText(textArea.GetText());
        }
    }

    /// <summary>Empty, as in Java (Java <c>keyTyped</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyTyped(KeyPressEventArgs e)
    {
        _ = e;
    }

    /// <summary>Empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>Refreshes the status line after a key stroke (Java <c>keyReleased</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        _ = e;
        UpdateStatusBar();
    }

    /// <summary>
    /// Shows a dialog centred on its owner (the port's substitute for <c>AEnv.showCenterWindow(Frame, Dialog)</c>, which
    /// the ported <see cref="AEnv"/> does not declare).
    /// </summary>
    /// <param name="owner">the owner, or <see langword="null"/>.</param>
    /// <param name="window">the dialog.</param>
    private static void ShowCenterWindow(Form? owner, Form window)
    {
        if (owner is null || window is not { } form || !(form is CDialog cd && cd.ModalMode))
        {
            window.StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            window.Show();
            window.Activate();
            return;
        }

        window.StartPosition = FormStartPosition.CenterParent;
        _ = window.ShowDialog(owner);
    }

    /// <summary>Forwards the text area's key event to <see cref="KeyReleased"/> (Java <c>textArea.addKeyListener(this)</c>).</summary>
    /// <param name="sender">the text area.</param>
    /// <param name="e">the key event.</param>
    private void OnTextAreaKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyReleased(e);
    }

    /// <summary>Forwards the tab change to <see cref="StateChanged"/> (Java <c>tabbedPane.addChangeListener(this)</c>).</summary>
    /// <param name="sender">the tabbed pane.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTabbedPaneSelectedIndexChanged(object? sender, EventArgs e)
    {
        _ = sender;
        StateChanged(e);
    }

    /// <summary>Handles the Import menu item (Java <c>mImport.addActionListener(this)</c> → <c>importText</c>).</summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnImportClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ImportText();
    }

    /// <summary>Handles the Export menu item (Java <c>mExport.addActionListener(this)</c> → <c>exportText</c>).</summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnExportClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ExportText();
    }
}
