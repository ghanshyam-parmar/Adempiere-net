using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel painting helpers: background fill, 3D bevels, translucent colours and image loading. Port of
/// <c>org.compiere.plaf.CompiereUtils</c>.
/// </summary>
/// <remarks>
/// <para>Java works on a <c>Graphics2D</c>; the port works on a <see cref="Graphics"/>, which provides the same
/// primitives (<see cref="Graphics.FillRectangle(Brush, Rectangle)"/>, <see cref="Graphics.DrawImage(Image, Rectangle)"/>,
/// <see cref="Graphics.GetHdc()"/> aside). <c>GradientPaint</c> becomes <see cref="LinearGradientBrush"/>,
/// <c>RoundRectangle2D</c> becomes the rounded-rectangle path helper below, <c>RectangularShape</c> becomes
/// <see cref="GraphicsPath"/>.</para>
/// <para><c>BufferedImage</c> is <see cref="Bitmap"/>; <c>BufferedImage.TYPE_INT_ARGB_PRE</c> maps to
/// <see cref="PixelFormat.Format32bppPArgb"/> (premultiplied ARGB, the same layout). <c>MediaTracker</c> has no
/// counterpart: WinForms loads images synchronously, so <see cref="LoadImage(System.Uri?)"/> returns the loaded image and
/// reports failure by returning <see langword="null"/>.</para>
/// </remarks>
public class CompiereUtils
{
    private static readonly Compiere.Util.CLogger Log = Compiere.Util.CLogger.GetCLogger(typeof(CompiereUtils));

    /// <summary>Top colour, white with alpha 128 (Java <c>COL_1TOP</c>).</summary>
    public static readonly Color COL_1TOP = Color.FromArgb(128, 255, 255, 255);

    /// <summary>End top colour, white with alpha 0 (Java <c>COL_1END</c>).</summary>
    public static readonly Color COL_1END = Color.FromArgb(0, 255, 255, 255);

    /// <summary>Top end colour, black with alpha 0 (Java <c>COL_2TOP</c>).</summary>
    public static readonly Color COL_2TOP = Color.FromArgb(0, 0, 0, 0);

    /// <summary>End end colour, black with alpha 64 (Java <c>COL_2END</c>).</summary>
    public static readonly Color COL_2END = Color.FromArgb(64, 0, 0, 0);

    /// <summary>
    /// Fills the component with its background: an <c>AdempiereColor</c> when one is set, otherwise the control's
    /// <see cref="Control.BackColor"/> (Java <c>fillRectange</c>).
    /// </summary>
    /// <param name="g2D">the graphics.</param>
    /// <param name="c">the control.</param>
    /// <param name="round">whether to paint rounded corners.</param>
    public static void FillRectange(Graphics g2D, Control c, bool round)
    {
        ArgumentNullException.ThrowIfNull(g2D);
        ArgumentNullException.ThrowIfNull(c);

        //	Paint in CompiereColor?
        CompiereColor? cc = null;
        var stdCC = Swing.ClientProperties.Get(c, CompiereLookAndFeel.BACKGROUND_FILL) is not null;
        var property = Swing.ClientProperties.Get(c, CompiereLookAndFeel.BACKGROUND);
        if (property is null or CompiereColor)
        {
            cc = property as CompiereColor;
        }
        else
        {
            stdCC = true;
        }

        if (stdCC)
        {
            cc = CompiereColor.GetDefaultBackground();
        }

        //	Paint CompiereColor.
        if (cc is not null && !cc.IsFlat())
        {
            //	bounds are often not within the panel bounds.
            cc.Paint(g2D, c);
        }
        //	Paint flat colour.
        else
        {
            using var brush = new SolidBrush(c.BackColor);
            g2D.FillPath(brush, Shape(round, 0, 0, c.Width, c.Height));
        }
    }

    /// <summary>
    /// Paints a 3D effect (lighten the upper half, darken the lower half) into <paramref name="r"/> (Java
    /// <c>paint3Deffect(Graphics2D, Rectangle, boolean, boolean)</c>).
    /// </summary>
    /// <param name="g2D">the graphics.</param>
    /// <param name="r">the rectangle.</param>
    /// <param name="round">whether to paint rounded corners.</param>
    /// <param name="out">whether the control sticks out (not pressed).</param>
    public static void Paint3Deffect(Graphics g2D, Rectangle r, bool round, bool @out)
    {
        ArgumentNullException.ThrowIfNull(g2D);

        //	The plain (un-rounded) shape is shared with every UI back end: it lives in CompiereEffects against IPainter, so
        //	the WinForms client and the planned Avalonia client paint the identical Java gradients from one implementation.
        if (!round)
        {
            var painter = new Compiere.Swing.WinFormsPainter(g2D);
            Compiere.Plaf.CompiereEffects.Paint3Deffect(painter, r, @out);
            return;
        }

        //	Upper gradient.
        var topPaint = @out
            ? new LinearGradientBrush(new Point(r.X, r.Y), new Point(r.X, r.Y + r.Height / 2), COL_1TOP, COL_1END)
            : new LinearGradientBrush(new Point(r.X, r.Y), new Point(r.X, r.Y + r.Height / 2), COL_2END, COL_2TOP);
        using (topPaint)
        {
            g2D.FillPath(topPaint, Shape(round, r.X, r.Y, r.Width, r.Height / 2));
        }

        //	Lower gradient.
        var endPaint = @out
            ? new LinearGradientBrush(new Point(r.X, r.Y + r.Height / 2), new Point(r.X, r.Y + r.Height), COL_2TOP,
                COL_2END)
            : new LinearGradientBrush(new Point(r.X, r.Y + r.Height / 2), new Point(r.X, r.Y + r.Height), COL_1END,
                COL_1TOP);
        using (endPaint)
        {
            g2D.FillPath(endPaint, Shape(round, r.X, r.Y + r.Height / 2, r.Width, r.Height / 2));
        }
    }

