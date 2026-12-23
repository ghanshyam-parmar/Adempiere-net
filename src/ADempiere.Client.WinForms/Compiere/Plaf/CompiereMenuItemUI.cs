namespace Compiere.Plaf;

/// <summary>
/// Menu item UI: the Compiere background of a menu item, with the standard selection background while it is armed. Port of
/// <c>org.compiere.plaf.CompiereMenuItemUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicMenuItemUI</c>, makes the item non-opaque at install time, paints the Compiere background in
/// <c>update</c> and paints it again in <c>paintBackground</c> unless the item is armed (armed items use the standard
/// selection background the base class paints). WinForms menu items paint themselves and the look-and-feel installs no
/// delegates (see <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the menu item's <b>painting
/// helper</b>: the same geometry, the same armed condition and the same background choice.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicMenuItemUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JMenuItem</c> → <see cref="ToolStripMenuItem"/> (the ported
/// <see cref="Compiere.Swing.CMenuItem"/>); <c>Graphics</c> → <see cref="Graphics"/>; <c>Color</c> → <see cref="Color"/>
/// (the <c>bgColor</c> argument stays).</item>
/// <item><c>createUI</c> returns a new instance in Java; the port returns this class because there is no <c>ComponentUI</c>
/// type to return.</item>
/// <item><c>installUI</c>: Java calls the base install and sets <c>opaque</c> to <see langword="false"/> (the menu bar paints
/// the background). The port represents that flag as a transparent <see cref="Control.BackColor"/>.</item>
/// <item><c>update(Graphics, JComponent)</c>: the opaque branch keeps the Java
/// <c>CompiereColor.getDefaultBackground().paint(g, c)</c>; the trailing <c>paint(g, c)</c> is <c>BasicMenuItemUI.paint</c>,
/// which paints the text, the accelerator and the arrow of the item — a WinForms menu item paints those itself.</item>
/// <item><c>paintBackground(Graphics, JMenuItem, Color)</c>: <c>ButtonModel.isArmed()</c> → <see cref="ToolStripItem.Selected"/>
/// (the item is highlighted while the menu is open); an armed item keeps the Java call to the base implementation, expressed
/// as a fill of the item's bounds with the passed <c>bgColor</c> (a WinForms menu item has no overridable
/// default renderer to call), and an unarmed item keeps the Compiere background paint.</item>
/// <item><c>paintBackground</c> is protected and virtual, as it is overridable in Java.</item>
/// </list>
/// </remarks>
public class CompiereMenuItemUI
{
    /// <summary>Creates the menu-item UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereMenuItemUI CreateUI(Control c) => new();

    /// <summary>
    /// Installs the menu item (Java <c>installUI(JComponent)</c>): the item is made non-opaque so the menu bar's background
    /// shows through.
    /// </summary>
    /// <param name="c">the menu item being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — a WinForms menu item is owned by its ToolStrip (no delegate counterpart).
        //	Java: c.setOpaque(false) — use the MenuBarUI background.
        c.BackColor = Color.Transparent;
    }

    /// <summary>
    /// Paints the menu item (Java <c>update(Graphics, JComponent)</c>): an opaque item gets the Compiere background before
    /// its text is painted.
    /// </summary>
    /// <param name="g">the graphics context, translated to the control origin (a WinForms paint event provides this).</param>
    /// <param name="c">the menu item being painted.</param>
    public void Update(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (IsOpaque(c))
        {
            //	Java: CompiereColor bg = CompiereColor.getDefaultBackground(); bg.paint(g, c);
            CompiereColor.GetDefaultBackground().Paint(g, c);
        }

        //	Java: paint(g, c) — BasicMenuItemUI paints the text/accelerator/arrow, which a WinForms menu item paints itself.
    }

    /// <summary>
    /// Paints the item's background (Java <c>paintBackground(Graphics, JMenuItem, Color)</c>): an armed (highlighted) item
    /// keeps the standard selection background, any other item the Compiere background.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="menuItem">the menu item.</param>
    /// <param name="bgColor">the selection background colour Java passed to the base implementation.</param>
    /// <remarks>
    /// Java takes a <c>JMenuItem</c> (a component); the port takes the <see cref="ToolStripItem"/> instead, because a WinForms
    /// menu item is not a <see cref="Control"/> and has no client coordinates. The Compiere gradient/line/texture background
    /// is painted through a <see cref="Control"/> in the rest of the port, so for a menu item the port fills the item's
    /// bounds with the default background's flat colour and records the substitution here.
    /// </remarks>
    protected virtual void PaintBackground(Graphics g, ToolStripItem menuItem, Color bgColor)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(menuItem);

        //	Java: ButtonModel model = menuItem.getModel(); if (model.isArmed()) ...
        if (menuItem.Selected)
        {
            //	Java: super.paintBackground(g, menuItem, bgColor) — fills the item with the selection colour. A WinForms menu
            //	item has no overridable default renderer, so the port fills the same bounds with the same colour.
            using var brush = new SolidBrush(bgColor);
            g.FillRectangle(brush, 0, 0, menuItem.Width, menuItem.Height);
        }
        else
        {
            //	Java: CompiereColor bg = CompiereColor.getDefaultBackground(); bg.paint(g, menuItem);
            using var brush = new SolidBrush(CompiereColor.GetDefaultBackground().GetFlatColor());
            g.FillRectangle(brush, 0, 0, menuItem.Width, menuItem.Height);
        }
    }

    /// <summary>
    /// Whether the control paints its own background (Java <c>JComponent.isOpaque()</c>): the port represents Swing's opaque
    /// flag as a non-transparent <see cref="Control.BackColor"/>.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns><see langword="true"/> when the background is not transparent.</returns>
    private static bool IsOpaque(Control c) => c.BackColor != Color.Transparent;
}
