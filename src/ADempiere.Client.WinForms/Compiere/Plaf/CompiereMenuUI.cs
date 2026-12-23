namespace Compiere.Plaf;

/// <summary>
/// Menu UI: the main menu's non-opaque item container. Port of <c>org.compiere.plaf.CompiereMenuUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicMenuUI</c> and overrides <c>installUI</c> only, to clear the menu's opaque flag so the menu bar's
/// background shows through. WinForms menus paint themselves and the look-and-feel installs no delegates (see
/// <see cref="CompiereLookAndFeel"/>), so the port keeps the class with the one contribution Java made, expressed on the
/// control.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicMenuUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JMenu</c> → <see cref="ToolStripMenuItem"/> (a WinForms drop-down
/// menu is a menu item with a <see cref="ToolStripItem.Owner"/> chain).</item>
/// <item><c>createUI</c> returns a new instance in Java; the port returns this class because there is no <c>ComponentUI</c>
/// type to return.</item>
/// <item><c>installUI</c>: Java calls the base install and sets <c>opaque</c> to <see langword="false"/>; the port represents
/// that flag as a transparent <see cref="Control.BackColor"/> — the menu bar paints the background.</item>
/// </list>
/// </remarks>
public class CompiereMenuUI
{
    /// <summary>Creates the menu UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="x">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereMenuUI CreateUI(Control x) => new();

    /// <summary>
    /// Installs the menu (Java <c>installUI(JComponent)</c>): the menu is made non-opaque so the menu bar's background shows
    /// through.
    /// </summary>
    /// <param name="c">the menu being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — a WinForms menu is drawn by its ToolStrip (no delegate counterpart).
        //	Java: c.setOpaque(false) — use the MenuBarUI background.
        c.BackColor = Color.Transparent;
    }
}
