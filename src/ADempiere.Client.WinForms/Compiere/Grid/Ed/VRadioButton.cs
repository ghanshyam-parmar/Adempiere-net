using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Radio-button control that selects one of a number of options; used as a single-row field editor (originally for the
/// BOM Drop variant selection) and as a table-cell editor. Port of <c>org.compiere.grid.ed.VRadioButton</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CRadioButton</c> and implements <c>VEditor</c> and <c>ActionListener</c>; the port extends the
/// ported <see cref="CRadioButton"/> and implements the ported <see cref="VEditor"/>, which already extends
/// <see cref="CEditor"/>, so the whole editor contract is provided here.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JRadioButton</c> → <see cref="CRadioButton"/>; <c>isSelected</c>/<c>setSelected</c> →
/// <see cref="CheckBox.Checked"/>; <c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="ButtonBase.TextAlign"/> =
/// <see cref="ContentAlignment.MiddleCenter"/>.</item>
/// <item><c>VEditor</c>/<c>CEditor</c> members Java inherits from <c>JComponent</c>: <c>getName</c>/<c>setName</c> →
/// <see cref="Control.Name"/> through <see cref="GetName"/>/<see cref="SetName"/>; <c>setFont</c> →
/// <see cref="Control.Font"/>; <c>setForeground</c> → <see cref="Control.ForeColor"/>; <c>setBorder</c> → a stored
/// <see cref="Border"/> painted through <see cref="BorderSupport"/> (the same idiom as <see cref="VCheckBox"/> and
/// <see cref="CButton"/>); <c>addActionListener</c> → the <see cref="Control.Click"/> event; <c>dispose</c> is the
/// inherited <see cref="Control.Dispose()"/>, which is not shadowed because Java's own override is empty (the same
/// documented substitution as <see cref="VCheckBox"/> and <see cref="VChart"/>).</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <c>ActionPerformed(string?)</c>. A WinForms control carries
/// no action command, so it is a parameter: the popup-menu item passes <see cref="RecordInfo.CHANGE_LOG_COMMAND"/> and a
/// click on the button itself passes the empty command; <c>this.addActionListener(this)</c> → the own
/// <see cref="Control.Click"/> handler <see cref="OnRadioButtonClick"/>.</item>
/// <item><c>fireVetoableChange(columnName, null, getValue())</c> is inherited from Java's bean support
/// (<c>VetoableChangeSupport</c>); the port has no such class, so the registered
/// <see cref="IVetoableChangeListener"/>s are kept in an explicit list and raised by
/// <see cref="FireVetoableChange"/> (the same idiom as <see cref="VCheckBox"/>). The inherited
/// <see cref="CRadioButton.AddVetoableChangeListener"/> is shadowed so the listener is actually stored.</item>
/// <item><c>JPopupMenu popupMenu</c> → <see cref="ContextMenuStrip"/>; the Java inner <c>MouseAdapter</c> subclass
/// <c>VRadioButton_mouseAdapter</c> becomes the nested <c>VRadioButton_mouseAdapter</c> subscribed to
/// <see cref="Control.MouseClick"/>, <c>SwingUtilities.isRightMouseButton(e)</c> → <c>e.Button == MouseButtons.Right</c>,
/// and <c>popupMenu.show(Component, x, y)</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/>.</item>
/// <item><c>RecordInfo.addMenu(this, popupMenu)</c>: Java's <c>ActionListener</c> becomes the ported
/// <see cref="AppsAction.ActionListenerHandler"/> that <see cref="RecordInfo.AddMenu"/> takes; the item click invokes
/// <see cref="ActionPerformed"/> with <see cref="RecordInfo.CHANGE_LOG_COMMAND"/>.</item>
/// <item><c>setToolTipText(description)</c> → the stored <see cref="ToolTipText"/> property: a <see cref="Control"/> has no
/// tooltip of its own (WinForms shows tooltips through a <see cref="ToolTip"/> provider), the same policy the ported
/// <see cref="CButton"/> and <see cref="VCheckBox"/> follow.</item>
/// <item><c>setBackground()</c> (Java's no-argument override, a no-op) is kept as an overload next to the inherited
/// <see cref="CRadioButton.SetBackground(bool)"/>.</item>
/// <item><c>Boolean.valueOf(isSelected())</c> → the boxed <see cref="bool"/> returned by <see cref="GetValue()"/>;
/// <c>"Y".equals(value)</c> → <c>"Y".Equals(value)</c>, which is ordinal and false for a non-string exactly as Java's
/// <c>String.equals(Object)</c> is.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET); it is declared
/// <c>new</c> because the ported <see cref="CRadioButton"/> already carries its own constant.</item>
/// <item>Java's package-private field names <c>columnName</c>, <c>field</c>, <c>popupMenu</c>, <c>oldValue</c> and
/// <c>savedMnemonic</c> are kept as written (the class never used the <c>m_</c> prefix).</item>
/// </list>
/// </remarks>
public class VRadioButton : CRadioButton, VEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -9199643773556184995L;

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VRadioButton_mouseAdapter</c>.
    /// </summary>
    private sealed class VRadioButton_mouseAdapter
    {
        /// <summary>Creates the adapter for a radio button (Java <c>VRadioButton_mouseAdapter(VRadioButton)</c>).</summary>
        /// <param name="adaptee">the radio button.</param>
        public VRadioButton_mouseAdapter(VRadioButton adaptee) => m_adaptee = adaptee;

        /// <summary>The radio button the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VRadioButton m_adaptee;

        /// <summary>Shows the popup menu for a right-button click (Java <c>mouseClicked(MouseEvent)</c>).</summary>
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

    /// <summary>Creates a radio button with the Java defaults (Java <c>VRadioButton()</c>).</summary>
    public VRadioButton()
        : this(string.Empty, false, false, true, string.Empty, null, false)
    {
    }

    /// <summary>
    /// Creates a radio-button editor (Java
    /// <c>VRadioButton(String, boolean, boolean, boolean, String, String, boolean)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="title">the text shown next to the button (non-table editors only).</param>
    /// <param name="description">the tooltip text.</param>
    /// <param name="tableEditor">whether the control is used inside a table cell (centred, without text).</param>
    public VRadioButton(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable, string? title,
        string? description, bool tableEditor)
    {
        //	Java: super.setName(columnName).
        Name = columnName ?? string.Empty;
        this.columnName = columnName ?? string.Empty;
        SetMandatory(mandatory);
        //
        if (isReadOnly || !isUpdateable)
        {
            SetEditable(false);
        }
        else
        {
            SetEditable(true);
        }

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
        //	Java: this.addActionListener(this) — the button reports its own clicks through actionPerformed.
        Click += OnRadioButtonClick;
        //	Java: addMouseListener(new VRadioButton_mouseAdapter(this)).
        MouseClick += new VRadioButton_mouseAdapter(this).MouseClicked;
        BorderSupport.Attach(this, () => m_border);
    }

    /// <summary>Mnemonic saved for the label (Java <c>savedMnemonic</c>).</summary>
    private char savedMnemonic;

    /// <summary>The column name, used as the vetoed property name (Java <c>columnName</c>).</summary>
    private readonly string columnName;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>field</c>).</summary>
    private GridField? field;

    /// <summary>Popup menu with the record-info entry (Java <c>popupMenu</c>; a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The old value kept for future comparisons (Java <c>oldValue</c>).</summary>
    private object? oldValue;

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
    /// <param name="newColumnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? newColumnName) => Name = newColumnName ?? string.Empty;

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

    /// <summary>
    /// Sets the foreground colour (Java inherits <c>Component.setForeground</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>
    /// Registers an action listener (Java <c>addActionListener</c>; the WinForms counterpart is the click event).
    /// </summary>
    /// <param name="listener">the listener, invoked when the button is clicked.</param>
    public void AddActionListener(EventHandler listener) => Click += listener;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="ActionPerformed"/> can raise the event, see the type remarks).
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
    /// Sets editability (Java <c>setEditable</c>: delegates to the base's read-write state, exactly as Java calls
    /// <c>super.setReadWrite</c>).
    /// </summary>
    /// <param name="value">whether the editor is editable.</param>
    public void SetEditable(bool value) => SetReadWrite(value);

    /// <summary>Whether the editor is editable (Java <c>isEditable</c>: the base's read-write state).</summary>
    /// <returns>the flag.</returns>
    public bool IsEditable() => IsReadWrite();

    /// <summary>
    /// Sets the value: a <see cref="bool"/> is used as-is, otherwise the string <c>"Y"</c> selects the button (Java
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
            RecordInfo.Start(field!);
            return;
        }

        //	Java: ADebug.info("VCheckBox.actionPerformed"); then fireVetoableChange(columnName, null, getValue()).
        try
        {
            FireVetoableChange(columnName, null, GetValue());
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
        field = mField;
        if (field is not null)
        {
            _ = RecordInfo.AddMenu(OnRecordInfoAction, popupMenu);
        }
    }

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public new GridField? GetField() => field;

    /// <summary>The saved mnemonic (Java <c>getSavedMnemonic</c>).</summary>
    /// <returns>the mnemonic character, or <c>'\0'</c>.</returns>
    public char GetSavedMnemonic() => savedMnemonic;

    /// <summary>Sets the saved mnemonic (Java <c>setSavedMnemonic</c>).</summary>
    /// <param name="newMnemonic">the mnemonic character.</param>
    public void SetSavedMnemonic(char newMnemonic) => savedMnemonic = newMnemonic;

    /// <summary>
    /// Sets the old value of the field to the current value, for future comparisons (Java <c>set_oldValue</c>; the Java
    /// Javadoc has a <c>@param oldValue</c> tag but no parameter, so the port keeps the no-argument signature).
    /// </summary>
    public void Set_oldValue() => oldValue = GetValue();

    /// <summary>The old value captured by <see cref="Set_oldValue"/> (Java <c>get_oldValue</c>).</summary>
    /// <returns>the old value.</returns>
    public object? Get_oldValue() => oldValue;

    /// <summary>Whether the value differs from the old value (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    public bool HasChanged()
    {
        //	Both or either could be null (Java).
        var current = GetValue();
        if (current is not null)
        {
            return oldValue is null || !oldValue.Equals(current);
        }

        return oldValue is not null;
    }

    /// <summary>
    /// The click handler Java installed with <c>this.addActionListener(this)</c>; it reports the empty action command,
    /// because a WinForms control has none (see the type remarks).
    /// </summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event arguments.</param>
    private void OnRadioButtonClick(object? sender, EventArgs e)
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
    /// <param name="oldValueOfProperty">the previous value.</param>
    /// <param name="newValue">the proposed value.</param>
    private void FireVetoableChange(string propertyName, object? oldValueOfProperty, object? newValue)
    {
        if (m_vetoableChangeListeners.Count == 0)
        {
            return;
        }

        var evt = new PropertyChangeEvent(this, propertyName, oldValueOfProperty, newValue);
        foreach (var listener in m_vetoableChangeListeners.ToArray())
        {
            listener.VetoableChange(evt);
        }
    }
}
