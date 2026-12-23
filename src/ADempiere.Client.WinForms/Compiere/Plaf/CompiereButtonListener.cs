using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Plaf;

/// <summary>
/// Button listener that widens a button's mnemonic binding to the window that has the focus. Port of
/// <c>org.compiere.plaf.CompiereButtonListener</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicButtonListener</c>. The base class subscribes the button model and follows its
/// armed/pressed/rollover state; this subclass only replaces the mnemonic key binding. A WinForms button keeps that state in
/// the native control and raises its own events, so there is no base listener <em>to</em> extend and no state to keep: the
/// port class derives from nothing and keeps the mnemonic half — the mask decision and the binding lifecycle.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicButtonListener</c> → no counterpart (see above), hence no base type.</item>
/// <item><c>AbstractButton</c> → <see cref="ButtonBase"/>, the common base of <see cref="Button"/>, <see cref="CheckBox"/>
/// and <see cref="RadioButton"/> and therefore of the ported <see cref="CButton"/>, <see cref="CCheckBox"/>,
/// <see cref="CToggleButton"/> and <see cref="CRadioButton"/>.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JCheckBox</c> → <see cref="CheckBox"/>.</item>
/// <item><c>installKeyboardActions</c>: Java calls the base implementation, which installs the button's input and action
/// maps, and then rebinds the mnemonic. WinForms has no input/action map for a control — keys go to the focused control and
/// a button's Space/Enter activation is native — so the port keeps the method and applies only the mnemonic-binding update
/// that followed the base call.</item>
/// <item><c>InputMap</c>, <c>ComponentInputMapUIResource</c>, <c>KeyStroke</c> and
/// <c>SwingUtilities.replaceUIInputMap</c> → no counterpart. Java bound <em>pressed</em>/<em>released</em> keystrokes for
/// <c>WHEN_IN_FOCUSED_WINDOW</c>; the port records the binding's modifier mask in <see cref="ClientProperties"/> under
/// <see cref="MNEMONIC_MASK_KEY"/> so the information is not lost (read it back with <see cref="GetMnemonicMask"/>). The
/// mnemonic WinForms itself supports is the <c>&amp;</c> prefix of <see cref="Control.Text"/>, which the ported button
/// classes keep in their text.</item>
/// <item><c>InputEvent.ALT_MASK</c>, <c>SHIFT_MASK</c> and <c>CTRL_MASK</c> → private constants with the same numeric
/// values (there is no <c>InputEvent</c> in the port); the masking rule is unchanged.</item>
/// <item><c>PropertyChangeEvent</c> → the ported <see cref="Compiere.Util.PropertyChangeEvent"/>; the event source is
/// <see cref="Compiere.Util.PropertyChangeEvent.Source"/>. A <see cref="ButtonBase"/> raises no property events, so a
/// caller passes the event it has — the same signature the ported button classes expose.</item>
/// <item><c>updateMnemonicBindingX</c> is package-private in Java → <see langword="internal"/> here.</item>
/// <item>Java's <c>b.getClass().getName().indexOf("VButton")</c> test uses the .NET type name; the check is the same.</item>
/// </list>
/// <para><b>Port gaps (documented, nothing faked):</b> the three <c>KeyStroke</c> bindings (<c>mask+m</c> pressed,
/// <c>mask+m</c> released, <c>m</c> released) cannot be registered because WinForms has no per-control input map;
/// <see cref="MNEMONIC_MASK_KEY"/> carries their mask instead. Java's <c>JToggleButton</c> is not a <c>JCheckBox</c>, so
/// the port's check-box test excludes <see cref="CToggleButton"/> (whose port base is a <see cref="CheckBox"/>).</para>
/// </remarks>
public class CompiereButtonListener
{
    /// <summary>The Java property name of a mnemonic change (Java <c>AbstractButton.MNEMONIC_CHANGED_PROPERTY</c>).</summary>
    public const string MNEMONIC_CHANGED_PROPERTY = "mnemonic";

    /// <summary>
    /// Client-property key under which the port stores the modifier mask of the mnemonic binding (port-only; replaces the
    /// Swing <c>WHEN_IN_FOCUSED_WINDOW</c> input-map entries — see the class remarks).
    /// </summary>
    public const string MNEMONIC_MASK_KEY = "CompiereMnemonicMask";

    /// <summary>Java <c>InputEvent.SHIFT_MASK</c>.</summary>
    private const int SHIFT_MASK = 1;

    /// <summary>Java <c>InputEvent.CTRL_MASK</c>.</summary>
    private const int CTRL_MASK = 2;

    /// <summary>Java <c>InputEvent.ALT_MASK</c>.</summary>
    private const int ALT_MASK = 8;

    /// <summary>
    /// The button this listener was created for (Java <c>BasicButtonListener</c>'s private <c>b</c> field, which the Java
    /// constructor stores through <c>super(b)</c>). The port has no base class to hold it, so it is declared here.
    /// </summary>
    private readonly ButtonBase m_button;

