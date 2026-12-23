using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Data-binding password editor: a masked field for encrypted columns that reports entered values through vetoable changes.
/// Port of <c>org.compiere.grid.ed.VPassword</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPassword</c> (a <c>JPasswordField</c> that already implements <c>CEditor</c>) and implements
/// <c>VEditor</c>, <c>KeyListener</c>, <c>ActionListener</c> and <c>FocusListener</c>. The port extends the ported
/// <see cref="CPassword"/> and implements the ported <see cref="VEditor"/> (which already extends <see cref="CEditor"/>),
/// so the data-binding contract is unchanged: <see cref="SetValue"/> fills the field, <see cref="GetValue"/> returns the
/// clear text, and every change is reported to the registered vetoable-change listeners with the column name as the event
/// property.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPasswordField</c> → the ported <see cref="CPassword"/> (a <see cref="TextBox"/> with the <c>'*'</c> echo
/// character); <c>getPassword()</c> → <see cref="Control.Text"/> (WinForms returns the real text — the substitution
/// <see cref="CPassword"/> records); <c>setEditable(false)</c> → <see cref="CPassword.SetReadWrite"/><c>(false)</c> (the
/// inverse of <see cref="TextBoxBase.ReadOnly"/>); <c>setBackground(Color)</c> → <see cref="Control.BackColor"/>;
/// <c>setForeground(Color)</c> → <see cref="Control.ForeColor"/>.</item>
/// <item><c>setDocument(new MDocString(m_VFormat, m_fieldLength, this))</c> → a <see cref="MDocString"/> instance whose
/// <see cref="MDocString.InsertString"/> (typed characters, <see cref="Control.KeyPress"/>),
/// <see cref="MDocString.Remove"/> (<c>Back</c>/<c>Delete</c>, <see cref="Control.KeyDown"/>) and
/// <see cref="MDocString.CaretUpdate"/> (caret, <see cref="Control.KeyUp"/>) are driven from the field's key events — the
/// port's replacement for a document model, documented in <see cref="MDocString"/> and the same substitution
/// <c>MDocNumber</c>/<c>MDocTime</c> record. The mask is therefore applied to typed input exactly as Java's document did;
/// text assigned programmatically (Java's document also saw it) is <b>not</b> re-masked — the documented gap of the
/// document-model substitution.</item>
/// <item><c>setCaret(new VOvrCaret())</c> → <see cref="VOvrCaret.Install"/><c>(TextBoxBase)</c>. Java installs it only when
/// the field has a format, and the port keeps that condition; a WinForms text box draws its own native caret and cannot
/// hide it, so the overwrite bracket is painted <i>in addition</i> to the native caret (the documented gap of
/// <see cref="VOvrCaret"/>).</item>
/// <item><c>addKeyListener(this)</c> → the <see cref="Control.KeyUp"/> event calling <see cref="KeyReleased"/> (the port's
/// idiom from <c>VString</c>); <see cref="KeyPressed"/> and <see cref="KeyTyped"/> are declared because Java implements the
/// interface, but their bodies are empty in Java as well, so no event calls them.</item>
/// <item><c>addActionListener(this)</c> → the <see cref="Control.KeyDown"/> handler for <c>ENTER</c> calling
/// <see cref="ActionPerformed"/>, because a WinForms <see cref="TextBox"/> has no action event (Swing's text field fires
/// <c>actionPerformed</c> on ENTER). The listeners registered through <see cref="AddActionListener"/> are raised with it.
/// In a dialog WinForms routes ENTER/ESC to the form's <see cref="Form.AcceptButton"/>/<see cref="Form.CancelButton"/>
/// before the single-line field raises its key events, so ENTER may be taken by the form — the same caveat
/// <c>VString</c> records.</item>
/// <item><c>addFocusListener(this)</c> → <see cref="Control.Enter"/>/<see cref="Control.Leave"/> calling
/// <see cref="FocusGained"/>/<see cref="FocusLost"/>. There is no WinForms <c>FocusEvent</c>, so both take
/// <see cref="EventArgs"/> (the same substitution <c>VLookup</c> documents).</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> (Java bean support, provided to the Java class by the
/// <c>JComponent</c> plumbing) → an explicit <see cref="List{T}"/> of <see cref="IVetoableChangeListener"/> raised through
/// the ported <see cref="PropertyChangeEvent"/>, the idiom <c>VString</c>/<c>VColor</c> use; a listener may still reject
/// the change with <see cref="PropertyVetoException"/> (Java swallows it in the three call sites as well).</item>
/// <item><c>dispose()</c> (Java nulls <c>m_mField</c>) → a <see cref="Control.Dispose(bool)"/> override that clears the same
/// field before the base disposal.</item>
/// <item><c>setBorder</c>/<c>setFont</c>/<c>setForeground</c>/<c>setName</c>/<c>getName</c> are the Java <c>JComponent</c>
/// members required by <see cref="VEditor"/>; the ported <see cref="CPassword"/> does not declare the first three, so this
/// class implements them over the WinForms <see cref="Control.Name"/>/<see cref="Control.Font"/>/
/// <see cref="Control.ForeColor"/> properties (and <c>BorderSupport</c> for the border, as the other ported fields do).</item>
/// <item><b>Interface dispatch:</b> the class re-lists <see cref="CEditor"/> in its base list on purpose. The
/// <c>SetValue</c>/<c>GetValue</c>/<c>GetDisplay</c>/<c>GetField</c>/<c>PropertyChange</c> members are declared <c>new</c>
/// (they hide the password field's own implementations); without the re-listing a cast through <see cref="CEditor"/> would
/// keep <see cref="CPassword"/>'s interface map and call the field version. Re-listing forces the compiler to map the
/// interface onto this class's members — the C# counterpart of Java's single virtual dispatch (the precedent is
/// <c>VString</c>/<c>VColor</c>).</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET); Java's
/// <c>final</c> class is not carried over (the port's editors are subclassable).</item>
/// </list>
/// </remarks>
public class VPassword : CPassword, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 1659042515884579907L;

    /// <summary>Logger (Java's class has none; added for the document-model substitution's diagnostics).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VPassword));

    /// <summary>The field this editor shows (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The text last set from the value, used as the veto event's old value (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The format mask (Java <c>m_VFormat</c>); empty when the column has none.</summary>
    private readonly string m_VFormat;

    /// <summary>The column's field length (Java <c>m_fieldLength</c>).</summary>
    private readonly int m_fieldLength;

    /// <summary>Guards <see cref="SetValue"/> from re-entering while a focus-lost change is being fired (Java
    /// <c>volatile boolean m_setting</c>).</summary>
    private volatile bool m_setting;

    /// <summary>The port's replacement for Java's <c>MDocString</c> document, or <see langword="null"/> when the field has
    /// neither a format nor a field length (Java installed no document then either).</summary>
    private readonly MDocString? m_document;

    /// <summary>Registered vetoable-change listeners (replaces Java's inherited <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces Java's inherited <c>EventListenerList</c> entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The border, or <see langword="null"/> (port-only storage for the <see cref="VEditor.SetBorder"/> contract).</summary>
    private Border? m_border;

    /// <summary>Creates the IDE-bean editor for a 30-character updateable field (Java <c>VPassword()</c>).</summary>
    public VPassword()
        : this("Password", false, false, true, 30, 30, "")
    {
    }

    /// <summary>
    /// Creates a password editor for an encrypted column (Java
    /// <c>VPassword(String, boolean, boolean, boolean, int, int, String)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayLength">the display length (capped at <see cref="VString.MAXDISPLAY_LENGTH"/>).</param>
    /// <param name="fieldLength">the column's field length, or 0.</param>
    /// <param name="VFormat">the format mask, or <see langword="null"/>.</param>
    public VPassword(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        int displayLength, int fieldLength, string? VFormat)
        : base(displayLength > VString.MAXDISPLAY_LENGTH ? VString.MAXDISPLAY_LENGTH : displayLength)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        m_columnName = columnName ?? string.Empty;
        m_VFormat = VFormat ?? string.Empty;
        m_fieldLength = fieldLength;

        //	Java: if (m_VFormat.length() != 0 || m_fieldLength != 0) setDocument(new MDocString(m_VFormat, m_fieldLength, this)).
        if (m_VFormat.Length != 0 || m_fieldLength != 0)
        {
            m_document = new MDocString(m_VFormat, m_fieldLength, this);
            //	The document model has no WinForms counterpart, so its hooks are driven from the field's key events.
            KeyPress += OnDocumentKeyPress;
            KeyDown += OnDocumentKeyDown;
            KeyUp += OnDocumentKeyUp;
        }

        if (m_VFormat.Length != 0)
        {
            //	Java: setCaret(new VOvrCaret()).
            new VOvrCaret().Install(this);
        }

        //
        SetMandatory(mandatory);

        //	Editable.
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
            BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        }

        //	Java: this.addKeyListener(this); this.addFocusListener(this); this.addActionListener(this).
        KeyUp += OnKeyUpEvent;
        KeyDown += OnActionKeyDownEvent;
        Enter += OnEnterEvent;
        Leave += OnLeaveEvent;

        SetForeground(AdempierePLAF.GetTextColor_Normal());
        BackColor = AdempierePLAF.GetFieldBackground_Normal();
    }

    /// <summary>
    /// Disposes the editor and clears the field Java's <c>dispose()</c> nulls (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Control.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_mField = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>The format mask (Java <c>m_VFormat</c>).</summary>
    public string VFormat => m_VFormat;

    /// <summary>The column's field length (Java <c>m_fieldLength</c>).</summary>
    public int FieldLength => m_fieldLength;

    /// <summary>The port's document-model replacement, or <see langword="null"/> (see the type remarks).</summary>
    public MDocString? Document => m_document;

    /// <summary>
    /// Sets the editor to a value, storing it as the veto event's old value and writing it into the field unless a
    /// focus-lost change is being fired (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; <see langword="null"/> becomes the empty text.</param>
    public new void SetValue(object? value)
    {
        m_oldText = value?.ToString() ?? string.Empty;
        if (!m_setting)
        {
            Text = m_oldText;
        }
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

    /// <summary>Returns the editor value: the clear text (Java <c>getValue</c> returns
    /// <c>String.valueOf(getPassword())</c>).</summary>
    /// <returns>the value.</returns>
    public new object? GetValue() => Text;

    /// <summary>Returns the displayed value: the clear text, as in Java (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public new string GetDisplay() => Text;

    /// <summary>Key typed — empty, as in Java (Java <c>keyTyped</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyTyped(KeyPressEventArgs e)
    {
        _ = e;
    }

    /// <summary>Key pressed — empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>Key released — empty, as in Java (Java <c>keyReleased</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>
    /// Data binding — the new text is fired as a vetoable change when ENTER is pressed or the field's action fires (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    public void ActionPerformed()
    {
        var newText = Text;
        //  Data Binding
        try
        {
            FireVetoableChange(m_columnName, m_oldText, newText);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>
    /// Sets the field (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField) => m_mField = mField;

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public new GridField? GetField() => m_mField;

    /// <summary>Focus gained — empty, as in Java (Java <c>focusGained</c>).</summary>
    /// <param name="e">the event.</param>
    public void FocusGained(EventArgs e)
    {
        _ = e;
    }

    /// <summary>
    /// Focus lost — the new text is fired as a vetoable change with the <see cref="m_setting"/> guard set (Java
    /// <c>focusLost</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    public void FocusLost(EventArgs e)
    {
        _ = e;
        var newText = Text;
        m_setting = true;
        try
        {
            FireVetoableChange(m_columnName, m_oldText, newText);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }

        m_setting = false;
    }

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
    /// Sets the border; its insets become the field padding (Java inherits <c>JComponent.setBorder</c>; required by
    /// <see cref="VEditor"/>).
    /// </summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public void SetBorder(Border? border)
    {
        m_border = border;
        BorderSupport.Apply(this, border);
    }

    /// <summary>The border, or <see langword="null"/> (Java inherits <c>JComponent.getBorder</c>).</summary>
    /// <returns>the border.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>
    /// Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>
    /// Sets the foreground colour (Java <c>setForeground</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="ActionPerformed"/> and <see cref="FocusLost"/> can raise the event, see the type remarks).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public new void AddVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>Registers an action listener (Java <c>addActionListener</c>; raised on ENTER, see the type remarks).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>Removes an action listener (Java inherits <c>JTextField.removeActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveActionListener(EventHandler listener) => m_actionListeners.Remove(listener);

    /// <summary>Registers a value-change listener (Java inherits the <c>CPassword</c> no-op).</summary>
    /// <param name="listener">the listener.</param>
    public new void AddValueChangeListener(ValueChangeListener listener) => base.AddValueChangeListener(listener);

    /// <summary>
    /// Raises the action event to the registered listeners (Java's <c>fireActionPerformed</c>, reached through the text
    /// field's ENTER action).
    /// </summary>
    private void RaiseActionListeners()
    {
        for (var index = m_actionListeners.Count - 1; index >= 0; index--)
        {
            m_actionListeners[index](this, EventArgs.Empty);
        }
    }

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

    /// <summary>
    /// Applies a typed character through the port's document-model replacement (the <see cref="MDocString"/> hook for Java's
    /// <c>insertString</c>).
    /// </summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the key-press event.</param>
    private void OnDocumentKeyPress(object? sender, KeyPressEventArgs e)
    {
        _ = sender;
        if (m_document is null || e.Handled || char.IsControl(e.KeyChar))
        {
            return;
        }

        e.Handled = true;
        var caret = SelectionStart;
        var result = m_document.InsertString(Text, caret, e.KeyChar.ToString(), out var text, out var caretPosition);
        Log.Finest("KeyPress " + e.KeyChar + " -> " + result + ", text=" + text + ", caret=" + caretPosition);
        ApplyEdit(text, caretPosition);
    }

    /// <summary>
    /// Applies <c>Back</c>/<c>Delete</c> through the port's document-model replacement (the <see cref="MDocString"/> hook for
    /// Java's <c>remove</c>).
    /// </summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the key event.</param>
    private void OnDocumentKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (m_document is null)
        {
            return;
        }

        int offset;
        int length;
        if (e.KeyCode == Keys.Back)
        {
            length = Math.Max(1, SelectionLength);
            offset = SelectionLength == 0 ? Math.Max(0, SelectionStart - 1) : SelectionStart;
        }
        else if (e.KeyCode == Keys.Delete)
        {
            length = Math.Max(1, SelectionLength);
            offset = SelectionStart;
        }
        else
        {
            return;
        }

        e.SuppressKeyPress = true;
        m_document.Remove(Text, offset, length, out var text, out var caretPosition);
        Log.Finest("KeyDown " + e.KeyCode + " -> text=" + text + ", caret=" + caretPosition);
        ApplyEdit(text, caretPosition);
    }

    /// <summary>
    /// Keeps the caret off the mask's fixed characters (the <see cref="MDocString"/> hook for Java's <c>caretUpdate</c>).
    /// </summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the key event.</param>
    private void OnDocumentKeyUp(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (m_document is null)
        {
            return;
        }

        var dot = SelectionStart;
        var mark = SelectionStart + SelectionLength;
        var caretPosition = m_document.CaretUpdate(Text, dot, mark);
        if (caretPosition >= 0)
        {
            SelectionStart = Math.Clamp(caretPosition, 0, Text.Length);
            SelectionLength = 0;
        }
    }

    /// <summary>
    /// Writes the text and caret a document hook produced back into the field.
    /// </summary>
    /// <param name="text">the resulting text, or <see langword="null"/>.</param>
    /// <param name="caretPosition">the caret position, or <b>-1</b> to leave it alone.</param>
    private void ApplyEdit(string? text, int caretPosition)
    {
        if (text is not null && !string.Equals(text, Text, StringComparison.Ordinal))
        {
            Text = text;
        }

        if (caretPosition >= 0)
        {
            SelectionStart = Math.Clamp(caretPosition, 0, Text.Length);
            SelectionLength = 0;
        }
    }

    /// <summary>Forwards a key-up to <see cref="KeyReleased"/> (Java's key-listener registration).</summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the event.</param>
    private void OnKeyUpEvent(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyReleased(e);
    }

    /// <summary>Carries Java's ENTER action: raises the action listeners and binds the value.</summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the event.</param>
    private void OnActionKeyDownEvent(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.KeyCode == Keys.Enter)
        {
            RaiseActionListeners();
            ActionPerformed();
        }
    }

    /// <summary>Forwards focus gained (Java's focus-listener registration).</summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the event.</param>
    private void OnEnterEvent(object? sender, EventArgs e)
    {
        _ = sender;
        FocusGained(e);
    }

    /// <summary>Forwards focus lost (Java's focus-listener registration).</summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the event.</param>
    private void OnLeaveEvent(object? sender, EventArgs e)
    {
        _ = sender;
        FocusLost(e);
    }
}
