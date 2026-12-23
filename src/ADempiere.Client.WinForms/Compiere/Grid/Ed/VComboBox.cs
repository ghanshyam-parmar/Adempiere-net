using Adempiere.Plaf;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Combo box over <see cref="KeyNamePair"/>/<see cref="ValueNamePair"/> lists (and locators), the same height as a text
/// field. Port of <c>org.compiere.grid.ed.VComboBox</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="CComboBox"/>; the port keeps that base so the auto-reduction and the field-colour states
/// come from the same class. The value contract is the important part: the combo holds pairs, but
/// <see cref="GetValue"/> returns the pair's <i>ID</i> as an <see cref="int"/> (key pairs) or a <see cref="string"/>
/// (value pairs), and <see cref="SetValue(object)"/> selects by that ID.</para>
/// <para><b>Documented substitutions:</b> <c>ComboBoxModel.getElementAt</c>/<c>getSize</c> â†’ the visible item accessors on
/// <see cref="CComboBox"/> (<c>GetItemAt</c>/<c>GetItemCount</c>), which are the same window onto the reducible model;
/// <c>setSelectedIndex</c>/<c>getSelectedItem</c> â†’ the WinForms properties; <c>MLocator</c> is the ported model class, so
/// locator entries resolve their ID the same way.</para>
/// <para><b>Java's <c>common_init</c>:</b> the Java method is dead code â€” it and its <c>s_text</c> reference field are inside
/// a block comment and none of the three constructors calls it (their calls are commented out too). The port keeps it as
/// <see cref="CommonInit"/> so the member set matches Java's, documents every substitution it needs, and does not call it
/// either â€” that is Java's actual behaviour, not a stub.</para>
/// </remarks>
public class VComboBox : CComboBox
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 7632613004262943867L;

    private static readonly CLogger log = CLogger.GetCLogger(typeof(VComboBox));

    /// <summary>
    /// Reference text field the combo box copies its height from (Java <c>private static JTextField s_text</c>).
    /// </summary>
    /// <remarks>
    /// Java: <c>new JTextField(VTextField.DISPLAY_SIZE)</c>. Neither <c>VTextField</c> nor its <c>DISPLAY_SIZE</c> constant
    /// exists in this source level of Adempiere (the class the comment names is absent from
    /// <c>client/src/org/compiere/grid/ed</c>), so the statement could not compile if it were live. The port uses the ported
    /// <see cref="CTextField"/>'s default column count â€” a documented gap: the exact width of Java's reference field is
    /// unknowable from the ported sources. The value is unobservable in Java anyway, because the only reader
    /// (<see cref="CommonInit"/>) is dead code (see its remarks).
    /// </remarks>
    private static readonly CTextField s_text = new();

    /// <summary>
    /// Common setup (Java's commented-out <c>common_init</c>): installs the text-field colours and font, the Adempiere normal
    /// text colour and field background, and the preferred size of <see cref="s_text"/>.
    /// </summary>
    /// <remarks>
    /// <para><b>Java status: dead code.</b> Both <c>common_init</c> and <c>s_text</c> sit inside the block comment that starts
    /// at the "Common Setup" javadoc of the Java source, and every constructor's <c>common_init()</c> call is commented out
    /// too. The port keeps the method (Java's name in PascalCase, never called) so the ported class has the same member set,
    /// and documents the substitutions the body needs:</para>
    /// <list type="bullet">
    /// <item><c>LookAndFeel.installColorsAndFont(this, "TextField.background", "TextField.foreground", "TextField.font")</c> â€”
    /// the ported <see cref="LookAndFeel"/> declares no <c>installColorsAndFont</c> (it is a Swing UI-delegate helper). The same
    /// three UI defaults are read from <see cref="UIManager"/> and assigned to <see cref="Control.BackColor"/>/
    /// <see cref="Control.ForeColor"/>/<see cref="Control.Font"/>, which is all the Java helper did.</item>
    /// <item><c>setForeground(AdempierePLAF.getTextColor_Normal())</c> â†’
    /// <see cref="AdempierePLAF.GetTextColor_Normal"/> assigned to <see cref="Control.ForeColor"/>.</item>
    /// <item><c>setBackground(AdempierePLAF.getFieldBackground_Normal())</c> â†’
    /// <see cref="AdempierePLAF.GetFieldBackground_Normal"/> assigned to <see cref="Control.BackColor"/>.</item>
    /// <item><c>setPreferredSize(s_text.getPreferredSize())</c> â€” a WinForms control has no settable preferred size; the port
    /// records the reference size in <see cref="Control.MinimumSize"/>, the layout hint WinForms does honour.</item>
    /// <item><c>this.setKeySelectionManager(new ComboSelectionManager())</c> stays commented out, as in Java.</item>
    /// </list>
    /// </remarks>
    private void CommonInit()
    {
        //	Java: LookAndFeel.installColorsAndFont(this, "TextField.background", "TextField.foreground", "TextField.font").
        if (UIManager.GetColor("TextField.background") is { } background)
        {
            BackColor = background;
        }

        if (UIManager.GetColor("TextField.foreground") is { } foreground)
        {
            ForeColor = foreground;
        }

        if (UIManager.GetFont("TextField.font") is { } font)
        {
            Font = font;
        }

        //	Java: setForeground(AdempierePLAF.getTextColor_Normal()).
        ForeColor = AdempierePLAF.GetTextColor_Normal();
        //	Java: setBackground(AdempierePLAF.getFieldBackground_Normal()).
        BackColor = AdempierePLAF.GetFieldBackground_Normal();
        //	Java: setPreferredSize(s_text.getPreferredSize()) â€” MinimumSize is the WinForms layout hint (see the remarks).
        var preferredSize = s_text.GetPreferredSize(Size.Empty);
        if (!preferredSize.IsEmpty)
        {
            MinimumSize = preferredSize;
        }

        //	Java: this.setKeySelectionManager(new ComboSelectionManager()) â€” commented out there too.
    }   //  common_init

    /// <summary>The old value, for comparison (Java <c>m_oldValue</c>).</summary>
    private object? m_oldValue;

    /// <summary>Creates an empty combo box (Java <c>VComboBox()</c>).</summary>
    public VComboBox()
    {
        //	Field margin: no extra spacing around the editor (Java's setMargin(BUTTON_INSETS)); the grid layout owns the gaps,
        //	so a combo taller than its row no longer overlaps the row below.
        Margin = Padding.Empty;
    }

    /// <param name="items">the items.</param>
    public VComboBox(object?[] items)
        : base(items)
    {
    }

    /// <summary>Creates a combo box from model items (Java <c>VComboBox(ComboBoxModel)</c>).</summary>
    /// <param name="model">the items.</param>
    public VComboBox(IList<object?> model)
        : base(model)
    {
    }

    /// <summary>
    /// Selects the item whose ID equals <paramref name="key"/> (Java <c>setValue(Object)</c>). <see langword="null"/>
    /// clears the selection; an unknown key leaves nothing selected.
    /// </summary>
    /// <param name="key">the key.</param>
    public new void SetValue(object? key)
    {
        if (key is null)
        {
            SelectedIndex = -1;
            return;
        }

        var size = GetItemCount();
        for (var index = 0; index < size; index++)
        {
            var element = GetItemAt(index);
            string? id;
            if (element is NamePair pair)
            {
                id = pair.GetID();
            }
            else if (element is MLocator locator)
            {
                //	Java: String.valueOf(((MLocator)element).getM_Locator_ID()).
                id = locator.M_Locator_ID.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                log.Severe("Element not NamePair - " + element?.GetType().ToString());
                id = null;
            }

            if (id is null)
            {
                if (key is null)
                {
                    SelectedIndex = index;
                    return;
                }
            }
            else if (id.Equals(key.ToString(), StringComparison.Ordinal))
            {
                SelectedIndex = index;
                return;
            }
        }

        SelectedIndex = -1;
        SelectedItem = null;
    }

    /// <summary>Selects the item whose ID equals the key's string form (Java <c>setValue(int)</c>).</summary>
    /// <param name="key">the key.</param>
    public void SetValueInt(int key) => SetValue(key.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>
    /// The value: the pair's ID as an <see cref="int"/> (key pairs) or a <see cref="string"/> (value pairs), or the raw
    /// selected item (Java <c>getValue</c>).
    /// </summary>
    /// <returns>the value, or <see langword="null"/> when there is no ID.</returns>
    public new object? GetValue()
    {
        var selected = SelectedItem;
        if (selected is NamePair pair)
        {
            if (pair is KeyNamePair keyPair)
            {
                //	-1 returns null.
                return keyPair.GetID() is null ? null : keyPair.Key;
            }

            if (pair is ValueNamePair valuePair)
            {
                //	-1 returns null.
                return valuePair.GetID() is null ? null : valuePair.Value;
            }

            if (pair.GetID() is null)
            {
                return null;
            }

            return int.TryParse(pair.GetID(), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var id)
                ? id
                : null;
        }

        return selected;
    }

    /// <summary>The displayed text: a string item as-is, a pair by name (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public new string GetDisplay()
    {
        var selected = SelectedItem;
        if (selected is null)
        {
            return string.Empty;
        }

        if (selected is string text)
        {
            return text;
        }

        return selected is NamePair pair ? pair.Name : selected.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Filters on the pair's <i>name</i> rather than its <c>ToString</c> (Java <c>isMatchingFilter</c> override), so typing
    /// matches what the user sees.
    /// </summary>
    /// <param name="element">the element.</param>
    /// <returns>the flag.</returns>
    protected override bool IsMatchingFilter(object? element)
        => base.IsMatchingFilter(element is NamePair pair ? pair.Name : element);

    /// <summary>Sets the old value to the current value (Java <c>set_oldValue</c>).</summary>
    public void Set_oldValue() => m_oldValue = GetValue();
    /// <summary>The old value (Java <c>get_oldValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Whether the value differs from the old value (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    public bool HasChanged()
    {
        var current = GetValue();
        if (current is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }
}