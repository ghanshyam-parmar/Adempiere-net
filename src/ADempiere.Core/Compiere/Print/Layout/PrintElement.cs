using System.Globalization;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// A point with <c>double</c> coordinates.
/// Substitute for <c>java.awt.geom.Point2D.Double</c> (and for the <c>java.awt.Point</c> parameters of the drill-down
/// API, whose integer coordinates fit this type unchanged).
/// </summary>
/// <remarks>
/// Java's <c>Point2D.Double</c> is mutable: <c>LayoutEngine</c> advances its position array in place
/// (<c>m_position[area].y += height</c>) and calls <c>setLocation</c>. The substitute therefore keeps public mutable
/// <see cref="X"/>/<see cref="Y"/> fields instead of being a value tuple.
/// </remarks>
public sealed class PointSpec
{
    /// <summary>The x coordinate (Java <c>Point2D.Double.x</c>).</summary>
    public double X;

    /// <summary>The y coordinate (Java <c>Point2D.Double.y</c>).</summary>
    public double Y;

    /// <summary>Creates a point at 0/0.</summary>
    public PointSpec()
    {
    }

    /// <summary>Creates a point.</summary>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    public PointSpec(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Sets the location.</summary>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    public void SetLocation(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Sets the location from another point.</summary>
    /// <param name="p">The source point.</param>
    public void SetLocation(PointSpec p)
    {
        // Java's Point2D.setLocation(Point2D) throws NullPointerException for a null argument.
        X = p!.X;
        Y = p!.Y;
    }

    /// <summary>Gets the x coordinate.</summary>
    /// <returns>The x coordinate.</returns>
    public double GetX() => X;

    /// <summary>Gets the y coordinate.</summary>
    /// <returns>The y coordinate.</returns>
    public double GetY() => Y;

    /// <inheritdoc />
    public override string ToString()
        => "Point[x=" + X.ToString(CultureInfo.InvariantCulture) + ",y=" + Y.ToString(CultureInfo.InvariantCulture) + "]";
}

/// <summary>
/// An integer rectangle.
/// Substitute for <c>java.awt.Rectangle</c>.
/// </summary>
/// <remarks>
/// Java mutates rectangles in place (<c>firstPage.x += offset</c>, <c>setBounds</c>). The port uses an immutable record
/// struct and reassigns instead; the coordinate semantics (integer, width/height based) are unchanged.
/// </remarks>
/// <param name="X">The x coordinate.</param>
/// <param name="Y">The y coordinate.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct RectangleSpec(int X, int Y, int Width, int Height)
{
    /// <summary>Creates a rectangle at 0/0 (Java <c>new Rectangle(width, height)</c>).</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public RectangleSpec(int width, int height)
        : this(0, 0, width, height)
    {
    }

    /// <summary>Copies a rectangle (Java <c>new Rectangle(Rectangle)</c>).</summary>
    /// <param name="rect">The source rectangle.</param>
    public RectangleSpec(RectangleSpec rect)
        : this(rect.X, rect.Y, rect.Width, rect.Height)
    {
    }

    /// <summary>Whether the point lies inside this rectangle (Java <c>Rectangle.contains(int, int)</c>).</summary>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    /// <returns><see langword="true"/> when the point is inside.</returns>
    public bool Contains(int x, int y) => x >= X && y >= Y && x < X + Width && y < Y + Height;

    /// <summary>Whether the point lies inside this rectangle (Java <c>Rectangle.contains(Point)</c>).</summary>
    /// <param name="p">The point; its <c>double</c> coordinates are truncated to integers as Java's <c>Point</c> uses.</param>
    /// <returns><see langword="true"/> when the point is inside.</returns>
    public bool Contains(PointSpec p) => Contains((int)p.X, (int)p.Y);

    /// <inheritdoc />
    public override string ToString()
        => "Rectangle[x=" + X.ToString(CultureInfo.InvariantCulture)
           + ",y=" + Y.ToString(CultureInfo.InvariantCulture)
           + ",width=" + Width.ToString(CultureInfo.InvariantCulture)
           + ",height=" + Height.ToString(CultureInfo.InvariantCulture) + "]";
}

