using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Check-box control used as a single-row field editor and as a table-cell editor. Port of
/// <c>org.compiere.grid.ed.VCheckBox</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CCheckBox</c> and implements <c>VEditor</c> and <c>ActionListener</c>; the port subclasses the
/// ported <see cref="CCheckBox"/> and implements the ported <see cref="VEditor"/>, which already extends
/// <see cref="CEditor"/>, so the whole editor contract (<see cref="CEditor.SetValue"/>, <see cref="CEditor.GetValue"/>,
/// <see cref="CEditor.GetDisplay"/>, <see cref="CEditor.SetReadWrite"/>, <see cref="CEditor.IsReadWrite"/>,
/// <see cref="CEditor.SetMandatory"/>, <see cref="CEditor.IsMandatory"/>, <see cref="CEditor.SetBackground(bool)"/>,
/// <see cref="CEditor.AddVetoableChangeListener"/>, <see cref="CEditor.AddValueChangeListener"/>,
/// <see cref="CEditor.PropertyChange"/>, <see cref="CEditor.GetField"/>) is provided here.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JCheckBox</c> → the ported <see cref="CCheckBox"/>; <c>isSelected</c>/<c>setSelected</c> →
/// <see cref="CheckBox.Checked"/>.</item>
/// <item><c>VEditor</c> → the ported <see cref="VEditor"/>; because Java's <c>VEditor</c> extends <c>CEditor</c>, listing it
/// also satisfies <see cref="CEditor"/>. The members Java inherits from <c>JComponent</c> and that <see cref="VEditor"/>
/// declares are mapped as follows: <c>getName</c>/<c>setName</c> → <see cref="Control.Name"/>; <c>setFont</c> →
/// <see cref="Control.Font"/>; <c>setForeground</c> → <see cref="Control.ForeColor"/>; <c>setBorder</c> → a stored
/// <see cref="Border"/> painted through <see cref="BorderSupport"/> (the same idiom as <see cref="CTextField"/> and
/// <see cref="CCheckBox"/>); <c>addActionListener</c> → the <see cref="Control.Click"/> event.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <c>ActionPerformed(string)</c>. WinForms controls
/// carry no action command, so the command is a parameter; the popup-menu item passes
/// <see cref="RecordInfo.CHANGE_LOG_COMMAND"/> (as Java's <c>CMenuItem.setActionCommand</c> did) and a click on the box
/// itself passes the empty command (Java's default action command is the button text, which never equalled the change-log
/// command either). <c>this.addActionListener(this)</c> → the control's own <see cref="Control.Click"/> handler.</item>
/// <item><c>dispose()</c> is an empty override in Java; the inherited <see cref="Control.Dispose()"/> already implements the
/// <see cref="VEditor"/> member and is not shadowed with a no-op, so the observable effect matches (see
/// <c>VChart</c>, which documents the same substitution).</item>
/// <item><c>setEditable</c>/<c>isEditable</c> → <see cref="CCheckBox.SetReadWrite"/>/<see cref="CCheckBox.IsReadWrite"/>
/// through the base class, exactly as Java delegates to <c>super.setReadWrite</c>/<c>super.isReadWrite</c>.</item>
/// <item><c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="ButtonBase.TextAlign"/> =
/// <see cref="ContentAlignment.MiddleCenter"/>.</item>
/// <item><c>setToolTipText(description)</c> → the <see cref="ToolTipText"/> property: a <see cref="Control"/> has no tooltip
/// of its own (WinForms shows tooltips through a <see cref="ToolTip"/> provider), the same policy the ported
/// <see cref="CButton"/> follows.</item>
/// <item><c>JPopupMenu popupMenu</c> → <see cref="ContextMenuStrip"/>; the Java <c>MouseAdapter</c> subclass
/// <c>VCheckBox_mouseAdapter</c> becomes the nested <c>VCheckBox_mouseAdapter</c> that is subscribed to
/// <see cref="Control.MouseClick"/>, <c>SwingUtilities.isRightMouseButton(e)</c> → <c>e.Button == MouseButtons.Right</c>,
/// and <c>popupMenu.show(Component, x, y)</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/>.</item>
/// <item><c>RecordInfo.addMenu(this, popupMenu)</c>: Java's <c>ActionListener</c> becomes the ported
/// <see cref="AppsAction.ActionListenerHandler"/> (the delegate <see cref="RecordInfo.AddMenu"/> takes); the item click
/// invokes <c>ActionPerformed(string)</c> with <see cref="RecordInfo.CHANGE_LOG_COMMAND"/>.</item>
/// <item><c>fireVetoableChange(propertyName, null, value)</c> is inherited from Java's bean support
/// (<c>VetoableChangeSupport</c>); the port has no such class, so the listeners are kept in an explicit list and the event
/// is raised through <see cref="PropertyChangeEvent"/> exactly as Java's <c>PropertyVetoException</c> contract requires.</item>
/// <item><c>setBackground()</c> (Java's no-argument override, a no-op) is kept as an overload next to the inherited
/// <see cref="CEditor.SetBackground(bool)"/>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET); it is declared
/// <see langword="new"/> because the ported <see cref="CCheckBox"/> already carries its own constant.</item>
/// <item><c>m_savedMnemonic</c> is a plain field, because Java keeps the <c>CLabel</c>-style saved mnemonic here and never
/// uses WinForms' <see cref="CCheckBox.Mnemonic"/>.</item>
/// <item><b>Interface dispatch:</b> the class re-lists <see cref="CEditor"/> in its base list on purpose. The
/// <c>SetValue</c>/<c>GetValue</c>/<c>GetDisplay</c>/<c>GetField</c> members are declared <c>new</c> (they hide the check
/// box's own implementations); without the re-listing a cast through <see cref="CEditor"/> would keep the base class's
/// interface map and call the check-box version. Re-listing forces the compiler to map the interface onto this class's
/// members — the C# counterpart of Java's single virtual dispatch.</item>
/// </list>
/// </remarks>
public class VCheckBox : CCheckBox, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -9199643773556184995L;

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VCheckBox_mouseAdapter</c>.
    /// </summary>
    private sealed class VCheckBox_mouseAdapter
    {
        /// <summary>Creates the adapter for a check box (Java <c>VCheckBox_mouseAdapter(VCheckBox)</c>).</summary>
        /// <param name="adaptee">the check box.</param>
        public VCheckBox_mouseAdapter(VCheckBox adaptee) => m_adaptee = adaptee;

        /// <summary>The check box the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VCheckBox m_adaptee;

        /// <summary>
        /// Shows the popup menu for a right-button click (Java <c>mouseClicked(MouseEvent)</c>).
        /// </summary>
        /// <param name="sender">the event source (unused; the adaptee is the control).</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            _ = sender;
            //	Java: if (SwingUtilities.isRightMouseButton(e)).
            if (e.Button == MouseButtons.Right)
            {
                //	Java: m_adaptee.popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
                m_adaptee.popupMenu.Show(m_adaptee, e.Location);
            }
        }
    }

    /// <summary>Creates a check box with the Java defaults (Java <c>VCheckBox()</c>).</summary>
    public VCheckBox()
        : this(string.Empty, false, false, true, string.Empty, null, false)
    {
    }

    /// <summary>Creates a check box editor (Java <c>VCheckBox(String, boolean, boolean, boolean, String, String, boolean)</c>).</summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="title">the text shown next to the box (non-table editors only).</param>
    /// <param name="description">the tooltip text.</param>
    /// <param name="tableEditor">whether the control is used inside a table cell (centred, without text).</param>
    public VCheckBox(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable, string? title,
        string? description, bool tableEditor)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        m_columnName = columnName ?? string.Empty;
        SetMandatory(mandatory);
        //
        SetEditable(!isReadOnly && isUpdateable);

        //  Normal
        if (!tableEditor)
        {
            Text = title ?? string.Empty;
            if (!string.IsNullOrEmpty(description))
            {
                ToolTipText = description;
            }
        }
        else
        {
            //	Java: setHorizontalAlignment(JLabel.CENTER).
            TextAlign = ContentAlignment.MiddleCenter;
        }

        //
        //	Java: this.addActionListener(this) — the box reports its own clicks through actionPerformed.
        Click += OnCheckBoxClick;
        //	Java: addMouseListener(new VCheckBox_mouseAdapter(this)).
        MouseClick += new VCheckBox_mouseAdapter(this).MouseClicked;
        BorderSupport.Attach(this, () => m_border);
    }

    /// <summary>Mnemonic saved for the label (Java <c>m_savedMnemonic</c>).</summary>
    private char m_savedMnemonic;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>Popup menu with the record-info entry (Java <c>popupMenu</c>; a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The old value kept for future comparisons (Java <c>m_oldValue</c>).</summary>
    private object? m_oldValue;

    /// <summary>The border (Java's inherited <c>JComponent.border</c>, required by <see cref="VEditor.SetBorder"/>).</summary>
    private Border? m_border;

    /// <summary>
    /// Registered vetoable-change listeners (the port replacement for Java's inherited
    /// <c>VetoableChangeSupport</c>, see the type remarks).
    /// </summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>The tooltip text (Java <c>setToolTipText</c>; stored because a WinForms control has no tooltip property).</summary>
    public string? ToolTipText { get; private set; }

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

    /// <summary>Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>Sets the foreground colour (Java inherits <c>Component.setForeground</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>Registers an action listener (Java <c>addActionListener</c>; the WinForms counterpart is the click event).</summary>
    /// <param name="listener">the listener, invoked when the box is clicked.</param>
    public void AddActionListener(EventHandler listener) => Click += listener;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <c>ActionPerformed(string)</c> can raise the event, see the type remarks).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public new void AddVetoableChangeListener(IVetoableChangeListener listener) => m_vetoableChangeListeners.Add(listener);

    /// <summary>
    /// Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>, required by
    /// <see cref="VEditor"/>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>Sets editability (Java <c>setEditable</c>: delegates to the base's read-write state).</summary>
    /// <param name="value">whether the editor is editable.</param>
    public void SetEditable(bool value) => SetReadWrite(value);

    /// <summary>Whether the editor is editable (Java <c>isEditable</c>: the base's read-write state).</summary>
    /// <returns>the flag.</returns>
    public bool IsEditable() => IsReadWrite();

    /// <summary>
    /// Sets the value: a <see cref="bool"/> is used as-is, otherwise the string <c>"Y"</c> selects the box (Java
    /// <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    public new void SetValue(object? value)
    {
        var sel = false;
        if (value is not null)
        {
            if (value is bool flag)
            {
                sel = flag;
            }
            else
            {
                //	Java: "Y".equals(value) — false for any non-string, as String.equals(Object) is.
                sel = "Y".Equals(value);
            }
        }

        Checked = sel;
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

    /// <summary>Returns the editor value as a boxed boolean (Java <c>getValue</c>).</summary>
    /// <returns><see langword="true"/> when selected, otherwise <see langword="false"/>.</returns>
    public new object? GetValue() => Checked;

    /// <summary>Returns the translated <c>"Y"</c>/<c>"N"</c> display text (Java <c>getDisplay</c>).</summary>
    /// <returns>the display text.</returns>
    public new string GetDisplay() => Msg.Translate(Env.GetCtx(), Checked ? "Y" : "N");

    /// <summary>Sets the background — a no-op, as in Java (Java's no-argument <c>setBackground()</c> override).</summary>
    public void SetBackground()
    {
    }

    /// <summary>
    /// Action listener — data binding (Java <c>actionPerformed(ActionEvent)</c>). The change-log command opens the record
    /// info; every other action fires the vetoable change with the new value.
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand)
    {
        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            //	The menu entry only exists after setField, so the field is set here (Java would throw otherwise).
            RecordInfo.Start(m_mField!);
            return;
        }

        //	Java: ADebug.info("VCheckBox.actionPerformed"); then fireVetoableChange(m_columnName, null, getValue()).
        try
        {
            FireVetoableChange(m_columnName, null, GetValue());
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

    /// <summary>The saved mnemonic (Java <c>getSavedMnemonic</c>).</summary>
    /// <returns>the mnemonic character, or <c>'\0'</c>.</returns>
    public char GetSavedMnemonic() => m_savedMnemonic;

    /// <summary>Sets the saved mnemonic (Java <c>setSavedMnemonic</c>).</summary>
    /// <param name="savedMnemonic">the mnemonic character.</param>
    public void SetSavedMnemonic(char savedMnemonic) => m_savedMnemonic = savedMnemonic;

    /// <summary>
    /// Sets the old value of the field to the current value, for future comparisons (Java <c>set_oldValue</c>).
    /// </summary>
    public void Set_oldValue() => m_oldValue = GetValue();

    /// <summary>The old value captured by <see cref="Set_oldValue"/> (Java <c>get_oldValue</c>).</summary>
    /// <returns>the old value.</returns>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Whether the value differs from the old value (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    public bool HasChanged()
    {
        //	Both or either could be null (Java).
        if (GetValue() is { } current)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>
    /// The click handler Java installed with <c>this.addActionListener(this)</c>; it reports the empty action command,
    /// because a WinForms control has none (see the type remarks).
    /// </summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event arguments.</param>
    private void OnCheckBoxClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(string.Empty);
    }

    /// <summary>
    /// Adapts the ported record-info menu handler to the editor's action listener (Java passed <c>this</c> as the
    /// <c>ActionListener</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the menu item.</param>
    /// <param name="source">the control that raised the action (unused).</param>
    private void OnRecordInfoAction(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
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
