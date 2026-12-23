using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Long text (<c>CBLOB</c>) editor: a rich text pane whose "Editor" popup opens the HTML/large text editor and whose
/// changes are reported on focus loss. Port of <c>org.compiere.grid.ed.VTextLong</c> (282 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CTextPane</c> (a <c>JScrollPane</c> around a <c>JTextPane</c> whose content type is
/// <c>text/html</c>) and implements <c>VEditor</c>, <c>KeyListener</c>, <c>ActionListener</c> and <c>FocusListener</c>;
/// the port extends the ported <see cref="CTextPane"/> and implements <see cref="VEditor"/>. <b>VTextLong does not derive
/// from <see cref="VText"/> in the Java source</b> — it derives from <c>CTextPane</c> while <c>VText</c> derives from
/// <c>CTextArea</c> — so it cannot derive from <see cref="VText"/> here either; the two classes share behaviour through
/// the ported controls and through <c>VText.EditorDialog</c> instead. The listener interfaces become handlers on the inner
/// rich text control.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>VEditor</c> extends <c>CEditor</c> in Java. The ported <see cref="CTextPane"/> declares <c>CEditor</c> with
/// no-op listener members (a documented gap of that class: Java's <c>JComponent</c> owns the real
/// <c>VetoableChangeSupport</c>), so <see cref="CEditor"/> is listed explicitly on this class to <i>re-implement</i> it.
/// Without that, interface dispatch would bind to the base class members instead of the real ones declared here — C#
/// inherits an interface map from the base class unless the interface is re-listed.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → <see cref="CMenuItem"/>;
/// <c>popupMenu.show(Component, x, y)</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/>; the Java
/// <c>MouseAdapter</c> subclass <c>VTextLong_mouseAdapter</c> becomes the nested adapter subscribed to the inner rich text
/// control's <see cref="Control.MouseClick"/>, with <c>SwingUtilities.isRightMouseButton(e)</c> →
/// <c>e.Button == MouseButtons.Right</c>.</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c>: the ported <see cref="Compiere.Swing.LookAndFeel"/>
/// has no <c>InstallBorder</c>, so the field border is installed through the same border mechanism
/// <see cref="VEditor.SetBorder"/> uses (a one-pixel <see cref="BorderFactory.CreateLineBorder(Color)"/> painted by
/// <see cref="BorderSupport"/>).</item>
/// <item><c>setPreferredSize(new Dimension(500, 80))</c> → <see cref="Control.MinimumSize"/> (the port's documented
/// substitute for a preferred size, the same one <c>RecordInfo</c> uses); <c>setName</c>/<c>getName</c> →
/// <see cref="Control.Name"/>.</item>
/// <item><c>setBackground(Color)</c>/<c>setForeground(Color)</c> → the <see cref="Control.BackColor"/>/
/// <see cref="Control.ForeColor"/> properties (the ported <see cref="CTextPane"/> forwards them to the inner pane);
/// <c>setForeground</c> is also exposed as <see cref="SetForeground"/> for <see cref="VEditor"/>.</item>
/// <item><c>addKeyListener(this)</c>: <see cref="CTextPane.AddKeyListener"/> registers <c>KeyDown</c> only, while Java's
/// <c>keyTyped</c>/<c>keyPressed</c> are empty and only <c>keyReleased</c> has behaviour, so <see cref="Control.KeyUp"/>
/// is subscribed on the inner pane directly.</item>
/// <item><c>addFocusListener(this)</c>: <see cref="CTextPane.AddFocusListener"/> registers <c>GotFocus</c> only, while
/// Java's <c>focusGained</c> is empty and <c>focusLost</c> has the behaviour, so <see cref="Control.LostFocus"/> is
/// subscribed on the inner pane directly (and <c>GotFocus</c> through the ported helper for parity).</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>. A WinForms event carries
/// neither an action command nor the clicked item, so the command (the change-log menu item's
/// <see cref="RecordInfo.CHANGE_LOG_COMMAND"/>) and the source (the editor menu item) are explicit parameters.</item>
/// <item><c>Env.getImageIcon(...)</c> has no port: the menu item is created without an icon (the same fallback
/// <see cref="RecordInfo.AddMenu"/> uses when the icon font is unavailable).</item>
/// <item><c>HTMLEditor</c> (the dialog behind <see cref="StartEditor"/>) is not ported. Its formatting toolbar, menu bar,
/// HTML actions and HTML scroll pane are therefore not reproduced; the modal editor contract callers depend on (find the
/// owner frame, edit the text, return the edited text, flag an oversize value) is provided by <c>VText.EditorDialog</c>,
/// the local stand-in for the unported <c>org.compiere.grid.ed.Editor</c>/<c>HTMLEditor</c> dialogs.</item>
/// <item><c>Env.getFrame(Container)</c> has no port: the owner form is found with <see cref="Control.FindForm"/> (see
/// <c>VText.EditorDialog.FindFrame</c>).</item>
/// <item><c>fireVetoableChange(propertyName, oldValue, newValue)</c> (Java's <c>JComponent</c> bean support) has no port:
/// the listeners are kept in an explicit list (see <see cref="AddVetoableChangeListener"/>) and raised through
/// <see cref="PropertyChangeEvent"/>; <see cref="PropertyVetoException"/> is caught exactly where Java catches it.</item>
/// <item><c>Document</c>/<c>StyledDocument</c>: <c>CTextPane</c>'s content model has no WinForms counterpart; text is
/// plain text through the ported control, and the HTML is not rendered (the documented gap of <see cref="CTextPane"/>).</item>
/// <item><c>dispose()</c> is an empty override in Java; the inherited <see cref="Control.Dispose()"/> already implements
/// the <see cref="VEditor"/> member and is not shadowed with a no-op.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (no Java serialization in .NET); it is declared
/// <see langword="new"/> because the ported <see cref="CTextPane"/> already carries its own constant.</item>
/// <item>Java's nullable <c>String</c> members (column name, texts, values) are nullable here; Java would throw on a
/// <see langword="null"/> column name, the port stores the empty string.</item>
/// </list>
/// </remarks>
public class VTextLong : CTextPane, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 6484690202241390248L;

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VTextLong_mouseAdapter</c>.
    /// </summary>
    private sealed class VTextLong_mouseAdapter
    {
        /// <summary>Creates the adapter for a long text editor (Java <c>VTextLong_mouseAdapter(VTextLong)</c>).</summary>
        /// <param name="adaptee">the long text editor.</param>
        public VTextLong_mouseAdapter(VTextLong adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>adaptee</c>).</summary>
        private readonly VTextLong m_adaptee;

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
    /// Factory: opens the (modal) long text editor for the given container (Java
    /// <c>startEditor(Container, String, String, boolean)</c>).
    /// </summary>
    /// <param name="jc">the control whose parent frame owns the dialog (Java <c>Container</c>).</param>
    /// <param name="header">the dialog title; empty means the "Editor" message.</param>
    /// <param name="text">the initial text.</param>
    /// <param name="editable">whether the text can be edited.</param>
    /// <returns>the edited text.</returns>
    /// <remarks>
    /// Java instantiates the unported <c>HTMLEditor</c> and returns <c>getHtmlText()</c>; the port uses the local modal
    /// text editor that stands in for the unported <c>Editor</c>/<c>HTMLEditor</c> dialogs (see the type remarks), with
    /// no maximum size (Java passed none).
    /// </remarks>
    public static string StartEditor(Control? jc, string? header, string? text, bool editable)
    {
        //	Java: JFrame frame = Env.getFrame(jc).
        var frame = VText.EditorDialog.FindFrame(jc);
        //	Java: HTMLEditor ed = new HTMLEditor(frame, header, text, editable); String s = ed.getHtmlText().
        return VText.EditorDialog.StartEditor(frame, header, text, editable, 0);
    }

    /// <summary>
    /// Creates the editor (Java <c>VTextLong(String, boolean, boolean, boolean, int, int)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayLength">the displayed length (unused, as in Java).</param>
    /// <param name="fieldLength">the maximum length of the value (unused, as in Java).</param>
    public VTextLong(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable, int displayLength,
        int fieldLength)
        : base()
    {
        _ = displayLength;
        _ = fieldLength;
        //	Java: super.setName(columnName).
        SetName(columnName);

        //	Java: LookAndFeel.installBorder(this, "TextField.border") — no port counterpart (see the type remarks).
        BorderSupport.Attach(this, () => m_border);
        SetBorder(BorderFactory.CreateLineBorder(SystemColors.ControlDark));
        //	Java: setPreferredSize(new Dimension(500, 80)).
        MinimumSize = new Size(500, 80);

        //  Create Editor
        SetForeground(global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal());
        //	Java: setBackground(AdempierePLAF.getFieldBackground_Normal()).
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();

        SetMandatory(mandatory);
        m_columnName = columnName ?? string.Empty;

        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }

        //	Java: addKeyListener(this) — only keyReleased has behaviour (see the type remarks).
        GetTextPane().KeyUp += OnKeyReleased;
        //	Java: addFocusListener(this) — focusGained is empty; only focusLost has behaviour.
        AddFocusListener(OnFocusGained);
        GetTextPane().LostFocus += OnFocusLost;

        //	Popup
        AddMouseListener(new VTextLong_mouseAdapter(this).MouseClicked);
        menuEditor = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Editor"));
        //	Java: menuEditor.addActionListener(this) — the click is reported as the action source.
        menuEditor.Click += (_, _) => ActionPerformed(null, null);
        popupMenu.Items.Add(menuEditor);
    }

    /// <summary>Popup menu with the editor and record-info entries (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The "Editor" menu item (Java <c>menuEditor</c>).</summary>
    private readonly CMenuItem menuEditor;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The text the value was last set to (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The text the value was initialised with, restored by Escape (Java <c>m_initialText</c>).</summary>
    private string m_initialText = string.Empty;

    /// <summary>Whether a value is being set from the model (Java <c>m_setting</c>, volatile there and here).</summary>
    private volatile bool m_setting;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>The border (Java's inherited <c>JComponent.border</c>, required by <see cref="VEditor.SetBorder"/>).</summary>
    private Border? m_border;

    /// <summary>
    /// Registered vetoable-change listeners (the port replacement for Java's inherited
    /// <c>VetoableChangeSupport</c>, see the type remarks).
    /// </summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VTextLong));

    /// <summary>
    /// Sets the value, keeps the old/initial texts and moves the caret to the top (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; <see langword="null"/> becomes the empty string.</param>
    public new void SetValue(object? value)
    {
        m_oldText = value?.ToString() ?? string.Empty;
        if (m_setting)
        {
            return;
        }

        base.SetValue(m_oldText);
        m_initialText = m_oldText;
        //	Always position Top
        SetCaretPosition(0);
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> sets the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public new void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>
    /// Action listener: the editor menu item opens the long text editor and reports the result as a vetoable change; the
    /// change-log command opens the record info (Java <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>. Java compared it with
    /// <c>menuEditor</c>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        log.Finest("VTestLong.actionPerformed - " + actionCommand);
        if (ReferenceEquals(source, menuEditor))
        {
            menuEditor.Enabled = false;
            //	Java: VTextLong.startEditor(this, Msg.translate(ctx, m_columnName), getText(), isEditable()).
            var text = StartEditor(this, Msg.Translate(Env.GetCtx(), m_columnName), GetText(), IsEditable());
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

    /// <summary>Registers an action listener — a no-op, as in Java (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => _ = listener;

    /// <summary>
    /// Key-released handler: Escape restores the initial text (Java <c>keyReleased</c>; unlike <see cref="VText"/> this
    /// does not report a vetoable change).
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
    }

    /// <summary>Focus-gained handler — empty, as in Java (Java <c>focusGained</c>).</summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event arguments.</param>
    private void OnFocusGained(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
    }

    /// <summary>
    /// Focus-lost handler: reports the text as a vetoable change unless the value is being set from the model (Java
    /// <c>focusLost</c>).
    /// </summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event arguments.</param>
    private void OnFocusLost(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        m_setting = true;
        try
        {
            FireVetoableChange(m_columnName, m_oldText, GetText());
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
        finally
        {
            m_setting = false;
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
    /// Sets the font (Java <c>setFont</c>, required by <see cref="VEditor"/>). The font is forwarded to the inner rich text
    /// control so the visible text changes, which the ported <see cref="CTextPane"/> does for colours but not for the
    /// font.
    /// </summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font)
    {
        Font = font;
        GetTextPane().Font = font;
    }

    /// <summary>Sets the foreground colour (Java <c>setForeground</c>, required by <see cref="VEditor"/>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="ActionPerformed"/> and the focus handler can raise the event, see the type remarks).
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
}
