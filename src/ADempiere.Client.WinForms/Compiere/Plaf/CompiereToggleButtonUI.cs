namespace Compiere.Plaf;

/// <summary>
/// Toggle-button UI: paints the Compiere background and the 3D bevel of a toggle button. Port of
/// <c>org.compiere.plaf.CompiereToggleButtonUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalToggleButtonUI</c>, makes the button non-opaque at install time and paints the background plus
/// the 3D bevel (which always points out unless the button is pressed or selected, without the
/// <c>isBorderPainted</c> condition its sibling <see cref="CompiereButtonUI"/> has). WinForms toggle buttons paint themselves
/// and the look-and-feel installs no delegates (see <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the
/// button's <b>painting helper</b>, with the same geometry and order.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalToggleButtonUI</c>/<c>BasicToggleButtonUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the
/// class derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>Graphics</c>/<c>Graphics2D</c> → <see cref="Graphics"/>;
/// <c>AbstractButton</c> → <see cref="ButtonBase"/>; <c>JToggleButton</c> → the ported
/// <see cref="Compiere.Swing.CToggleButton"/> (a <see cref="CheckBox"/> with <see cref="Appearance.Button"/>).</item>
/// <item><c>createUI</c> returns the shared instance in Java; the port returns the shared instance of this class and keeps the
/// unused argument for signature parity.</item>
/// <item><c>installDefaults(AbstractButton)</c>: Java installs the <c>ToggleButton.*</c> colours/font through the base class and
/// then clears the opaque flag. The port's look-and-feel publishes <c>Button.*</c> and its opaque flag <em>is</em> the
/// background, so only the override's own statement survives (the button is transparent).</item>
/// <item><c>update(Graphics, JComponent)</c>: <c>c.isOpaque()</c> → <see cref="IsOpaque"/> (a non-transparent
/// <see cref="Control.BackColor"/>), then the Java <c>CompiereUtils.fillRectange(g2D, c, ROUND)</c> and <c>paint</c> are
/// kept. Java's <c>AdempiereColor.getDefaultBackground().paint(g, c)</c> alternative in that line is commented out in the
/// source and stays so.</item>
/// <item><c>paint(Graphics, JComponent)</c>: the base call paints the text/icon/border (the WinForms button does that) and the
/// port keeps the Java <c>CompiereUtils.paint3Deffect(g2D, c, ROUND, !in)</c> with <c>in = isPressed() || isSelected()</c>,
/// where pressed → <see cref="Control.Capture"/> and selected → <see cref="CheckBox.Checked"/>/
/// <see cref="RadioButton.Checked"/>.</item>
/// <item><c>paintButtonPressed</c> is protected and empty in Java (its body is commented out); the port keeps it empty, which is
/// the complete Java behaviour.</item>
/// <item><c>CompiereLookAndFeel.ROUND</c> is a <see langword="protected"/> static field in the port (Java read it from the same
/// package); C# has no package-private access, so the value — the Java default, never assigned by the client — is kept in the
/// local <see cref="ROUND"/> constant (reported as a dependency gap).</item>
/// </list>
/// </remarks>
public class CompiereToggleButtonUI
{
    /// <summary>
    /// Whether corners are painted round (Java <c>CompiereLookAndFeel.ROUND</c>, which is <see langword="protected"/> in the
    /// port and therefore not readable from here; the Java default, never assigned by the client).
    /// </summary>
    private const bool ROUND = false;

    /// <summary>Creates (or returns the shared) toggle-button UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>the shared instance.</returns>
    public static CompiereToggleButtonUI CreateUI(Control c) => s_toggleButtonUI;

    /// <summary>The shared UI instance (Java <c>s_toggleButtonUI</c>).</summary>
    private static readonly CompiereToggleButtonUI s_toggleButtonUI = new();

    /// <summary>
    /// Installs the button defaults (Java <c>installDefaults(AbstractButton)</c>); the port's surviving effect is that the
    /// toggle button is not opaque.
    /// </summary>
    /// <param name="b">the toggle button.</param>
    public void InstallDefaults(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);

        //	Java: super.installDefaults(b) — installs ToggleButton.* colours/font; the port has no ToggleButton.* keys and its
        //	opaque flag is the background, so only the override's own statement is applied (see the class remarks).
        //	Java: b.setOpaque(false).
        b.BackColor = Color.Transparent;
    }

    /// <summary>
    /// Paints the toggle button (Java <c>update(Graphics, JComponent)</c>): the flat Compiere background when the button is
    /// opaque, then <see cref="Paint"/>.
    /// </summary>
    /// <param name="g">the graphics context, translated to the control origin (a WinForms paint event provides this).</param>
    /// <param name="c">the control being painted.</param>
    public void Update(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (IsOpaque(c))
        {
            CompiereUtils.FillRectange(g, c, ROUND);
        }

        Paint(g, c);
    }

    /// <summary>
    /// Paints the 3D box of the toggle button (Java <c>paint(Graphics, JComponent)</c>).
    /// </summary>
    /// <remarks>
    /// Java calls <c>super.paint(g, c)</c> first (text/icon/border, which the WinForms button paints itself) and then the 3D
    /// effect, which points in when the button is pressed or selected. Java cast <paramref name="c"/> to
    /// <c>AbstractButton</c>; the port returns for anything else instead of throwing.
    /// </remarks>
    /// <param name="g">the graphics context.</param>
    /// <param name="c">the control being painted.</param>
    public void Paint(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (c is not ButtonBase button)
        {
            return;
        }

        var pressed = IsPressed(button) || IsSelected(button);
        CompiereUtils.Paint3Deffect(g, button, ROUND, !pressed);
    }

    /// <summary>
    /// Paints the pressed button (Java <c>paintButtonPressed(Graphics, AbstractButton)</c>): a no-op that deliberately keeps
    /// the default colour, because the Java body is commented out.
    /// </summary>
    /// <param name="g">the graphics context (unused, as in Java).</param>
    /// <param name="b">the button (unused, as in Java).</param>
    protected virtual void PaintButtonPressed(Graphics g, ButtonBase b)
    {
        _ = g;
        _ = b;
    }

    /// <summary>
    /// Whether the control paints its own background (Java <c>JComponent.isOpaque()</c>): the port represents Swing's opaque
    /// flag as a non-transparent <see cref="Control.BackColor"/>.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns><see langword="true"/> when the background is not transparent.</returns>
    private static bool IsOpaque(Control c) => c.BackColor != Color.Transparent;

    /// <summary>
    /// Whether the button is currently held down (the port's stand-in for <c>ButtonModel.isPressed()</c>): a WinForms button
    /// captures the mouse while it is pressed.
    /// </summary>
    /// <param name="button">the button.</param>
    /// <returns><see langword="true"/> while pressed.</returns>
    private static bool IsPressed(ButtonBase button) => button.Capture;

    /// <summary>Whether the button is selected (the port's stand-in for <c>ButtonModel.isSelected()</c>).</summary>
    /// <param name="button">the button.</param>
    /// <returns><see langword="true"/> for a checked check box or radio button; <see langword="false"/> otherwise.</returns>
    private static bool IsSelected(ButtonBase button) => button switch
    {
        CheckBox checkBox => checkBox.Checked,
        RadioButton radioButton => radioButton.Checked,
        _ => false,
    };
}