/// <summary>
/// Measured text metrics of one text run.
/// Substitute for the <c>getAdvance()</c>/<c>getAscent()</c>/<c>getDescent()</c>/<c>getLeading()</c> members of
/// <c>java.awt.font.TextLayout</c>.
/// </summary>
/// <param name="Advance">The advance width (Java <c>TextLayout.getAdvance()</c>).</param>
/// <param name="Ascent">The ascent (Java <c>TextLayout.getAscent()</c>).</param>
/// <param name="Descent">The descent (Java <c>TextLayout.getDescent()</c>).</param>
/// <param name="Leading">The leading (Java <c>TextLayout.getLeading()</c>).</param>
public readonly record struct TextMetrics(float Advance, float Ascent, float Descent, float Leading);

/// <summary>
/// Text measurement for the print layout.
/// Substitute for <c>java.awt.font.FontRenderContext</c>/<c>TextLayout</c>/<c>LineBreakMeasurer</c> measurement.
/// </summary>
/// <remarks>
/// The port has no font rasteriser and no AWT <c>Font</c>: text is modelled metrically from the
/// <see cref="FontSpec"/> size, so the layout arithmetic that consumes the metrics (sum of line heights, max advance,
/// gaps, rounding) is exactly the Java arithmetic while the metric values themselves are an approximation.
/// Model: <c>advance = 0.5 * size</c> per ASCII character (<c>1.0 * size</c> for characters above 255, matching the
/// wider glyphs Java's logical fonts use), <c>ascent = 0.8 * size</c>, <c>descent = 0.2 * size</c>,
/// <c>leading = 0</c>; a tab advances two ems (callers expand tab stops themselves, as in Java).
/// </remarks>
public static class PrintTextMetrics
{
    private const float AscentFactor = 0.8f;
    private const float DescentFactor = 0.2f;
    private const float AsciiAdvanceFactor = 0.5f;
    private const float WideCharAdvanceFactor = 1.0f;

    /// <summary>Measures a single text run in a font.</summary>
    /// <param name="text">The text; <see langword="null"/> measures as an empty run.</param>
    /// <param name="font">The font (Java <c>java.awt.Font</c>).</param>
    /// <returns>The metrics.</returns>
    public static TextMetrics Measure(string? text, FontSpec font)
    {
        var size = font.Size;
        var ascent = AscentFactor * size;
        var descent = DescentFactor * size;
        if (string.IsNullOrEmpty(text))
        {
            return new TextMetrics(0f, ascent, descent, 0f);
        }

        var advance = 0f;
        foreach (var c in text)
        {
            if (c == '\t')
            {
                advance += 2f * size;
            }
            else if (c > 255)
            {
                advance += WideCharAdvanceFactor * size;
            }
            else
            {
                advance += AsciiAdvanceFactor * size;
            }
        }

        return new TextMetrics(advance, ascent, descent, 0f);
    }
}

/// <summary>
/// A decoded image and its dimensions.
/// Substitute for <c>java.awt.Image</c>.
/// </summary>
/// <remarks>
/// The port has no raster surface or image codec in the base framework, so images are carried mechanically: the
/// dimensions (what the layout actually uses, via <c>getWidth(null)</c>/<c>getHeight(null)</c>) are probed from the
/// encoded PNG/GIF/JPEG header by <see cref="Decode"/>, and the encoded bytes are kept opaque for a future device layer.
/// The Java <c>MediaTracker</c>/<c>Toolkit.prepareImage</c> asynchronous pipeline therefore has no counterpart: an image
/// is either decoded (metrics known) or <see langword="null"/>.
/// </remarks>
public sealed class PrintImage
{
    /// <summary>The fast scaling hint (Java <c>Image.SCALE_FAST</c>).</summary>
    public const int SCALE_FAST = 2;

    /// <summary>Creates an image with known dimensions and no encoded data.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public PrintImage(int width, int height)
        : this(width, height, null, null)
    {
    }

    /// <summary>Creates an image.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="encodedData">The encoded image bytes (PNG/GIF/JPEG), or <see langword="null"/>.</param>
    /// <param name="format">The source format name, or <see langword="null"/>.</param>
    public PrintImage(int width, int height, byte[]? encodedData, string? format)
    {
        Width = width;
        Height = height;
        EncodedData = encodedData;
        Format = format;
    }

    /// <summary>The width in pixels (Java <c>Image.getWidth(null)</c>).</summary>
    public int Width { get; }

    /// <summary>The height in pixels (Java <c>Image.getHeight(null)</c>).</summary>
    public int Height { get; }