    /// <summary>
    /// Paints a 3D effect into the control's bounds (Java <c>paint3Deffect(Graphics2D, JComponent, boolean, boolean)</c>).
    /// </summary>
    /// <param name="g2D">the graphics.</param>
    /// <param name="c">the control.</param>
    /// <param name="round">whether to paint rounded corners.</param>
    /// <param name="out">whether the control sticks out (not pressed).</param>
    public static void Paint3Deffect(Graphics g2D, Control c, bool round, bool @out)
    {
        ArgumentNullException.ThrowIfNull(c);

        Paint3Deffect(g2D, new Rectangle(0, 0, c.Width, c.Height), round, @out);
    }

    /// <summary>Builds a translucent colour (Java <c>getTranslucentColor</c>).</summary>
    /// <param name="c">the colour.</param>
    /// <param name="alpha">the alpha.</param>
    /// <returns>the translucent colour.</returns>
    public static Color GetTranslucentColor(Color c, int alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);

    /// <summary>
    /// Turns off double buffering for the control and all its children (Java <c>setNotBuffered</c>).
    /// </summary>
    /// <param name="c">the control.</param>
    /// <remarks>
    /// <c>DoubleBuffered</c> is a <see langword="protected"/> member of <see cref="Control"/>, so it can only be set from
    /// inside a control subclass; the port therefore keeps the recursive walk (the part callers rely on) and leaves the
    /// flag to the controls that set it in their own constructors.
    /// </remarks>
    public static void SetNotBuffered(Control? c)
    {
        if (c is null)
        {
            return;
        }

        foreach (Control child in c.Controls)
        {
            SetNotBuffered(child);
        }
    }

    /// <summary>
    /// Loads an image from a file path, or relative to the assembly (Java <c>loadImage(String)</c>).
    /// </summary>
    /// <param name="path">the path.</param>
    /// <returns>the image, or <see langword="null"/> when it cannot be loaded.</returns>
    public static Image? LoadImage(string? path)
    {
        if (path is null)
        {
            return null;
        }

        try
        {
            return LoadImage(new Uri(path));
        }
        catch (UriFormatException exception)
        {
            Log.Severe("Path= " + path + " - " + exception.Message);
        }

        return null;
    }

