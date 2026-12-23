using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Multi-line memo editor: a text area with the "Editor" (or "Script") popup that opens the large text/script editor and
/// reports the entered value as a vetoable change. Port of <c>org.compiere.grid.ed.VMemo</c> (292 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CTextArea</c> (a <c>JScrollPane</c> around a <c>JTextArea</c>) and implements <c>VEditor</c>,
/// <c>KeyListener</c> and <c>ActionListener</c>. The port extends the ported <see cref="CTextArea"/> and implements the
/// ported <see cref="VEditor"/> (which already extends <see cref="CEditor"/>); the listener interfaces become handlers on
/// the inner text box, because a WinForms control publishes events instead of listener lists. Every Java field, both
/// constructors, every method and the nested mouse adapter and input verifier are carried over.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><b>Interface dispatch:</b> the class re-lists <see cref="CEditor"/> in its base list on purpose. The ported
/// <see cref="CTextArea"/> declares <see cref="CEditor"/> with no-op listener members (a documented gap of that class:
/// Java's <c>JComponent</c> owns the real <c>VetoableChangeSupport</c>), so <see cref="CEditor"/> is re-listed here to
/// <i>re-implement</i> it: <see cref="SetValue"/>, <see cref="GetField"/> and
/// <see cref="AddVetoableChangeListener"/> are declared <see langword="new"/> and hide the text area's versions. Without
/// the re-listing, a cast through <see cref="CEditor"/> would keep the base class's interface map and call the text area's
/// members instead of the real ones — the C# counterpart of Java's single virtual dispatch.</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c>: the ported <see cref="Compiere.Swing.LookAndFeel"/>
/// has no <c>InstallBorder</c>, so the field border is installed through the same border mechanism
/// <see cref="SetBorder"/> uses (a one-pixel <see cref="BorderFactory.CreateLineBorder(Color)"/>), the substitution
/// <c>VText</c> records. The ported <see cref="CTextArea"/> has no border member (its Swing base <c>JScrollPane</c> draws
/// one, which WinForms does through <see cref="BorderStyle"/>), so the border field and the
/// <see cref="SetBorder"/>/<see cref="GetBorder"/> pair exist here to satisfy <see cref="VEditor"/> and are painted with
/// <see cref="BorderSupport"/> — the same port-level contract <c>VText</c> provides.</item>
/// <item><c>setName</c>/<c>getName</c> → <see cref="Control.Name"/> through <see cref="SetName"/>/<see cref="GetName"/>;
/// <c>setColumns</c> → <see cref="CTextArea.SetColumns"/>; <c>setLineWrap</c>/<c>setWrapStyleWord</c> →
/// <see cref="CTextArea.SetLineWrap"/>/<see cref="CTextArea.SetWrapStyleWord"/>; <c>setText</c>/<c>getText</c> →
/// <see cref="CTextArea.SetText"/>/<see cref="CTextArea.GetText"/>; <c>isEditable</c> →
/// <see cref="CTextArea.IsEditable"/>; <c>setBackground(Color)</c> → <see cref="Control.BackColor"/> (the ported text area
/// forwards it to the inner text box); <c>setForeground(Color)</c> → <see cref="SetForeground"/>.</item>
/// <item><c>VString.MAXDISPLAY_LENGTH</c> (used to cap the column count): the Java constant is an alias of
/// <c>org.compiere.model.GridField.MAXDISPLAY_LENGTH</c>, so the ported <see cref="GridField.MAXDISPLAY_LENGTH"/> is used
/// directly (the same substitution <c>VText</c> documents; the values are identical, 60).</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → the ported <see cref="CMenuItem"/> (a
/// <see cref="ToolStripMenuItem"/>); the Java inner class <c>VMemo_mouseAdapter</c> (a <c>MouseAdapter</c>) becomes the
/// nested <c>VMemo_mouseAdapter</c> subscribed to the inner text box's <see cref="Control.MouseClick"/> (the ported
/// <see cref="CTextArea.AddMouseListener"/> registers exactly that event), with
/// <c>SwingUtilities.isRightMouseButton(e)</c> → <c>e.Button == MouseButtons.Right</c> and
/// <c>popupMenu.show(Component, x, y)</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/>.</item>
/// <item><c>Env.getImageIcon("Script16.gif")</c>/<c>Env.getImageIcon("Editor16.gif")</c>: the ported <see cref="Env"/> has
/// no <c>getImageIcon</c> (the port ships no GIF resources), so the menu items use Font Awesome glyphs from
/// <see cref="AIcon"/> — <c>fa-code</c> for the script editor and <c>fa-pen-to-square</c> for the text editor. When the icon
/// font is unavailable the item is created text-only (the fallback <c>VString</c> uses).</item>
/// <item><c>addKeyListener(this)</c>: the ported <see cref="CTextArea.AddKeyListener"/> registers <c>KeyDown</c> only, while
/// Java's <c>keyTyped</c>/<c>keyPressed</c> are empty and only <c>keyReleased</c> has behaviour, so
/// <see cref="Control.KeyUp"/> is subscribed on the inner text box directly and also calls the two empty members (the Java
/// listener contract). <c>addActionListener</c> is a no-op, exactly as in Java.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>. A
/// WinForms <see cref="ToolStripMenuItem"/> is not a <see cref="Control"/>, so Java's <c>e.getSource() == menuEditor</c> can
/// never be reproduced by the event source; the menu item's own click handler calls <see cref="ActionPerformed"/> with no
/// source, and the branch accepts that (the menu item is this editor's only action source, so the mapping is exact).</item>
/// <item><c>setInputVerifier(new CInputVerifier())</c> → <see cref="CTextArea.SetInputVerifier"/> with the nested
/// <c>CInputVerifier</c> object; the ported text area stores the verifier (WinForms validates through
/// <see cref="Control.Validating"/>), and the verifier returns <see langword="true"/> as Java's does (the commented-out
/// code records that the real work moved to the focus-lost binding).</item>
/// <item><c>Editor.startEditor(this, ...)</c>: Java's separate <c>org.compiere.grid.ed.Editor</c> dialog is not ported, so the
/// port reuses <see cref="VText.EditorDialog"/>, the modal editor VText already provides (find the owner form, edit the
/// multi-line text, report its UTF-8 size against the column length, return the edited text). Its HTML preview tab,
/// Import/Export menu and status-bar widget are the documented gaps of that unported dialog.</item>
/// <item><c>ScriptEditor.start(Env.getFrame(parent), ...)</c>: <see cref="Env.GetFrame"/> has no port, so the owner form is
/// found with <see cref="VText.EditorDialog.FindFrame"/> (the <see cref="Control.FindForm"/> walk plus the active-form
/// fallback); <c>Env.getWindowNo(Container)</c> is the ported <see cref="Env.GetWindowNo"/>.</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> (Java bean support) → an explicit
/// <see cref="List{T}"/> of <see cref="IVetoableChangeListener"/> raised through the ported
/// <see cref="PropertyChangeEvent"/>, the same idiom <c>VText</c> and <c>VCheckBox</c> use; a listener may still reject the
/// change with <see cref="PropertyVetoException"/>.</item>
/// <item><c>dispose()</c> is an empty override in Java; the inherited <see cref="Control.Dispose()"/> already implements the
/// <see cref="VEditor"/> member and is not shadowed with a no-op.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (no Java serialization in .NET); it is declared
/// <see langword="new"/> because the ported <see cref="CTextArea"/> already carries its own constant.</item>
/// <item>Java's nullable <c>String</c> members (column name, texts, values) are nullable here; Java would throw on a
/// <see langword="null"/> column name, the port stores the empty string.</item>
/// </list>
/// </remarks>
public class VMemo : CTextArea, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -1589654941310687511L;

    /// <summary>
    /// The Font Awesome <c>fa-code</c> code point used in place of the Java <c>images/Script16.gif</c> resource
    /// (port-only constant; <see cref="AIcon"/> declares no script glyph and is not modified).
    /// </summary>
    private const char ScriptGlyph = '\uf121';

    /// <summary>
    /// The Font Awesome <c>fa-pen-to-square</c> code point used in place of the Java <c>images/Editor16.gif</c> resource
    /// (port-only constant; the same glyph <c>VString</c> declares).
    /// </summary>
    private const char EditorGlyph = '\uf044';

    /// <summary>The script menu icon (Java <c>Env.getImageIcon("Script16.gif")</c>).</summary>
    private static readonly Image? s_scriptIcon = AIcon.GetIcon(ScriptGlyph);

    /// <summary>The editor menu icon (Java <c>Env.getImageIcon("Editor16.gif")</c>).</summary>
    private static readonly Image? s_editorIcon = AIcon.GetIcon(EditorGlyph);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VMemo));

    /// <summary>The border (Java <c>JComponent.border</c>, required by <see cref="VEditor"/>).</summary>
    private Border? m_border;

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


    /// <summary>Popup menu with the editor entry (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The editor menu item (Java <c>menuEditor</c>).</summary>
    private readonly CMenuItem menuEditor;

    /// <summary>The column's field length (Java <c>m_fieldLength</c>).</summary>
    private readonly int m_fieldLength;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The text the value was last set to (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>Registered vetoable-change listeners (replaces Java's inherited <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VMemo_mouseAdapter</c> (a <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VMemo_mouseAdapter
    {
        /// <summary>Creates the adapter for a memo editor (Java <c>VMemo_mouseAdapter(VMemo)</c>).</summary>
        /// <param name="adaptee">the memo editor.</param>
        public VMemo_mouseAdapter(VMemo adaptee) => this.adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>adaptee</c>).</summary>
        private readonly VMemo adaptee;

        /// <summary>
        /// Shows the popup menu for a right-button click (Java <c>mouseClicked(MouseEvent)</c>).
        /// </summary>
        /// <param name="sender">the event source (the inner text box), or <see langword="null"/>.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Java: if (SwingUtilities.isRightMouseButton(e)).
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            //	Java: adaptee.popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
            adaptee.popupMenu.Show(sender as Control ?? adaptee, e.Location);
        }
    }

    /// <summary>
    /// Input verifier introduced only to fire the vetoable change in due time (Java nested class <c>CInputVerifier</c>).
    /// </summary>
    /// <remarks>
    /// Java's <c>verify(JComponent)</c> returns <see langword="true"/> unconditionally: its commented-out body explains that
    /// the binding was moved to the focus-lost handler, so this verifier has no behaviour by design.
    /// </remarks>
    private sealed class CInputVerifier
    {
        /// <summary>Verifies the input — always accepted (Java <c>verify(JComponent)</c>).</summary>
        /// <param name="input">the component being verified.</param>
        /// <returns>always <see langword="true"/>, as in Java.</returns>
        public bool Verify(Control? input)
        {
            _ = input;
            return true;
        }
    }

    /// <summary>Creates the IDE-bean memo editor (Java <c>VMemo()</c>).</summary>
    public VMemo()
        : this("", false, false, true, 60, 4000)
    {
    }

    /// <summary>
    /// Creates a memo editor for a column (Java
    /// <c>VMemo(String, boolean, boolean, boolean, int, int)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayLength">the displayed column count (capped at the maximum display length).</param>
    /// <param name="fieldLength">the column's field length, which also derives the visible row count
    /// (<c>fieldLength / 80</c>).</param>
    public VMemo(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        int displayLength, int fieldLength)
        : base(fieldLength / 80, 50)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        //	Java: LookAndFeel.installBorder(this, "TextField.border") — no port counterpart (see the type remarks).
        BorderSupport.Attach(this, () => m_border);
        SetBorder(BorderFactory.CreateLineBorder(SystemColors.ControlDark));

        //  Create Editor
        SetColumns(displayLength > GridField.MAXDISPLAY_LENGTH ? GridField.MAXDISPLAY_LENGTH : displayLength);
        SetForeground(AdempierePLAF.GetTextColor_Normal());
        //	Java: setBackground(AdempierePLAF.getFieldBackground_Normal()).
        BackColor = AdempierePLAF.GetFieldBackground_Normal();

        SetLineWrap(true);
        SetWrapStyleWord(true);
        //	Must be set AFTER the focus listener in order to work (Java comment).
        SetInputVerifier(new CInputVerifier());
        SetMandatory(mandatory);
        m_columnName = columnName ?? string.Empty;
        m_fieldLength = fieldLength;

        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }

        //	Java: addKeyListener(this) — only keyReleased has behaviour (see the type remarks).
        GetTextArea().KeyDown += (_, e) => KeyPressed(e);
        GetTextArea().KeyPress += (_, e) => KeyTyped(e);
        GetTextArea().KeyUp += (_, e) => KeyReleased(e);

        //	Popup
        AddMouseListener(new VMemo_mouseAdapter(this).MouseClicked);
        if ("Script".Equals(columnName, StringComparison.Ordinal))
        {
            var icon = s_scriptIcon;
            menuEditor = icon is null
                ? new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Script"))
                : new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Script"), icon);
        }
        else
        {
            var icon = s_editorIcon;
            menuEditor = icon is null
                ? new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Editor"))
                : new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Editor"), icon);
        }

        //	Java: menuEditor.addActionListener(this) — a ToolStripMenuItem is not a Control, so the click calls the
        //	action handler directly (see the type remarks).
        menuEditor.Click += (_, _) => ActionPerformed(null, null);
        popupMenu.Items.Add(menuEditor);
    }

    /// <summary>
    /// Sets the editor to a value and keeps its text as the veto event's old value (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; <see langword="null"/> becomes the empty text.</param>
    public new void SetValue(object? value)
    {
        base.SetValue(value);
        m_oldText = GetText();
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> that differs from the current text sets the
    /// new value (Java <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public new void PropertyChange(PropertyChangeEvent evt)
    {
        //	Java: evt.getPropertyName().equals(GridField.PROPERTY) && !getText().equals(evt.getNewValue()).
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal)
            && !string.Equals(GetText(), evt.NewValue?.ToString(), StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>
    /// Action listener: the editor menu item opens the text editor (the script editor for script columns) and reports the
    /// result as a vetoable change (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/> (the menu item carries none here).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/> for the menu item.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        _ = actionCommand;
        if (source is null || ReferenceEquals(source, menuEditor))
        {
            menuEditor.Enabled = false;
            string? s;
            if ("Script".Equals(m_columnName, StringComparison.Ordinal)
                || m_columnName.EndsWith("_Script", StringComparison.Ordinal))
            {
                //	Java: ScriptEditor.start(Env.getFrame(this.getParent()), Msg.translate(ctx, m_columnName),
                //	      getText(), isEditable(), findWindowNo()).
                s = ScriptEditor.Start(VText.EditorDialog.FindFrame(Parent),
                    Msg.Translate(Env.GetCtx(), m_columnName), GetText(), IsEditable(), FindWindowNo());
            }
            else
            {
                //	Java: Editor.startEditor(this, Msg.translate(ctx, m_columnName), getText(), isEditable(), m_fieldLength).
                s = VText.EditorDialog.StartEditor(VText.EditorDialog.FindFrame(this),
                    Msg.Translate(Env.GetCtx(), m_columnName), GetText(), IsEditable(), m_fieldLength);
            }

            menuEditor.Enabled = true;
            try
            {
                FireVetoableChange(m_columnName, m_oldText, s);
            }
            catch (PropertyVetoException)
            {
                //	Java swallows the veto as well.
            }
        }
    }

    /// <summary>
    /// Finds the window number of the parent container (Java <c>findWindowNo</c>).
    /// </summary>
    /// <returns>the window number, or 0 when there is no parent.</returns>
    private int FindWindowNo()
    {
        var c = Parent;
        return c is not null ? Env.GetWindowNo(c) : 0;
    }

    /// <summary>Registers an action listener — a no-op, as in Java (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => _ = listener;

    /// <summary>Key typed — empty, as in Java (Java <c>keyTyped</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyTyped(KeyPressEventArgs e) => _ = e;

    /// <summary>Key pressed — empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyPressed(KeyEventArgs e) => _ = e;

    /// <summary>
    /// Key released: Escape restores the old text, then the change is reported to the vetoable-change listeners (Java
    /// <c>keyReleased</c>).
    /// </summary>
    /// <param name="e">the key event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        //  ESC
        if (e.KeyCode == Keys.Escape && !string.Equals(GetText(), m_oldText, StringComparison.Ordinal))
        {
            log.Fine("VMemo.keyReleased - ESC");
            SetText(m_oldText);
            return;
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
    /// Sets the field for value preference (Java <c>setField</c>); the Java method only stores it.
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField) => m_mField = mField;

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public new GridField? GetField() => m_mField;

    /// <summary>
    /// Sets the column name (Java inherits <c>Component.setName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>
    /// Returns the column name (Java inherits <c>Component.getName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>
    /// Sets the font (Java <c>setFont</c>, required by <see cref="VEditor"/>). The font is forwarded to the inner text box so
    /// the visible text changes, which the ported <see cref="CTextArea"/> does for colours but not for the font.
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
    /// <see cref="ActionPerformed"/> and <see cref="KeyReleased"/> can raise the event, see the type remarks).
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
    /// Raises a vetoable change (Java's inherited <c>fireVetoableChange</c>): every listener is called with the same event and
    /// may reject the change by throwing <see cref="PropertyVetoException"/>.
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
