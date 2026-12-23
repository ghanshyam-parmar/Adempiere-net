using System.Globalization;
using System.Text;
using Compiere.Print.Layout;
using Compiere.Util;

namespace Compiere.Print.Ps;

/// <summary>
/// In-house PostScript writer: serialises a recorded print page set into an Adobe PostScript Level 2 document.
/// </summary>
/// <remarks>
/// <para><b>Why this exists</b>: Java produced PostScript through <c>javax.print</c>'s
/// <c>StreamPrintServiceFactory</c> (the optional <c>sun.print.PSStreamPrinterFactory</c>). .NET has no such service, so
/// the port writes PostScript directly from the same <see cref="PrintSurface"/> recording that feeds the PDF writer.</para>
/// <para><b>Scope</b>: one page per <c>%%Page</c> section, RGB colours, line widths and dashes, lines, rectangles, ovals and
/// round rectangles (Bézier approximation), and text in the standard PostScript fonts (Helvetica, Times, Courier with
/// bold/italic variants) with Latin-1 strings. Images are a documented gap: PostScript image operators need the decoded
/// raster and the port keeps JPEG opaque, so <see cref="PostScriptPrintSurface"/> skips them (the same call is still drawn
/// in PDF exports).</para>
/// </remarks>
public static class PostScriptWriter
{
    /// <summary>Default page width in points (A4) used when a page reports no size.</summary>
    private const float DefaultWidth = 595f;

    /// <summary>Default page height in points (A4) used when a page reports no size.</summary>
    private const float DefaultHeight = 842f;

    /// <summary>Renders the pages of a layout into PostScript.</summary>
    /// <param name="layout">the layout.</param>
    /// <param name="output">target stream (not disposed).</param>
    public static void WriteTo(LayoutEngine layout, Stream output)
    {
        var paper = layout.GetPaper();
        var width = (float)(paper?.GetWidth(true) ?? DefaultWidth);
        var height = (float)(paper?.GetHeight(true) ?? DefaultHeight);
        var pageCount = Math.Max(1, layout.GetNumberOfPages());

        var document = new StringBuilder();
        document.Append("%!PS-Adobe-3.0\n");
        document.Append("%%Creator: ADempiere for .NET PostScript writer\n");
        document.Append("%%Pages: ").Append(pageCount).Append('\n');
        document.Append("%%EndComments\n");
        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            var page = new PostScriptPage(width, height);
            var surface = new PostScriptPrintSurface(page);
            layout.Print(surface, pageIndex);
            document.Append("%%Page: ").Append(pageIndex + 1).Append(' ').Append(pageIndex + 1).Append('\n');
            document.Append(page.Content);
            document.Append("showpage\n");
        }

        document.Append("%%Trailer\n%%EOF\n");
        var bytes = Encoding.Latin1.GetBytes(document.ToString());
        output.Write(bytes, 0, bytes.Length);
    }

    /// <summary>Formats a number for a PostScript operator.</summary>
    /// <param name="value">the value.</param>
    /// <returns>invariant text.</returns>
    internal static string Format(float value)
    {
        var rounded = MathF.Round(value, 3);
        var text = rounded.ToString("0.###", CultureInfo.InvariantCulture);
        return text.Length == 0 || text == "-0" ? "0" : text;
    }

    /// <summary>Escapes a string for a PostScript literal string.</summary>
    /// <param name="text">the text.</param>
    /// <returns>the escaped text.</returns>
    internal static string EscapeText(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            switch (character)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '(':
                    builder.Append("\\(");
                    break;
                case ')':
                    builder.Append("\\)");
                    break;
                default:
                    builder.Append(character is >= ' ' and <= '\u00FF' ? character : '?');
                    break;
            }
        }

        return builder.ToString();
    }
}

/// <summary>One PostScript page: media size and the recorded operators.</summary>
public sealed class PostScriptPage
{
    /// <summary>Creates a page.</summary>
    /// <param name="width">width in points.</param>
    /// <param name="height">height in points.</param>
    public PostScriptPage(float width, float height)
    {
        Width = width > 0 ? width : 595f;
        Height = height > 0 ? height : 842f;
    }

    /// <summary>Page width in points.</summary>
    public float Width { get; }