    /// <summary>Loads an image from a URI (Java <c>loadImage(URL)</c>).</summary>
    /// <param name="url">the uri.</param>
    /// <returns>the image, or <see langword="null"/> when it cannot be loaded.</returns>
    public static Image? LoadImage(Uri? url)
    {
        if (url is null)
        {
            return null;
        }

        try
        {
            Image image;
            if (url.IsFile || string.Equals(url.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
            {
                //	Copy the decoded image so the file is not kept locked (GDI+ keeps a file handle otherwise).
                using var loaded = new Bitmap(url.LocalPath);
                image = new Bitmap(loaded);
            }
            else
            {
                using var stream = OpenResourceStream(url);
                if (stream is null)
                {
                    return null;
                }

                using var loaded = new Bitmap(stream);
                image = new Bitmap(loaded);
            }

            if (image.Width < 0 || image.Height < 0)
            {
                Log.Severe("Image=0");
                image.Dispose();
                return null;
            }

            return image;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException
                                              or OutOfMemoryException)
        {
            Log.Severe("Url= " + url + " - " + exception.Message);
        }

        return null;
    }

    /// <summary>Loads a file into a <see cref="Bitmap"/> of the given pixel format (Java <c>loadBufferedImage(File, int)</c>).</summary>
    /// <param name="file">the file.</param>
    /// <param name="imageType">the pixel format.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    public static Bitmap? LoadBufferedImage(FileInfo file, PixelFormat imageType)
    {
        ArgumentNullException.ThrowIfNull(file);
        return LoadBufferedImage(new Uri(file.FullName), imageType);
    }

    /// <summary>Loads a path into a <see cref="Bitmap"/> of the given pixel format (Java <c>loadBufferedImage(String, int)</c>).</summary>
    /// <param name="path">the path.</param>
    /// <param name="imageType">the pixel format.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    public static Bitmap? LoadBufferedImage(string? path, PixelFormat imageType)
    {
        if (path is null)
        {
            return null;
        }

        try
        {
            return LoadBufferedImage(new Uri(path), imageType);
        }
        catch (UriFormatException exception)
        {
            Log.Severe("Path: " + path + " - " + exception.Message);
        }

        return null;
    }

    /// <summary>
    /// Loads a URI into a <see cref="Bitmap"/> of the given pixel format (Java <c>loadBufferedImage(URL, int)</c>). The
    /// Java special case for <c>.jpg</c> (decode with <c>ImageIO</c>) is unnecessary: GDI+ decodes every source format in
    /// one step, and the type conversion below is the same.
    /// </summary>
    /// <param name="url">the uri.</param>
    /// <param name="imageType">the pixel format.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    public static Bitmap? LoadBufferedImage(Uri? url, PixelFormat imageType)
    {
        using var source = LoadImage(url);
        if (source is null)
        {
            return null;
        }

        var image = new Bitmap(source.Width, source.Height, imageType);
        using var graphics = Graphics.FromImage(image);
        graphics.DrawImage(source, 0, 0, source.Width, source.Height);
        return image;
    }

    /// <summary>
    /// Loads a JPEG image from a URI (Java <c>loadBufferedJPEGImage</c>, which calls <c>ImageIO.read</c>).
    /// </summary>
    /// <param name="url">the uri.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    public static Bitmap? LoadBufferedJpegImage(Uri? url)
    {
        if (url is null)
        {
            return null;
        }

        var image = LoadImage(url);
        if (image is null)
        {
            return null;
        }

        var bitmap = new Bitmap(image);
        Log.Config("Image type : " + bitmap.PixelFormat);
        if (bitmap.Width <= 0 || bitmap.Height <= 0)
        {
            Log.Severe("URL: " + url + " =0");
            image.Dispose();
            bitmap.Dispose();
            return null;
        }

        image.Dispose();
        return bitmap;
    }

    /// <summary>
    /// Whether the component's orientation is left-to-right (Java <c>isLeftToRight</c>, copied from MetalUtils).
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns><see langword="true"/> when left-to-right.</returns>
    public static bool IsLeftToRight(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.RightToLeft == RightToLeft.No;
    }

    /// <summary>Debug sequence number (Java <c>s_no</c>).</summary>
    private static int s_no;

    /// <summary>
    /// Prints the control and its parents for debugging (Java <c>printParents</c>, package-private).
    /// </summary>
    /// <param name="c">the control.</param>
    internal static void PrintParents(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        if (c.Name.Length == 0)
        {
            c.Name = "C" + s_no++;
        }

        Console.Write(c.Name);
        Console.Write(" - " + c.GetType().FullName);
        Console.WriteLine(" ** " + c.Visible + " bg="
                                   + (Swing.ClientProperties.Get(c, CompiereLookAndFeel.BACKGROUND) is not null));
        //
        var container = c.Parent;
        while (container is not null)
        {
            Console.Write(" - " + container.Name + " " + container.GetType().FullName
                          + " ** " + container.Visible);
            Console.Write(" bg="
                          + (Swing.ClientProperties.Get(container, CompiereLookAndFeel.BACKGROUND) is not null));
            Console.WriteLine();
            container = container.Parent;
        }
    }

    /// <summary>Builds a rectangle or rounded-rectangle path (Java <c>Rectangle</c>/<c>RoundRectangle2D.Float</c>).</summary>
    /// <param name="round">whether the corners are round.</param>
    /// <param name="x">x position.</param>
    /// <param name="y">y position.</param>
    /// <param name="width">width.</param>
    /// <param name="height">height.</param>
    /// <returns>the path; the caller disposes it.</returns>
    private static GraphicsPath Shape(bool round, float x, float y, float width, float height)
    {
        var path = new GraphicsPath();
        if (round)
        {
            const float diameter = 15f;
            if (width <= 0 || height <= 0)
            {
                return path;
            }

            path.AddArc(x, y, diameter, diameter, 180, 90);
            path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
            path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
            path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
        }
        else
        {
            path.AddRectangle(new RectangleF(x, y, width, height));
        }

        return path;
    }

    /// <summary>Opens a stream for an assembly resource or remote image URI.</summary>
    /// <param name="url">the uri.</param>
    /// <returns>the stream, or <see langword="null"/>.</returns>
    private static Stream? OpenResourceStream(Uri url)
    {
        if (string.Equals(url.Scheme, ResourceScheme, StringComparison.OrdinalIgnoreCase))
        {
            //	resource:///<manifest resource name>
            var name = url.AbsolutePath.TrimStart('/');
            return typeof(CompiereUtils).Assembly.GetManifestResourceStream(name);
        }

        if (string.Equals(url.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || string.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var client = new HttpClient();
                return client.GetStreamAsync(url).GetAwaiter().GetResult();
            }
            catch (HttpRequestException exception)
            {
                Log.Severe("Url= " + url + " - " + exception.Message);
            }
        }

        return null;
    }

    /// <summary>The scheme used for embedded assembly resources (the port's stand-in for a class-path resource).</summary>
    public const string ResourceScheme = "resource";
}