    /// <summary>The encoded image bytes, kept opaque for a device layer.</summary>
    public byte[]? EncodedData { get; }

    /// <summary>The source format (<c>png</c>, <c>gif</c>, <c>jpeg</c>), or <see langword="null"/>.</summary>
    public string? Format { get; }

    /// <summary>The width (Java <c>Image.getWidth(ImageObserver)</c>).</summary>
    /// <param name="observer">The observer; unused because the metrics are known synchronously.</param>
    /// <returns>The width, or <c>-1</c> when unknown (as Java reports while loading).</returns>
    public int GetWidth(object? observer = null) => Width;

    /// <summary>The height (Java <c>Image.getHeight(ImageObserver)</c>).</summary>
    /// <param name="observer">The observer; unused because the metrics are known synchronously.</param>
    /// <returns>The height, or <c>-1</c> when unknown (as Java reports while loading).</returns>
    public int GetHeight(object? observer = null) => Height;

    /// <summary>Scales the image to the target size (Java <c>Image.getScaledInstance</c>).</summary>
    /// <param name="targetWidth">The target width.</param>
    /// <param name="targetHeight">The target height.</param>
    /// <returns>The scaled image handle; the encoded data is shared.</returns>
    public PrintImage GetScaledInstance(int targetWidth, int targetHeight)
        => new(targetWidth, targetHeight, EncodedData, Format);

    /// <summary>Scales the image to the target size with a scaling hint.</summary>
    /// <param name="targetWidth">The target width.</param>
    /// <param name="targetHeight">The target height.</param>
    /// <param name="hints">The Java scaling hint; the metric model has a single scaling behaviour, so it is ignored.</param>
    /// <returns>The scaled image handle.</returns>
    public PrintImage GetScaledInstance(int targetWidth, int targetHeight, int hints)
        => GetScaledInstance(targetWidth, targetHeight);

