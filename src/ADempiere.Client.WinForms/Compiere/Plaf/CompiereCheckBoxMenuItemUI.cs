namespace Compiere.Plaf;

/// <summary>
/// Menu check-box UI. Port of <c>org.compiere.plaf.CompiereCheckBoxMenuItemUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicCheckBoxMenuItemUI</c>, but its <c>createUI</c> returns a <see cref="CompiereMenuItemUI"/> —
/// the menu-item UI, not this class — so the class exists for its <c>installUI</c> override alone. The port keeps exactly
/// that: the factory returns the menu-item UI, and the install behaviour is expressed on the WinForms menu item
/// (<see cref="ToolStripMenuItem"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicCheckBoxMenuItemUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives from
/// nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JCheckBoxMenuItem</c> → <see cref="ToolStripMenuItem"/> with
/// <see cref="ToolStripMenuItem.CheckOnClick"/> (the ported <see cref="Compiere.Swing.CCheckBoxMenuItem"/>).</item>
/// <item><c>createUI(JComponent)</c> returns <see cref="CompiereMenuItemUI"/> here as it does in Java; it is
/// <see langword="static"/> and ignores its argument, as Java does.</item>
/// <item><c>super.installUI(c)</c> installs the Swing menu item's UI defaults and listeners; a WinForms menu item is drawn
/// and handled by its <see cref="ToolStrip"/>, so there is no delegate to install. What the Java override added is kept:
/// <c>setOpaque(false)</c> → a transparent <see cref="Control.BackColor"/>, the port's representation of Swing's opaque
/// flag (the menu bar paints the background).</item>
/// </list>
/// </remarks>
public class CompiereCheckBoxMenuItemUI
{
    /// <summary>
    /// Creates the menu item UI (Java <c>createUI(JComponent)</c>): Java returns a <see cref="CompiereMenuItemUI"/> here,
    /// not an instance of this class.
    /// </summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new menu-item UI.</returns>
    public static CompiereMenuItemUI CreateUI(Control c) => new();

    /// <summary>
    /// Installs the menu item (Java <c>installUI(JComponent)</c>): the menu item is made non-opaque so the menu bar's
    /// background shows through.
    /// </summary>
    /// <param name="c">the menu item being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — a WinForms menu item is owned by its ToolStrip (no delegate counterpart).
        //	Java: c.setOpaque(false) — use the MenuBarUI background.
        c.BackColor = Color.Transparent;
    }
}