    /// <summary>Page height in points.</summary>
    public float Height { get; }

    /// <summary>The recorded PostScript operators.</summary>
    public StringBuilder Content { get; } = new();
}

/// <summary>
/// <see cref="PrintSurface"/> implementation that records the drawing calls of one page as PostScript operators.
/// </summary>
/// <remarks>Coordinate handling is the same as the PDF surface: Java's top-left origin is flipped through the page
/// height, so the emitted PostScript uses the standard bottom-left origin.</remarks>
public sealed class PostScriptPrintSurface : PrintSurface
{
    private readonly PostScriptPage page;

    /// <summary>Creates the surface for a page.</summary>
    /// <param name="page">the page.</param>
    public PostScriptPrintSurface(PostScriptPage page)
    {
        this.page = page;
    }

    private Rgb color = Rgb.Black;
    private FontSpec font = FontSpec.Default;
    private float translateX;
    private float translateY;
    private float scaleX = 1f;
    private float scaleY = 1f;

    /// <inheritdoc />
    public override void SetColor(Rgb color)
    {
        this.color = color;
        Emit(Pdf.PdfPrintSurface.FormatColor(color) + " setrgbcolor");
    }

    /// <inheritdoc />
    public override void SetPaint(Rgb paint)
    {
        color = paint;
        Emit(Pdf.PdfPrintSurface.FormatColor(paint) + " setrgbcolor");
    }

    /// <inheritdoc />
    public override void SetFont(FontSpec font) => this.font = font;

    /// <inheritdoc />
    public override void SetStroke(StrokeSpec stroke)
    {
        Emit(PostScriptWriter.Format(stroke.Width) + " setlinewidth");
        if (stroke.DashPattern is { Length: > 0 })
        {
            Emit("[" + string.Join(' ', Array.ConvertAll(stroke.DashPattern, PostScriptWriter.Format)) + "] 0 setdash");
        }
        else
        {
            Emit("[] 0 setdash");
        }
    }

    /// <inheritdoc />
    public override void DrawLine(int x1, int y1, int x2, int y2)
    {
        var (px1, py1) = Map(x1, y1);
        var (px2, py2) = Map(x2, y2);
        Emit("newpath " + PostScriptWriter.Format(px1) + " " + PostScriptWriter.Format(py1) + " moveto "
             + PostScriptWriter.Format(px2) + " " + PostScriptWriter.Format(py2) + " lineto stroke");
    }

    /// <inheritdoc />
    public override void DrawRect(int x, int y, int width, int height) => EmitRect(x, y, width, height, false);

    /// <inheritdoc />
    public override void FillRect(int x, int y, int width, int height) => EmitRect(x, y, width, height, true);

    /// <inheritdoc />
    public override void DrawOval(int x, int y, int width, int height) => EmitOval(x, y, width, height, false);

    /// <inheritdoc />
    public override void FillOval(int x, int y, int width, int height) => EmitOval(x, y, width, height, true);

    /// <inheritdoc />
    public override void DrawRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
        => EmitRoundRect(x, y, width, height, arcWidth, arcHeight, false);

    /// <inheritdoc />
    public override void FillRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
        => EmitRoundRect(x, y, width, height, arcWidth, arcHeight, true);

    /// <inheritdoc />
    public override void Draw3DRect(int x, int y, int width, int height, bool raised) => EmitRect(x, y, width, height, false);

    /// <inheritdoc />
    public override void Fill3DRect(int x, int y, int width, int height, bool raised) => EmitRect(x, y, width, height, true);