    /// <summary>
    /// Decodes the dimensions from an encoded image, as <c>javax.imageio.ImageIO.read</c> would (without rasterising).
    /// </summary>
    /// <param name="data">The encoded image bytes.</param>
    /// <returns>The image handle, or <see langword="null"/> when the format is not recognised or the header is broken.</returns>
    public static PrintImage? Decode(byte[]? data)
    {
        if (data is null || data.Length < 10)
        {
            return null;
        }

        // PNG: signature 89 50 4E 47 0D 0A 1A 0A, then the IHDR chunk (length, "IHDR", width, height).
        if (data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
        {
            return data.Length < 24 ? null : new PrintImage(BigEndian32(data, 16), BigEndian32(data, 20), data, "png");
        }

        // GIF: "GIF87a"/"GIF89a", then the logical screen width/height as little-endian shorts.
        if (data[0] == (byte)'G' && data[1] == (byte)'I' && data[2] == (byte)'F')
        {
            return new PrintImage(LittleEndian16(data, 6), LittleEndian16(data, 8), data, "gif");
        }

        // JPEG: SOI FF D8, then segments; the SOFn segment carries height (2 bytes) then width (2 bytes).
        if (data[0] == 0xFF && data[1] == 0xD8)
        {
            return DecodeJpeg(data);
        }

        return null;
    }

    /// <inheritdoc />
    public override string ToString()
        => "PrintImage[w=" + Width.ToString(CultureInfo.InvariantCulture)
           + ",h=" + Height.ToString(CultureInfo.InvariantCulture)
           + (Format is null ? "" : ",format=" + Format) + "]";

    private static PrintImage? DecodeJpeg(byte[] data)
    {
        var pos = 2;
        while (pos + 3 < data.Length)
        {
            if (data[pos] != 0xFF)
            {
                pos++;
                continue;
            }

            var marker = data[pos + 1];
            if (marker == 0xFF)
            {
                // Fill byte.
                pos++;
                continue;
            }

            pos += 2;
            // Standalone markers carry no length.
            if (marker == 0xD8 || marker == 0xD9 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
            {
                continue;
            }

            if (pos + 1 >= data.Length)
            {
                return null;
            }

            var segmentLength = (data[pos] << 8) | data[pos + 1];
            if (segmentLength < 2)
            {
                return null;
            }

            // SOF0..SOF15 carry the frame size; C4 (DHT), C8 (JPG) and CC (DAC) are not SOF markers.
            if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
            {
                if (pos + 6 >= data.Length)
                {
                    return null;
                }

                var height = (data[pos + 3] << 8) | data[pos + 4];
                var width = (data[pos + 5] << 8) | data[pos + 6];
                return new PrintImage(width, height, data, "jpeg");
            }

            pos += segmentLength;
        }

        return null;
    }

    private static int BigEndian32(byte[] data, int index)
        => (data[index] << 24) | (data[index + 1] << 16) | (data[index + 2] << 8) | data[index + 3];

    private static int LittleEndian16(byte[] data, int index) => data[index] | (data[index + 1] << 8);
}

/// <summary>
/// The device surface the print elements paint on.
/// Substitute for <c>java.awt.Graphics2D</c>.
/// </summary>
/// <remarks>
/// The port is headless: there is no AWT <c>Graphics2D</c>, and no raster, PDF or PostScript device is part of this
/// slice. The surface is therefore a concrete class whose members record nothing by default; a device layer (an iText
/// or print backend, when ported) overrides the members it supports. The members mirror exactly the <c>Graphics2D</c>
/// calls made by the layout classes, so the call sequences and their coordinates are unchanged. Affine transforms used
/// by the layout are exposed as <see cref="Translate(float, float)"/>/<see cref="Scale(float, float)"/>;
/// <c>drawImage(Image, AffineTransform, ImageObserver)</c> is folded into
/// <see cref="DrawImage(PrintImage?, float, float, float)"/> (origin plus uniform scale) and the Java
/// <c>Color</c>/<c>Paint</c>/<c>Font</c>/<c>BasicStroke</c> arguments use <see cref="Rgb"/>/<see cref="FontSpec"/>/
/// <see cref="StrokeSpec"/>.
/// </remarks>
public class PrintSurface
{
    /// <summary>Sets the colour (Java <c>Graphics.setColor</c>).</summary>
    /// <param name="color">The colour.</param>
    public virtual void SetColor(Rgb color)
    {
    }

    /// <summary>Sets the paint (Java <c>Graphics2D.setPaint</c>).</summary>
    /// <param name="paint">The paint colour.</param>
    public virtual void SetPaint(Rgb paint)
    {
    }

    /// <summary>Sets the font (Java <c>Graphics.setFont</c>).</summary>
    /// <param name="font">The font.</param>
    public virtual void SetFont(FontSpec font)
    {
    }

    /// <summary>Sets the stroke (Java <c>Graphics2D.setStroke</c>).</summary>
    /// <param name="stroke">The stroke.</param>
    public virtual void SetStroke(StrokeSpec stroke)
    {
    }

    /// <summary>Draws a line (Java <c>Graphics.drawLine</c>).</summary>
    /// <param name="x1">The start x.</param>
    /// <param name="y1">The start y.</param>
    /// <param name="x2">The end x.</param>
    /// <param name="y2">The end y.</param>
    public virtual void DrawLine(int x1, int y1, int x2, int y2)
    {
    }

    /// <summary>Draws a rectangle outline (Java <c>Graphics.drawRect</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public virtual void DrawRect(int x, int y, int width, int height)
    {
    }

    /// <summary>Fills a rectangle (Java <c>Graphics.fillRect</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public virtual void FillRect(int x, int y, int width, int height)
    {
    }

    /// <summary>Draws an oval outline (Java <c>Graphics.drawOval</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public virtual void DrawOval(int x, int y, int width, int height)
    {
    }

    /// <summary>Fills an oval (Java <c>Graphics.fillOval</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public virtual void FillOval(int x, int y, int width, int height)
    {
    }

    /// <summary>Draws a rounded rectangle outline (Java <c>Graphics.drawRoundRect</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="arcWidth">The arc width.</param>
    /// <param name="arcHeight">The arc height.</param>
    public virtual void DrawRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
    {
    }

    /// <summary>Fills a rounded rectangle (Java <c>Graphics.fillRoundRect</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="arcWidth">The arc width.</param>
    /// <param name="arcHeight">The arc height.</param>
    public virtual void FillRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
    {
    }

    /// <summary>Draws a 3D rectangle outline (Java <c>Graphics.draw3DRect</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="raised">Whether the rectangle appears raised.</param>
    public virtual void Draw3DRect(int x, int y, int width, int height, bool raised)
    {
    }

    /// <summary>Fills a 3D rectangle (Java <c>Graphics.fill3DRect</c>).</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="raised">Whether the rectangle appears raised.</param>
    public virtual void Fill3DRect(int x, int y, int width, int height, bool raised)
    {
    }

    /// <summary>Draws text with the font and paint last set (Java <c>Graphics2D.drawString</c>).</summary>
    /// <param name="text">The text.</param>
    /// <param name="x">The x coordinate of the baseline start.</param>
    /// <param name="y">The y coordinate of the baseline.</param>
    public virtual void DrawString(string text, float x, float y)
    {
    }

    /// <summary>Draws an image at its natural size (Java <c>Graphics.drawImage(img, x, y, observer)</c>).</summary>
    /// <param name="image">The image; <see langword="null"/> draws nothing, as Java does.</param>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    public virtual void DrawImage(PrintImage? image, float x, float y)
    {
    }

    /// <summary>
    /// Draws a scaled image (Java <c>Graphics2D.drawImage(img, AffineTransform, observer)</c> after
    /// <c>transform.translate(x, y); transform.scale(scale, scale)</c>).
    /// </summary>
    /// <param name="image">The image; <see langword="null"/> draws nothing, as Java does.</param>
    /// <param name="x">The translated x origin.</param>
    /// <param name="y">The translated y origin.</param>
    /// <param name="scale">The uniform scale factor.</param>
    public virtual void DrawImage(PrintImage? image, float x, float y, float scale)
    {
    }

    /// <summary>Translates the origin (Java <c>Graphics2D.translate</c>).</summary>
    /// <param name="x">The x translation.</param>
    /// <param name="y">The y translation.</param>
    public virtual void Translate(float x, float y)
    {
    }

    /// <summary>Scales the coordinate system (Java <c>Graphics2D.scale</c>).</summary>
    /// <param name="sx">The x scale.</param>
    /// <param name="sy">The y scale.</param>
    public virtual void Scale(float sx, float sy)
    {
    }

    /// <summary>Gets the current clip (Java <c>Graphics.getClip</c>).</summary>
    /// <returns>The clip bounds, or <see langword="null"/> when unclipped.</returns>
    public virtual RectangleSpec? GetClip() => null;

    /// <summary>Sets the clip (Java <c>Graphics.setClip</c>).</summary>
    /// <param name="clip">The clip bounds, or <see langword="null"/> to clear the clip.</param>
    public virtual void SetClip(RectangleSpec? clip)
    {
    }
}

/// <summary>
/// Print element base class: calculated size, page location and the paint contract.
/// Port of <c>org.compiere.print.layout.PrintElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.geom.Point2D</c>/<c>Point2D.Double</c> → <see cref="PointSpec"/>;
/// <c>java.awt.Rectangle</c> → <see cref="RectangleSpec"/>; <c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>;
/// <c>java.awt.Image</c> → <see cref="PrintImage"/>; <c>java.awt.Color</c> → <see cref="Rgb"/>;
/// <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object, as everywhere in this
/// port.</item>
/// <item><c>ImageObserver</c>/<c>Serializable</c> are not implemented: the port has no AWT image pipeline and no
/// <c>BinaryFormatter</c>. <see cref="ImageUpdate(PrintImage?, int, int, int, int, int)"/> and
/// <see cref="WaitForLoad(PrintImage?)"/> are kept for call-site compatibility (the Java code compares their result) but
/// an image's metrics are known synchronously, so there is never anything to wait for.</item>
/// <item><c>getClass().getName()</c> in <see cref="ToString"/> → <see cref="object.GetType"/>'s full name.</item>
/// </list>
/// </remarks>
public abstract class PrintElement
{
    /// <summary>Link colour (Java <c>Color.blue</c>).</summary>
    public static readonly Rgb LINK_COLOR = new(0, 0, 255);

    /// <summary>Image-observer flag: every bit of the image is loaded (Java <c>ImageObserver.ALLBITS</c>).</summary>
    public const int ALLBITS = 32;

    /// <summary>Image-observer flag: the loading was aborted (Java <c>ImageObserver.ABORT</c>).</summary>
    public const int ABORT = 128;

    /// <summary>Calculated size of element.</summary>
    protected float p_width = 0f;

    /// <summary>Calculated size of element.</summary>
    protected float p_height = 0f;

    /// <summary>Whether the size is calculated.</summary>
    protected bool p_sizeCalculated = false;

    /// <summary>Max width of element.</summary>
    protected float p_maxWidth = 0f;

    /// <summary>Max height of element.</summary>
    protected float p_maxHeight = 0f;

    /// <summary>Field align type.</summary>
    protected string? p_FieldAlignmentType;

    /// <summary>Location on page.</summary>
    protected PointSpec? p_pageLocation = null;

    /// <summary>Loading flag.</summary>
    private bool m_imageNotLoaded = true;

    /// <summary>Logger (named after the concrete class, as Java's <c>getClass()</c> logger is).</summary>
    protected CLogger log;

    /// <summary>Constructor.</summary>
    protected PrintElement()
    {
        // Java initialises the field with CLogger.getCLogger(getClass()), i.e. the concrete subclass's logger.
        // GetType() cannot run in a field initialiser (it needs 'this'), so the assignment happens here.
        log = CLogger.GetCLogger(GetType());
    }

    /// <summary>Gets the calculated width.</summary>
    /// <returns>The width.</returns>
    public float GetWidth()
    {
        if (!p_sizeCalculated)
        {
            p_sizeCalculated = CalculateSize();
        }

        return p_width;
    }

    /// <summary>Gets the calculated height.</summary>
    /// <returns>The height.</returns>
    public float GetHeight()
    {
        if (!p_sizeCalculated)
        {
            p_sizeCalculated = CalculateSize();
        }

        return p_height;
    }

    /// <summary>Gets the calculated height on the page.</summary>
    /// <param name="pageNo">The page number.</param>
    /// <returns>The height.</returns>
    public virtual float GetHeight(int pageNo)
    {
        return GetHeight();
    }

    /// <summary>Gets the number of pages.</summary>
    /// <returns>The page count (1).</returns>
    public virtual int GetPageCount()
    {
        return 1;
    }

    /// <summary>Lays out and calculates the size, setting <see cref="p_width"/> and <see cref="p_height"/>.</summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    protected abstract bool CalculateSize();

    /// <summary>Lays out the element.</summary>
    /// <param name="maxWidth">The maximum width.</param>
    /// <param name="maxHeight">The maximum height.</param>
    /// <param name="isHeightOneLine">Whether the height is one line only.</param>
    /// <param name="fieldAlignmentType">The alignment type (<c>MPrintFormatItem.FIELDALIGNMENTTYPE_*</c>).</param>
    public void Layout(float maxWidth, float maxHeight, bool isHeightOneLine, string? fieldAlignmentType)
    {
        if (isHeightOneLine)
        {
            p_maxHeight = -1f;
        }
        else if (maxHeight > 0f)
        {
            p_maxHeight = maxHeight;
        }

        p_maxWidth = maxWidth;
        //
        p_FieldAlignmentType = fieldAlignmentType;
        if (p_FieldAlignmentType == null || p_FieldAlignmentType == MPrintFormatItem.FIELDALIGNMENTTYPE_Default)
        {
            p_FieldAlignmentType = MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft;
        }

        //
        p_sizeCalculated = CalculateSize();
    }

    /// <summary>Sets the maximum height.</summary>
    /// <param name="maxHeight">The maximum height (<c>0</c> is no limit).</param>
    public void SetMaxHeight(float maxHeight)
    {
        p_maxHeight = maxHeight;
    }

    /// <summary>Sets the maximum width.</summary>
    /// <param name="maxWidth">The maximum width (<c>0</c> is no limit).</param>
    public void SetMaxWidth(float maxWidth)
    {
        p_maxWidth = maxWidth;
    }

    /// <summary>Sets the location within the page.</summary>
    /// <param name="pageLocation">The location within the page.</param>
    public void SetLocation(PointSpec pageLocation)
    {
        p_pageLocation = new PointSpec(pageLocation.X, pageLocation.Y);
    }

    /// <summary>Gets the location within the page.</summary>
    /// <returns>The location within the page, or <see langword="null"/> when not positioned.</returns>
    public PointSpec? GetLocation()
    {
        return p_pageLocation;
    }

    /// <summary>Gets the absolute position.</summary>
    /// <param name="pageStart">The start of the page.</param>
    /// <returns>The absolute position.</returns>
    protected PointSpec GetAbsoluteLocation(PointSpec pageStart)
    {
        // Java dereferences p_pageLocation here (NullPointerException when unset); the null-forgiving operator keeps
        // that exact contract.
        var pageLocation = p_pageLocation!;
        var retValue = new PointSpec(pageLocation.X + pageStart.X, pageLocation.Y + pageStart.Y);
        return retValue;
    }

    /// <summary>Gets the relative bounds of the element.</summary>
    /// <returns>The bounds relative to the page.</returns>
    public RectangleSpec GetBounds()
    {
        if (p_pageLocation == null)
        {
            return new RectangleSpec(0, 0, (int)p_width, (int)p_height);
        }

        return new RectangleSpec((int)p_pageLocation.X, (int)p_pageLocation.Y, (int)p_width, (int)p_height);
    }

    /// <summary>Gets the drill-down value.</summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <param name="pageNo">The page number.</param>
    /// <returns><see langword="null"/> (subclasses overwrite).</returns>
    public virtual MQuery? GetDrillDown(PointSpec relativePoint, int pageNo)
    {
        return null;
    }

    /// <summary>Gets the drill-across value.</summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <param name="pageNo">The page number.</param>
    /// <returns><see langword="null"/> (subclasses overwrite).</returns>
    public virtual MQuery? GetDrillAcross(PointSpec relativePoint, int pageNo)
    {
        return null;
    }

    /// <summary>Translates the context if required.</summary>
    /// <param name="ctx">The context.</param>
    public virtual void Translate(IDictionary<string, object?> ctx)
    {
        // Noop.
    }

    /// <summary>Whether the content is translated.</summary>
    /// <returns><see langword="false"/>.</returns>
    public virtual bool IsTranslated()
    {
        return false;
    }

    /// <summary>Paints/prints the element.</summary>
    /// <param name="surface">The device surface (Java <c>Graphics2D</c>).</param>
    /// <param name="pageNo">The page number for multi-page support (<c>0</c> = header/footer).</param>
    /// <param name="pageStart">The top-left location of the page.</param>
    /// <param name="ctx">The context.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    public abstract void Paint(PrintSurface surface, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView);

    /// <summary>Image-observer callback (Java <c>ImageObserver.imageUpdate</c>).</summary>
    /// <param name="image">The image.</param>
    /// <param name="infoflags">The observer flags.</param>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns><see langword="false"/> when the flags indicate the image is completely loaded; otherwise
    /// <see langword="true"/>.</returns>
    public bool ImageUpdate(PrintImage? image, int infoflags, int x, int y, int width, int height)
    {
        // Copied from java.awt.Component.
        m_imageNotLoaded = (infoflags & (ALLBITS | ABORT)) == 0;
        if (CLogMgt.IsLevelFinest())
        {
            log.Finest("Flags=" + infoflags
                      + ", x=" + x + ", y=" + y + ", width=" + width + ", height=" + height
                      + " - NotLoaded=" + m_imageNotLoaded);
        }

        return m_imageNotLoaded;
    }

    /// <summary>Waits until the image is loaded.</summary>
    /// <param name="image">The image.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    public bool WaitForLoad(PrintImage? image)
    {
        // Substitute for Toolkit.prepareImage + the ImageObserver loop: PrintImage carries its metrics (Decode probes
        // the encoded header), so loading is already complete unless the image is null.
        if (image is null)
        {
            log.Warning("WaitForLoad - Image is NULL");
            return false;
        }

        return image.Width >= 0 && image.Height >= 0;
    }

    /// <summary>Gets detail info from the sub-class.</summary>
    /// <returns>The detail info.</returns>
    protected virtual string GetDetailInfo()
    {
        return "";
    }

    /// <summary>String representation.</summary>
    /// <returns>The info.</returns>
    public override string ToString()
    {
        var cn = GetType().FullName ?? GetType().Name;
        var sb = new System.Text.StringBuilder();
        sb.Append(cn.Substring(cn.LastIndexOf('.') + 1)).Append('[');
        sb.Append("Bounds=").Append(GetBounds())
            .Append(",Height=").Append(p_height).Append('(').Append(p_maxHeight)
            .Append("),Width=").Append(p_width).Append('(').Append(p_maxHeight)
            .Append("),PageLocation=").Append(p_pageLocation is null ? "null" : p_pageLocation.ToString());
        sb.Append(']');
        return sb.ToString();
    }
}

