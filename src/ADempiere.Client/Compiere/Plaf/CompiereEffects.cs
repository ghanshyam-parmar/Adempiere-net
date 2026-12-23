using System.Drawing;
using Compiere.Drawing;

namespace Compiere.Plaf;

/// <summary>
/// Toolkit-independent reproductions of the Compiere painting effects, drawable through <see cref="IPainter"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why this class exists:</b> Java's <c>CompiereUtils.paint3Deffect</c> and <c>fillRectange</c> are the core of the
/// Compiere look (button bevels, tab gradients, header bevels, task-pane gradients). They only need rectangles and vertical
/// gradients, so the formula lives here once, against <see cref="IPainter"/>, and both UI back ends share it: the WinForms
/// client wraps its <see cref="System.Drawing.Graphics"/> in <c>Compiere.Swing.WinFormsPainter</c>, the planned Avalonia
/// client will wrap its <c>DrawingContext</c>.
/// </para>
/// <para>
/// <b>Exact Java values</b> (<c>org.compiere.plaf.CompiereUtils</c>): <c>COL_1TOP = (255,255,255,128)</c>,
/// <c>COL_1END = (255,255,255,0)</c>, <c>COL_2TOP = (0,0,0,0)</c>, <c>COL_2END = (0,0,0,64)</c>. The upper half of the
/// component gets the first gradient pair, the lower half the second; an "out" effect lights the top half and a pressed
/// ("in") effect lights the bottom half, exactly as Java's <c>paint3Deffect</c> swaps the pairs.
/// </para>
/// <para>
/// <b>Rounded corners</b> are a WinForms-path detail (Java's <c>ROUND</c> is <see langword="false"/> in the client and never
/// assigned); the shared implementation paints the plain rectangular halves, which is the shape Java paints in the client.
/// </para>
/// </remarks>
public static class CompiereEffects
{
    /// <summary>Top colour, white with alpha 128 (Java <c>CompiereUtils.COL_1TOP</c>).</summary>
    public static readonly Color Col1Top = Color.FromArgb(128, 255, 255, 255);

    /// <summary>End of the top gradient, white with alpha 0 (Java <c>COL_1END</c>).</summary>
    public static readonly Color Col1End = Color.FromArgb(0, 255, 255, 255);

    /// <summary>Start of the bottom gradient, black with alpha 0 (Java <c>COL_2TOP</c>).</summary>
    public static readonly Color Col2Top = Color.FromArgb(0, 0, 0, 0);

    /// <summary>End of the bottom gradient, black with alpha 64 (Java <c>COL_2END</c>).</summary>
    public static readonly Color Col2End = Color.FromArgb(64, 0, 0, 0);

    /// <summary>
    /// Paints the two-half 3D effect (Java <c>CompiereUtils.paint3Deffect(Graphics2D, Rectangle, boolean, boolean)</c>).
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the component bounds (control-relative).</param>
    /// <param name="out">whether the effect points out (light top) or in (light bottom).</param>
    public static void Paint3Deffect(IPainter painter, Rectangle bounds, bool @out)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var half = bounds.Height / 2;
        if (half <= 0)
        {
            return;
        }

        //	Upper gradient (Java: GradientPaint(x, y, COL_1TOP -> x, y + h/2, COL_1END) when out).
        painter.FillVerticalGradient(
            new Rectangle(bounds.X, bounds.Y, bounds.Width, half),
            @out ? Col1Top : Col2End,
            @out ? Col1End : Col2Top);

        //	Lower gradient (Java: GradientPaint(x, y + h/2, COL_2TOP -> x, y + h, COL_2END) when out).
        var lowerHeight = bounds.Height - half;
        painter.FillVerticalGradient(
            new Rectangle(bounds.X, bounds.Y + half, bounds.Width, lowerHeight),
            @out ? Col2Top : Col1End,
            @out ? Col2End : Col1Top);
    }
}
