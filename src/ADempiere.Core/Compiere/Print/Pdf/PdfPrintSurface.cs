using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Print.Pdf;

/// <summary>
/// One PDF page: its media box, the recorded content-stream operators, the fonts it references and the images it
/// embeds.
/// </summary>
/// <remarks>Produced by <see cref="PdfPrintSurface"/> and consumed by <see cref="PdfWriter"/>.</remarks>
public sealed class PdfPage
{
    /// <summary>Creates a page with the given media box (in points, 1/72 inch).</summary>
    /// <param name="width">page width in points.</param>
    /// <param name="height">page height in points.</param>
    public PdfPage(float width, float height)
    {
        Width = width > 0 ? width : 595f;   //	A4 default, never a zero page
        Height = height > 0 ? height : 842f;
    }

    /// <summary>Page width in points.</summary>
    public float Width { get; }

    /// <summary>Page height in points.</summary>
    public float Height { get; }

    /// <summary>The content-stream text (PDF operators).</summary>
    public StringBuilder Content { get; } = new();

    /// <summary>The standard-14 base fonts referenced by the content stream.</summary>
    public List<string> Fonts { get; } = [];

    /// <summary>Embedded images: resource key → image XObject dictionary/stream body.</summary>
    public List<KeyValuePair<string, string>> Images { get; } = [];

    /// <summary>Registers a font and returns its resource name (<c>F&lt;base-font&gt;</c>).</summary>
    /// <param name="baseFont">the standard-14 base font name.</param>
    /// <returns>resource name.</returns>
    internal string RegisterFont(string baseFont)
    {
        if (!Fonts.Contains(baseFont))
        {
            Fonts.Add(baseFont);
        }

        return "F" + baseFont;
    }
}

/// <summary>
/// <see cref="Layout.PrintSurface"/> implementation that records the drawing calls of one
/// <see cref="Layout.LayoutEngine"/> page as PDF content-stream operators.
/// </summary>
/// <remarks>
/// <para><b>Coordinate model</b>: <see cref="Layout.LayoutEngine"/> paints in the Java convention (origin top-left, y axis
/// pointing down, points). PDF uses the opposite y axis, so every y coordinate is flipped through the page height inside
/// the transform; <see cref="Translate(float,float)"/> and <see cref="Scale(float,float)"/> update that transform, and the
/// emitted operators are pre-multiplied so the writer needs no graphics state beyond colours and fonts.</para>
/// <para><b>Documented gaps</b>: clip rectangles are emitted only when the surface is asked to clip a rectangle
/// (Java's arbitrary clip shapes are not expressible), 3-D rectangles are drawn as plain rectangles (Java's
/// <c>draw3DRect</c> bevel is a Swing look-and-feel detail), GIF images are skipped (only JPEG and 8-bit PNG are
/// decodable without a third-party codec), and text outside WinAnsi/latin-1 becomes <c>?</c>.</para>
/// </remarks>
public sealed class PdfPrintSurface : Layout.PrintSurface
{
    private readonly PdfPage page;

    /// <summary>Creates the surface for a page.</summary>
    /// <param name="page">the page to record into.</param>
    public PdfPrintSurface(PdfPage page)
    {
        this.page = page;
    }

    //	Graphics state
    private Rgb color = Rgb.Black;
    private FontSpec font = FontSpec.Default;
    private StrokeSpec stroke = new(1f);
    private float translateX;
    private float translateY;
    private float scaleX = 1f;
    private float scaleY = 1f;

    /// <summary>Whether anything was drawn (the writer uses it to detect empty pages).</summary>
    public bool HasContent => page.Content.Length > 0;

    /// <summary>The page being recorded.</summary>
    public PdfPage Page => page;

    /// <inheritdoc />
    public override void SetColor(Rgb color)
    {
        this.color = color;
        Emit(FormatColor(color) + " rg " + FormatColor(color) + " RG");
    }

    /// <inheritdoc />
    public override void SetPaint(Rgb paint)
    {
        color = paint;
        Emit(FormatColor(paint) + " rg " + FormatColor(paint) + " RG");
    }

    /// <inheritdoc />
    public override void SetFont(FontSpec font)
    {
        this.font = font;
        //	Font state is recorded here and emitted by DrawString (one BT/ET block per string, like Graphics2D).
    }

