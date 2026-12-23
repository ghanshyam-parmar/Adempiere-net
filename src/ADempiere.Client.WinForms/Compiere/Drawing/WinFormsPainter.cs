using System.Drawing.Drawing2D;
using Compiere.Drawing;

namespace Compiere.Swing;

/// <summary>
/// WinForms back end of <see cref="IPainter"/>: draws on a <see cref="Graphics"/>.
/// </summary>
/// <remarks>
/// <para>
/// The adapter the WinForms client uses for every ported Java painter. It owns no control: a caller wraps the graphics of a
/// paint event (<c>using var painter = new WinFormsPainter(e.Graphics);</c>) and the ported painter draws through
/// <see cref="IPainter"/>, exactly as Java passes a <c>Graphics</c> to <c>ComponentUI.paint</c>.
/// </para>
/// <para>
/// <b>Fonts:</b> <see cref="CFont"/> is materialised into a cached <see cref="Font"/>; Java's logical family
/// <c>Dialog</c> is requested as-is, so GDI resolves it to the same physical font Java's Windows configuration uses.
/// </para>
/// <para>
/// <b>Text:</b> measured and drawn with <see cref="TextRenderer"/> (GDI), which is what WinForms controls use for plain text
/// and matches the Java capture's rasterisation more closely than <c>Graphics.MeasureString</c>.
/// </para>
/// </remarks>
public sealed class WinFormsPainter : IPainter
{
    private static readonly Dictionary<CFont, Font> FontCache = new();

    private static readonly StringFormat LeftFormat = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Center,
    };

    private static readonly StringFormat CenterFormat = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
    };

    private static readonly StringFormat RightFormat = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Far,
        LineAlignment = StringAlignment.Center,
    };

    private readonly Graphics m_graphics;

    /// <summary>Creates the painter around a graphics context.</summary>
    /// <param name="graphics">the graphics context of the paint event.</param>
    public WinFormsPainter(Graphics graphics)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        m_graphics = graphics;
    }

    /// <summary>Returns (and caches) the WinForms font of a portable font.</summary>
    /// <param name="font">the portable font.</param>
    /// <returns>the WinForms font.</returns>
    public static Font ToFont(CFont font)
    {
        lock (FontCache)
        {
            if (FontCache.TryGetValue(font, out var cached))
            {
                return cached;
            }

            var style = FontStyle.Regular;
            if ((font.Style & CFontStyle.Bold) != 0)
            {
                style |= FontStyle.Bold;
            }

            if ((font.Style & CFontStyle.Italic) != 0)
            {
                style |= FontStyle.Italic;
            }

            if ((font.Style & CFontStyle.Underline) != 0)
            {
                style |= FontStyle.Underline;
            }

            if ((font.Style & CFontStyle.Strikeout) != 0)
            {
                style |= FontStyle.Strikeout;
            }

            var created = new Font(font.Family, font.Size, style, GraphicsUnit.Point);
            FontCache[font] = created;
            return created;
        }
    }

    /// <summary>Returns the portable font of a WinForms font (used when a control's font feeds a painter).</summary>
    /// <param name="font">the WinForms font.</param>
    /// <returns>the portable font.</returns>
    public static CFont FromFont(Font font)
    {
        ArgumentNullException.ThrowIfNull(font);
        var style = CFontStyle.Regular;
        if (font.Bold)
        {
            style |= CFontStyle.Bold;
        }

        if (font.Italic)
        {
            style |= CFontStyle.Italic;
        }

        if (font.Underline)
        {
            style |= CFontStyle.Underline;
        }

        if (font.Strikeout)
        {
            style |= CFontStyle.Strikeout;
        }

        return new CFont(font.FontFamily.Name, font.SizeInPoints, style);
    }

    /// <inheritdoc />
    public void FillRectangle(Color color, Rectangle bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        using var brush = new SolidBrush(color);
        m_graphics.FillRectangle(brush, bounds);
    }

    /// <inheritdoc />
    public void FillPolygon(Color color, Point[] points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Length < 3)
        {
            return;
        }

        using var brush = new SolidBrush(color);
        m_graphics.FillPolygon(brush, points);
    }

    /// <inheritdoc />
    public void DrawRectangle(Color color, Rectangle bounds, int width = 1)
    {
        using var pen = new Pen(color, width);
        m_graphics.DrawRectangle(pen, bounds);
    }

    /// <inheritdoc />
    public void DrawLine(Color color, Point from, Point to, int width = 1)
    {
        using var pen = new Pen(color, width);
        m_graphics.DrawLine(pen, from, to);
    }

    /// <inheritdoc />
    public void FillVerticalGradient(Rectangle bounds, Color start, Color end)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        //	A degenerate gradient (equal colours) is a plain fill, which is also how Java's GradientPaint behaves.
        if (start.ToArgb() == end.ToArgb())
        {
            FillRectangle(start, bounds);
            return;
        }

        var state = m_graphics.Save();
        try
        {
            m_graphics.SetClip(bounds, CombineMode.Intersect);
            using var brush = new LinearGradientBrush(
                new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height + 1), start, end, LinearGradientMode.Vertical);
            m_graphics.FillRectangle(brush, bounds);
        }
        finally
        {
            m_graphics.Restore(state);
        }
    }

    /// <inheritdoc />
    public void DrawText(string text, CFont font, Color color, Rectangle bounds, CTextAlign align = CTextAlign.Left,
        bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0 || bounds.Width <= 0)
        {
            return;
        }

        var winFormsFont = ToFont(font);
        var textColor = enabled ? color : SystemColors.GrayText;
        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        switch (align)
        {
            case CTextAlign.Center:
                flags |= TextFormatFlags.HorizontalCenter;
                break;
            case CTextAlign.Right:
                flags |= TextFormatFlags.Right;
                break;
            default:
                flags |= TextFormatFlags.Left;
                break;
        }

        TextRenderer.DrawText(m_graphics, text, winFormsFont, bounds, textColor, flags);
    }

    /// <inheritdoc />
    public Size MeasureText(string text, CFont font)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return Size.Empty;
        }

        return TextRenderer.MeasureText(text, ToFont(font), Size.Empty,
            TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }

    /// <inheritdoc />
    public int FontHeight(CFont font) => ToFont(font).Height;

    /// <inheritdoc />
    public void DrawImage(CImage image, Rectangle bounds)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image is WinFormsImage winFormsImage && winFormsImage.BitmapOrDefault is { } bitmap)
        {
            m_graphics.DrawImage(bitmap, bounds);
        }
    }

    /// <inheritdoc />
    public void Clip(Rectangle bounds) => m_graphics.SetClip(bounds, CombineMode.Intersect);

    /// <inheritdoc />
    public void Translate(int x, int y) => m_graphics.TranslateTransform(x, y);

    /// <inheritdoc />
    public object Save() => m_graphics.Save();

    /// <inheritdoc />
    public void Restore(object state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state is GraphicsState graphicsState)
        {
            m_graphics.Restore(graphicsState);
        }
    }
}
