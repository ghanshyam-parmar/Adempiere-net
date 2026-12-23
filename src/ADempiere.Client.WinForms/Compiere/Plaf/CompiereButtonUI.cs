namespace Compiere.Plaf;

/// <summary>
/// Button UI: paints the Compiere background and the 3D bevel of a button. Port of
/// <c>org.compiere.plaf.CompiereButtonUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalButtonUI</c> and is installed by the look-and-feel as the button's <c>ComponentUI</c>; the
/// base class paints the text, the icon and the border, and this class adds the Compiere background fill and the 3D
/// bevel. WinForms buttons paint themselves and the look-and-feel installs no delegates (see
/// <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the button's <b>painting helper</b>: the same
/// geometry, the same conditions and the same order as the Java <c>update</c>/<c>paint</c>. A caller runs it from a
/// <see cref="Control.Paint"/> handler (<c>ui.Update(e.Graphics, button)</c> or <c>ui.Paint(e.Graphics, button)</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalButtonUI</c>/<c>BasicButtonUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type): the class
/// derives from nothing and the base-class painting of the text/icon/border is left to the WinForms control.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>Graphics</c>/<c>Graphics2D</c> → <see cref="Graphics"/> (the
/// Compiere helpers take the same); <c>AbstractButton</c> → <see cref="ButtonBase"/>.</item>
/// <item><c>createUI</c> returns the shared instance in Java; the port keeps a shared instance but returns this class
/// (there is no <c>ComponentUI</c> type to return), and the <c>c</c> argument stays for signature parity
/// although Java ignores it as well.</item>
/// <item><c>JComponent.isOpaque()</c> → <see cref="IsOpaque"/>: the port represents Swing's opaque flag as a
/// non-transparent <see cref="Control.BackColor"/>, the convention <see cref="Compiere.Swing.CPanel"/> and
/// <see cref="Compiere.Swing.CScrollPane"/> already use.</item>
/// <item><c>ButtonModel.isPressed()</c> → <see cref="Control.Capture"/>, the WinForms signal that the button is held
/// down; <c>ButtonModel.isSelected()</c> → <see cref="CheckBox.Checked"/>/<see cref="RadioButton.Checked"/> (a plain
/// <see cref="Button"/> has no selected state and reports <see langword="false"/>, exactly as its Java model would).</item>
/// <item><c>AbstractButton.isBorderPainted()</c> → no counterpart: a WinForms button always paints its border according to
/// its <see cref="ButtonBase.FlatStyle"/>, so the 3D effect is painted whenever the control is opaque (the Java condition
/// <c>isOpaque() &amp;&amp; isBorderPainted()</c> reduced to the half that exists).</item>
/// <item><c>JToolBar</c> → <see cref="ToolStrip"/>; <c>getParent()</c> → <see cref="Control.Parent"/>.</item>
/// <item><c>BasicButtonListener</c> → <see cref="CompiereButtonListener"/>; <c>createButtonListener</c> is
/// <see langword="protected"/> and virtual, as the Java method is overridable.</item>
/// <item><c>paintButtonPressed</c> is protected and empty in Java (its body is commented out so a pressed button keeps the
/// default colour); the port keeps it empty, which is the complete Java behaviour, not a stub.</item>
/// <item><c>CompiereLookAndFeel.ROUND</c> is read by Java from the look-and-feel's <c>protected</c> static field. C# has no
/// package-private access, so a <see langword="protected"/> member of <see cref="CompiereLookAndFeel"/> is not readable here;
/// the value — the Java default, which nothing in the client ever assigns — is kept in the local <see cref="ROUND"/>
/// constant (reported as a dependency gap: widening the port field to <see langword="internal"/> would let this class read
/// it).</item>
/// </list>
/// </remarks>
public class CompiereButtonUI
{
    /// <summary>
    /// Whether corners are painted round (Java <c>CompiereLookAndFeel.ROUND</c>, which is <see langword="protected"/> in the
    /// port and therefore not readable from here; the Java default, never assigned by the client).
    /// </summary>
    private const bool ROUND = false;

    /// <summary>Creates (or returns the shared) button UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="c">the component the UI is created for (unused, as in Java).</param>
    /// <returns>the shared instance.</returns>
    public static CompiereButtonUI CreateUI(Control c) => s_buttonUI;

    /// <summary>The shared UI instance (Java <c>s_buttonUI</c>).</summary>
    private static readonly CompiereButtonUI s_buttonUI = new();

    /// <summary>
    /// Paints the button (Java <c>update(Graphics, JComponent)</c>): the background is filled with the control's Compiere
    /// or flat background when the control is opaque, then <see cref="Paint"/> adds the bevel.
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
    /// Paints the 3D bevel of the button (Java <c>paint(Graphics, JComponent)</c>).
    /// </summary>
    /// <remarks>
    /// Java calls <c>super.paint(g, c)</c> first, which paints the text, the icon and the border; a WinForms button paints
    /// those itself, so the port keeps only the part Java added: the bevel, pointing out unless the button is pressed or
    /// selected. Java cast <paramref name="c"/> to <c>AbstractButton</c> and would throw <c>ClassCastException</c> for
    /// anything else; the port returns instead, because the bevel is only meaningful for a button.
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
        if (IsOpaque(button))
        {
            CompiereUtils.Paint3Deffect(g, button, ROUND, !pressed);
        }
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
    /// Whether the component is a button of a tool bar (Java <c>isToolBarButton(JComponent)</c>, package-private in Java).
    /// </summary>
    /// <param name="c">the component.</param>
    /// <returns><see langword="true"/> when the parent is a <see cref="ToolStrip"/>.</returns>
    internal bool IsToolBarButton(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Parent is ToolStrip;
    }

    /// <summary>
    /// Creates the button listener (Java <c>createButtonListener(AbstractButton)</c>).
    /// </summary>
    /// <param name="b">the button.</param>
    /// <returns>the Compiere button listener.</returns>
    protected virtual CompiereButtonListener CreateButtonListener(ButtonBase b)
    {
        ArgumentNullException.ThrowIfNull(b);
        return new CompiereButtonListener(b);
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