    /// <inheritdoc />
    public override void SetStroke(StrokeSpec stroke)
    {
        this.stroke = stroke;
        Emit(PdfWriter.Format(stroke.Width) + " w");
        if (stroke.DashPattern is { Length: > 0 })
        {
            var dashes = string.Join(' ', Array.ConvertAll(stroke.DashPattern,
                value => PdfWriter.Format(value)));
            Emit("[" + dashes + "] 0 d");
        }
        else
        {
            Emit("[] 0 d");
        }
    }

    /// <inheritdoc />
    public override void DrawLine(int x1, int y1, int x2, int y2)
    {
        var (px1, py1) = Map(x1, y1);
        var (px2, py2) = Map(x2, y2);
        Emit("n " + PdfWriter.Format(px1) + " " + PdfWriter.Format(py1) + " m " + PdfWriter.Format(px2) + " "
             + PdfWriter.Format(py2) + " l S");
    }

    /// <inheritdoc />
    public override void DrawRect(int x, int y, int width, int height)
        => EmitRectangle(x, y, width, height, fill: false);

    /// <inheritdoc />
    public override void FillRect(int x, int y, int width, int height)
        => EmitRectangle(x, y, width, height, fill: true);

    /// <inheritdoc />
    public override void DrawOval(int x, int y, int width, int height) => EmitOval(x, y, width, height, fill: false);

    /// <inheritdoc />
    public override void FillOval(int x, int y, int width, int height) => EmitOval(x, y, width, height, fill: true);

    /// <inheritdoc />
    public override void DrawRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
        => EmitRoundRect(x, y, width, height, arcWidth, arcHeight, fill: false);

    /// <inheritdoc />
    public override void FillRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
        => EmitRoundRect(x, y, width, height, arcWidth, arcHeight, fill: true);

    /// <inheritdoc />
    public override void Draw3DRect(int x, int y, int width, int height, bool raised)
        => EmitRectangle(x, y, width, height, fill: false);

    /// <inheritdoc />
    public override void Fill3DRect(int x, int y, int width, int height, bool raised)
        => EmitRectangle(x, y, width, height, fill: true);

