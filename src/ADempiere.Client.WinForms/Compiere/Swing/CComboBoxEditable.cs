using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere coloured combo box for user-entered values: an editable combo with the <see cref="CEditor"/> contract but
/// <b>without</b> auto-reduction. Port of <c>org.compiere.swing.CComboBoxEditable</c>.
/// </summary>
/// <remarks>
/// <para>Java makes this a separate <c>JComboBox</c> subclass rather than reusing <see cref="CComboBox"/>, because
/// <c>CComboBox</c> filters its list as the user types and this one must let the user type a value that is not in the list.
/// The port keeps that split.</para>
/// <para><b>Documented substitutions:</b> <c>JComboBox</c> → <see cref="ComboBox"/> with
/// <see cref="ComboBoxStyle.DropDown"/>; <c>ComboBoxModel</c> → an item list (see <see cref="CComboBox"/> for the same
/// mapping); <c>setIcon</c> stores the icon and <c>setUI</c> plus the <c>CompiereComboBoxUI</c>/
/// <c>AdempiereComboBoxUI</c> arrow-button mouse forwarding are omitted (the port installs no UI delegates);
/// <c>setActionCommand</c> is stored in <see cref="ClientProperties"/>.</para>
/// <para><c>addMouseListener</c>/<c>removeMouseListener</c> keep the Java names but attach the supplied handler to the
/// combo box's own .NET press/release/click events, because the Java override existed only to copy the listener onto the
/// Swing arrow button (a 1.4.0 Metal bug, see Java's comment). A WinForms combo box has no separate arrow-button control:
/// its built-in drop-down button opens the list natively, so the click-to-open behaviour Java's listeners relied on is
/// preserved without a forwarded listener. <c>MouseListener.mouseEntered</c>/<c>mouseExited</c> carry no coordinates in
/// .NET (<see cref="Control.MouseEnter"/>/<see cref="Control.MouseLeave"/> are plain <see cref="EventHandler"/>s) and are
/// therefore not forwarded; the three positional callbacks are.</para>
/// </remarks>
public class CComboBoxEditable : ComboBox, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -3036970630981224309L;

    /// <summary>Field height captured at construction (Java <c>FIELD_HIGHT</c>).</summary>
    public static int FIELD_HIGHT;

    private const string ActionCommandKey = "ActionCommand";

    /// <summary>The icon (Java <c>m_icon</c>; stored only).</summary>
    private Image? m_icon;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>Creates an empty editable combo box (Java <c>CComboBoxEditable()</c>).</summary>
    public CComboBoxEditable()
    {
        Init();
    }

    /// <summary>Creates an editable combo box from model items (Java <c>CComboBoxEditable(ComboBoxModel)</c>).</summary>
    /// <param name="model">the items.</param>
    public CComboBoxEditable(IList<object?>? model)
        : this()
    {
        if (model is not null)
        {
            foreach (var item in model)
            {
                _ = Items.Add(item ?? string.Empty);
            }
        }
    }

    /// <summary>Creates an editable combo box from an item array (Java <c>CComboBoxEditable(Object[])</c>).</summary>
    /// <param name="items">the items.</param>
    public CComboBoxEditable(object?[]? items)
        : this(items is null ? null : new List<object?>(items))
    {
    }

    /// <summary>
    /// Creates an editable combo box from an item array, selecting the entry whose ID equals <paramref name="key"/> (Java
    /// <c>CComboBoxEditable(Object[], String)</c>). Java's loop condition is <c>i &lt; 0</c>, so it never runs and the key
    /// is effectively ignored; the port keeps that behaviour.
    /// </summary>
    /// <param name="items">the items.</param>
    /// <param name="key">the key, ignored as in Java.</param>
    public CComboBoxEditable(object?[]? items, string? key)
        : this(items)
    {
        _ = key;
    }

    /// <summary>Common init (Java <c>init</c>): captures the field height.</summary>
    private void Init()
    {
        DropDownStyle = ComboBoxStyle.DropDown;
        FIELD_HIGHT = Height;
    }

    /// <summary>Whether the combo box is editable (Java <c>isEditable</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsEditable() => DropDownStyle != ComboBoxStyle.DropDownList;

    /// <summary>Sets editability (Java <c>setEditable</c>).</summary>
    /// <param name="editable">the flag.</param>
    public void SetEditable(bool editable)
        => DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList;

    /// <summary>
    /// Sets the icon of the arrow button (Java <c>setIcon</c>). WinForms has no drop-down arrow-button icon, so the port
    /// stores it.
    /// </summary>
    /// <param name="defaultIcon">the icon.</param>
    public void SetIcon(Image? defaultIcon) => m_icon = defaultIcon;

    /// <summary>The stored arrow-button icon (Java <c>m_icon</c>).</summary>
    /// <returns>the icon.</returns>
    public Image? GetIconValue() => m_icon;

    /// <summary>Whether the popup should be displayed (Java <c>displayPopup</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool DisplayPopup() => true;

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">the flag.</param>
    public void SetMandatory(bool mandatory)
    {
        m_mandatory = mandatory;
        SetBackground(false);
    }

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_mandatory;

    /// <summary>Enables or disables the combo box (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">the flag.</param>
    public void SetReadWrite(bool readWrite)
    {
        if (Enabled != readWrite)
        {
            Enabled = readWrite;
        }

        SetBackground(false);
    }

    /// <summary>Whether the combo box is enabled (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => Enabled;

    /// <summary>Sets the background by edit/mandatory/error state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state.</param>
    public void SetBackground(bool error)
    {
        if (error)
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Error();
        }
        else if (!IsReadWrite())
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        }
        else if (m_mandatory)
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Mandatory();
        }
        else
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        }
    }

    /// <summary>The background colour (Java <c>setBackground(Color)</c> ignores an unchanged value).</summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            if (value.Equals(base.BackColor))
            {
                return;
            }

            base.BackColor = value;
        }
    }

    /// <summary>Sets the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => SelectedItem = value;

    /// <summary>The value (Java <c>getValue</c>).</summary>
    /// <returns>the selected item.</returns>
    public object? GetValue() => SelectedItem;

    /// <summary>The display value (Java <c>getDisplay</c>); empty for <see langword="null"/>.</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => SelectedItem?.ToString() ?? string.Empty;

    /// <summary>Sets the action command; defaults the name to it (Java <c>setActionCommand</c>).</summary>
    /// <param name="actionCommand">the command.</param>
    public void SetActionCommand(string? actionCommand)
    {
        ClientProperties.Put(this, ActionCommandKey, actionCommand ?? string.Empty);
        if (string.IsNullOrEmpty(Name) && !string.IsNullOrEmpty(actionCommand))
        {
            Name = actionCommand;
        }
    }

    /// <summary>The stored action command (Java <c>getActionCommand</c>).</summary>
    /// <returns>the command.</returns>
    public string GetActionCommand() => ClientProperties.Get(this, ActionCommandKey) as string ?? string.Empty;

    /// <summary>
    /// Registers a Swing-style mouse listener (Java <c>addMouseListener</c>). The Java override also copied the handler to
    /// the Swing arrow button; a WinForms combo box has no arrow-button control (its drop-down button is native and opens
    /// the list itself), so the handler is attached to the combo box's own press/release/click events.
    /// </summary>
    /// <param name="listener">the handler.</param>
    public void AddMouseListener(MouseEventHandler listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        MouseDown += listener;
        MouseUp += listener;
        MouseClick += listener;
    }

    /// <summary>Removes a listener added with <see cref="AddMouseListener"/> (Java <c>removeMouseListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void RemoveMouseListener(MouseEventHandler listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        MouseDown -= listener;
        MouseUp -= listener;
        MouseClick -= listener;
    }

    /// <summary>Not used (Java <c>propertyChange</c> override is empty).</summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt) => _ = evt;

    /// <summary>Registers a value-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener) => _ = listener;

    /// <summary>Registers a vetoable-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => _ = listener;

    /// <summary>The field this editor shows: none, as in Java.</summary>
    /// <returns><see langword="null"/>.</returns>
    public GridField? GetField() => null;
}
