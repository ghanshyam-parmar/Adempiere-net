using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// URL editor: a text field with an "open the URL in the browser" button, the value-preference/change-log popup entries and
/// the optional large editor popup. Port of <c>org.compiere.grid.ed.VURL</c> (516 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements <c>VEditor</c>, <c>ActionListener</c>, <c>KeyListener</c> and
/// <c>FocusListener</c>. The port extends the ported <see cref="CPanel"/> (a WinForms composite control must be a
/// <see cref="Control"/>, and <see cref="CPanel"/> is the port's <c>JComponent</c> stand-in with the same border
/// field/paint idiom — the same base <c>VNumber</c> uses) and implements the ported <see cref="VEditor"/> (which already
/// extends <see cref="CEditor"/>); the listener interfaces become handlers on the inner text field. Every Java field, both
/// constructors, every method and the nested mouse adapter are carried over.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/>; <c>this.setLayout(new BorderLayout())</c> → docking: the text field is
/// <see cref="DockStyle.Fill"/> (Java <c>BorderLayout.CENTER</c>) and the button is <see cref="DockStyle.Right"/> (Java
/// <c>BorderLayout.EAST</c>), added in Java's order (Fill first).</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c>: the ported <see cref="Compiere.Swing.LookAndFeel"/>
/// installs no borders (it keeps only the data half of a look-and-feel), and a WinForms <see cref="TextBox"/> already draws
/// its standard fixed-3D field border — the same rationale <c>VNumber</c> records.</item>
/// <item><c>JTextField</c> → the ported <see cref="CTextField"/>; <c>getText</c>/<c>setText</c> →
/// <see cref="Control.Text"/>; <c>setEditable(boolean)</c> → <see cref="CTextField.SetReadWrite"/> with the <i>inverse</i>
/// flag (Java's <c>setEditable(isReadOnly)</c> quirk is kept: it is corrected immediately afterwards by
/// <see cref="SetReadWrite"/>); <c>isEditable</c> → <see cref="CTextField.IsReadWrite"/>; <c>setFocusable</c> →
/// <see cref="Control.TabStop"/>; <c>setBorder(null)</c> → <see cref="CTextField.SetBorder"/><c>(null)</c>;
/// <c>setHorizontalAlignment(JTextField.LEADING)</c> → <see cref="TextBox.TextAlign"/> = <see cref="HorizontalAlignment.Left"/>;
/// <c>setCaretPosition(0)</c> → <see cref="TextBoxBase.SelectionStart"/> = 0.</item>
/// <item><c>setPreferredSize(...)</c>: a WinForms <see cref="Control.PreferredSize"/> is <b>read-only</b>, so the Java
/// preferred size is kept in <c>m_preferredSize</c> and returned by the <see cref="GetPreferredSize"/> override (the same
/// substitution <c>VNumber</c> documents); <c>getPreferredSize()</c> of the text field becomes
/// <see cref="Control.GetPreferredSize"/><c>(Size.Empty)</c> and <see cref="Size"/> replaces <c>Dimension</c>.</item>
/// <item><c>JButton</c> → the ported <see cref="CButton"/>; <c>setIcon(Env.getImageIcon("Online10.gif"))</c> →
/// <see cref="Control.Image"/> from <see cref="AIcon"/> (the port ships no GIF resources, so the glyph is a Font Awesome
/// code point declared here — the same substitution <c>VNumber</c>, <c>ValuePreference</c> and <c>RecordInfo</c> use);
/// <c>setMargin(new Insets(0,0,0,0))</c> → an empty <see cref="Padding"/>; <c>setPreferredSize(new Dimension(h, h))</c> →
/// <see cref="Control.MinimumSize"/>/<see cref="Control.Size"/>/<see cref="Control.Width"/>;
/// <c>setFocusable(false)</c> → <see cref="Control.TabStop"/> = <see langword="false"/>.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → the ported <see cref="CMenuItem"/> (a
/// <see cref="ToolStripMenuItem"/>); <c>Env.getImageIcon("Editor16.gif")</c> → the <c>fa-pen-to-square</c> glyph (the same
/// one <c>VString</c> declares); the Java inner class <c>VURL_mouseAdapter</c> (a <c>MouseAdapter</c>) becomes the nested
/// <c>VURL_mouseAdapter</c> subscribed to the text field's <see cref="Control.MouseClick"/>, with
/// <c>SwingUtilities.isRightMouseButton(e)</c> → <c>e.Button == MouseButtons.Right</c>.</item>
/// <item><c>addKeyListener(this)</c> → <see cref="Control.KeyDown"/>/<see cref="Control.KeyPress"/>/<see cref="Control.KeyUp"/>
/// calling <see cref="KeyPressed"/>/<see cref="KeyTyped"/>/<see cref="KeyReleased"/>; <c>addFocusListener(this)</c> →
/// <see cref="Control.Enter"/>/<see cref="Control.Leave"/> calling <see cref="FocusGained"/>/<see cref="FocusLost"/> (there is
/// no WinForms <c>FocusEvent</c>, so those two take <see cref="EventArgs"/>).</item>
/// <item><c>addActionListener(this)</c> (Java forwards the listener to the text field, whose ENTER fires it) → the text
/// field's <see cref="Control.KeyDown"/> for ENTER raises the registered listeners and calls
/// <see cref="ActionPerformed"/>; a WinForms <see cref="TextBox"/> has no action event.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>: WinForms
/// events carry neither an action command nor a source, so both become parameters. Java's <c>e.getSource() == mEditor</c>
/// cannot be tested (a <see cref="CMenuItem"/> is not a <see cref="Control"/>), so the menu item's click calls the handler
/// with no source and the editor branch accepts that; the button branch uses <see cref="object.ReferenceEquals"/>.</item>
/// <item><c>Env.getImageIcon</c> has no port (see above); <c>Env.getFrame</c> has no port either, so the owner form of the
/// large editor is found with <see cref="VText.EditorDialog.FindFrame"/> (the substitute <c>VText</c> established), and the
/// unported <c>org.compiere.grid.ed.Editor</c> dialog is replaced by <see cref="VText.EditorDialog"/> (documented gaps: its
/// HTML preview tab, Import/Export menu and status-bar widget).</item>
/// <item><c>Env.startBrowser(String)</c> is not part of the ported <see cref="Env"/>, so <see cref="StartBrowser"/> opens the
/// URL with the platform shell (<see cref="System.Diagnostics.Process.Start(ProcessStartInfo)"/> with
/// <see cref="ProcessStartInfo.UseShellExecute"/>) — the mechanism <c>DefaultContextProvider</c> uses for its
/// <c>ShowURL</c> port.</item>
/// <item><c>ADialog.warn(0, Component, String, String)</c> (message token plus a detail string) has no ported counterpart:
/// the ported <see cref="ADialog.Warn"/> takes one text, so the token is translated with
/// <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/> and the exception message is appended; the owner is the
/// enclosing <see cref="Form"/> (<see cref="Control.FindForm"/>), because <see cref="ADialog"/> needs an
/// <see cref="IWin32Window"/> and a <see cref="Control"/> is not one.</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> → an explicit <see cref="List{T}"/> of
/// <see cref="IVetoableChangeListener"/> raised through the ported <see cref="PropertyChangeEvent"/>, the same idiom
/// <c>VString</c> and <c>VNumber</c> use; a listener may still reject the change with
/// <see cref="PropertyVetoException"/>.</item>
/// <item><c>ActionListener</c> list of the text field → an explicit <see cref="List{T}"/> of <see cref="EventHandler"/>
/// raised on ENTER (Java's <c>JTextField</c> action), the same substitution <c>VString</c> records.</item>
/// <item><c>m_infocus</c> is assigned but read nowhere in Java either; the port keeps it and exposes it through the
/// port-only <see cref="IsInFocus"/> accessor so the field is not an unused private field (warnings are errors in this
/// build), and so the focus state can be inspected.</item>
/// <item><c>dispose()</c> (Java nulls <c>m_text</c>, <c>m_button</c> and <c>m_mField</c>) → a
/// <see cref="Control.Dispose(bool)"/> override that clears the same fields before the base disposal, so
/// <see cref="GetValue"/> returns <see langword="null"/> after disposal exactly as it does in Java.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item><c>setName</c>/<c>getName</c> → <see cref="Control.Name"/>; <c>setFont</c> → <see cref="Control.Font"/>;
/// <c>setForeground</c> → <see cref="Control.ForeColor"/> (forwarded to the text field, as Java's override did).</item>
/// </list>
/// </remarks>
public class VURL : CPanel, VEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -3023749380845372419L;

    /// <summary>
    /// The Font Awesome <c>fa-link</c> code point used in place of the Java <c>images/Online10.gif</c> resource (port-only
    /// constant; <see cref="AIcon"/> declares no link glyph and is not modified).
    /// </summary>
    private const char OnlineGlyph = '\uf0c1';

    /// <summary>
    /// The Font Awesome <c>fa-pen-to-square</c> code point used in place of the Java <c>images/Editor16.gif</c> resource
    /// (the same glyph <c>VString</c> declares).
    /// </summary>
    private const char EditorGlyph = '\uf044';

    /// <summary>The browser-button icon (Java <c>Env.getImageIcon("Online10.gif")</c>).</summary>
    private static readonly Image? s_onlineIcon = AIcon.GetIcon(OnlineGlyph);

    /// <summary>The editor menu icon (Java <c>Env.getImageIcon("Editor16.gif")</c>).</summary>
    private static readonly Image? s_editorIcon = AIcon.GetIcon(EditorGlyph);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VURL));

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The text field (Java <c>m_text</c>); cleared by <see cref="Dispose(bool)"/> as in Java.</summary>
    private CTextField? m_text = new CTextField();

    /// <summary>Whether the editor is read-write (Java <c>m_readWrite</c>).</summary>
    private bool m_readWrite;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The browser button (Java <c>m_button</c>); cleared by <see cref="Dispose(bool)"/> as in Java.</summary>
    private CButton? m_button = new CButton();

    /// <summary>Popup menu with the editor, preference and record-info entries (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The large-editor popup item, or <see langword="null"/> when the column is not longer than its display (Java <c>mEditor</c>).</summary>
    private CMenuItem? mEditor;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>The text last set from the value, used as the veto event's old value (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The text the editor started with, restored by ESC (Java <c>m_initialText</c>).</summary>
    private string m_initialText = string.Empty;

    /// <summary>Whether a value is being set from the model (Java <c>m_setting</c>, volatile there and here).</summary>
    private volatile bool m_setting;

    /// <summary>
    /// Whether the field has the focus (Java <c>m_infocus</c>, volatile there and here). Java only assigns it; the port
    /// exposes it through <see cref="IsInFocus"/> (see the type remarks).
    /// </summary>
    private volatile bool m_infocus;

    /// <summary>The column's field length (Java <c>m_fieldLength</c>).</summary>
    private readonly int m_fieldLength;

    /// <summary>The preferred size computed from the field parts (Java's <c>setPreferredSize</c> calls).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>Registered vetoable-change listeners (replaces Java's inherited <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces the text field's inherited event-listener entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VURL_mouseAdapter</c> (a <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VURL_mouseAdapter
    {
        /// <summary>Creates the adapter for a URL editor (Java <c>VURL_mouseAdapter(VURL)</c>).</summary>
        /// <param name="adaptee">the URL editor.</param>
        public VURL_mouseAdapter(VURL adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VURL m_adaptee;

        /// <summary>
        /// Shows the popup menu for a right-button click (Java <c>mouseClicked(MouseEvent)</c>).
        /// </summary>
        /// <param name="sender">the event source (the text field), or <see langword="null"/>.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Java: if (SwingUtilities.isRightMouseButton(e)).
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            //	Java: m_adaptee.popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
            m_adaptee.popupMenu.Show(sender as Control ?? m_adaptee, e.Location);
        }
    }

    /// <summary>Creates the IDE-bean URL editor for a 60-character updateable field (Java <c>VURL()</c>).</summary>
    public VURL()
        : this("URL", false, false, true, 20, 60)
    {
    }

    /// <summary>
    /// Creates a URL editor for a column (Java
    /// <c>VURL(String, boolean, boolean, boolean, int, int)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayLength">the display length (capped at the maximum display length).</param>
    /// <param name="fieldLength">the column's field length.</param>
    public VURL(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        int displayLength, int fieldLength)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        m_columnName = columnName ?? string.Empty;
        m_fieldLength = fieldLength;
        m_mandatory = mandatory;

        //	Java: LookAndFeel.installBorder(this, "TextField.border") — no counterpart (see the type remarks).
        //	Java: this.setLayout(new BorderLayout()) — docking instead (see the type remarks).

        //  Size — Java reads the field's preferred size before replacing it.
        var initialPreferred = m_text!.GetPreferredSize(Size.Empty);
        m_preferredSize = initialPreferred;
        var height = Math.Max(1, initialPreferred.Height);

        //	***	Text	***
        //	Java: m_text = new CTextField(displayLength > VString.MAXDISPLAY_LENGTH ? VString.MAXDISPLAY_LENGTH : displayLength).
        m_text = new CTextField(displayLength > GridField.MAXDISPLAY_LENGTH
            ? GridField.MAXDISPLAY_LENGTH
            : displayLength);
        var text = m_text;
        //	Java: m_text.setEditable(isReadOnly) — the immediate setReadWrite below corrects it, as in Java.
        text.SetReadWrite(isReadOnly);
        //	Java: m_text.setFocusable(true).
        text.TabStop = true;
        //	Java: m_text.setBorder(null).
        text.SetBorder(null);
        //	Java: m_text.setHorizontalAlignment(JTextField.LEADING).
        text.TextAlign = HorizontalAlignment.Left;

        //	Background
        SetMandatory(mandatory);
        Controls.Add(text);
        text.Dock = DockStyle.Fill;

        //	***	Button	***
        var button = m_button!;
        //	Java: m_button.setIcon(Env.getImageIcon("Online10.gif")).
        button.Image = s_onlineIcon;
        //	Java: m_button.setMargin(new Insets(0,0,0,0)).
        button.Padding = Padding.Empty;
        //	Java: m_button.setPreferredSize(new Dimension(height, height)).
        button.MinimumSize = new Size(height, height);
        button.Size = new Size(height, height);
        //	A WinForms docked control is sized from its current width, not its preferred width.
        button.Width = height;
        button.Click += OnButtonClick;
        //	Java: m_button.setFocusable(false).
        button.TabStop = false;
        Controls.Add(button);
        button.Dock = DockStyle.Right;

        //	Preferred Size — Java: this.setPreferredSize(this.getPreferredSize()) (causes r/o to be the same length).
        var textPreferred = text.GetPreferredSize(Size.Empty);
        m_preferredSize = new Size(textPreferred.Width + height, Math.Max(textPreferred.Height, height));

        //	ReadWrite
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        //	Java: m_text.addKeyListener(this) / addFocusListener(this) / addActionListener(this) / addMouseListener(...).
        text.KeyDown += OnTextKeyDown;
        text.KeyPress += OnTextKeyPress;
        text.KeyUp += OnTextKeyUp;
        text.Enter += OnTextEnter;
        text.Leave += OnTextLeave;
        text.MouseClick += new VURL_mouseAdapter(this).MouseClicked;

        //	Popup for Editor
        if (fieldLength > displayLength)
        {
            var caption = Msg.GetMsg(Env.GetCtx(), "Editor");
            var icon = s_editorIcon;
            mEditor = icon is null ? new CMenuItem(caption) : new CMenuItem(caption, icon);
            //	Java: mEditor.addActionListener(this); a ToolStripMenuItem is not a Control (see the type remarks).
            mEditor.Click += (_, _) => ActionPerformed(null, null);
            popupMenu.Items.Add(mEditor);
        }

        SetForeground(AdempierePLAF.GetTextColor_Normal());
        //	Java: setBackground(AdempierePLAF.getFieldBackground_Normal()) — forwarded to the text field.
        SetBackground(AdempierePLAF.GetFieldBackground_Normal());
    }

    /// <summary>
    /// Disposes the editor and clears the fields Java's <c>dispose()</c> nulls (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Control.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null;
            m_button = null;
            m_mField = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Sets the mandatory state and colours the field (Java <c>setMandatory</c>).
    /// </summary>
    /// <param name="mandatory">whether a value is required.</param>
    public void SetMandatory(bool mandatory)
    {
        m_mandatory = mandatory;
        m_text!.SetMandatory(mandatory);
        SetBackground(false);
    }

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_mandatory;

    /// <summary>Enables or disables editing and colours the field (Java <c>setReadWrite</c>).</summary>
    /// <param name="rw">whether data can be entered.</param>
    public void SetReadWrite(bool rw)
    {
        m_readWrite = rw;
        m_text!.SetReadWrite(rw);
        SetBackground(false);
    }

    /// <summary>Whether the editor accepts input (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_readWrite;

    /// <summary>Sets the foreground colour of the text field (Java <c>setForeground</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => m_text!.ForeColor = color;

    /// <summary>
    /// Sets the background according to the error, read-only and mandatory state (Java <c>setBackground(boolean)</c>).
    /// </summary>
    /// <param name="error">whether the value is in error.</param>
    public void SetBackground(bool error)
    {
        if (error)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Error());
        }
        else if (!m_readWrite)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Inactive());
        }
        else if (m_mandatory)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Mandatory());
        }
        else
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Normal());
        }
    }

    /// <summary>Sets the background colour of the text field (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color) => m_text!.BackColor = color;

    /// <summary>
    /// Sets the editor to a value, keeping the old/initial texts and moving the caret to the top for a read-only field
    /// (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; <see langword="null"/> becomes the empty text.</param>
    public void SetValue(object? value)
    {
        m_oldText = value?.ToString() ?? string.Empty;
        //	Only set when not updated here.
        if (m_setting)
        {
            return;
        }

        SetText(m_oldText);
        m_initialText = m_oldText;
        //	If R/O left justify.
        var text = m_text!;
        if (!text.IsReadWrite() || !Enabled)
        {
            text.SelectionStart = 0;
            text.SelectionLength = 0;
        }
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> sets the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>Returns the editor value: the text (Java <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? GetValue() => GetText();

    /// <summary>Returns the displayed value (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text!.Text;

    /// <summary>
    /// Key released: Escape restores the initial text (Java <c>keyReleased</c>).
    /// </summary>
    /// <param name="e">the key event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        log.Finest("Key=" + e.KeyCode + " - " + (char)e.KeyValue + " -> " + GetText());
        //  ESC
        if (e.KeyCode == Keys.Escape)
        {
            SetText(m_initialText);
        }
    }

    /// <summary>Key pressed — empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyPressed(KeyEventArgs e) => _ = e;

    /// <summary>Key typed — empty, as in Java (Java <c>keyTyped</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyTyped(KeyPressEventArgs e) => _ = e;

    /// <summary>
    /// Registers an action listener on the text field, which raises it on ENTER (Java <c>addActionListener</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>
    /// Action listener: the value-preference and change-log commands, the large editor, the browser button and the data
    /// binding on ENTER (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/> for a popup-menu item.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, ValuePreference.NAME, StringComparison.Ordinal))
        {
            if (MRole.GetDefault().IsShowPreference())
            {
                ValuePreference.Start(m_mField!, GetValue());
            }

            return;
        }

        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            RecordInfo.Start(m_mField!);
            return;
        }

        //  Invoke Editor — Java: else if (e.getSource() == mEditor); the menu item's click handler calls this handler with
        //	no source (see the type remarks). Java then also falls through to the data binding below.
        if (source is null || ReferenceEquals(source, mEditor))
        {
            //	Java: Editor.startEditor(this, Msg.translate(ctx, m_columnName), getText(), m_text.isEditable(), m_fieldLength).
            var s = VText.EditorDialog.StartEditor(VText.EditorDialog.FindFrame(this),
                Msg.Translate(Env.GetCtx(), m_columnName), GetText(), m_text!.IsReadWrite(), m_fieldLength);
            SetText(s);
        }
        //	Java: else if (e.getSource() == m_button) { action_button(); return; }.
        else if (ReferenceEquals(source, m_button))
        {
            ActionButton();
            return;
        }

        //  Data Binding
        try
        {
            FireVetoableChange(m_columnName, m_oldText, GetText());
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>
    /// Action button pressed — show the URL in the browser, or warn when it is not a valid URL (Java <c>action_button</c>).
    /// </summary>
    private void ActionButton()
    {
        var urlString = m_text!.Text;
        string? message = null;
        if (!string.IsNullOrEmpty(urlString))
        {
            try
            {
                //	Java: URL url = new URL(urlString); Env.startBrowser(urlString).
                _ = new Uri(urlString);
                StartBrowser(urlString);
                return;
            }
            catch (Exception e)
            {
                //	Java: catch (Exception e) { message = e.getMessage(); }.
                message = e.Message;
            }
        }

        //	Java: ADialog.warn(0, this, "URLnotValid", message) — the 4-argument form has no port (see the type remarks).
        var text = Msg.GetMsg(Env.GetCtx(), "URLnotValid");
        if (!string.IsNullOrEmpty(message))
        {
            text = text + " " + message;
        }

        ADialog.Warn(0, FindForm(), text);
    }

    /// <summary>
    /// Sets the field and, when there is one, adds the value-preference and record-info menu entries (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_mField = mField;
        if (m_mField is not null && MRole.GetDefault().IsShowPreference())
        {
            ValuePreference.AddMenu(OnPopupMenuAction, popupMenu);
        }

        if (m_mField is not null)
        {
            RecordInfo.AddMenu(OnPopupMenuAction, popupMenu);
        }
    }

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>Sets the text of the text field (Java <c>setText</c>).</summary>
    /// <param name="text">the text; <see langword="null"/> becomes the empty string.</param>
    public void SetText(string? text) => m_text!.Text = text ?? string.Empty;

    /// <summary>Returns the text of the text field (Java <c>getText</c>).</summary>
    /// <returns>the text.</returns>
    public string GetText() => m_text!.Text;

    /// <summary>
    /// Focus gained: enables the obscure/clear round trip and clears the text (Java <c>focusGained</c>).
    /// </summary>
    /// <param name="e">the event arguments.</param>
    public void FocusGained(EventArgs e)
    {
        _ = e;
        m_infocus = true;
        SetText(GetText());		//	clear
    }

    /// <summary>
    /// Focus lost: reports the (field-length-truncated) text as a vetoable change and re-displays the value (Java
    /// <c>focusLost</c>).
    /// </summary>
    /// <param name="e">the event arguments.</param>
    public void FocusLost(EventArgs e)
    {
        _ = e;
        m_setting = true;
        try
        {
            var clear = GetText();
            if (clear.Length > m_fieldLength)
            {
                clear = clear[..m_fieldLength];
            }

            FireVetoableChange(m_columnName, m_oldText, clear);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
        finally
        {
            m_setting = false;
        }

        m_infocus = false;
        SetText(GetText());		//	obscure
    }

    /// <summary>
    /// Whether the editor currently has the focus (port-only accessor for the Java <c>m_infocus</c> field, which Java only
    /// assigns — see the type remarks).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsInFocus() => m_infocus;

    /// <summary>
    /// Registers a value-change listener — a no-op, as in Java (Java <c>addValueChangeListener</c> has an empty body with a
    /// <c>TODO</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener) => _ = listener;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="ActionPerformed"/> and <see cref="FocusLost"/> can raise the event, see the type remarks).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>Sets the column name (Java inherits <c>Component.setName</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>Returns the column name (Java inherits <c>Component.getName</c>; required by <see cref="VEditor"/>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>
    /// Sets the table editor border (Java inherits <c>JComponent.setBorder</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public new void SetBorder(Border? border) => base.SetBorder(border);

    /// <summary>
    /// Returns the preferred size computed from the field parts (Java's <c>setPreferredSize</c> calls).
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize.IsEmpty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>
    /// Opens a URL with the platform's default browser — the local stand-in for <c>Env.startBrowser(String)</c>, which the
    /// ported <see cref="Env"/> does not declare (see the type remarks).
    /// </summary>
    /// <param name="url">the URL to open.</param>
    private static void StartBrowser(string url)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
    }

    /// <summary>
    /// Adapts the ported popup-menu handler to the editor's action listener (Java passed <c>this</c> as the
    /// <c>ActionListener</c>; the menu items carry their Java action command).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the menu item.</param>
    /// <param name="source">the control that raised the action (unused).</param>
    private void OnPopupMenuAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);

    /// <summary>Forwards a key-down to <see cref="KeyPressed"/>, and raises the ENTER action (Java's text-field action).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyPressed(e);
        if (e.KeyCode == Keys.Enter)
        {
            RaiseActionListeners();
            ActionPerformed(null, m_text);
        }
    }

    /// <summary>Forwards a key-press to <see cref="KeyTyped"/> (Java's key listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key-press event.</param>
    private void OnTextKeyPress(object? sender, KeyPressEventArgs e)
    {
        _ = sender;
        KeyTyped(e);
    }

    /// <summary>Forwards a key-up to <see cref="KeyReleased"/> (Java's key listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextKeyUp(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyReleased(e);
    }

    /// <summary>Forwards focus gained to <see cref="FocusGained"/> (Java's focus listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTextEnter(object? sender, EventArgs e)
    {
        _ = sender;
        FocusGained(e);
    }

    /// <summary>Forwards focus lost to <see cref="FocusLost"/> (Java's focus listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTextLeave(object? sender, EventArgs e)
    {
        _ = sender;
        FocusLost(e);
    }

    /// <summary>Raises the action event to the registered listeners (Java's text-field ENTER action).</summary>
    private void RaiseActionListeners()
    {
        for (var index = m_actionListeners.Count - 1; index >= 0; index--)
        {
            m_actionListeners[index](this, EventArgs.Empty);
        }
    }

    /// <summary>The browser button's click (Java's <c>e.getSource() == m_button</c> branch).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnButtonClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, m_button);
    }

    /// <summary>
    /// Raises a vetoable change (Java's inherited <c>fireVetoableChange</c>): every listener is called with the same event
    /// and may reject the change by throwing <see cref="PropertyVetoException"/>.
    /// </summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the previous value.</param>
    /// <param name="newValue">the proposed value.</param>
    private void FireVetoableChange(string propertyName, object? oldValue, object? newValue)
    {
        if (m_vetoableChangeListeners.Count == 0)
        {
            return;
        }

        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in m_vetoableChangeListeners.ToArray())
        {
            listener.VetoableChange(evt);
        }
    }
}
