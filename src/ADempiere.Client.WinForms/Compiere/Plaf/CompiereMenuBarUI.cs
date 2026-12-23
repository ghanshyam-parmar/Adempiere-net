namespace Compiere.Plaf;

/// <summary>
/// Menu bar UI: paints the main menu's Compiere background. Port of <c>org.compiere.plaf.CompiereMenuBarUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalMenuBarUI</c>, makes the menu bar opaque at install time and paints the Compiere background
/// (or the flat background colour when the bar is not opaque) before the menus are painted. WinForms menu bars paint
/// themselves and the look-and-feel installs no delegates (see <see cref="CompiereLookAndFeel"/>), so the port keeps the
/// class as the menu bar's <b>painting helper</b>: a caller runs <see cref="Update"/> from a <see cref="Control.Paint"/>
/// handler. A <see cref="MenuStrip"/> paints its own area, so the Java band is drawn before its menus only when the caller
/// paints first.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalMenuBarUI</c>/<c>BasicMenuBarUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class
/// derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JMenuBar</c> → <see cref="MenuStrip"/>; <c>Graphics</c> →
/// <see cref="Graphics"/>.</item>
/// <item><c>createUI</c> returns a new instance in Java (this UI is not shared); the port returns this class because there is
/// no <c>ComponentUI</c> type to return.</item>
/// <item><c>installUI</c>: Java calls the base install and sets <c>opaque</c> to <see langword="true"/>. The port installs the
/// background the Java <c>update</c> paints for an opaque bar — the flat colour of
/// <see cref="CompiereColor.GetDefaultBackground"/> — because the port represents Swing's opaque flag as a non-transparent
/// <see cref="Control.BackColor"/>.</item>
/// <item><c>update(Graphics, JComponent)</c>: the opaque branch keeps the Java
/// <c>CompiereColor.getDefaultBackground().paint(g, c)</c>; the non-opaque branch keeps the Java flat fill
/// <c>g.fillRect(0, 0, width, height)</c> with the control's background. The trailing <c>paint(g, c)</c> is
/// <c>MetalMenuBarUI.paint</c>, which paints the bar's menus — a WinForms menu bar paints them itself.</item>
/// </list>
/// </remarks>
public class CompiereMenuBarUI
{
    /// <summary>Creates the menu-bar UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="x">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereMenuBarUI CreateUI(Control x) => new();

    /// <summary>
    /// Installs the menu bar (Java <c>installUI(JComponent)</c>): the bar is made opaque and shows the Compiere background.
    /// </summary>
    /// <param name="c">the menu bar being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — a WinForms menu bar is owned by its window (no delegate counterpart).
        //	Java: c.setOpaque(true) — the opaque flag is the background colour in the port; the colour is the one update()
        //	paints for an opaque bar.
        c.BackColor = CompiereColor.GetDefaultBackground().GetFlatColor();
    }

    /// <summary>
    /// Paints the menu bar's background (Java <c>update(Graphics, JComponent)</c>): the Compiere background when the bar is
    /// opaque, the flat background colour otherwise; then the bar's menus.
    /// </summary>
    /// <param name="g">the graphics context, translated to the control origin (a WinForms paint event provides this).</param>
    /// <param name="c">the menu bar being painted.</param>
    public void Update(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (IsOpaque(c))
        {
            //	Java: CompiereColor bg = CompiereColor.getDefaultBackground(); bg.paint(g, c);
            CompiereColor.GetDefaultBackground().Paint(g, c);
        }
        else
        {
            //	Java: g.setColor(c.getBackground()); g.fillRect(0, 0, c.getWidth(), c.getHeight());
            using var brush = new SolidBrush(c.BackColor);
            g.FillRectangle(brush, 0, 0, c.Width, c.Height);
        }

        //	Java: paint(g, c) — MetalMenuBarUI paints the bar's menus, which a WinForms menu bar paints itself.
    }

    /// <summary>
    /// Whether the control paints its own background (Java <c>JComponent.isOpaque()</c>): the port represents Swing's opaque
    /// flag as a non-transparent <see cref="Control.BackColor"/>.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns><see langword="true"/> when the background is not transparent.</returns>
    private static bool IsOpaque(Control c) => c.BackColor != Color.Transparent;
}
