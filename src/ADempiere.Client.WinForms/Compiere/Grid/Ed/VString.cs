using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Single-line text editor for string columns, with the optional format mask, field length and obscuring of
/// <c>AD_Field</c>. Port of <c>org.compiere.grid.ed.VString</c> (388 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CTextField</c> and implements <c>VEditor</c> and <c>ActionListener</c>; the port keeps the ported
/// <see cref="CTextField"/> base and implements the ported <see cref="VEditor"/> (which already extends
/// <see cref="CEditor"/>), so the data-binding contract is unchanged: <see cref="SetValue(object?)"/> fills the field,
/// <see cref="GetValue"/> returns the clear text, and every change is reported to the registered vetoable-change listeners
/// with the column name as the event property. <see cref="Text"/> keeps the Java <c>setText</c>/<c>getText</c> pair — the
/// override stores the <i>obscured</i> text while the getter returns the <i>clear</i> text, exactly as Java does.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextField</c> → the ported <see cref="CTextField"/>; <c>setText(String)</c>/<c>getText()</c> →
/// <see cref="Control.Text"/> (the property override below keeps Java's obscure/clear asymmetry);
/// <c>setEditable(false)</c> → <see cref="CTextField.SetReadWrite"/><c>(false)</c> (the inverse of
/// <see cref="TextBoxBase.ReadOnly"/>); <c>setBackground(Color)</c> → <see cref="Control.BackColor"/>;
/// <c>setForeground(Color)</c> → <see cref="Control.ForeColor"/>.</item>
/// <item><c>Document</c>/<c>MDocString</c> are not ported (the ported <see cref="CTextField"/> has no document model — a
/// <see cref="TextBox"/> owns its text buffer, the substitution its own remarks record), so Java's
/// <c>setDocument(new MDocString(m_VFormat, m_fieldLength, this))</c> is not installed. The field-length half is applied
/// with <see cref="TextBoxBase.MaxLength"/> (the same character limit <c>MDocString</c> enforced); the format-mask half has
/// no WinForms counterpart and is a documented gap — the mask is still parsed and kept by <see cref="SetVFormat"/>/
/// <see cref="GetVFormat"/>.</item>
/// <item><c>setCaret(new VOvrCaret())</c> → <see cref="VOvrCaret.Install"/><c>(TextBoxBase)</c>. A WinForms text box draws
/// its own native caret and exposes no way to hide it, so the overwrite bracket is painted <i>in addition</i> to the native
/// caret (documented gap of <see cref="VOvrCaret"/>).</item>
/// <item><c>new Font("SansSerif", Font.ITALIC, size)</c> → <see cref="Font"/> built from
/// <see cref="FontFamily.GenericSansSerif"/> with <see cref="FontStyle.Italic"/> (Java's logical <c>SansSerif</c> family).</item>
/// <item><c>addKeyListener(this)</c> → the <see cref="Control.KeyUp"/> event calling <see cref="KeyReleased"/>. The ported
/// <see cref="CTextField"/> key callbacks are not virtual, so <see cref="KeyReleased"/> is declared <see langword="new"/>
/// and driven from the event, which is what Java's listener registration did.</item>
/// <item><c>addActionListener(this)</c> → the <see cref="Control.KeyDown"/> handler for <c>ENTER</c> calling
/// <see cref="ActionPerformed"/>, because a WinForms <see cref="TextBox"/> has no action event (Swing's text field fires
/// <c>actionPerformed</c> on ENTER). The listeners registered through <see cref="AddActionListener"/> are raised with it.
/// In a dialog WinForms routes ENTER/ESC to the form's <see cref="Form.AcceptButton"/>/<see cref="Form.CancelButton"/>
/// before the single-line field raises its key events, so ENTER/ESC may not reach the handlers there; every other key
/// release still reports the change, which is the path Java's per-keystroke <c>keyReleased</c> used.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>:
/// WinForms events carry neither an action command nor a source, so both become parameters. The popup items keep their
/// Java command (<see cref="ValuePreference.NAME"/>/<see cref="RecordInfo.CHANGE_LOG_COMMAND"/>); Java's
/// <c>e.getSource() == mEditor</c> test becomes the menu item's own click handler, because a
/// <see cref="CMenuItem"/> is a <see cref="ToolStripMenuItem"/>, not a <see cref="Control"/>.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; the Java inner class <c>VString_mouseAdapter</c> (a
/// <c>MouseAdapter</c>) becomes the nested <c>VString_mouseAdapter</c> subscribed to <see cref="Control.MouseClick"/>;
/// <c>SwingUtilities.isRightMouseButton(e)</c> → <c>e.Button == MouseButtons.Right</c>; <c>popupMenu.show(Component, x, y)</c>
/// → <see cref="ContextMenuStrip.Show(Control, Point)"/>.</item>
/// <item><c>CMenuItem</c> → the ported <see cref="CMenuItem"/> (a <see cref="ToolStripMenuItem"/>);
/// <c>Env.getImageIcon("Editor16.gif")</c> → a Font Awesome glyph from <see cref="AIcon"/> (the port ships no GIF
/// resources — the same substitution <see cref="ValuePreference"/> and <see cref="RecordInfo"/> use). <see cref="AIcon"/>
/// declares no editor glyph and is not modified, so the <c>fa-pen-to-square</c> code point is declared here.</item>
/// <item><c>Editor.startEditor(Container, String, String, boolean, int)</c>: the <c>Editor</c> dialog class is not ported
/// and is not re-implemented as a public type; <see cref="StartEditor"/> keeps Java's contract (frame lookup, header
/// fallback, modeless-when-no-owner rule) and shows the port-only nested <c>VStringEditorDialog</c> — a multi-line text box
/// with the OK confirm bar. Omitted Editor features (the HTML view tab, the import/export menu and the size status bar) are
/// gaps of that unported class, not of this editor.</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> (Java bean support, provided to the Java class by the
/// <c>CEditor</c> plumbing) → an explicit <see cref="List{T}"/> of <see cref="IVetoableChangeListener"/> raised through the
/// ported <see cref="PropertyChangeEvent"/>, the same idiom <c>VCheckBox</c> and <c>VNumber</c> use; a listener may still
/// reject the change with <see cref="PropertyVetoException"/>.</item>
/// <item><c>ValuePreference.addMenu</c>/<c>RecordInfo.addMenu</c> take the ported
/// <see cref="AppsAction.ActionListenerHandler"/> instead of an <c>ActionListener</c>.</item>
/// <item><c>dispose()</c> (Java nulls <c>m_mField</c>) → a <see cref="Control.Dispose(bool)"/> override that clears the same
/// field before the base disposal.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET);
/// <c>org.compiere.model.GridField.MAXDISPLAY_LENGTH</c> → <see cref="Compiere.Model.GridField.MAXDISPLAY_LENGTH"/> in the
/// <see cref="MAXDISPLAY_LENGTH"/> constant.</item>
/// <item>Java's <c>final</c> on the class is not carried over (the port's editors are subclassable).</item>
/// <item><b>Interface dispatch:</b> the class re-lists <see cref="CEditor"/> in its base list on purpose. The
/// <c>SetValue</c>/<c>GetValue</c>/<c>GetDisplay</c>/<c>GetField</c> members are declared <c>new</c> (they hide the text
/// field's own implementations); without the re-listing a cast through <see cref="CEditor"/> would keep the base class's
/// interface map and call the text-field version. Re-listing forces the compiler to map the interface onto this class's
/// members — the C# counterpart of Java's single virtual dispatch.</item>
/// </list>
/// </remarks>
public class VString : CTextField, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8487860095322876086L;

    /// <summary>Max display length - 60 (Java <c>MAXDISPLAY_LENGTH</c>, taken from <see cref="Compiere.Model.GridField"/>).</summary>
    public const int MAXDISPLAY_LENGTH = Compiere.Model.GridField.MAXDISPLAY_LENGTH;

    /// <summary>
    /// The Font Awesome <c>fa-pen-to-square</c> code point used in place of the Java <c>images/Editor16.gif</c> resource
    /// (port-only constant; <see cref="AIcon"/> declares no editor glyph and is not modified).
    /// </summary>
    private const char EditorGlyph = '\uf044';

    /// <summary>The popup-menu icon (Java <c>Env.getImageIcon("Editor16.gif")</c>).</summary>
    private static readonly Image? s_editorIcon = AIcon.GetIcon(EditorGlyph);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VString));

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VString_mouseAdapter</c> (a <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VString_mouseAdapter
    {
        /// <summary>Creates the adapter for a text editor (Java <c>VString_mouseAdapter(VString)</c>).</summary>
        /// <param name="adaptee">the text editor.</param>
        public VString_mouseAdapter(VString adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VString m_adaptee;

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
            var source = sender as Control ?? m_adaptee;
            m_adaptee.popupMenu.Show(source, e.Location);
        }
    }

    /// <summary>Popup menu with the editor, preference and record-info entries (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>Registered vetoable-change listeners (replaces Java's inherited <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces Java's inherited <c>EventListenerList</c> entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The editor popup item, or <see langword="null"/> when the column is not longer than its display (Java <c>mEditor</c>).</summary>
    private CMenuItem? mEditor;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The text last set from the value, used as the veto event's old value (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The text the editor started with, restored by ESC (Java <c>m_initialText</c>).</summary>
    private string m_initialText = string.Empty;

    /// <summary>The format mask (Java <c>m_VFormat</c>); empty when the column has none.</summary>
    private string m_VFormat;

    /// <summary>The column's field length (Java <c>m_fieldLength</c>); 0 when unknown.</summary>
    private int m_fieldLength;

    /// <summary>The obscure helper, or <see langword="null"/> when the column is not obscured (Java <c>m_obscure</c>).</summary>
    private Obscure? m_obscure;

    /// <summary>The standard font, restored when obscuring is turned off (Java <c>m_stdFont</c>).</summary>
    private Font? m_stdFont;

    /// <summary>The italic font used for obscured text (Java <c>m_obscureFont</c>).</summary>
    private Font? m_obscureFont;

    /// <summary>Creates the IDE-bean editor for a 30-character updateable field (Java <c>VString()</c>).</summary>
    public VString()
        : this("String", false, false, true, 30, 30, "", null)
    {
    }

    /// <summary>
    /// Creates a text editor for a column (Java
    /// <c>VString(String, boolean, boolean, boolean, int, int, String, String)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayLength">the display length (capped at <see cref="MAXDISPLAY_LENGTH"/>).</param>
    /// <param name="fieldLength">the column's field length, or 0.</param>
    /// <param name="VFormat">the format mask, or <see langword="null"/>.</param>
    /// <param name="ObscureType">the obscure type code, or <see langword="null"/> when the column is not obscured.</param>
    public VString(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        int displayLength, int fieldLength, string? VFormat, string? ObscureType)
        : base(displayLength > MAXDISPLAY_LENGTH ? MAXDISPLAY_LENGTH : displayLength)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        m_columnName = columnName ?? string.Empty;
        m_VFormat = VFormat ?? string.Empty;
        m_fieldLength = fieldLength;
        if (m_VFormat.Length != 0 || m_fieldLength != 0)
        {
            ApplyDocument();
        }

        if (m_VFormat.Length != 0)
        {
            //	Java: setCaret(new VOvrCaret()).
            new VOvrCaret().Install(this);
        }

        //
        SetMandatory(mandatory);
        if (!string.IsNullOrEmpty(ObscureType))
        {
            m_obscure = new Obscure(string.Empty, ObscureType);
            var stdFont = Font;
            m_stdFont = stdFont;
            m_obscureFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        }

        //	Editable
        if (isReadOnly || !isUpdateable)
        {
            //	Java: setEditable(false); setBackground(AdempierePLAF.getFieldBackground_Inactive()).
            SetReadWrite(false);
            BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        }

        //	Java: this.addKeyListener(this) / this.addActionListener(this).
        KeyDown += OnKeyDownEvent;
        KeyUp += OnKeyUpEvent;
        MouseClick += new VString_mouseAdapter(this).MouseClicked;

        //	Popup for Editor
        if (fieldLength > displayLength)
        {
            var text = Msg.GetMsg(Env.GetCtx(), "Editor");
            //	Java: new CMenuItem(text, Env.getImageIcon("Editor16.gif")).
            var icon = s_editorIcon;
            mEditor = icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
            mEditor.Click += OnEditorMenuClick;
            popupMenu.Items.Add(mEditor);
        }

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

    /// <summary>
    /// Sets the editor to a value, storing it as the clear text and as the veto event's old value (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; <see langword="null"/> becomes the empty text.</param>
    public new void SetValue(object? value)
    {
        m_oldText = value?.ToString() ?? string.Empty;
        Text = m_oldText;
        m_initialText = m_oldText;
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="Compiere.Model.GridField.PROPERTY"/> sets the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public new void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, Compiere.Model.GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>Returns the editor value: the clear text (Java <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    public new object? GetValue() => Text;

    /// <summary>Returns the displayed (possibly obscured) text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public new string GetDisplay() => base.Text;

    /// <summary>
    /// Key released: ESC restores the initial text, then the entered text is reported to the vetoable-change listeners
    /// (Java <c>keyReleased</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    public new void KeyReleased(KeyEventArgs e)
    {
        Log.Finest("Key=" + e.KeyCode + " - " + (char)e.KeyValue + " -> " + Text);
        //  ESC
        if (e.KeyCode == Keys.Escape)
        {
            Text = m_initialText;
        }

        try
        {
            FireVetoableChange(m_columnName, m_oldText, Text);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>
    /// Action listener — data binding: the value-preference and record-info commands, the editor popup and every other action
    /// reports the new text (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/> (a WinForms control has none).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/> for a popup-menu item.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        _ = source;
        if (string.Equals(actionCommand, ValuePreference.NAME, StringComparison.Ordinal))
        {
            if (MRole.GetDefault().IsShowPreference())
            {
                //	The menu entry only exists after setField, so the field is set here (Java would throw otherwise).
                ValuePreference.Start(m_mField!, GetValue());
            }

            return;
        }

        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            RecordInfo.Start(m_mField!);
            return;
        }

        //	Invoke Editor — Java: if (e.getSource() == mEditor); a ToolStripMenuItem is not a Control, so the item's click
        //	handler (OnEditorMenuClick) performs that branch (see the type remarks).
        //  Data Binding
        try
        {
            FireVetoableChange(m_columnName, m_oldText, Text);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>
    /// Sets the field and, when there is one, adds the value-preference and record-info menu entries (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_mField = mField;
        if (m_mField is not null
            && MRole.GetDefault().IsShowPreference())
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
    public new GridField? GetField() => m_mField;

    /// <summary>
    /// Sets the format mask, preserving the current text (Java <c>setVFormat</c>, feature request [1707462]).
    /// </summary>
    /// <param name="strMask">the format mask.</param>
    /// <remarks>
    /// Java also removes the text field's first caret listener here (a work-around for the overwrite caret); WinForms has no
    /// caret-listener list — the caret is native — so only the document re-installation (see the type remarks) is carried
    /// over. The current text is read before and restored after it, as Java's hengsin fix [ adempiere-Bugs-1891037 ] did.
    /// </remarks>
    public void SetVFormat(string? strMask)
    {
        m_VFormat = strMask ?? string.Empty;
        var text = Text;
        ApplyDocument();
        Text = text;
    }

    /// <summary>The format mask (Java <c>getVFormat</c>, feature request [1707462]).</summary>
    /// <returns>the mask.</returns>
    public string GetVFormat() => m_VFormat;

    /// <summary>
    /// Sets the font and derives the italic font used for obscured text (Java <c>setFont</c>).
    /// </summary>
    /// <param name="f">the font.</param>
    public void SetFont(Font f)
    {
        Font = f;
        m_stdFont = f;
        m_obscureFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
    }

    /// <summary>
    /// Sets the foreground colour (Java inherits <c>Component.setForeground</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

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
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="KeyReleased"/> and <see cref="ActionPerformed"/> can raise the event, see the type remarks).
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

    /// <summary>
    /// The text of the editor: the getter returns the <i>clear</i> text, the setter stores the <i>obscured</i> text and the
    /// obscure font/colour (Java's <c>getText</c>/<c>setText</c> overrides).
    /// </summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get
        {
            var text = base.Text;
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            //	Java: if (text.equals(m_obscure.getObscuredValue())) text = m_obscure.getClearValue().
            if (m_obscure is not null && text.Equals(m_obscure.GetObscuredValue()))
            {
                text = m_obscure.GetClearValue() ?? string.Empty;
            }

            return text;
        }
        set
        {
            if (m_obscure is not null)
            {
                base.Font = m_obscureFont ?? Font;
                base.Text = m_obscure.GetObscuredValue(value) ?? string.Empty;
                base.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
            }
            else
            {
                if (m_stdFont is not null)
                {
                    base.Font = m_stdFont;
                    base.ForeColor = AdempierePLAF.GetTextColor_Normal();
                }

                base.Text = value ?? string.Empty;
            }
        }
    }

    /// <summary>
    /// Applies Java's <c>setDocument(new MDocString(m_VFormat, m_fieldLength, this))</c>: the unported document model is
    /// replaced with the field-length limit on the text box (see the type remarks).
    /// </summary>
    private void ApplyDocument()
    {
        if (m_fieldLength > 0)
        {
            MaxLength = m_fieldLength;
        }
    }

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
    /// The editor popup click: Java's <c>e.getSource() == mEditor</c> branch — start the editor, take its text and report the
    /// change (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="sender">the menu item.</param>
    /// <param name="e">the event arguments.</param>
    private void OnEditorMenuClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        //	Java: Editor.startEditor(this, Msg.translate(Env.getCtx(), m_columnName), getText(), isEditable(), m_fieldLength).
        var s = StartEditor(this, Msg.Translate(Env.GetCtx(), m_columnName), Text, IsReadWrite(), m_fieldLength);
        Text = s ?? string.Empty;
        try
        {
            FireVetoableChange(m_columnName, m_oldText, Text);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>
    /// The text field's key-down: Java's key listener is empty here, but the Swing text field's ENTER action is what this
    /// handler carries (see the type remarks).
    /// </summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnKeyDownEvent(object? sender, KeyEventArgs e)
    {
        _ = sender;
        //	Java's CTextField.keyPressed is empty; the ENTER action is what this listener carries.
        if (e.KeyCode == Keys.Enter)
        {
            RaiseActionListeners();
            ActionPerformed(string.Empty, this);
        }
    }

    /// <summary>Forwards a key-up to <see cref="KeyReleased"/> (Java's key listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnKeyUpEvent(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyReleased(e);
    }

    /// <summary>
    /// Adapts the ported popup-menu handler to the editor's action listener (Java passed <c>this</c> as the
    /// <c>ActionListener</c>; the menu items carry their Java action command).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the menu item.</param>
    /// <param name="source">the control that raised the action (unused).</param>
    private void OnPopupMenuAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);

    /// <summary>
    /// Starts the text editor for the field value (Java <c>Editor.startEditor(Container, String, String, boolean, int)</c>).
    /// </summary>
    /// <param name="jc">the component whose window owns the editor.</param>
    /// <param name="header">the header; an empty one falls back to the translated "Editor" message.</param>
    /// <param name="text">the initial text.</param>
    /// <param name="editable">whether the text is editable.</param>
    /// <param name="maxSize">the maximum size Java showed in the status bar (unused here, see the remarks).</param>
    /// <returns>the edited text, or the initial text when the dialog was cancelled.</returns>
    private static string? StartEditor(Control? jc, string? header, string? text, bool editable, int maxSize)
    {
        //	Find frame — Java: JFrame frame = Env.getFrame(jc).
        var frame = jc?.FindForm() ?? Form.ActiveForm;
        var hdr = header;
        if (string.IsNullOrEmpty(hdr))
        {
            hdr = Msg.GetMsg(Env.GetCtx(), "Editor");
        }

        //	Java: Editor ed = new Editor(frame, hdr, text, editable, maxSize); AEnv.showCenterWindow(frame, ed).
        var editor = new VStringEditorDialog(frame, hdr, text, editable, maxSize);
        AEnv.PositionCenterScreen(editor);
        if (frame is null)
        {
            editor.ShowDialog();
        }
        else
        {
            editor.ShowDialog(frame);
        }

        var result = editor.GetText();
        editor.Dispose();
        return result;
    }

    /// <summary>
    /// Port-only substitute for the unported <c>org.compiere.grid.ed.Editor</c> dialog: a multi-line text box with the OK
    /// confirm bar. The HTML view, the import/export menu and the size status bar of the Java dialog are not reproduced (see
    /// the type remarks).
    /// </summary>
    private sealed class VStringEditorDialog : CDialog
    {
        /// <summary>The multi-line text box (Java <c>Editor.textArea</c>, a <c>CTextArea</c>).</summary>
        private readonly CTextArea m_textArea = new();

        /// <summary>The confirm bar (Java <c>Editor.confirmPanel</c>, an OK-only <c>ConfirmPanel()</c>).</summary>
        private readonly ConfirmPanel m_confirmPanel = new();

        /// <summary>The text the dialog returns (Java <c>Editor.m_text</c>).</summary>
        private string m_text;

        /// <summary>
        /// Creates the editor dialog (Java <c>Editor(Frame, String, String, boolean, int)</c>); it is modal when it has an
        /// owner, exactly as Java's <c>super(frame, header, frame != null)</c>.
        /// </summary>
        /// <param name="owner">the owner window, or <see langword="null"/>.</param>
        /// <param name="header">the dialog title.</param>
        /// <param name="text">the initial text, or <see langword="null"/>.</param>
        /// <param name="editable">whether the text is editable.</param>
        /// <param name="maxSize">the maximum size shown by Java's status bar (not reproduced).</param>
        public VStringEditorDialog(Form? owner, string? header, string? text, bool editable, int maxSize)
            : base(owner, header, owner is not null)
        {
            _ = maxSize;
            m_text = text ?? string.Empty;
            m_textArea.SetText(m_text);
            m_textArea.SetEditable(editable);
            m_textArea.BackColor = editable
                ? AdempierePLAF.GetFieldBackground_Normal()
                : AdempierePLAF.GetFieldBackground_Inactive();
            m_textArea.Dock = DockStyle.Fill;
            m_confirmPanel.Dock = DockStyle.Bottom;
            m_confirmPanel.AddActionListener(OnConfirmAction);
            m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
            Controls.Add(m_textArea);
            Controls.Add(m_confirmPanel);
            ClientSize = new Size(300, 300);
        }

        /// <summary>The edited text (Java <c>Editor.getText</c>).</summary>
        /// <returns>the text the dialog returns; the initial text until OK is pressed.</returns>
        public string GetText() => m_text;

        /// <summary>
        /// Handles the confirm bar: OK takes the text over (Java <c>Editor.actionPerformed</c>).
        /// </summary>
        /// <param name="actionCommand">the Java action command.</param>
        /// <param name="source">the control that raised the action.</param>
        private void OnConfirmAction(string actionCommand, Control? source)
        {
            _ = source;
            if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
            {
                m_text = m_textArea.GetText();
            }

            DialogResult = DialogResult.OK;
        }
    }
}