    /// <inheritdoc />
    public override void DrawString(string text, float x, float y)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var resource = page.RegisterFont(BaseFont(font));
        var (px, py) = Map(x, y);
        var builder = new StringBuilder();
        builder.Append("BT /").Append(resource).Append(" ").Append(font.Size.ToString(CultureInfo.InvariantCulture))
            .Append(" Tf ").Append(PdfWriter.Format(px)).Append(' ').Append(PdfWriter.Format(py))
            .Append(" Td (").Append(EscapeText(text)).Append(") Tj ET");
        Emit(builder.ToString());
    }

    /// <inheritdoc />
    public override void DrawImage(Layout.PrintImage? image, float x, float y) => EmitImage(image, x, y, 1f);

    /// <inheritdoc />
    public override void DrawImage(Layout.PrintImage? image, float x, float y, float scale)
        => EmitImage(image, x, y, scale);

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

    /// <inheritdoc />
    public override void SetClip(Layout.RectangleSpec? clip)
    {
        if (clip is null)
        {
            return;
        }

        var rectangle = clip.Value;
        var (x, y) = Map(rectangle.X, rectangle.Y);
        var width = rectangle.Width * scaleX;
        var height = rectangle.Height * scaleY;
        Emit("n " + PdfWriter.Format(x) + " " + PdfWriter.Format(y - height) + " " + PdfWriter.Format(width) + " "
             + PdfWriter.Format(height) + " re W n");
    }

    /// <summary>The page height in points (the surface reports its own page geometry).</summary>
    /// <param name="pageNo">page number.</param>
    /// <returns>the page height.</returns>
    public float GetHeight(int pageNo) => page.Height;

    /// <summary>Always one page per surface.</summary>
    /// <returns>1.</returns>
    public int GetPageCount() => 1;

    /// <summary>Maps a Java-convention point to PDF coordinates.</summary>
    /// <param name="x">x.</param>
    /// <param name="y">y.</param>
    /// <returns>PDF point.</returns>
    private (float X, float Y) Map(float x, float y)
        => (translateX + x * scaleX, page.Height - (translateY + y * scaleY));

    /// <summary>Appends one operator line.</summary>
    /// <param name="operators">the operators.</param>
    private void Emit(string operators)
    {
        if (operators.Length > 0)
        {
            page.Content.Append(operators).Append('\n');
        }
    }


    /// <summary>Emits a rectangle.</summary>
    private void EmitRectangle(int x, int y, int width, int height, bool fill)
    {
        var (px, py) = Map(x, y);
        var w = width * scaleX;
        var h = height * scaleY;
        Emit("n " + PdfWriter.Format(px) + " " + PdfWriter.Format(py - h) + " " + PdfWriter.Format(w) + " "
             + PdfWriter.Format(h) + " re " + (fill ? "f" : "S"));
    }

    /// <summary>Emits an oval (four Bézier quarter arcs).</summary>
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
        builder.Append("n ").Append(PdfWriter.Format(cx - rx)).Append(' ').Append(PdfWriter.Format(cy)).Append(" m ");
        builder.Append(PdfWriter.Format(cx - rx)).Append(' ').Append(PdfWriter.Format(cy + oy)).Append(' ')
            .Append(PdfWriter.Format(cx - ox)).Append(' ').Append(PdfWriter.Format(cy + ry)).Append(' ')
            .Append(PdfWriter.Format(cx)).Append(' ').Append(PdfWriter.Format(cy + ry)).Append(" c ");
        builder.Append(PdfWriter.Format(cx + ox)).Append(' ').Append(PdfWriter.Format(cy + ry)).Append(' ')
            .Append(PdfWriter.Format(cx + rx)).Append(' ').Append(PdfWriter.Format(cy + oy)).Append(' ')
            .Append(PdfWriter.Format(cx + rx)).Append(' ').Append(PdfWriter.Format(cy)).Append(" c ");
        builder.Append(PdfWriter.Format(cx + rx)).Append(' ').Append(PdfWriter.Format(cy - oy)).Append(' ')
            .Append(PdfWriter.Format(cx + ox)).Append(' ').Append(PdfWriter.Format(cy - ry)).Append(' ')
            .Append(PdfWriter.Format(cx)).Append(' ').Append(PdfWriter.Format(cy - ry)).Append(" c ");
        builder.Append(PdfWriter.Format(cx - ox)).Append(' ').Append(PdfWriter.Format(cy - ry)).Append(' ')
            .Append(PdfWriter.Format(cx - rx)).Append(' ').Append(PdfWriter.Format(cy - oy)).Append(' ')
            .Append(PdfWriter.Format(cx - rx)).Append(' ').Append(PdfWriter.Format(cy)).Append(" c ");
        builder.Append(fill ? "f" : "S");
        Emit(builder.ToString());
    }

    /// <summary>Emits a round rectangle (lines plus quarter arcs).</summary>
    private void EmitRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight, bool fill)
    {
        const float Kappa = 0.5522848f;
        var (px, py) = Map(x, y);
        var w = width * scaleX;
        var h = height * scaleY;
        var radiusX = Math.Min(Math.Abs(arcWidth * scaleX) / 2f, w / 2f);
        var radiusY = Math.Min(Math.Abs(arcHeight * scaleY) / 2f, h / 2f);
        var left = px;
        var bottom = py - h;
        var right = px + w;
        var top = py;
        var ox = radiusX * Kappa;
        var oy = radiusY * Kappa;
        var builder = new StringBuilder();
        builder.Append("n ").Append(PdfWriter.Format(left + radiusX)).Append(' ').Append(PdfWriter.Format(bottom))
            .Append(" m ");
        builder.Append(PdfWriter.Format(right - radiusX)).Append(' ').Append(PdfWriter.Format(bottom)).Append(" l ");
        builder.Append(PdfWriter.Format(right - radiusX + ox)).Append(' ').Append(PdfWriter.Format(bottom)).Append(' ')
            .Append(PdfWriter.Format(right)).Append(' ').Append(PdfWriter.Format(bottom + radiusY - oy)).Append(' ')
            .Append(PdfWriter.Format(right)).Append(' ').Append(PdfWriter.Format(bottom + radiusY)).Append(" c ");
        builder.Append(PdfWriter.Format(right)).Append(' ').Append(PdfWriter.Format(top - radiusY)).Append(" l ");
        builder.Append(PdfWriter.Format(right)).Append(' ').Append(PdfWriter.Format(top - radiusY + oy)).Append(' ')
            .Append(PdfWriter.Format(right - radiusX + ox)).Append(' ').Append(PdfWriter.Format(top)).Append(' ')
            .Append(PdfWriter.Format(right - radiusX)).Append(' ').Append(PdfWriter.Format(top)).Append(" c ");
        builder.Append(PdfWriter.Format(left + radiusX)).Append(' ').Append(PdfWriter.Format(top)).Append(" l ");
        builder.Append(PdfWriter.Format(left + radiusX - ox)).Append(' ').Append(PdfWriter.Format(top)).Append(' ')
            .Append(PdfWriter.Format(left)).Append(' ').Append(PdfWriter.Format(top - radiusY + oy)).Append(' ')
            .Append(PdfWriter.Format(left)).Append(' ').Append(PdfWriter.Format(top - radiusY)).Append(" c ");
        builder.Append(PdfWriter.Format(left)).Append(' ').Append(PdfWriter.Format(bottom + radiusY)).Append(" l ");
        builder.Append(PdfWriter.Format(left)).Append(' ').Append(PdfWriter.Format(bottom + radiusY - oy)).Append(' ')
            .Append(PdfWriter.Format(left + radiusX - ox)).Append(' ').Append(PdfWriter.Format(bottom)).Append(' ')
            .Append(PdfWriter.Format(left + radiusX)).Append(' ').Append(PdfWriter.Format(bottom)).Append(" c ");
        builder.Append(fill ? "f" : "S");
        Emit(builder.ToString());
    }

    /// <summary>Embeds an image and emits the placement operator.</summary>
    private void EmitImage(Layout.PrintImage? image, float x, float y, float scale)
    {
        if (image?.EncodedData is null || image.Format is null)
        {
            return;   //	nothing to draw when the image carries no encoded bytes
        }

        var embedded = PdfImages.Embed(image);
        if (embedded is null)
        {
            return;   //	unsupported format: documented gap
        }

        if (!page.Images.Exists(entry => entry.Key == embedded.Value.Key))
        {
            page.Images.Add(new KeyValuePair<string, string>(embedded.Value.Key, embedded.Value.Body));
        }

        var width = image.Width * scale;
        var height = image.Height * scale;
        var (px, py) = Map(x, y);
        Emit("q " + PdfWriter.Format(width) + " 0 0 " + PdfWriter.Format(height) + " " + PdfWriter.Format(px) + " "
             + PdfWriter.Format(py - height) + " cm /" + embedded.Value.Key + " Do Q");
    }

    /// <summary>Formats an RGB triple as PDF <c>r g b</c>.</summary>
    internal static string FormatColor(Rgb value)
        => PdfWriter.Format(value.Red / 255f) + " " + PdfWriter.Format(value.Green / 255f) + " "
           + PdfWriter.Format(value.Blue / 255f);

    /// <summary>Maps a <see cref="FontSpec"/> onto a PDF standard-14 base font.</summary>
    public static string BaseFont(FontSpec font)
    {
        var family = (font.Family ?? string.Empty).ToLowerInvariant();
        if (family.Contains("mono", StringComparison.Ordinal) || family.Contains("courier", StringComparison.Ordinal))
        {
            return font.IsBold
                ? font.IsItalic ? "Courier-BoldOblique" : "Courier-Bold"
                : font.IsItalic ? "Courier-Oblique" : "Courier";
        }

        if (family.Contains("times", StringComparison.Ordinal) || family.Contains("serif", StringComparison.Ordinal))
        {
            return font.IsBold
                ? font.IsItalic ? "Times-BoldItalic" : "Times-Bold"
                : font.IsItalic ? "Times-Italic" : "Times-Roman";
        }

        return font.IsBold
            ? font.IsItalic ? "Helvetica-BoldOblique" : "Helvetica-Bold"
            : font.IsItalic ? "Helvetica-Oblique" : "Helvetica";
    }

    /// <summary>Escapes a string for a PDF literal string (WinAnsi).</summary>
    public static string EscapeText(string text)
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