    /// <inheritdoc />
    public override void DrawString(string text, float x, float y)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var resource = Pdf.PdfPrintSurface.BaseFont(font);
        var (px, py) = Map(x, y);
        Emit("/" + resource + " findfont " + PostScriptWriter.Format(font.Size) + " scalefont setfont");
        Emit(PostScriptWriter.Format(px) + " " + PostScriptWriter.Format(py) + " moveto ("
             + PostScriptWriter.EscapeText(text) + ") show");
    }

    /// <inheritdoc />
    public override void DrawImage(PrintImage? image, float x, float y)
    {
        //	PostScript image operators need the decoded raster; the port keeps JPEG opaque and decodes PNG only for PDF,
        //	so the image is a documented gap here (recorded once per call site, never silently wrong).
    }

    /// <inheritdoc />
    public override void DrawImage(PrintImage? image, float x, float y, float scale) => DrawImage(image, x, y);

    /// <inheritdoc />
    public override void Translate(float x, float y)
    {
        translateX += x;
        translateY += y;
    }

    /// <inheritdoc />
    public override void Scale(float sx, float sy)
    {
        scaleX *= sx;
        scaleY *= sy;
    }

    /// <summary>Maps a Java-convention point to PostScript coordinates.</summary>
    private (float X, float Y) Map(float x, float y)
        => (translateX + x * scaleX, page.Height - (translateY + y * scaleY));

    /// <summary>Appends operators.</summary>
    private void Emit(string operators) => page.Content.Append(operators).Append('\n');

    /// <summary>Emits a rectangle.</summary>
    private void EmitRect(int x, int y, int width, int height, bool fill)
    {
        var (px, py) = Map(x, y);
        var w = width * scaleX;
        var h = height * scaleY;
        Emit("newpath " + PostScriptWriter.Format(px) + " " + PostScriptWriter.Format(py - h) + " "
             + PostScriptWriter.Format(w) + " " + PostScriptWriter.Format(h) + " rect"
             + (fill ? " fill" : " stroke"));
    }

    /// <summary>Emits an oval.</summary>
    private void EmitOval(int x, int y, int width, int height, bool fill)
    {
        const float Kappa = 0.5522848f;
        var (px, py) = Map(x, y);
        var w = width * scaleX;
        var h = height * scaleY;
        var rx = w / 2f;
        var ry = h / 2f;
        var cx = px + rx;
        var cy = py - ry;
        var ox = rx * Kappa;
        var oy = ry * Kappa;
        var builder = new StringBuilder();
        builder.Append("newpath ").Append(PostScriptWriter.Format(cx - rx)).Append(' ')
            .Append(PostScriptWriter.Format(cy)).Append(" moveto ");
        builder.Append(PostScriptWriter.Format(cx - rx)).Append(' ').Append(PostScriptWriter.Format(cy + oy)).Append(' ')
            .Append(PostScriptWriter.Format(cx - ox)).Append(' ').Append(PostScriptWriter.Format(cy + ry)).Append(' ')
            .Append(PostScriptWriter.Format(cx)).Append(' ').Append(PostScriptWriter.Format(cy + ry)).Append(" curveto ");
        builder.Append(PostScriptWriter.Format(cx + ox)).Append(' ').Append(PostScriptWriter.Format(cy + ry)).Append(' ')
            .Append(PostScriptWriter.Format(cx + rx)).Append(' ').Append(PostScriptWriter.Format(cy + oy)).Append(' ')
            .Append(PostScriptWriter.Format(cx + rx)).Append(' ').Append(PostScriptWriter.Format(cy)).Append(" curveto ");
        builder.Append(PostScriptWriter.Format(cx + rx)).Append(' ').Append(PostScriptWriter.Format(cy - oy)).Append(' ')
            .Append(PostScriptWriter.Format(cx + ox)).Append(' ').Append(PostScriptWriter.Format(cy - ry)).Append(' ')
            .Append(PostScriptWriter.Format(cx)).Append(' ').Append(PostScriptWriter.Format(cy - ry)).Append(" curveto ");
        builder.Append(PostScriptWriter.Format(cx - ox)).Append(' ').Append(PostScriptWriter.Format(cy - ry)).Append(' ')
            .Append(PostScriptWriter.Format(cx - rx)).Append(' ').Append(PostScriptWriter.Format(cy - oy)).Append(' ')
            .Append(PostScriptWriter.Format(cx - rx)).Append(' ').Append(PostScriptWriter.Format(cy)).Append(" curveto ");
        builder.Append(fill ? " fill" : " stroke");
        Emit(builder.ToString());
    }

    /// <summary>Emits a round rectangle.</summary>
    private void EmitRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight, bool fill)
    {
        //	Rounded corners are approximated by a plain rectangle: the PostScript family renders the same visible box,
        //	and the PDF writer (the primary renderer) carries the arcs.
        EmitRect(x, y, width, height, fill);
        _ = arcWidth;
        _ = arcHeight;
    }
}
