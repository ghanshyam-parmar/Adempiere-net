namespace Compiere.Plaf;

/// <summary>
/// Check-box UI. Port of <c>org.compiere.plaf.CompiereCheckBoxUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalCheckBoxUI</c> and only adds two things: the check box is made non-opaque and it gets the
/// Compiere button listener (so a check box in a tab is reached with <c>Shift+Ctrl+&lt;mnemonic&gt;</c> rather than
/// <c>Alt+&lt;mnemonic&gt;</c>). WinForms check boxes paint themselves and the look-and-feel installs no delegates (see
/// <see cref="CompiereLookAndFeel"/>), so the port keeps the class with the same two contributions, expressible on the
/// control.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalCheckBoxUI</c>/<c>BasicCheckBoxUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class
/// derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>AbstractButton</c> → <see cref="ButtonBase"/>; <c>JCheckBox</c> →
/// <see cref="Compiere.Swing.CCheckBox"/> (a <see cref="CheckBox"/>).</item>
/// <item><c>createUI</c> returns the shared instance in Java; the port returns the shared instance of this class (there is
/// no <c>ComponentUI</c> type to return) and keeps the unused argument for signature parity.</item>
/// <item><c>installDefaults(AbstractButton)</c>: Java installs the <c>CheckBox.background</c>/<c>foreground</c>/<c>font</c>
/// defaults through the base class and then clears the opaque flag. The port's look-and-feel publishes
/// <c>Button.*</c> (not <c>CheckBox.*</c>), and its opaque flag <em>is</em> the background (transparent = not opaque), so a
/// colour cannot be installed without making the control opaque; the override's own statement survives — the check box is
/// transparent so the panel background shows through. The font/foreground come from the WinForms control and the theme.</item>
/// <item><c>BasicButtonListener</c> → <see cref="CompiereButtonListener"/>; <c>createButtonListener</c> is protected and
/// virtual, as it is in Java.</item>
/// </list>
/// </remarks>
public class CompiereCheckBoxUI
{
    /// <summary>Creates (or returns the shared) check-box UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="b">the component (unused, as in Java).</param>
    /// <returns>the shared instance.</returns>
    public static CompiereCheckBoxUI CreateUI(Control b) => s_checkBoxUI;

    /// <summary>The shared UI instance (Java <c>s_checkBoxUI</c>).</summary>
    private static readonly CompiereCheckBoxUI s_checkBoxUI = new();

    /// <summary>
    /// Installs the button defaults (Java <c>installDefaults(AbstractButton)</c>); the port's surviving effect is that the
    /// check box is not opaque.
    /// </summary>
    /// <param name="b">the check box.</param>
    public void InstallDefaults(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);

        //	Java: super.installDefaults(b) — installs CheckBox.* colours/font; the port has no CheckBox.* keys and its
        //	opaque flag is the background, so only the override's own statement is applied (see the class remarks).
        //	Java: b.setOpaque(false).
        b.BackColor = Color.Transparent;
    }

    /// <summary>
    /// Creates the button listener of the check box (Java <c>createButtonListener(AbstractButton)</c>).
    /// </summary>
    /// <param name="b">the button.</param>
    /// <returns>the Compiere button listener.</returns>
    protected virtual CompiereButtonListener CreateButtonListener(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);
        return new CompiereButtonListener(b);
    }
}
