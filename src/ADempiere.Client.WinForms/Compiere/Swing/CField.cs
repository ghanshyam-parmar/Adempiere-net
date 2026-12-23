using System.Globalization;
using System.Text.RegularExpressions;
using Adempiere.Exceptions;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere coloured field with an external popup editor: a combo box that satisfies the <see cref="CEditor"/> contract and
/// delegates validation/formatting to a <see cref="CFieldEditor"/>. Port of <c>org.compiere.swing.CField</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComboBox</c> "for UI consistency purposes"; the port derives from <see cref="CComboBox"/> (the
/// ported <c>JComboBox</c>) so the combo-box behaviour and the field-colour states come from the same class.</para>
/// <para><b>Interface dispatch:</b> the Java class implements <c>CEditor</c> on top of the combo box. In the port the value,
/// mandatory, read-write, background and listener members are declared <c>new</c> because <see cref="CComboBox"/> already
/// exposes them as non-virtual members; <see cref="CEditor"/> is re-listed in the base list so the compiler maps the
/// interface onto <i>this</i> class's members. Without the re-listing a cast through <see cref="CEditor"/> would keep
/// <see cref="CComboBox"/>'s interface map and call the combo-box version — the same reason (and precedent) as
/// <c>VString</c>.</para>
/// <para><b>The Java class is a legacy skeleton and the port reproduces it as such:</b> the <c>create*</c> factories return
/// <see langword="null"/>; the constructor validates the popup class but never stores it (<c>m_popupClass</c> stays
/// <see langword="null"/>, so <see cref="DisplayPopup"/> always answers <see langword="false"/>); the editor field is never
/// assigned (Java's <c>setEditor(editor)</c> call is commented out); and <see cref="GetValue"/> always returns
/// <see langword="null"/> (Java's <c>super.getSelectedItem()</c> is commented out, so <see cref="GetDisplay"/> is always
/// empty). Every one of those cases is called out on the member itself; nothing was invented to make the class behave
/// differently.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComboBox</c> → <see cref="CComboBox"/>; <c>Icon</c> → <see cref="Image"/>; <c>Class&lt;?&gt;</c> →
/// <see cref="Type"/>; <c>java.text.NumberFormat</c> → <see cref="NumberFormatInfo"/>, <c>DateFormat</c> →
/// <see cref="DateTimeFormatInfo"/>, <c>java.util.regex.Pattern</c> → <see cref="Regex"/>.</item>
/// <item><c>setBackground(Color)</c> → the <see cref="Control.BackColor"/> override, while <c>setBackground(boolean)</c>
/// keeps its separate field-state meaning (<see cref="CEditor.SetBackground(bool)"/>).</item>
/// <item><c>isEditable</c>/<c>setEditable</c> → <see cref="CComboBox.IsEditable"/>/<see cref="CComboBox.SetEditable"/>;
/// <c>isEnabled</c>/<c>setEnabled</c> → <see cref="Control.Enabled"/>.</item>
/// <item><c>ActionListener</c>/<c>actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>(<see cref="EventArgs"/>),
/// raised from <see cref="ListControl.SelectedIndexChanged"/> (a WinForms combo box has no action event); the Java
/// <c>firePropertyChange("DataChanged", old, new)</c> becomes the <see cref="DataChanged"/> event carrying the ported
/// <see cref="PropertyChangeEvent"/>.</item>
/// <item><c>JOptionPane.showMessageDialog(this, …, "Field Error", ERROR_MESSAGE)</c> → <see cref="ADialog.Error"/>, the
/// client's standard error dialog. Its title is the window header (Java used the fixed title <c>Field Error</c>); the
/// exception text goes through the message translation, which returns an unknown string unchanged.</item>
/// <item><c>SwingUtilities.getWindowAncestor(this)</c> → <see cref="Control.FindForm"/>; Java chooses the popup constructor
/// by owner type (<c>Dialog</c> or <c>Frame</c>). WinForms has one window type, so the port looks for the
/// <see cref="CFieldPopup"/> constructor <c>(Form, string, bool)</c> — the shape the Java <c>(Dialog|Frame, String,
/// Boolean)</c> lookups produce — and throws <see cref="MissingMethodException"/> when it is absent, exactly where Java
/// threw <c>NoSuchMethodException</c> and reported it to the user.</item>
/// <item><c>setUI(TextUI)</c> has no WinForms counterpart (the port installs no UI delegates); the method is kept for
/// signature parity and does nothing, which is the only effect Java's <c>super.setUI(ui)</c> has left.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item>Java's <c>m_icon</c> is not re-declared: <see cref="CComboBox"/> already stores the combo-box icon and the port
/// reuses that storage. The mandatory flag is declared here because this class's <see cref="SetMandatory"/> and
/// <see cref="SetBackground(bool)"/> hide the base class's non-virtual members and keep their own state, as Java's
/// overrides did.</item>
/// <item><b>Null guards:</b> Java dereferences the never-assigned <c>m_editor</c> in <c>setBackground(Color)</c>,
/// <c>setBackground(boolean)</c> and <c>displayPopup()</c>. The port guards those uses and documents the fallback — the
/// field colour is then applied to the combo box itself and the popup path returns <see langword="false"/>. No Java
/// behaviour that could actually run is changed by the guards.</item>
/// </list>
/// </remarks>
public class CField : CComboBox, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2570380982649145678L;

    /// <summary>The property name Java fires when the value changed (Java literal <c>"DataChanged"</c>).</summary>
    private const string DataChangedProperty = "DataChanged";

    /// <summary>The validating editor (Java <c>m_editor</c>). Never assigned, as in Java — see the class remarks.</summary>
    private CFieldEditor? m_editor = null;

    /// <summary>The popup dialog class (Java <c>m_popupClass</c>). Never assigned, as in Java — see the class remarks.</summary>
    private Type? m_popupClass = null;

    /// <summary>The title of the popup (Java <c>m_title</c>).</summary>
    private string? m_title = null;

    /// <summary>The old value kept for the change comparison (Java <c>m_oldValue</c>).</summary>
    private object? m_oldValue = null;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory = false;

    /// <summary>
    /// Creates a numeric field (Java <c>createNumeric(NumberFormat)</c>). The Java body returns <see langword="null"/> — the
    /// factory is an unimplemented skeleton — so the port does the same.
    /// </summary>
    /// <param name="format">the number format (unused, as in Java).</param>
    /// <returns><see langword="null"/>.</returns>
    public static CField? CreateNumeric(NumberFormatInfo? format)
    {
        _ = format;
        return null;
    }

    /// <summary>
    /// Creates a numeric field with the current culture's number format (Java <c>createNumeric()</c>, which passes
    /// <c>new DecimalFormat()</c>). Returns <see langword="null"/>, as in Java.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public static CField? CreateNumeric() => CreateNumeric(CultureInfo.CurrentCulture.NumberFormat);

    /// <summary>
    /// Creates a date field (Java <c>createDate(DateFormat)</c>). The Java body returns <see langword="null"/> — the factory
    /// is an unimplemented skeleton — so the port does the same.
    /// </summary>
    /// <param name="format">the date format (unused, as in Java).</param>
    /// <returns><see langword="null"/>.</returns>
    public static CField? CreateDate(DateTimeFormatInfo? format)
    {
        _ = format;
        return null;
    }

    /// <summary>
    /// Creates a date field with the current culture's date format (Java <c>createDate()</c>, which passes
    /// <c>new SimpleDateFormat()</c>). Returns <see langword="null"/>, as in Java.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public static CField? CreateDate() => CreateDate(CultureInfo.CurrentCulture.DateTimeFormat);

    /// <summary>
    /// Creates a text field with a validation pattern (Java <c>createText(Pattern)</c>). The Java body returns
    /// <see langword="null"/> — the factory is an unimplemented skeleton — so the port does the same.
    /// </summary>
    /// <param name="pattern">the pattern (unused, as in Java).</param>
    /// <returns><see langword="null"/>.</returns>
    public static CField? CreateText(Regex? pattern)
    {
        _ = pattern;
        return null;
    }

    /// <summary>
    /// Creates a text field with a maximum length (Java <c>createText(int)</c>). The Java body returns
    /// <see langword="null"/> — the factory is an unimplemented skeleton — so the port does the same.
    /// </summary>
    /// <param name="length">the maximum length (unused, as in Java).</param>
    /// <returns><see langword="null"/>.</returns>
    public static CField? CreateText(int length)
    {
        _ = length;
        return null;
    }

    /// <summary>Creates a field without editor, popup or title (Java <c>CField()</c>, which calls <c>this(null, null, "")</c>).</summary>
    public CField()
        : this(null, null, string.Empty)
    {
    }

    /// <summary>
    /// Creates an Adempiere field with an external popup editor (Java <c>CField(CFieldEditor, Class&lt;?&gt;, String)</c>).
    /// The combo box is seeded with the two demo items Java passes to <c>super</c>.
    /// </summary>
    /// <param name="editor">the (validating) editor; only tested for <see langword="null"/>, because Java's
    /// <c>setEditor</c> call is commented out and <see cref="m_editor"/> therefore stays <see langword="null"/>.</param>
    /// <param name="cFieldPopup">the popup dialog class; must implement <see cref="CFieldPopup"/>.</param>
    /// <param name="title">the title for the popup.</param>
    /// <exception cref="ArgumentException">when <paramref name="cFieldPopup"/> does not implement
    /// <see cref="CFieldPopup"/> (Java throws <c>IllegalArgumentException</c>).</exception>
    public CField(CFieldEditor? editor, Type? cFieldPopup, string? title)
        : base(new object?[] { "1", "2" })
    {
        if (editor is not null)
        {
            //	Java: the setEditor(editor) call is commented out; only this statement is left.
            SetEditable(true);
        }

        m_title = title;

        //	Check popup.
        if (cFieldPopup is not null)
        {
            var interfaces = cFieldPopup.GetInterfaces();
            var found = false;
            for (var i = 0; i < interfaces.Length; i++)
            {
                if (interfaces[i].Equals(typeof(CFieldPopup)))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                throw new ArgumentException("Popup class must be CFieldPopup", nameof(cFieldPopup));
            }
        }

        //	Java: super.addActionListener(this).
        SelectedIndexChanged += (_, _) => ActionPerformed(EventArgs.Empty);
    }

    /// <summary>
    /// Sets the icon of the arrow button (Java <c>setIcon</c>). WinForms has no arrow-button icon of its own, so the icon is
    /// stored by <see cref="CComboBox"/>.
    /// </summary>
    /// <param name="defaultIcon">the icon to be displayed.</param>
    public new void SetIcon(Image? defaultIcon) => base.SetIcon(defaultIcon);

    /// <summary>The icon of the arrow button (Java <c>getIcon</c>).</summary>
    /// <returns>the icon, or <see langword="null"/>.</returns>
    public Image? GetIcon() => base.GetIconValue();

    /// <summary>
    /// Sets the UI and re-sets the icon of the arrow button (Java <c>setUI(TextUI)</c>). WinForms components are not painted
    /// by a UI delegate, so there is no counterpart for the delegate: the method is kept for signature parity and does
    /// nothing (the port already ignores the delegate Java installs).
    /// </summary>
    /// <param name="ui">the Swing text UI (unused).</param>
    public void SetUI(object? ui) => _ = ui;

    /// <summary>
    /// Displays the popup editor (Java <c>displayPopup</c>), called by the combo-box UI to allow an alternative to showing
    /// the list. As in Java, <see cref="m_popupClass"/> is never assigned, so this method always returns
    /// <see langword="false"/> before any popup work happens; the Java body is ported in full underneath that guard.
    /// </summary>
    /// <returns>whether the popup should be displayed; always <see langword="false"/>.</returns>
    public new bool DisplayPopup()
    {
        //	Java: if (m_popupClass == null) return false. The port also requires the editor, which Java would dereference
        //	below; both fields are null in the Java class, so the path is unreachable there as well.
        if (m_popupClass is null || m_editor is null)
        {
            return false;
        }

        try
        {
            //	Get the owner and create the popup instance.
            var window = FindForm();
            CFieldPopup? popup = null;
            if (window is not null)
            {
                var constructor = m_popupClass.GetConstructor(new[] { typeof(Form), typeof(string), typeof(bool) })
                    ?? throw new MissingMethodException(
                        m_popupClass.FullName + ".ctor(Form, String, Boolean)");
                popup = constructor.Invoke(new object?[] { window, m_title, true }) as CFieldPopup;
            }

            if (popup is null)
            {
                return false;
            }

            //	Start the popup.
            popup.SetValue(m_editor.GetItem());
            popup.SetFormat(m_editor.GetFormat());
            popup.Show();
            m_editor.SetItem(popup.GetValue());
            popup = null;
        }
        catch (Exception exception)
        {
            NotifyUser(exception);
        }

        return false;
    }

    /// <summary>
    /// Notifies the user about a problem starting the popup (Java <c>notifyUser</c>): Java shows an error message box with
    /// the title "Field Error"; the port routes it through <see cref="ADialog.Error"/>, the client's standard error dialog.
    /// </summary>
    /// <param name="e">the exception.</param>
    public void NotifyUser(Exception e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ADialog.Error(0, FindForm(), e.ToString());
    }

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether data must be entered.</param>
    public new void SetMandatory(bool mandatory)
    {
        m_mandatory = mandatory;
        SetBackground(false);
    }

    /// <summary>Whether the field is mandatory (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public new bool IsMandatory() => m_mandatory;

    /// <summary>Enables or disables the field (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">whether data can be entered/selected.</param>
    public new void SetReadWrite(bool readWrite)
    {
        if (Enabled != readWrite)
        {
            Enabled = readWrite;
        }

        SetBackground(false);
    }

    /// <summary>Whether the field can be edited (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public new bool IsReadWrite() => Enabled;

    /// <summary>
    /// Sets the background according to the editable/mandatory/error state (Java <c>setBackground(boolean)</c>). The colour
    /// is applied to the editor when one is attached; Java's never-assigned editor means the port applies it to the combo
    /// box itself — the field the colour is meant for.
    /// </summary>
    /// <param name="error">whether the value is in error.</param>
    public new void SetBackground(bool error)
    {
        Color bg;
        if (error)
        {
            bg = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Error();
        }
        else if (!IsReadWrite())
        {
            bg = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        }
        else if (m_mandatory)
        {
            bg = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Mandatory();
        }
        else
        {
            bg = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        }

        if (m_editor is null)
        {
            BackColor = bg;
            return;
        }

        if (bg.Equals(m_editor.BackColor))
        {
            return;
        }

        m_editor.BackColor = bg;
    }

    /// <summary>
    /// The background colour (Java <c>setBackground(Color)</c>): applied to the attached editor; with no editor (the Java
    /// case) it is applied to the combo box itself instead of dereferencing <see langword="null"/>.
    /// </summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            if (m_editor is not null)
            {
                m_editor.BackColor = value;
                return;
            }

            base.BackColor = value;
        }
    }

    /// <summary>
    /// Sets the editor value (Java <c>setValue</c>). Only the old value is stored, exactly like Java (the
    /// <c>super.setSelectedItem(value)</c> call is commented out).
    /// </summary>
    /// <param name="value">the value.</param>
    public new void SetValue(object? value) => m_oldValue = value;

    /// <summary>
    /// Returns the editor value (Java <c>getValue</c>): always <see langword="null"/>, because Java's
    /// <c>super.getSelectedItem()</c> is commented out.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public new object? GetValue() => null;

    /// <summary>
    /// Returns the display value (Java <c>getDisplay</c>): always empty, because Java returns the literal <c>""</c> (its
    /// <c>super.getSelectedItem()</c> branches are commented out).
    /// </summary>
    /// <returns>the empty string.</returns>
    public new string GetDisplay() => string.Empty;

    /// <summary>
    /// Action listener (Java <c>actionPerformed</c>): when the value differs from the old one, raises the
    /// <see cref="DataChanged"/> property change and remembers the new value. Raised from the combo box's selection change,
    /// which is where Java's <c>addActionListener(this)</c> delivered it.
    /// </summary>
    /// <param name="e">the event (WinForms events carry no command or source, so it is unused).</param>
    public void ActionPerformed(EventArgs e)
    {
        _ = e;

        //	Do we have a change?
        var newValue = GetValue();
        if ((newValue is not null && newValue.Equals(m_oldValue)) || (newValue is null && m_oldValue is null))
        {
            return;
        }

        FirePropertyChange(DataChangedProperty, m_oldValue, newValue);
        m_oldValue = newValue;
    }

    /// <summary>
    /// Raised when the value changed: the ported carrier of Java's
    /// <c>firePropertyChange("DataChanged", m_oldValue, newValue)</c>.
    /// </summary>
    public event EventHandler<PropertyChangeEvent>? DataChanged;

    /// <summary>
    /// Raises the property change for the ported listeners (Java <c>JComponent.firePropertyChange</c>): nothing is raised
    /// when the old and new values are equal.
    /// </summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the old value.</param>
    /// <param name="newValue">the new value.</param>
    private void FirePropertyChange(string propertyName, object? oldValue, object? newValue)
    {
        if (oldValue is null ? newValue is null : oldValue.Equals(newValue))
        {
            return;
        }

        if (string.Equals(propertyName, DataChangedProperty, StringComparison.Ordinal))
        {
            DataChanged?.Invoke(this, new PropertyChangeEvent(this, propertyName, oldValue, newValue));
        }
    }

    /// <summary>Receives property changes — empty, as in Java (Java <c>propertyChange</c> override).</summary>
    /// <param name="evt">the event.</param>
    public new void PropertyChange(PropertyChangeEvent evt) => _ = evt;

    /// <summary>Registers a value-change listener — a no-op, as in Java (Java <c>addValueChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public new void AddValueChangeListener(ValueChangeListener listener) => _ = listener;

    /// <summary>The field this editor shows: none, as in Java (Java <c>getField</c> returns <see langword="null"/>).</summary>
    /// <returns><see langword="null"/>.</returns>
    public new GridField? GetField() => null;
}
