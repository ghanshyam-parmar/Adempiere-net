namespace Compiere.Swing;

/// <summary>
/// A border with a drop shadow, extracted from the JGoodies look demo. Port of
/// <c>org.compiere.swing.ShadowBorder</c>.
/// </summary>
/// <remarks>
/// <para>The paint geometry is reproduced pixel for pixel: a solid frame inset by one pixel, then two translucent shadow
/// lines along the right and bottom edges, with the Java <c>Colors</c> composed from the <c>controlShadow</c> UI key.</para>
/// <para><b>Documented substitutions:</b> <c>AbstractBorder</c> → the ported <see cref="AbstractBorder"/>;
/// <c>Insets</c> → <see cref="Padding"/>; <c>UIManager.getColor("controlShadow")</c> → the ported
/// <see cref="UIManager"/>, with the same <see cref="Color.Gray"/> fallback; <c>g.translate</c> becomes explicit coordinate
/// offsets, since the port's <see cref="Border.PaintBorder"/> contract already receives the border rectangle.</para>
/// </remarks>
public class ShadowBorder : AbstractBorder
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 4027643023639628783L;

    /// <summary>The border insets (Java <c>INSETS</c>).</summary>
    private static readonly Padding Insets = new(1, 1, 3, 3);

    /// <summary>The border insets (Java <c>getBorderInsets</c>).</summary>
    /// <param name="c">the control.</param>
    /// <returns>the insets.</returns>
    public override Padding GetBorderInsets(Control? c) => Insets;

    /// <summary>The border insets, reusing the caller's value (Java <c>getBorderInsets(Component, Insets)</c>).</summary>
    /// <param name="c">the control.</param>
    /// <param name="insets">the values to reuse.</param>
    /// <returns>the insets.</returns>
    public override Padding GetBorderInsets(Control? c, Padding insets) => Insets;

    /// <summary>Paints the frame and its drop shadow (Java <c>paintBorder</c>).</summary>
    /// <param name="c">the control.</param>
    /// <param name="g">the graphics.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
    {
        var shadow = UIManager.GetColor("controlShadow") ?? Color.Gray;
        var lightShadow = Color.FromArgb(170, shadow.R, shadow.G, shadow.B);
        var lighterShadow = Color.FromArgb(70, shadow.R, shadow.G, shadow.B);

        //	Java: g.translate(x, y) — the port's contract is already relative to the border rectangle.
        var w = width;
        var h = height;

        using (var brush = new SolidBrush(shadow))
        {
            g.FillRectangle(brush, x, y, w - 3, 1);
            g.FillRectangle(brush, x, y, 1, h - 3);
            g.FillRectangle(brush, x + w - 3, y + 1, 1, h - 3);
            g.FillRectangle(brush, x + 1, y + h - 3, w - 3, 1);
        }

        //	Shadow line 1.
        using (var brush = new SolidBrush(lightShadow))
        {
            g.FillRectangle(brush, x + w - 3, y, 1, 1);
            g.FillRectangle(brush, x, y + h - 3, 1, 1);
            g.FillRectangle(brush, x + w - 2, y + 1, 1, h - 3);
            g.FillRectangle(brush, x + 1, y + h - 2, w - 3, 1);
        }

        //	Shadow line 2.
        using (var brush = new SolidBrush(lighterShadow))
        {
            g.FillRectangle(brush, x + w - 2, y, 1, 1);
            g.FillRectangle(brush, x, y + h - 2, 1, 1);
            g.FillRectangle(brush, x + w - 2, y + h - 2, 1, 1);
            g.FillRectangle(brush, x + w - 1, y + 1, 1, h - 2);
            g.FillRectangle(brush, x + 1, y + h - 1, w - 2, 1);
        }
    }
}