    /// <summary>Creates the listener for a button (Java <c>CompiereButtonListener(AbstractButton)</c>).</summary>
    /// <param name="b">the button.</param>
    public CompiereButtonListener(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);
        m_button = b;
    }

    /// <summary>
    /// The button this listener is bound to (port-only read accessor for the Java base-class field; Java kept it private in
    /// <c>BasicButtonListener</c>).
    /// </summary>
    /// <returns>the button.</returns>
    public ButtonBase GetButton() => m_button;

    /// <summary>
    /// Installs the keyboard actions of the button (Java <c>installKeyboardActions(JComponent)</c>): the base call installs
    /// the input/action maps — there is no WinForms counterpart, see the class remarks — and the mnemonic binding is
    /// updated for the component.
    /// </summary>
    /// <param name="c">the component the actions are installed on.</param>
    public void InstallKeyboardActions(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installKeyboardActions(c); — a WinForms control owns its key handling (no counterpart).
        if (c is ButtonBase button)
        {
            UpdateMnemonicBindingX(button);
        }
    }

    /// <summary>
    /// Handles a property change (Java <c>propertyChange(PropertyChangeEvent)</c>): a mnemonic change rebinds the mnemonic,
    /// everything else went to the base listener (which kept the button model in sync — a WinForms button does that itself).
    /// </summary>
    /// <param name="e">the event.</param>
    public void PropertyChange(PropertyChangeEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (string.Equals(e.PropertyName, MNEMONIC_CHANGED_PROPERTY, StringComparison.Ordinal))
        {
            if (e.Source is ButtonBase button)
            {
                UpdateMnemonicBindingX(button);
            }

            return;
        }

        //	Java: super.propertyChange(e) — updates the button model, which the WinForms button maintains natively.
    }

    /// <summary>
    /// Updates the mnemonic binding of a button (Java <c>updateMnemonicBindingX(AbstractButton)</c>): a button without a
    /// mnemonic clears the binding, a button with one gets the modifier mask of its kind — <c>ALT</c> for an ordinary
    /// button, <c>SHIFT+CTRL</c> for a check box or a class whose name contains <c>VButton</c>.
    /// </summary>
    /// <param name="b">the button.</param>
    internal void UpdateMnemonicBindingX(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);

        var mnemonic = GetMnemonic(b);
        if (mnemonic != 0)
        {
            //	Java: int mask = InputEvent.ALT_MASK (default buttons).
            var mask = ALT_MASK;
            var className = b.GetType().FullName ?? string.Empty;
            //	Java: if (b instanceof JCheckBox || className.indexOf("VButton") != -1) mask = SHIFT_MASK + CTRL_MASK.
            //	CToggleButton is a JToggleButton in Java, not a JCheckBox, so it is not treated as a check box here.
            if ((b is CheckBox and not CToggleButton) || className.Contains("VButton", StringComparison.Ordinal))
            {
                mask = SHIFT_MASK + CTRL_MASK;
            }

            //	Java: map.put(KeyStroke…, "pressed"/"released") on the WHEN_IN_FOCUSED_WINDOW input map. The port keeps the
            //	mask of those bindings; WinForms has no input map to hold the strokes themselves.
            ClientProperties.Put(b, MNEMONIC_MASK_KEY, mask);
        }
        else
        {
            //	Java: InputMap map = getUIInputMap(...); if (map != null) map.clear();
            ClientProperties.Remove(b, MNEMONIC_MASK_KEY);
        }
    }

    /// <summary>
    /// The modifier mask of the mnemonic binding stored for a button (port-only; see <see cref="MNEMONIC_MASK_KEY"/>).
    /// </summary>
    /// <param name="b">the button.</param>
    /// <returns>the mask, or <see langword="null"/> when the button has no mnemonic binding.</returns>
    public static int? GetMnemonicMask(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);
        return ClientProperties.Get(b, MNEMONIC_MASK_KEY) is int mask ? mask : null;
    }

    /// <summary>
    /// The mnemonic of a button (Java <c>AbstractButton.getMnemonic()</c>): the character the ported button class stores, or
    /// — for a button class that has no mnemonic field — the <c>&amp;</c> mnemonic of its text, which is how WinForms
    /// expresses it.
    /// </summary>
    /// <param name="b">the button.</param>
    /// <returns>the mnemonic character, or <c>'\0'</c> when there is none.</returns>
    public static char GetMnemonic(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);

        return b switch
        {
            CButton button => button.Mnemonic,
            CCheckBox checkBox => checkBox.Mnemonic,
            CRadioButton radioButton => radioButton.Mnemonic,
            _ => MnemonicFromText(b.Text),
        };
    }

    /// <summary>Reads the <c>&amp;</c> mnemonic marker of a text (the WinForms form of a mnemonic).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the character, or <c>'\0'</c>.</returns>
    private static char MnemonicFromText(string? text)
    {
        if (text is null)
        {
            return '\0';
        }

        var position = text.IndexOf('&', StringComparison.Ordinal);
        if (position == -1 || position + 1 >= text.Length)
        {
            return '\0';
        }

        var mnemonic = char.ToUpperInvariant(text[position + 1]);
        return mnemonic == ' ' ? '\0' : mnemonic;
    }
}
