using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Location control (address): a read-only text field showing the formatted address, an edit button that opens
/// <see cref="VLocationDialog"/>, a "show on map" button and the value-preference/change-log popup.
/// Port of <c>org.compiere.grid.ed.VLocation</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/> (the same stand-in the sibling editors use): Java adds a
/// <c>BorderLayout</c> panel with the text field in the centre and a two-button grid in the east.</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/>; <c>CButton</c> → the ported <see cref="CButton"/> (which carries the
/// Java read-write/mandatory state); <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → the ported
/// <see cref="CMenuItem"/>.</item>
/// <item><c>LookAndFeel.installBorder</c> → <see cref="BorderSupport"/>; <c>setPreferredSize</c> → the stored size returned from
/// <see cref="GetPreferredSize"/> (a WinForms control's preferred size is read-only).</item>
/// <item><c>Env.getImageIcon("Online10.gif"/"Location10.gif"/"Delete16.gif")</c> → Font Awesome glyphs through
/// <see cref="AIcon"/> (the port ships no GIF resources).</item>
/// <item><c>Env.getFrame(Component)</c> → <see cref="Control.FindForm"/>.</item>
/// <item><c>Env.startBrowser(url)</c> → <see cref="Process.Start(ProcessStartInfo)"/> with <c>UseShellExecute</c>; the URL prefix
/// is the ported <see cref="DefaultContextProvider.GOOGLE_MAPS_URL_PREFIX"/>.</item>
/// <item><c>VLocationDialog.setVisible(true)</c> → the ported dialog's modal <see cref="Form.ShowDialog()"/>; the Java call
/// blocks, which is exactly what a modal dialog does.</item>
/// <item><c>fireVetoableChange</c>/<c>VetoableChangeSupport</c> → an explicit listener list raised through
/// <see cref="PropertyChangeEvent"/>, the idiom of the sibling editors; a listener may still reject the change with
/// <see cref="PropertyVetoException"/>.</item>
/// <item><c>RecordInfo.addMenu</c> takes the ported <see cref="AppsAction.ActionListenerHandler"/>; the action command arrives at
/// <see cref="ActionPerformed(string?, Control?)"/> where Java compared <c>e.getActionCommand()</c> and <c>e.getSource()</c>.</item>
/// <item><c>MLocationLookup</c> → the ported <see cref="MLocationLookup"/> (model layer); <c>MLocation</c> →
/// <see cref="MLocation"/>.</item>
/// <item><c>dispose()</c> (Java nulls the fields) → a <see cref="Control.Dispose(bool)"/> override that clears them.</item>
/// <item><c>addValueChangeListener</c> is an empty method in Java (a leftover <c>TODO</c>) and stays empty, documented rather than
/// invented.</item>
/// </list>
/// </remarks>
public class VLocation : CPanel, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -288409058154703379L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VLocation));

    /// <summary>The text field (Java <c>m_text</c>).</summary>
    private CTextField? m_text = new(VLookup.DISPLAY_LENGTH);

    /// <summary>The edit button (Java <c>m_button</c>).</summary>
    private CButton? m_button = new();

    /// <summary>The "to map" button (Java <c>m_toMapButton</c>).</summary>
    private readonly CButton m_toMapButton = new();

    /// <summary>The location lookup (Java <c>m_mLocation</c>).</summary>
    private MLocationLookup? m_mLocation;

    /// <summary>The current value (Java <c>m_value</c>).</summary>
    private MLocation? m_value;

    /// <summary>The column name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The popup menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new();

    /// <summary>The delete menu item (Java <c>mDelete</c>).</summary>
    private readonly CMenuItem m_delete;

    /// <summary>The grid tab, used for the callout (Java <c>m_GridTab</c>).</summary>
    private GridTab? m_GridTab;

    /// <summary>The grid field, used for the callout (Java <c>m_GridField</c>).</summary>
    private GridField? m_GridField;

    /// <summary>The field for the value preference (Java <c>m_mField</c>).</summary>
    private GridField? m_mField = null;

    /// <summary>Registered vetoable-change listeners (replaces Java's <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (Java <c>m_text.addActionListener</c> target list).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>Creates the editor without a grid tab (Java <c>VLocation(String, boolean, boolean, boolean, MLocationLookup)</c>).</summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="mandatory">whether the field is mandatory.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="mLocation">the location lookup.</param>
    public VLocation(string columnName, bool mandatory, bool isReadOnly, bool isUpdateable, MLocationLookup mLocation)
        : this(null, columnName, mandatory, isReadOnly, isUpdateable, mLocation)
    {
    }

    /// <summary>Creates the editor (Java's main constructor).</summary>
    /// <param name="gridTab">the grid tab, or <see langword="null"/>.</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="mandatory">whether the field is mandatory.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="mLocation">the location lookup.</param>
    public VLocation(GridTab? gridTab, string columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        MLocationLookup mLocation)
    {
        m_GridTab = gridTab;
        m_columnName = columnName;
        m_mLocation = mLocation;
        Name = columnName;

        //	Java: LookAndFeel.installBorder(this, "TextField.border"); this.setLayout(new BorderLayout()).
        BorderSupport.Apply(this, BorderFactory.CreateLineBorder(SystemColors.ControlDark));

        //	Size.
        var textSize = m_text!.GetPreferredSize(Size.Empty);
        m_preferredSize = textSize;		//	causes r/o to be the same length

        //	Normalize for the buttons.
        var buttonSize = new Size(textSize.Height, textSize.Height);

        //	Edit button + "to Internet" edit button: Java's GridLayout(1,2) panel in the east.
        var buttonPanel = new Panel
        {
            Dock = DockStyle.Right,
            Width = buttonSize.Width * 2,
            Height = buttonSize.Height,
        };
        Controls.Add(buttonPanel);

        //	"To map" button (Java: Online10.gif).
        m_toMapButton.Image = AIcon.GetIcon(AIcon.Query, 10);
        m_toMapButton.Padding = Padding.Empty;
        m_toMapButton.Size = buttonSize;
        m_toMapButton.Dock = DockStyle.Left;
        m_toMapButton.Click += (_, _) => ActionPerformed("ToMap", m_toMapButton);
        buttonPanel.Controls.Add(m_toMapButton);

        //	Size.
        var height = textSize.Height;

        //	Button (Java: Location10.gif).
        m_button!.Image = AIcon.GetIcon(AIcon.Home, 10);
        m_button.Padding = Padding.Empty;
        m_button.Size = new Size(height, height);
        m_button.Dock = DockStyle.Left;
        m_button.Click += (_, _) => ActionPerformed(null, m_button);
        buttonPanel.Controls.Add(m_button);

        //	***	Button & Text	***
        m_text.BorderStyle = BorderStyle.None;
        m_text.ReadOnly = true;
        m_text.TabStop = false;
        m_text.Font = AdempierePLAF.GetFont_Field();
        m_text.ForeColor = AdempierePLAF.GetTextColor_Normal();
        m_text.TextChanged += (_, _) => FireActionPerformed();
        m_text.MouseClick += OnTextMouseClick;
        m_text.Dock = DockStyle.Fill;
        Controls.Add(m_text);

        //	Editable.
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        SetMandatory(mandatory);

        m_delete = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Delete"), AIcon.GetIcon(AIcon.Delete, 16) ?? new Bitmap(1, 1));
        m_delete.Click += (_, _) => ActionPerformed("Delete", null);
        _ = m_popupMenu.Items.Add(m_delete);
    }

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize == Size.Empty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>Releases the Java-parity fields (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null;
            m_button = null;
            m_mLocation = null;
            m_GridField = null;
            m_GridTab = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>Enables/disables the edit button (Java <c>setReadWrite</c>).</summary>
    /// <param name="value">whether the field is read-write.</param>
    public void SetReadWrite(bool value)
    {
        m_button?.SetReadWrite(value);
        if (m_button is not null && m_button.Visible != value)
        {
            m_button.Visible = value;
        }

        SetBackground(false);
    }

    /// <summary>Whether the field is read-write (Java <c>isReadWrite</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsReadWrite() => m_button?.IsReadWrite() ?? false;

    /// <summary>Sets the mandatory state and the background (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether the field is mandatory.</param>
    public void SetMandatory(bool mandatory)
    {
        m_button?.SetMandatory(mandatory);
        SetBackground(false);
    }

    /// <summary>Whether the field is mandatory (Java <c>isMandatory</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsMandatory() => m_button?.IsMandatory() ?? false;

    /// <summary>Sets the text field background (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color)
    {
        if (m_text is not null && !color.Equals(m_text.BackColor))
        {
            m_text.BackColor = color;
        }
    }

    /// <summary>Sets the background from the field state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">whether the field has an error.</param>
    public void SetBackground(bool error)
    {
        if (error)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Error());
        }
        else if (!IsReadWrite())
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Inactive());
        }
        else if (IsMandatory())
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Mandatory());
        }
        else
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Normal());
        }
    }

    /// <summary>Sets the text field foreground (Java <c>setForeground</c>).</summary>
    /// <param name="fg">the colour.</param>
    public void SetForeground(Color fg)
    {
        if (m_text is not null)
        {
            m_text.ForeColor = fg;
        }
    }

    /// <summary>Sets the editor value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value (a <c>C_Location_ID</c>).</param>
    public void SetValue(object? value)
    {
        if (m_text is null)
        {
            return;
        }

        if (value is null)
        {
            m_value = null;
            m_text.Text = string.Empty;
        }
        else
        {
            m_value = m_mLocation?.GetLocation(value, null);
            m_text.Text = m_value is null ? "<" + value + ">" : m_value.ToString() ?? string.Empty;
        }

        m_toMapButton.Enabled = value is not null;
        var tip = new ToolTip();
        tip.SetToolTip(m_text, m_text.Text);
    }

    /// <summary>Requests the focus (Java <c>requestFocus</c>).</summary>
    public void RequestFocus() => m_text?.Focus();

    /// <summary>Reacts to a field property change (Java <c>propertyChange</c>).</summary>
    /// <param name="evt">the property-change event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>Gets the editor value (Java <c>getValue</c>).</summary>
    /// <returns>the <c>C_Location_ID</c>, or <see langword="null"/>.</returns>
    public object? GetValue() => m_value is null ? null : m_value.GetID();

    /// <summary>Gets the C_Location_ID (Java <c>getC_Location_ID</c>).</summary>
    /// <returns>the id, or 0.</returns>
    public int GetC_Location_ID() => m_value?.GetID() ?? 0;

    /// <summary>Gets the display text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text?.Text ?? string.Empty;

    /// <summary>Handles the edit/delete/map/change-log actions (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command, or <see langword="null"/> for the edit button.</param>
    /// <param name="source">the invoking control.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            if (m_GridField is not null)
            {
                RecordInfo.Start(m_GridField);
            }

            return;
        }

        if (ReferenceEquals(source, m_delete))
        {
            m_value = null;		//	create new
        }

        if (ReferenceEquals(source, m_toMapButton))
        {
            if (m_value is not null)
            {
                StartBrowser(DefaultContextProvider.GOOGLE_MAPS_URL_PREFIX
                    + (m_value.ToString() ?? string.Empty).Replace(" ", "%", StringComparison.Ordinal));
            }

            return;
        }

        //
        Log.Config("ActionPerformed - " + m_value);
        using var dialog = new VLocationDialog(FindForm(), Msg.GetMsg(Env.GetCtx(), "Location"), m_value);
        _ = dialog.ShowDialog();
        var oldValue = GetValue();
        m_value = dialog.GetValue();
        //
        if (ReferenceEquals(source, m_delete))
        {
            //	Java keeps an empty statement here: deleting resets the value and always continues.
        }
        else if (!dialog.IsChanged())
        {
            return;
        }

        //	Data binding.
        try
        {
            var C_Location_ID = 0;
            if (m_value is not null)
            {
                C_Location_ID = m_value.GetID();
            }

            var ii = (object)C_Location_ID;
            if (C_Location_ID != 0)
            {
                FireVetoableChange(m_columnName, oldValue, ii);
            }

            SetValue(ii);
            if (Equals(ii, oldValue) && m_GridTab is not null && m_GridField is not null)
            {
                //	Force change — the user does not realise that the embedded object is already saved.
                _ = m_GridTab.ProcessFieldChange(m_GridField);
            }
        }
        catch (PropertyVetoException pve)
        {
            Log.Log(LogLevel.Severe, "VLocation.ActionPerformed", pve);
        }
    }

    /// <summary>Registers an action listener (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>Removes an action listener.</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveActionListener(EventHandler listener) => _ = m_actionListeners.Remove(listener);

    /// <summary>Sets the grid field and registers the value-preference/change-log menu (Java <c>setField</c>).</summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_GridField = mField;
        if (m_GridField is not null)
        {
            _ = RecordInfo.AddMenu((_, _) => ActionPerformed(RecordInfo.CHANGE_LOG_COMMAND, null), m_popupMenu);
        }
    }

    /// <summary>Gets the grid field (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>
    /// Empty in Java too (a leftover <c>TODO</c>): the location editor dispatches the value instead of publishing it.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Registers a vetoable-change listener.</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener.</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => _ = m_vetoableChangeListeners.Remove(listener);

    /// <summary>Gets the control name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the control name (Java <c>setName</c>).</summary>
    /// <param name="columnName">the column name.</param>
    public void SetName(string? columnName) => Name = columnName;

    /// <summary>Sets the font (Java <c>setFont</c>, required by <see cref="VEditor"/>); forwards it to the text field.</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font)
    {
        base.Font = font;
        if (m_text is not null)
        {
            m_text.Font = font;
        }
    }

    /// <summary>Sets the border (Java inherits <c>JComponent.setBorder</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public new void SetBorder(Border? border) => BorderSupport.Apply(this, border);

    /// <summary>The border (Java inherits <c>JComponent.getBorder</c>).</summary>
    /// <returns>the border, or <see langword="null"/>.</returns>
    public new Border? GetBorder() => null;

    /// <summary>Raises the vetoable-change event (Java <c>fireVetoableChange</c>).</summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the old value.</param>
    /// <param name="newValue">the new value.</param>
    private void FireVetoableChange(string propertyName, object? oldValue, object? newValue)
    {
        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in m_vetoableChangeListeners)
        {
            listener.VetoableChange(evt);
        }
    }

    /// <summary>Raises the action event (Java <c>m_text.addActionListener</c> on ENTER).</summary>
    private void FireActionPerformed()
    {
        foreach (var listener in m_actionListeners)
        {
            listener(this, EventArgs.Empty);
        }
    }

    /// <summary>Shows the popup menu on a right click of the text field (Java's mouse adapter).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the mouse event.</param>
    private void OnTextMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            m_popupMenu.Show(this, e.Location);
        }
    }

    /// <summary>Opens a URL in the default browser (Java <c>Env.startBrowser</c>).</summary>
    /// <param name="url">the URL.</param>
    private static void StartBrowser(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
            {
                UseShellExecute = true,
            });
        }
        catch (Exception e)
        {
            Log.Warning("startBrowser: " + e.Message);
        }
    }
}
