namespace Compiere.Plaf;

/// <summary>
/// Radio-button UI. Port of <c>org.compiere.plaf.CompiereRadioButtonUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalRadioButtonUI</c> and only makes the radio button non-opaque at install time. WinForms radio
/// buttons paint themselves and the look-and-feel installs no delegates (see <see cref="CompiereLookAndFeel"/>), so the port
/// keeps the class with that one contribution, expressed on the control.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalRadioButtonUI</c>/<c>BasicRadioButtonUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the
/// class derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>AbstractButton</c> → <see cref="ButtonBase"/>; <c>JRadioButton</c> →
/// <see cref="Compiere.Swing.CRadioButton"/> (a <see cref="RadioButton"/>).</item>
/// <item><c>createUI</c> returns the shared instance in Java; the port returns the shared instance of this class (there is no
/// <c>ComponentUI</c> type to return) and keeps the unused argument for signature parity.</item>
/// <item><c>installDefaults(AbstractButton)</c>: Java installs the <c>RadioButton.*</c> colours/font through the base class
/// and then clears the opaque flag. The port's look-and-feel publishes <c>Button.*</c> (not <c>RadioButton.*</c>) and its
/// opaque flag <em>is</em> the background, so only the override's own statement survives: the button is transparent and lets
/// the panel background show through.</item>
/// </list>
/// </remarks>
public class CompiereRadioButtonUI
{
    /// <summary>Creates (or returns the shared) radio-button UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>the shared instance.</returns>
    public static CompiereRadioButtonUI CreateUI(Control c) => s_radioButtonUI;

    /// <summary>The shared UI instance (Java <c>s_radioButtonUI</c>).</summary>
    private static readonly CompiereRadioButtonUI s_radioButtonUI = new();

    /// <summary>
    /// Installs the button defaults (Java <c>installDefaults(AbstractButton)</c>); the port's surviving effect is that the
    /// radio button is not opaque.
    /// </summary>
    /// <param name="b">the radio button.</param>
    public void InstallDefaults(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);

        //	Java: super.installDefaults(b) — installs RadioButton.* colours/font; the port has no RadioButton.* keys and its
        //	opaque flag is the background, so only the override's own statement is applied (see the class remarks).
        //	Java: b.setOpaque(false).
        b.BackColor = Color.Transparent;
    }
}
