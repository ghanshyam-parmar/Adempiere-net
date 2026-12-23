namespace Compiere.Plaf;

/// <summary>
/// Table-header UI: fills the header with the Compiere background and paints the 3D bevel. Port of
/// <c>org.compiere.plaf.CompiereTableHeaderUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicTableHeaderUI</c>, whose <c>update</c>/<c>paint</c> fill and paint the header component; this
/// class replaces the background with the Compiere fill and adds the 3D effect after the header cells. A WinForms
/// <see cref="DataGridView"/> paints its column headers itself and the look-and-feel installs no delegates (see
/// <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the header's <b>painting helper</b>: the same order
/// (background, cells, bevel) with the cell painting left to the grid. A caller runs it from the grid's
/// <see cref="DataGridView.CellPainting"/> (or a <see cref="Control.Paint"/> handler restricted to the header band) — the grid
/// paints the cells, and the port adds the background and the bevel around them.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicTableHeaderUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JTableHeader</c> → the grid's column-header band
/// (<see cref="DataGridView.ColumnHeadersHeight"/>); <c>Graphics</c>/<c>Graphics2D</c> → <see cref="Graphics"/>.</item>
/// <item><c>createUI</c> returns a new instance in Java; the port returns this class because there is no <c>ComponentUI</c>
/// type to return.</item>
/// <item><c>installUI</c>: the Java body's live statement is the base install (which attaches the header to the table and
/// installs its listeners); a <see cref="DataGridView"/> has no header component to attach, so there is nothing to install.
/// The remaining Java statements are commented out in the source (<c>setOpaque(true)</c>,
/// <c>putClientProperty(BACKGROUND_FILL, "Y")</c>) and stay documented rather than invented.</item>
/// <item><c>update</c>: <c>c.isOpaque()</c> → <see cref="IsOpaque"/> (the port represents Swing's opaque flag as a
/// non-transparent <see cref="Control.BackColor"/>); the Compiere fill keeps the Java
/// <c>CompiereUtils.fillRectange(g2D, c, ROUND)</c>. The trailing <c>paint(g, c)</c> is the base header painting, which the
/// grid does itself.</item>
/// <item><c>paint</c>: the base call paints the header cells (the grid does that) and the port keeps the Java
/// <c>CompiereUtils.paint3Deffect(g2D, c, ROUND, true)</c>.</item>
/// <item>Java's commented-out <c>CompiereUtils.printParents(c)</c> debug call stays commented out.</item>
/// <item><c>CompiereLookAndFeel.ROUND</c> is a <see langword="protected"/> static field in the port (Java read it from the same
/// package); C# has no package-private access, so the value — the Java default, never assigned by the client — is kept in the
/// local <see cref="ROUND"/> constant (reported as a dependency gap).</item>
/// </list>
/// <para><b>Port note:</b> the Java <c>paint</c> applies the 3D effect to the whole header component. When the port is driven
/// from a grid that also paints rows, the caller must clip <c>g</c> (or paint only the header band) so the
/// effect covers the header, not the rows.</para>
/// </remarks>
public class CompiereTableHeaderUI
{
    /// <summary>
    /// Whether corners are painted round (Java <c>CompiereLookAndFeel.ROUND</c>, which is <see langword="protected"/> in the
    /// port and therefore not readable from here; the Java default, never assigned by the client).
    /// </summary>
    private const bool ROUND = false;

    /// <summary>Creates the table-header UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereTableHeaderUI CreateUI(Control c) => new();

    /// <summary>
    /// Installs the table header (Java <c>installUI(JComponent)</c>): the Java body only called the base install, which
    /// attached the header component to the table; a WinForms grid owns its header, so there is nothing to install.
    /// </summary>
    /// <param name="c">the header (or grid) being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — attaches the JTableHeader to the table and installs its listeners. A DataGridView
        //	paints its own column headers and has no replaceable header component, so there is nothing to attach.
        //	Java's remaining statements are commented out in the source:
        //	//  c.setOpaque(true);
        //	//  c.putClientProperty(CompierePLAF.BACKGROUND_FILL, "Y");
    }

    /// <summary>
    /// Paints the table header (Java <c>update(Graphics, JComponent)</c>): the Compiere background when the header is opaque,
    /// then <see cref="Paint"/>.
    /// </summary>
    /// <param name="g">the graphics context, translated to the header origin (a paint event provides this).</param>
    /// <param name="c">the header (or grid) being painted.</param>
    public void Update(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (IsOpaque(c))
        {
            CompiereUtils.FillRectange(g, c, ROUND);
        }

        //	Java: paint(g, c) — BasicTableHeaderUI paints the header cells, which the WinForms grid does itself.
        Paint(g, c);
    }

    /// <summary>
    /// Paints the 3D box of the header (Java <c>paint(Graphics, JComponent)</c>).
    /// </summary>
    /// <remarks>
    /// Java calls <c>super.paint(g, c)</c> first (the header cells) and then paints the 3D effect unconditionally with the
    /// "out" direction; a WinForms grid paints the cells itself, so the port keeps the effect.
    /// </remarks>
    /// <param name="g">the graphics context.</param>
    /// <param name="c">the header (or grid) being painted.</param>
    public void Paint(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        CompiereUtils.Paint3Deffect(g, c, ROUND, true);
    }

    /// <summary>
    /// Whether the control paints its own background (Java <c>JComponent.isOpaque()</c>): the port represents Swing's opaque
    /// flag as a non-transparent <see cref="Control.BackColor"/>.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns><see langword="true"/> when the background is not transparent.</returns>
    private static bool IsOpaque(Control c) => c.BackColor != Color.Transparent;
}
