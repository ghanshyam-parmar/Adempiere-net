using System.Globalization;
using System.Media;
using System.Text;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Multi-line text field editor: a text area with the "Editor" popup that opens the large text editor and the change-log
/// popup; every change is reported as a vetoable change. Port of <c>org.compiere.grid.ed.VText</c> (253 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CTextArea</c> (a <c>JScrollPane</c> around a <c>JTextArea</c>) and implements <c>VEditor</c>,
/// <c>KeyListener</c> and <c>ActionListener</c>. The port extends the ported <see cref="CTextArea"/> and implements
/// <see cref="VEditor"/>; the <c>KeyListener</c>/<c>ActionListener</c> interfaces become handlers on the inner text box,
/// because a WinForms control publishes events instead of listener lists.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>VEditor</c> extends <c>CEditor</c> in Java. The ported <see cref="CTextArea"/> declares <c>CEditor</c> with
/// no-op listener members (a documented gap of that class: Java's <c>JComponent</c> owns the real
/// <c>VetoableChangeSupport</c>), so <see cref="CEditor"/> is listed explicitly on this class to <i>re-implement</i> it.
/// Without that, <c>((CEditor)editor).AddVetoableChangeListener(...)</c> and <c>((CEditor)editor).SetValue(...)</c>
/// would bind to the base class members instead of the real ones declared here — C# inherits an interface map from the
/// base class unless the interface is re-listed.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>JMenuItem</c>/<c>CMenuItem</c> → <see cref="CMenuItem"/>
/// (a <see cref="ToolStripMenuItem"/>); <c>popupMenu.show(Component, x, y)</c> →
/// <see cref="ContextMenuStrip.Show(Control, Point)"/>; the Java <c>MouseAdapter</c> subclass
/// <c>VText_mouseAdapter</c> becomes the nested <c>VText_mouseAdapter</c> subscribed to the inner text box's
/// <see cref="Control.MouseClick"/>, with <c>SwingUtilities.isRightMouseButton(e)</c> →
/// <c>e.Button == MouseButtons.Right</c>.</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c>: the ported <see cref="Compiere.Swing.LookAndFeel"/>
/// has no <c>InstallBorder</c>, so the field border is installed through the same border mechanism
/// <see cref="VEditor.SetBorder"/> uses (a one-pixel <see cref="BorderFactory.CreateLineBorder(Color)"/> painted by
/// <see cref="BorderSupport"/>).</item>
/// <item><c>setName</c>/<c>getName</c> → <see cref="Control.Name"/> through <see cref="SetName"/>/<see cref="GetName"/>.</item>
/// <item><c>setBackground(Color)</c> → the <see cref="Control.BackColor"/> property (the ported <see cref="CTextArea"/>
/// forwards it to the inner text box); <c>setForeground(Color)</c> → <see cref="SetForeground"/>.</item>
/// <item><c>VString.MAXDISPLAY_LENGTH</c> (used to cap the column count) is not referenced here because <c>VString</c> is
/// written by a parallel task and is deliberately not a dependency of this file: the Java constant aliases
/// <c>org.compiere.model.GridField.MAXDISPLAY_LENGTH</c>, so the ported <see cref="GridField.MAXDISPLAY_LENGTH"/> is used
/// directly.</item>
/// <item><c>addKeyListener(this)</c>: <see cref="CTextArea.AddKeyListener"/> registers <c>KeyDown</c> only, while Java's
/// <c>keyTyped</c>/<c>keyPressed</c> are empty and only <c>keyReleased</c> has behaviour, so
/// <see cref="Control.KeyUp"/> is subscribed on the inner text box directly.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>. A WinForms event carries
/// neither an action command nor the clicked item, so the command (the change-log menu item's
/// <see cref="RecordInfo.CHANGE_LOG_COMMAND"/>) and the source (the editor menu item) are explicit parameters.</item>
/// <item><c>Env.getImageIcon(...)</c> has no port: the menu item is created without an icon (the same fallback
/// <see cref="RecordInfo.AddMenu"/> uses when the icon font is unavailable).</item>
/// <item><c>Env.getFrame(Container)</c> has no port: the owner form is found with <see cref="Control.FindForm"/> (see
/// <c>VText.EditorDialog.FindFrame</c>). <c>Env.getWindowNo(Container)</c> is the ported
/// <see cref="Env.GetWindowNo(object)"/>.</item>
/// <item><c>Editor.startEditor(this, header, text, editable, maxSize)</c>: Java's separate
/// <c>org.compiere.grid.ed.Editor</c> dialog is not ported, so <see cref="EditorDialog"/> below reproduces the behaviour
/// VText depends on — a modal multi-line editor that returns the edited text and reports the UTF-8 size against
/// <c>maxSize</c>. Its HTML preview tab, Import/Export menu and status-bar widget are not reproduced (recorded there).</item>
/// <item><c>fireVetoableChange(propertyName, oldValue, newValue)</c> (Java's <c>JComponent</c> bean support) has no port:
/// the listeners are kept in an explicit list (see <see cref="AddVetoableChangeListener"/>) and raised through
/// <see cref="PropertyChangeEvent"/>; <see cref="PropertyVetoException"/> is caught exactly where Java catches it.</item>
/// <item><c>dispose()</c> is an empty override in Java; the inherited <see cref="Control.Dispose()"/> already implements
/// the <see cref="VEditor"/> member and is not shadowed with a no-op.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (no Java serialization in .NET); it is declared
/// <see langword="new"/> because the ported <see cref="CTextArea"/> already carries its own constant.</item>
/// <item>Java's nullable <c>String</c> members (column name, texts, values) are nullable here; Java would throw on a
/// <see langword="null"/> column name, the port stores the empty string.</item>
/// </list>
/// </remarks>
public class VText : CTextArea, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 437954563775941704L;

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VText_mouseAdapter</c>.
    /// </summary>
    private sealed class VText_mouseAdapter
    {
        /// <summary>Creates the adapter for a text editor (Java <c>VText_mouseAdapter(VText)</c>).</summary>
        /// <param name="adaptee">the text editor.</param>
        public VText_mouseAdapter(VText adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>adaptee</c>).</summary>
        private readonly VText m_adaptee;

        /// <summary>Shows the popup menu for a right-button click (Java <c>mouseClicked(MouseEvent)</c>).</summary>
        /// <param name="sender">the event source (Java <c>(Component)e.getSource()</c>).</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Java: if (SwingUtilities.isRightMouseButton(e)).
            if (e.Button == MouseButtons.Right)
            {
                //	Java: adaptee.popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
                m_adaptee.popupMenu.Show(sender as Control ?? m_adaptee, e.Location);
            }
        }
    }

    /// <summary>
    /// Creates the editor (Java <c>VText(String, boolean, boolean, boolean, int, int)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayLength">the displayed column count.</param>
    /// <param name="fieldLength">the maximum length of the value.</param>
    public VText(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable, int displayLength,
        int fieldLength)
        : base(fieldLength < 300 ? 2 : 3, 50)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);

        //	Java: LookAndFeel.installBorder(this, "TextField.border") — no port counterpart (see the type remarks).
        BorderSupport.Attach(this, () => m_border);
        SetBorder(BorderFactory.CreateLineBorder(SystemColors.ControlDark));

        //  Create Editor: Java caps the columns with VString.MAXDISPLAY_LENGTH, which aliases GridField's constant.
        SetColumns(displayLength > GridField.MAXDISPLAY_LENGTH ? GridField.MAXDISPLAY_LENGTH : displayLength);
        SetForeground(global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal());
        //	Java: setBackground(AdempierePLAF.getFieldBackground_Normal()).
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();

        SetLineWrap(true);
        SetWrapStyleWord(true);
        SetMandatory(mandatory);
        m_columnName = columnName ?? string.Empty;
        m_fieldLength = fieldLength;

        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }

        //	Java: addKeyListener(this) — only keyReleased has behaviour (see the type remarks).
        GetTextArea().KeyUp += OnKeyReleased;

        //	Popup
        AddMouseListener(new VText_mouseAdapter(this).MouseClicked);
        menuEditor = "Script".Equals(columnName, StringComparison.Ordinal)
            ? new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Script"))
            : new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Editor"));
        //	Java: menuEditor.addActionListener(this) — the click is reported as the action source.
        menuEditor.Click += (_, _) => ActionPerformed(null, null);
        popupMenu.Items.Add(menuEditor);
    }

    /// <summary>Popup menu with the editor and record-info entries (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The "Editor"/"Script" menu item (Java <c>menuEditor</c>).</summary>
    private readonly CMenuItem menuEditor;

    /// <summary>The maximum length of the value (Java <c>m_fieldLength</c>).</summary>
    private readonly int m_fieldLength;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The text the value was last set to (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The text the value was initialised with, restored by Escape (Java <c>m_initialText</c>).</summary>
    private string m_initialText = string.Empty;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>The border (Java's inherited <c>JComponent.border</c>, required by <see cref="VEditor.SetBorder"/>).</summary>
    private Border? m_border;

    /// <summary>
    /// Registered vetoable-change listeners (the port replacement for Java's inherited
    /// <c>VetoableChangeSupport</c>, see the type remarks).
    /// </summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>
    /// Sets the value and keeps the old/initial texts (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; <see langword="null"/> becomes the empty string.</param>
    public new void SetValue(object? value)
    {
        m_oldText = value?.ToString() ?? string.Empty;
        base.SetValue(m_oldText);
        m_initialText = m_oldText;
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> that differs from the current text sets the
    /// new value (Java <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public new void PropertyChange(PropertyChangeEvent evt)
    {
        //	Java: evt.getPropertyName().equals(GridField.PROPERTY) &amp;&amp; !getText().equals(evt.getNewValue()).
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal)
            && !string.Equals(GetText(), evt.NewValue?.ToString(), StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>
    /// Action listener: the editor menu item opens the large editor (script editor for script columns) and reports the
    /// result as a vetoable change; the change-log command opens the record info (Java
    /// <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>. Java compared it with
    /// <c>menuEditor</c>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (ReferenceEquals(source, menuEditor))
        {
            menuEditor.Enabled = false;
            string? text;
            if ("Script".Equals(m_columnName, StringComparison.Ordinal)
                || m_columnName.EndsWith("_Script", StringComparison.Ordinal))
            {
                text = ScriptEditor.Start(EditorDialog.FindFrame(Parent), Msg.Translate(Env.GetCtx(), m_columnName),
                    GetText(), IsEditable(), FindWindowNo());
            }
            else
            {
                //	Java: Editor.startEditor(this, Msg.translate(ctx, m_columnName), getText(), isEditable(), m_fieldLength).
                text = EditorDialog.StartEditor(EditorDialog.FindFrame(Parent),
                    Msg.Translate(Env.GetCtx(), m_columnName), GetText(), IsEditable(), m_fieldLength);
            }

            menuEditor.Enabled = true;
            //	Data Binding
            try
            {
                FireVetoableChange(m_columnName, m_oldText, text);
            }
            catch (PropertyVetoException)
            {
                //	Java swallows the veto as well.
            }
        }
        else if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            RecordInfo.Start(m_mField!);
        }
    }

    /// <summary>
    /// Finds the window number of the parent container (Java <c>findWindowNo</c>).
    /// </summary>
    /// <returns>the window number, or 0 when there is no parent.</returns>
    private int FindWindowNo()
    {
        var parent = Parent;
        return parent is not null ? Env.GetWindowNo(parent) : 0;
    }

    /// <summary>Registers an action listener — a no-op, as in Java (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => _ = listener;

    /// <summary>
    /// Key-released handler: Escape restores the initial text, then the change is reported (Java <c>keyReleased</c>).
    /// </summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the key event.</param>
    private void OnKeyReleased(object? sender, KeyEventArgs e)
    {
        _ = sender;
        //  ESC
        if (e.KeyCode == Keys.Escape)
        {
            SetText(m_initialText);
        }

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
    /// Sets the field and, when there is one, adds the record-info menu entry (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_mField = mField;
        if (m_mField is not null)
        {
            RecordInfo.AddMenu(OnRecordInfoAction, popupMenu);
        }
    }

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public new GridField? GetField() => m_mField;

    /// <summary>
    /// Sets the column name (Java inherits <c>java.awt.Component.setName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>
    /// Returns the column name (Java inherits <c>java.awt.Component.getName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the border (Java inherits <c>JComponent.setBorder</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public void SetBorder(Border? border)
    {
        m_border = border;
        BorderSupport.Apply(this, border);
    }

    /// <summary>The border (Java inherits <c>JComponent.getBorder</c>).</summary>
    /// <returns>the border, or <see langword="null"/>.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>
    /// Sets the font (Java <c>setFont</c>, required by <see cref="VEditor"/>). The font is forwarded to the inner text box
    /// so the visible text changes, which the ported <see cref="CTextArea"/> does for colours but not for the font.
    /// </summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font)
    {
        Font = font;
        GetTextArea().Font = font;
    }

    /// <summary>Sets the foreground colour (Java <c>setForeground</c>, required by <see cref="VEditor"/>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="ActionPerformed"/> and the key handler can raise the event, see the type remarks).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public new void AddVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Add(listener);

    /// <summary>
    /// Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>, required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>
    /// Adapts the ported record-info menu handler to the editor's action listener (Java passed <c>this</c> as the
    /// <c>ActionListener</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the menu item.</param>
    /// <param name="source">the control that raised the action (unused).</param>
    private void OnRecordInfoAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);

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

    /// <summary>
    /// Modal multi-line text editor that stands in for the unported <c>org.compiere.grid.ed.Editor</c> dialog.
    /// </summary>
    /// <remarks>
    /// <para>Java's <c>Editor.startEditor(Container, String, String, boolean, int)</c> is called by
    /// <see cref="VText"/> and by the ported <c>VTextLong.startEditor</c>; it finds the owner frame with
    /// <c>Env.getFrame</c>, defaults an empty header to the "Editor" message, shows a modal dialog and returns the edited
    /// text (the initial text when the dialog is cancelled). Those are exactly the parts reproduced here, with the same
    /// status-bar rule: the UTF-8 byte count is compared against the maximum size, and an oversize text is flagged in the
    /// error colour and beeps (Java used <c>Toolkit.beep</c>).</para>
    /// <para><b>Not reproduced (unported dependency):</b> the Java dialog's HTML preview tab (<c>CTextPane</c> with
    /// <c>setContentType("text/html")</c>, rendered from the text when the tab is selected), its File -&gt; Import/Export
    /// menu (<c>JFileChooser</c> + file streams) and its <c>StatusBar</c> widget. The editor's text area, OK/Cancel bar
    /// and size reporting — the behaviour callers depend on — are ported.</para>
    /// <para><b>Documented substitutions:</b> the dialog is sized explicitly where Java's <c>AEnv.showCenterWindow</c>
    /// packed it; <see cref="Form.ShowDialog()"/> replaces the modal <c>setVisible(true)</c> of Java's dialog (which blocks
    /// the caller until the dialog closes — the same contract this port keeps, unlike the modeless
    /// <c>AEnv.ShowCenterScreen</c>); <c>Env.getFrame(Container)</c> has no port, so <see cref="FindFrame"/> walks up the
    /// parent chain.</para>
    /// </remarks>
    internal sealed class EditorDialog : CDialog
    {
        /// <summary>The edited text (Java <c>m_text</c>); only OK replaces it.</summary>
        private string m_text;

        /// <summary>The maximum size in UTF-8 bytes, 0 = unlimited (Java <c>m_maxSize</c>).</summary>
        private readonly int m_maxSize;

        /// <summary>The text area (Java <c>textArea</c>).</summary>
        private readonly CTextArea textArea = new();

        /// <summary>The size status line (Java's <c>StatusBar</c>).</summary>
        private readonly CLabel statusLabel = new();

        /// <summary>The OK/Cancel bar (Java <c>confirmPanel</c>).</summary>
        private readonly ConfirmPanel confirmPanel = new(true);

        /// <summary>Creates and lays out the editor (Java <c>Editor(Frame, String, String, boolean, int)</c>).</summary>
        /// <param name="owner">the owner form, or <see langword="null"/>.</param>
        /// <param name="header">the dialog title; empty means the "Editor" message.</param>
        /// <param name="text">the initial text.</param>
        /// <param name="editable">whether the text can be edited.</param>
        /// <param name="maxSize">the maximum size in UTF-8 bytes, 0 = unlimited.</param>
        private EditorDialog(Form? owner, string? header, string? text, bool editable, int maxSize)
            : base(owner, string.IsNullOrEmpty(header) ? Msg.GetMsg(Env.GetCtx(), "Editor") : header, true)
        {
            m_maxSize = maxSize;
            m_text = text ?? string.Empty;

            //	Java: textArea.setWrapStyleWord(true); textArea.setLineWrap(true).
            textArea.SetWrapStyleWord(true);
            textArea.SetLineWrap(true);
            textArea.Dock = DockStyle.Fill;
            //	Java: textArea.setText(text); textArea.setEditable(editable); normal/inactive background.
            //	The ported CTextArea.SetReadWrite applies the matching background for the read-only state.
            textArea.SetReadWrite(editable);
            textArea.SetText(m_text);
            textArea.GetTextArea().TextChanged += OnTextChanged;

            //	Java: confirmPanel.addActionListener(this).
            confirmPanel.Dock = DockStyle.Bottom;
            confirmPanel.AddActionListener(OnConfirmAction);
            //	The ported ConfirmPanel does not wire its own buttons.
            confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
            confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);

            //	Java's StatusBar sits below the confirm panel (contentPane SOUTH).
            statusLabel.Dock = DockStyle.Bottom;
            statusLabel.Padding = new Padding(4, 2, 4, 2);

            //	Dock layout processes the last child first: text area fills, confirm bar above the status line.
            Controls.Add(textArea);
            Controls.Add(confirmPanel);
            Controls.Add(statusLabel);

            //	Java's AEnv.showCenterWindow pack() has no counterpart: size the dialog explicitly.
            ClientSize = new Size(460, 360);
            UpdateStatus();
            AEnv.PositionCenterScreen(this);
        }

        /// <summary>
        /// Shows the editor modally and returns the edited text (Java <c>Editor.startEditor</c>).
        /// </summary>
        /// <param name="owner">the owner frame, or <see langword="null"/>.</param>
        /// <param name="header">the title; empty means the "Editor" message.</param>
        /// <param name="text">the initial text.</param>
        /// <param name="editable">whether the text can be edited.</param>
        /// <param name="maxSize">the maximum size in UTF-8 bytes, 0 = unlimited.</param>
        /// <returns>the edited text, or the initial text when the dialog was cancelled.</returns>
        public static string StartEditor(Form? owner, string? header, string? text, bool editable, int maxSize)
        {
            using var dialog = new EditorDialog(owner, header, text, editable, maxSize);
            if (owner is null)
            {
                dialog.ShowDialog();
            }
            else
            {
                dialog.ShowDialog(owner);
            }

            return dialog.m_text;
        }

        /// <summary>
        /// Finds the form a control belongs to (Java <c>Env.getFrame(Container)</c>, which has no port): the WinForms
        /// <see cref="Control.FindForm"/> walk, with the active form as fallback — the substitution the ported
        /// <c>VString</c> uses.
        /// </summary>
        /// <param name="control">the control, or <see langword="null"/>.</param>
        /// <returns>the enclosing form, or <see langword="null"/>.</returns>
        public static Form? FindFrame(Control? control) => control?.FindForm() ?? Form.ActiveForm;

        /// <summary>Handles the OK/Cancel actions (Java <c>actionPerformed</c>).</summary>
        /// <param name="actionCommand">the Java action command.</param>
        /// <param name="source">the control that raised the action.</param>
        private void OnConfirmAction(string actionCommand, Control? source)
        {
            _ = source;
            if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
            {
                m_text = textArea.GetText();
                DialogResult = System.Windows.Forms.DialogResult.OK;
                Close();
            }
            else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
            {
                DialogResult = System.Windows.Forms.DialogResult.Cancel;
                Close();
            }
        }

        /// <summary>Recomputes the size line when the text changes (Java <c>updateStatusBar</c>).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event arguments.</param>
        private void OnTextChanged(object? sender, EventArgs e)
        {
            _ = sender;
            _ = e;
            UpdateStatus();
        }

        /// <summary>
        /// Shows the UTF-8 byte count and compares it with the maximum size (Java <c>updateStatusBar</c>): below, equal and
        /// above the limit are reported with the same text, and an oversize text uses the issue colour and beeps.
        /// </summary>
        private void UpdateStatus()
        {
            var size = Encoding.UTF8.GetByteCount(textArea.GetText());
            if (m_maxSize == 0)
            {
                statusLabel.Text = size.ToString(CultureInfo.InvariantCulture);
                statusLabel.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
                return;
            }

            statusLabel.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
            if (size < m_maxSize)
            {
                statusLabel.Text = size.ToString(CultureInfo.InvariantCulture) + " < "
                    + m_maxSize.ToString(CultureInfo.InvariantCulture);
            }
            else if (size == m_maxSize)
            {
                statusLabel.Text = size.ToString(CultureInfo.InvariantCulture) + " = "
                    + m_maxSize.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                statusLabel.Text = size.ToString(CultureInfo.InvariantCulture) + " > "
                    + m_maxSize.ToString(CultureInfo.InvariantCulture);
                statusLabel.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Issue();
                //	Java: Toolkit.getDefaultToolkit().beep().
                SystemSounds.Beep.Play();
            }
        }
    }
}
