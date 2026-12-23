using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Db.Core;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Db;

/// <summary>
/// Connection editor: a read-only text field flanked by a server icon and a database icon; clicking either icon opens the
/// <see cref="CConnectionDialog"/> and, when it is confirmed, raises the editor's action. Port of
/// <c>org.compiere.db.CConnectionEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements the <c>CEditor</c> contract. <see cref="Control"/> cannot host
/// children, so the port derives from <see cref="Panel"/> (the WinForms host of child controls) and keeps the same three
/// children arrangement as Swing's <c>BorderLayout(0,0)</c>: the server label docks left, the text field fills, the database
/// label docks right.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextField</c> → <see cref="CTextField"/>; <c>JLabel</c> → <see cref="CLabel"/>;
/// <c>javax.swing.Icon</c> → <see cref="Image"/>. Java's <c>setEditable(false)</c> on the text field → its
/// <see cref="TextBoxBase.ReadOnly"/> property, because the ported <see cref="CTextField"/> has no <c>SetEditable</c>.</item>
/// <item><c>new ImageIcon(getClass().getResource("Server16.gif"))</c>/<c>"Database16.gif"</c> have no ported counterpart
/// (the port ships no GIF set): <see cref="GetImage"/> resolves the two names to Font Awesome glyphs (server, database), the
/// client's icon language (see <c>AIcon</c>).</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c> — the ported <see cref="LookAndFeel"/> keeps only the data
/// half of a look-and-feel and has no <c>installBorder</c> (WinForms controls are not painted by a UI delegate). The visual
/// role (a text-field frame around the combination) is reproduced with <see cref="Panel.BorderStyle"/> =
/// <see cref="System.Windows.Forms.BorderStyle.FixedSingle"/>.</item>
/// <item><c>setOpaque(true)</c> on the labels → a WinForms label paints its background by default; the port leaves it
/// (the background is then set explicitly, as in Java).</item>
/// <item><c>setFocusable(false)</c> → <see cref="Control.TabStop"/> = <see langword="false"/>.</item>
/// <item><c>addMouseListener(mouseAdapter)</c> → the labels' <see cref="Control.Click"/> event (the Java adapter implemented
/// only <c>mouseClicked</c>); <c>setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c> → <see cref="Cursors.WaitCursor"/>;
/// <c>getDefaultCursor()</c> → <see cref="Cursors.Default"/>.</item>
/// <item><c>implements ActionListener</c> → the <see cref="AppsAction.ActionListenerHandler"/> delegate list of the port
/// (<see cref="AddActionListener"/>/<see cref="RemoveActionListener"/>), raised with the Java action command
/// <c>"actionPerformed"</c>. Java's <c>listenerList</c> is not a WinForms concept, so the list is a plain delegate list.</item>
/// <item><c>synchronized</c> add/remove → plain list operations: the port's UI is single-threaded for these callbacks, so the
/// monitor Java took has no counterpart (documented rather than silently dropped).</item>
/// <item><c>void setVisible(boolean)</c>, which only called <c>super.setVisible</c>, is not overridden: the WinForms
/// <see cref="Control.Visible"/> property is not virtual and the Java body added nothing.</item>
/// <item><c>propertyChange</c>, <c>addValueChangeListener</c> and <c>getField</c> are empty in Java (its TODOs) and stay empty
/// here; <c>addVetoableChangeListener</c> is required by the ported <see cref="CEditor"/> interface but is not implemented in
/// the Java class, so the port adds the same empty body.</item>
/// <item><c>CConnectionDialog</c> is shown modelessly by its own constructor in the port (Java blocked inside the constructor
/// of a modal dialog), so the continuation Java wrote after the constructor — set the value, raise the action, or restore the
/// database target on cancel — runs from the dialog's <see cref="Form.FormClosed"/> event instead.</item>
/// <item><b>Gap:</b> <c>DB.closeTarget()</c>/<c>DB.setDBTarget(CConnection)</c> are not part of the ported
/// <see cref="DB"/> (it exposes a single connection provider, not a switchable target). The cancel branch of the adapter
/// therefore does nothing; recorded here because the Java code restored the previous target.</item>
/// <item><c>main(String[])</c> is a test launcher; it is ported as <see cref="RunStandalone"/> instead of <c>Main</c>, because
/// the WinForms project already owns the process entry point (a second <c>Main</c> would be a second entry point), the same
/// convention as <c>AStart.RunStandalone</c>.</item>
/// <item><c>format</c>/<c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</item>
/// </list>
/// </remarks>
public class CConnectionEditor : Panel, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 259945316129032408L;

    /// <summary>Java action command of the raised action (Java <c>new ActionEvent(this, ACTION_PERFORMED, "actionPerformed")</c>).</summary>
    private const string ActionCommand = "actionPerformed";

    /// <summary>Text element (Java <c>m_text</c>).</summary>
    private readonly CTextField m_text = new(10);

    /// <summary>DB button element (Java <c>m_db</c>).</summary>
    private readonly CLabel m_db = new();

    /// <summary>Host button element (Java <c>m_server</c>).</summary>
    private readonly CLabel m_server = new();

    /// <summary>The registered action listeners (Java's <c>listenerList</c> entries of type <c>ActionListener</c>).</summary>
    private readonly List<AppsAction.ActionListenerHandler> m_listeners = new();

    /// <summary>The value (Java <c>m_value</c>).</summary>
    private CConnection? m_value;

    /// <summary>ReadWrite (Java <c>m_rw</c>).</summary>
    private bool m_rw = true;

    /// <summary>Mandatory (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>
    /// Connection editor creating a new connection (Java <c>CConnectionEditor()</c>).
    /// </summary>
    public CConnectionEditor()
    {
        Name = "ConnectionEditor";
        var mouseListener = new CConnectionEditorMouseListener(this);
        //	Layout.
        m_text.ReadOnly = true;	//	Java: m_text.setEditable(false)
        m_text.SetBorder(null);
        m_text.Click += mouseListener.MouseClicked;
        m_server.Image = GetImage("Server16.gif");
        m_server.TabStop = false;
        m_server.SetBorder(null);
        m_server.Click += mouseListener.MouseClicked;
        m_db.Image = GetImage("Database16.gif");
        m_db.TabStop = false;
        m_db.SetBorder(null);
        m_db.Click += mouseListener.MouseClicked;
        //	Java: LookAndFeel.installBorder(this, "TextField.border") — no counterpart; a single-line border stands in.
        BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        //
        //	Java's JLabel preferred size is its 16 px icon; a docked WinForms label keeps whatever Width it has, which was the CLabel
        //	default 100 and pushed the editor to a 100 px high row in the login window (measured: CConnectionEditor 447x100 with
        //	m_server/m_db 100x98). Size the icon labels to 16 and give the editor a single-line preferred height.
        m_server.Size = new Size(16, 16);
        m_db.Size = new Size(16, 16);
        //	Java's preferred height is the JTextField's (one line); the plain Panel defaulted to 200x100, which the GridBag/table row
        //	inherited as its AutoSize height.
        //	Java's preferred height is the text field's one-line height; derive it from the field so the 12 pt font (and any
        //	DPI scaling) is never clipped by a hard-coded 23 px editor.
        var fieldHeight = m_text.PreferredSize.Height;
        MinimumSize = new Size(120, fieldHeight);
        Height = fieldHeight;

        //	The Fill child is added first so the left/right children keep their edge space (WinForms dock layout order).
        Controls.Add(m_text);
        m_text.Dock = DockStyle.Fill;
        Controls.Add(m_server);
        m_server.Dock = DockStyle.Left;
        Controls.Add(m_db);
        m_db.Dock = DockStyle.Right;
    }

    /// <summary>
    /// Enables the editor (Java <c>setReadWrite</c>).
    /// </summary>
    /// <param name="readWrite">true when data can be entered/selected.</param>
    public void SetReadWrite(bool readWrite)
    {
        m_rw = readWrite;
        SetBackground(false);
    }

    /// <summary>Whether data can be entered/selected (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_rw;

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">true when a value is required.</param>
    public void SetMandatory(bool mandatory) => m_mandatory = mandatory;

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_mandatory;

    /// <summary>
    /// Sets the background from the editable/mandatory/error state (Java <c>setBackground(boolean)</c>).
    /// </summary>
    /// <param name="error">whether the value is in error.</param>
    public void SetBackground(bool error)
    {
        Color color;
        if (error)
        {
            color = AdempierePLAF.GetFieldBackground_Error();
        }
        else if (!m_rw)
        {
            color = AdempierePLAF.GetFieldBackground_Inactive();
        }
        else if (m_mandatory)
        {
            color = AdempierePLAF.GetFieldBackground_Mandatory();
        }
        else
        {
            color = AdempierePLAF.GetFieldBackground_Normal();
        }

        BackColor = color;
    }

    /// <summary>
    /// The background colour, forwarded to the three children as Java's <c>setBackground(Color)</c> did.
    /// </summary>
    /// <remarks>
    /// Java's override set only the children and left the component itself alone; the port also colours the panel, so the
    /// combination reads as one field (documented deviation, see the type remarks).
    /// </remarks>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            base.BackColor = value;
            m_server.BackColor = value;
            m_text.BackColor = value;
            m_db.BackColor = value;
        }
    }

    /// <summary>Sets the editor value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value; only a <see cref="CConnection"/> is accepted, as in Java.</param>
    public void SetValue(object? value)
    {
        if (value is CConnection connection)
        {
            m_value = connection;
        }

        SetDisplay();
    }

    /// <summary>The editor value (Java <c>getValue</c>).</summary>
    /// <returns>the connection, or <see langword="null"/>.</returns>
    public object? GetValue() => m_value;

    /// <summary>The displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the connection name, or an empty string.</returns>
    public string GetDisplay() => m_value?.GetName() ?? "";

    /// <summary>Updates the display from the connection state (Java <c>setDisplay</c>).</summary>
    public void SetDisplay()
    {
        m_text.Text = GetDisplay();
        var value = m_value;
        if (value is null)
        {
            return;
        }

        //	Text.
        if (value.IsAppsServerOK(false) || value.IsDatabaseOK())
        {
            m_text.ForeColor = AdempierePLAF.GetTextColor_OK();
            SetBackground(false);
            if (!value.IsAppsServerOK(false))
            {
                m_server.BackColor = AdempierePLAF.GetFieldBackground_Error();
            }

            if (!value.IsDatabaseOK())
            {
                m_db.BackColor = AdempierePLAF.GetFieldBackground_Error();
            }
        }
        else
        {
            m_text.ForeColor = AdempierePLAF.GetTextColor_Issue();
            SetBackground(true);
        }
    }

    /// <summary>
    /// Removes an action listener (Java <c>removeActionListener</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void RemoveActionListener(AppsAction.ActionListenerHandler listener)
        => m_listeners.Remove(listener);

    /// <summary>
    /// Adds an action listener (Java <c>addActionListener</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(AppsAction.ActionListenerHandler listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        m_listeners.Add(listener);
    }

    /// <summary>Raises the action on every listener (Java <c>fireActionPerformed</c>).</summary>
    private void FireActionPerformed()
    {
        foreach (var listener in m_listeners.ToArray())
        {
            listener(ActionCommand, this);
        }
    }

    /// <summary>Not used (Java <c>propertyChange</c> override is empty).</summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt) => _ = evt;

    /// <summary>Registers a value-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener) => _ = listener;

    /// <summary>
    /// Registers a vetoable-change listener (no-op; the Java class does not implement this member of the interface).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => _ = listener;

    /// <summary>The field this editor shows: none, as in Java.</summary>
    /// <returns><see langword="null"/>.</returns>
    public GridField? GetField() => null;

    /// <summary>
    /// Resolves the two Java image names to client glyphs (substitute for the unported <c>Env.getImageIcon</c>/resource
    /// lookup).
    /// </summary>
    /// <param name="name">the Java image name.</param>
    /// <returns>the image, or <see langword="null"/> when the name has no glyph.</returns>
    private static Image? GetImage(string name) => name switch
    {
        "Server16.gif" => Compiere.Apps.AIcon.GetIcon('\uf233'),	//	fa-server
        "Database16.gif" => Compiere.Apps.AIcon.GetIcon('\uf1c0'),	//	fa-database
        _ => null,
    };

    /// <summary>
    /// Test launcher (Java <c>main(String[])</c>): puts the editor in a frame and runs it.
    /// </summary>
    /// <param name="args">command-line arguments (unused, as in Java).</param>
    public static void RunStandalone(string[] args)
    {
        _ = args;
        var frame = new Form();
        //	Java: frame.setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE) — Application.Run does that when the main form closes.
        frame.Text = "CConnectionEditor";
        var editor = new CConnectionEditor();
        editor.Dock = DockStyle.Fill;
        frame.Controls.Add(editor);
        //	Java: AdempierePLAF.showCenterScreen(frame) — Application.Run shows the frame, so centring is its start position.
        frame.StartPosition = FormStartPosition.CenterScreen;
        Application.Run(frame);
    }

    /// <summary>
    /// Mouse adapter of the editor: opens the connection dialog and applies its result (port of the Java inner class
    /// <c>CConnectionEditor_MouseListener</c>, a <c>MouseAdapter</c>).
    /// </summary>
    /// <remarks>
    /// <para>Java's <c>mouseClicked</c> blocks on the modal <see cref="CConnectionDialog"/> constructor. The ported dialog shows
    /// itself modelessly from its constructor, so the continuation (set the value, raise the action, restore the target on
    /// cancel, reset the cursor) is attached to <see cref="Form.FormClosed"/>. The <c>m_active</c> re-entrancy guard keeps the
    /// Java semantics while the dialog is open.</para>
    /// </remarks>
    public sealed class CConnectionEditorMouseListener
    {
        /// <summary>The editor that owns the listener (the Java outer instance).</summary>
        private readonly CConnectionEditor m_editor;

        /// <summary>Whether a dialog is already open (Java <c>m_active</c>).</summary>
        private bool m_active;

        /// <summary>Creates the adapter (Java's implicit outer-class reference).</summary>
        /// <param name="editor">the editor.</param>
        internal CConnectionEditorMouseListener(CConnectionEditor editor)
        {
            ArgumentNullException.ThrowIfNull(editor);
            m_editor = editor;
        }

        /// <summary>
        /// Opens the connection dialog and applies its result (Java <c>mouseClicked</c>).
        /// </summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the mouse event (unused).</param>
        internal void MouseClicked(object? sender, EventArgs e)
        {
            _ = sender;
            _ = e;
            if (!m_editor.Enabled || !m_editor.m_rw || m_active)
            {
                return;
            }

            m_active = true;
            m_editor.Cursor = Cursors.WaitCursor;
            //
            var dialog = new CConnectionDialog(m_editor.m_value);
            dialog.FormClosed += (_, _) =>
            {
                m_editor.SetValue(dialog.GetConnection());
                if (!dialog.IsCancel())
                {
                    m_editor.FireActionPerformed();
                }
                //	else: Java restored the previous database target here — the ported DB has no switchable target (gap,
                //	see the type remarks).
                //
                m_editor.Cursor = Cursors.Default;
                m_active = false;
            };
        }
    }
}
