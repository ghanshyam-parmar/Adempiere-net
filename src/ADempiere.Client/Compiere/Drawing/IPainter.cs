using System.Drawing;

namespace Compiere.Drawing;

/// <summary>
/// Horizontal alignment of drawn text (Java's <c>SwingConstants.LEFT/CENTER/RIGHT</c> subset the ported painters use).
/// </summary>
public enum CTextAlign
{
    /// <summary>Left aligned.</summary>
    Left,

    /// <summary>Centred.</summary>
    Center,

    /// <summary>Right aligned.</summary>
    Right,
}

/// <summary>
/// The painting surface the ported Java painters draw on, independent of the UI toolkit.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why:</b> Java's <c>ComponentUI</c> painters receive a <c>Graphics</c> and draw the whole widget (Metal button bevels,
/// tab shapes, grid cells, task-pane gradients). The port kept those painters but bound them to WinForms'
/// <c>System.Drawing.Graphics</c>. To share one Java-faithful painter between the WinForms client and the planned Avalonia
/// client, the drawing calls are declared here and each back end implements them
/// (<c>Compiere.Swing.WinFormsPainter</c> over <c>Graphics</c>; an Avalonia painter over <c>DrawingContext</c>).
/// </para>
/// <para>
/// <b>Coordinate space:</b> pixels at 96 DPI / control-relative, i.e. Java's coordinate space for a component painted at
/// its own origin. Clipping and translation follow Java's <c>Graphics.clipRect</c>/<c>translate</c> semantics with the same
/// save/restore discipline.
/// </para>
/// <para>
/// <b>Not a general drawing API:</b> only the primitives the ported painters actually use are declared (rectangles,
/// polygons, lines, vertical gradients, text, images, clip, translate). Adding a primitive means adding it to every back end,
/// so the surface stays deliberately small.
/// </para>
/// </remarks>
public interface IPainter
{
    /// <summary>Fills a rectangle with a solid colour (Java <c>g.fillRect</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <param name="bounds">the rectangle.</param>
    void FillRectangle(Color color, Rectangle bounds);

    /// <summary>Fills a polygon (Java <c>g.fillPolygon</c>), used by the tab and arrow shapes.</summary>
    /// <param name="color">the colour.</param>
    /// <param name="points">the polygon vertices.</param>
    void FillPolygon(Color color, Point[] points);

    /// <summary>Draws a rectangle outline (Java <c>g.drawRect</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <param name="bounds">the rectangle.</param>
    /// <param name="width">the line width in pixels.</param>
    void DrawRectangle(Color color, Rectangle bounds, int width = 1);

    /// <summary>Draws a line (Java <c>g.drawLine</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <param name="from">the start point.</param>
    /// <param name="to">the end point.</param>
    /// <param name="width">the line width in pixels.</param>
    void DrawLine(Color color, Point from, Point to, int width = 1);

    /// <summary>
    /// Fills a rectangle with a vertical two-colour gradient (Java <c>GradientPaint</c>; the Compiere 3D effect and the
    /// tab/task-pane gradients use it).
    /// </summary>
    /// <param name="bounds">the rectangle.</param>
    /// <param name="start">the colour at the top.</param>
    /// <param name="end">the colour at the bottom.</param>
    void FillVerticalGradient(Rectangle bounds, Color start, Color end);

    /// <summary>Draws text inside a rectangle (Java <c>g.drawString</c> + <c>FontMetrics</c>-based centring).</summary>
    /// <param name="text">the text.</param>
    /// <param name="font">the font.</param>
    /// <param name="color">the colour.</param>
    /// <param name="bounds">the layout rectangle.</param>
    /// <param name="align">the horizontal alignment.</param>
    /// <param name="enabled">whether to draw normally (<see langword="false"/> draws greyed text, as Java's disabled state).</param>
    void DrawText(string text, CFont font, Color color, Rectangle bounds, CTextAlign align = CTextAlign.Left,
        bool enabled = true);

    /// <summary>Measures text with a font (Java <c>FontMetrics.stringWidth</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="font">the font.</param>
    /// <returns>the width/height of the text.</returns>
    Size MeasureText(string text, CFont font);

    /// <summary>The line height of a font (Java <c>FontMetrics.getHeight</c>).</summary>
    /// <param name="font">the font.</param>
    /// <returns>the height in pixels.</returns>
    int FontHeight(CFont font);

    /// <summary>Draws an image (Java <c>g.drawImage</c>), scaled into the rectangle.</summary>
    /// <param name="image">the image.</param>
    /// <param name="bounds">the target rectangle.</param>
    void DrawImage(CImage image, Rectangle bounds);

    /// <summary>Intersects the clip with a rectangle (Java <c>g.clipRect</c>).</summary>
    /// <param name="bounds">the clip rectangle.</param>
    void Clip(Rectangle bounds);

    /// <summary>Translates the origin (Java <c>g.translate</c>).</summary>
    /// <param name="x">the x offset.</param>
    /// <param name="y">the y offset.</param>
    void Translate(int x, int y);

    /// <summary>Saves the graphics state, including the clip and the transform (Java's <c>Graphics.create()</c>).</summary>
    /// <returns>a token to pass to <see cref="Restore"/>.</returns>
    object Save();

    /// <summary>Restores a previously saved state (Java <c>g.dispose()</c> of a created graphics).</summary>
    /// <param name="state">the token returned by <see cref="Save"/>.</param>
    void Restore(object state);
}
