using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Print.Layout;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// View panel: paints the pages of a print layout on screen with a zoom factor and answers drill-down/drill-across
/// queries. Port of <c>org.compiere.print.View</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>paintComponent(Graphics)</c> → the <see cref="Control.OnPaint"/>
/// override.</item>
/// <item><c>java.awt.Graphics2D</c> → <see cref="Graphics"/> for the panel itself, plus the private
/// <see cref="GraphicsPrintSurface"/> device layer that implements the ported <see cref="PrintSurface"/> (the port's
/// substitute for <c>Graphics2D</c>, which the ported <see cref="LayoutEngine"/>/<see cref="Page"/> paint into) on top of
/// GDI+. It converts <see cref="Rgb"/> → <see cref="Color"/>, <see cref="FontSpec"/> → <see cref="Font"/>,
/// <see cref="StrokeSpec"/> → <see cref="Pen"/> and <see cref="PrintImage"/> → <see cref="Bitmap"/>.</item>
/// <item><c>java.awt.Dimension</c> → <see cref="Size"/>; <c>java.awt.Rectangle</c> → <see cref="RectangleSpec"/> (the
/// ported layout geometry type); <c>java.awt.Point</c> → <see cref="Point"/>.</item>
/// <item><c>getMinimumSize()</c>/<c>getMaximumSize()</c>/<c>getPreferredSize()</c> → <see cref="GetMinimumSize"/>,
/// <see cref="GetMaximumSize"/> and the override of <see cref="Control.GetPreferredSize(Size)"/> (WinForms asks for a
/// proposed size; the Java answer ignores it, and so does the port).</item>
/// <item><c>Rectangle.intersects</c> (and the clip bounds after <c>Graphics2D.scale</c>) → the private
/// <see cref="Intersects"/> helper over <see cref="Graphics.ClipRectangle"/> in user-space units.</item>
/// <item><c>ArchiveEngine.isValid(LayoutEngine)</c> is not ported (the ported <see cref="ArchiveEngine"/> documents that
/// <c>isValid</c> needs <c>ITextDocument</c>, which is not ported): <see cref="IsArchivable"/> keeps the part of the Java
/// condition that is available and reports the PDF-validity probe as a documented gap.</item>
/// <item><c>org.spin.util.ILayoutView</c> → the ported <see cref="ILayoutView"/>. The interface requires
/// <c>isDisplayable()</c>, which the Java <c>View</c> does not declare (its Java source would not compile against that
/// interface); the port answers it with the loaded state.</item>
/// <item><c>revalidate()</c> → <see cref="Control.Invalidate()"/> (WinForms has no separate validate/revalidate pair).</item>
/// <item><c>java.util.HashMap</c> → <see cref="Dictionary{TKey,TValue}"/>; the Java static initialiser becomes the static
/// field initialiser of <see cref="ZOOM_ScaleValues"/>.</item>
/// </list>
/// </remarks>
public class View : CPanel, ILayoutView
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 5640892952739279088L;

    /// <summary>Layout to be printed (Java <c>m_layout</c>).</summary>
    private LayoutEngine? m_layout;

    /// <summary>Zoom level (Java <c>m_zoomLevel</c>).</summary>
    private int m_zoomLevel = 2;

    /// <summary>Zoom options (Java <c>ZOOM_OPTIONS</c>).</summary>
    public static readonly string[] ZOOM_OPTIONS = ["200%", "150%", "100%", "75%", "50%"];

    /// <summary>Zoom scale values by option (Java <c>ZOOM_ScaleValues</c>).</summary>
    private static readonly Dictionary<string, double> ZOOM_ScaleValues = new()
    {
        ["200%"] = 2.00,
        ["150%"] = 1.50,
        ["100%"] = 1.00,
        ["75%"] = 0.75,
        ["50%"] = 0.50,
    };

    /// <summary>Margin around the paper (Java <c>MARGIN</c>).</summary>
    public static int MARGIN = 5;

    /// <summary>Margin background colour (Java <c>COLOR_BACKGROUND</c>).</summary>
    private static readonly Color COLOR_BACKGROUND = Color.LightGray;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(View));

    /// <summary>Gets the margin size, optionally scaled (Java <c>getMarginSize(boolean)</c>).</summary>
    /// <param name="doScale">whether to apply the zoom scale.</param>
    /// <returns>the margin in points.</returns>
    public int GetMarginSize(bool doScale)
    {
        var scale = doScale ? GetScale() : 1.00;
        return (int)(MARGIN * scale);
    }

    /// <summary>Minimum size (Java <c>getMinimumSize()</c>).</summary>
    /// <returns>the maximum page size.</returns>
    public Size GetMinimumSize() => GetMaximumSize();

    /// <summary>Maximum (and preferred) size (Java <c>getMaximumSize()</c>).</summary>
    /// <returns>the maximum page size.</returns>
    public Size GetMaximumSize()
        => new(GetPaperWidth() + (2 * GetMarginSize(true)),
            ((GetPaperHeight() + GetMarginSize(true)) * GetPageCount()) + GetMarginSize(true));

    /// <summary>Preferred size (Java <c>getPreferredSize()</c>).</summary>
    /// <param name="proposedSize">the proposed size, ignored like Java's no-argument call.</param>
    /// <returns>the maximum page size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        _ = proposedSize;
        return GetMaximumSize();
    }

    /// <summary>Whether the layout is archivable (Java <c>isArchivable()</c>).</summary>
    /// <returns><see langword="true"/> when a layout with at least one page is loaded.</returns>
    public bool IsArchivable() => m_layout is not null && m_layout.GetNumberOfPages() > 0;

    /// <summary>
    /// Paints the visible pages (Java <c>paintComponent(Graphics)</c>): the zoom is applied to the graphics, the margin
    /// background is filled, and every page that intersects the clip is painted together with the header/footer.
    /// </summary>
    /// <param name="e">the paint event.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        var layout = m_layout;
        if (layout is null)
        {
            base.OnPaint(e);
            return;
        }

        var graphics = e.Graphics;
        var scale = GetScale();
        var state = graphics.Save();
        try
        {
            graphics.ScaleTransform((float)scale, (float)scale);
            //	Java: Rectangle bounds = g2D.getClipBounds() — the clip in the (scaled) user space.
            var clip = e.ClipRectangle;
            var bounds = new RectangleF(
                clip.X / (float)scale,
                clip.Y / (float)scale,
                clip.Width / (float)scale,
                clip.Height / (float)scale);
            //
            using (var background = new SolidBrush(COLOR_BACKGROUND))
            {
                graphics.FillRectangle(background, bounds);
            }

            var surface = new GraphicsPrintSurface(graphics);
            var pages = layout.GetPages();
            //	For all pages.
            for (var page = 0; page < pages.Count; page++)
            {
                var pageRectangle = GetRectangleOfPage(page + 1, false);
                if (!Intersects(bounds, pageRectangle))
                {
                    continue;
                }

                var layoutPage = pages[page];
                layoutPage.Paint(surface, pageRectangle, true, false); //	sets context
                layout.GetHeaderFooter()?.Paint(surface, pageRectangle, true);
            }
        }
        finally
        {
            graphics.Restore(state);
        }

        base.OnPaint(e);
    }

    /// <summary>Sets the zoom level (Java <c>setZoomLevel(int)</c>).</summary>
    /// <param name="level">the zoom level.</param>
    public void SetZoomLevel(int level) => m_zoomLevel = level;

    /// <summary>
    /// Sets the zoom level from its option text (Java <c>setZoomLevel(String)</c>); an unknown text leaves the level
    /// unchanged.
    /// </summary>
    /// <param name="levelString">the zoom level string.</param>
    public void SetZoomLevel(string? levelString)
    {
        for (var i = 0; i < ZOOM_OPTIONS.Length; i++)
        {
            if (string.Equals(ZOOM_OPTIONS[i], levelString, StringComparison.Ordinal))
            {
                SetZoomLevel(i);
                break;
            }
        }
    }

    /// <summary>Gets the zoom level (Java <c>getZoomLevel()</c>).</summary>
    /// <returns>the zoom level.</returns>
    public int GetZoomLevel() => m_zoomLevel;

    /// <summary>Gets the zoom scale (Java <c>getScale()</c>).</summary>
    /// <returns>the scale factor.</returns>
    private double GetScale()
    {
        var scale = 1.00;
        if (m_zoomLevel >= 0 && m_zoomLevel < ZOOM_OPTIONS.Length)
        {
            if (ZOOM_ScaleValues.TryGetValue(ZOOM_OPTIONS[m_zoomLevel], out var scaleZoom))
            {
                scale = scaleZoom;
            }
        }

        return scale;
    }

    /// <summary>Gets the rectangle of a page (Java <c>getRectangleOfPage(int)</c>).</summary>
    /// <param name="pageNo">the page number (1-based).</param>
    /// <returns>the rectangle.</returns>
    public RectangleSpec GetRectangleOfPage(int pageNo) => GetRectangleOfPage(pageNo, true);

    /// <summary>Gets the rectangle of a page, optionally scaled (Java <c>getRectangleOfPage(int, boolean)</c>).</summary>
    /// <param name="pageNo">the page number (1-based).</param>
    /// <param name="doScale">whether to apply the zoom scale.</param>
    /// <returns>the rectangle.</returns>
    public RectangleSpec GetRectangleOfPage(int pageNo, bool doScale)
    {
        var y = (int)(GetMarginSize(doScale) + ((pageNo - 1) * (GetPaperHeight(doScale) + GetMarginSize(doScale))));
        return new RectangleSpec(GetMarginSize(doScale), y, GetPaperWidth(doScale), GetPaperHeight(doScale));
    }

    /// <summary>
    /// Gets the page at a point as a float, so the position on the page is preserved (Java <c>getPageNoAt(Point)</c>).
    /// </summary>
    /// <param name="p">the point.</param>
    /// <returns>the page number (1-based, fractional).</returns>
    public float GetPageNoAt(Point p)
    {
        var y = (float)(p.Y / GetScale());
        var pageHeight = GetPaperHeight(false) + GetMarginSize(false);
        return 1f + (y / pageHeight);
    }

    /// <summary>Gets the page count (Java <c>getPageCount()</c>).</summary>
    /// <returns>the page count; 0 when no layout is loaded.</returns>
    public int GetPageCount() => m_layout?.GetPages().Count ?? 0;

    /// <summary>Gets the page info for multi-page tables (Java <c>getPageInfo(int)</c>).</summary>
    /// <param name="pageNo">the page number.</param>
    /// <returns>the info, e.g. (1,1).</returns>
    public string GetPageInfo(int pageNo) => m_layout?.GetPageInfo(pageNo) ?? string.Empty;

    /// <summary>Gets the maximum page info for multi-page tables (Java <c>getPageInfoMax()</c>).</summary>
    /// <returns>the info, e.g. (3,2).</returns>
    public string GetPageInfoMax() => m_layout?.GetPageInfoMax() ?? string.Empty;

    /// <summary>Gets the paper (Java <c>getPaper()</c>).</summary>
    /// <returns>the paper, or <see langword="null"/> when no layout is loaded.</returns>
    public CPaper? GetPaper() => m_layout?.GetPaper();

    /// <summary>Gets the paper height in the current zoom (Java <c>getPaperHeight()</c>).</summary>
    /// <returns>the paper height.</returns>
    public int GetPaperHeight() => GetPaperHeight(true);

    /// <summary>Gets the paper height, optionally scaled (Java <c>getPaperHeight(boolean)</c>).</summary>
    /// <param name="doScale">whether to apply the zoom scale.</param>
    /// <returns>the paper height.</returns>
    public int GetPaperHeight(bool doScale)
    {
        var scale = doScale ? GetScale() : 1.0;
        return (int)((GetPaper()?.GetHeight(true) ?? 0) * scale);
    }

    /// <summary>Gets the paper width in the current zoom (Java <c>getPaperWidth()</c>).</summary>
    /// <returns>the paper width.</returns>
    public int GetPaperWidth() => GetPaperWidth(true);

    /// <summary>Gets the paper width, optionally scaled (Java <c>getPaperWidth(boolean)</c>).</summary>
    /// <param name="doScale">whether to apply the zoom scale.</param>
    /// <returns>the paper width.</returns>
    public int GetPaperWidth(bool doScale)
    {
        var scale = doScale ? GetScale() : 1.0;
        return (int)((GetPaper()?.GetWidth(true) ?? 0) * scale);
    }

    /// <summary>Gets the drill-down query at a point (Java <c>getDrillDown(Point)</c>).</summary>
    /// <param name="absolutePoint">the point.</param>
    /// <returns>the query, or <see langword="null"/> when there is none.</returns>
    public MQuery? GetDrillDown(Point absolutePoint)
    {
        var layout = m_layout;
        if (layout is null)
        {
            return null;
        }

        var pageNo = (int)GetPageNoAt(absolutePoint);
        var pageRectangle = GetRectangleOfPage(pageNo, false);
        var relativePoint = new Point(
            (int)((absolutePoint.X / GetScale()) - pageRectangle.X),
            (int)((absolutePoint.Y / GetScale()) - pageRectangle.Y));
        var pages = layout.GetPages();
        if (pageNo < 1 || pageNo > pages.Count)
        {
            return null;
        }

        var page = pages[pageNo - 1];
        //
        Log.Config("Relative=" + relativePoint + ", " + page);
        var retValue = page.GetDrillDown(new PointSpec(relativePoint.X, relativePoint.Y));
        if (retValue is null)
        {
            retValue = layout.GetHeaderFooter()?.GetDrillDown(new PointSpec(relativePoint.X, relativePoint.Y));
        }

        return retValue;
    }

    /// <summary>Gets the drill-across query at a point (Java <c>getDrillAcross(Point)</c>).</summary>
    /// <param name="absolutePoint">the point.</param>
    /// <returns>the query, or <see langword="null"/> when there is none.</returns>
    public MQuery? GetDrillAcross(Point absolutePoint)
    {
        var layout = m_layout;
        if (layout is null)
        {
            return null;
        }

        var pageNo = (int)GetPageNoAt(absolutePoint);
        var pageRectangle = GetRectangleOfPage(pageNo);
        var relativePoint = new Point(
            (int)((absolutePoint.X / GetScale()) - pageRectangle.X),
            (int)((absolutePoint.Y / GetScale()) - pageRectangle.Y));
        var pages = layout.GetPages();
        if (pageNo < 1 || pageNo > pages.Count)
        {
            return null;
        }

        var page = pages[pageNo - 1];
        //
        Log.Config("Relative=" + relativePoint + ", " + page);
        return page.GetDrillAcross(new PointSpec(relativePoint.X, relativePoint.Y));
    }

    /// <summary>Loads the layout to display (Java <c>loadView(LayoutEngine)</c>).</summary>
    /// <param name="layoutEngine">the layout engine.</param>
    public void LoadView(LayoutEngine layoutEngine) => m_layout = layoutEngine;

    /// <summary>Reloads the view (Java <c>reloadVew()</c>).</summary>
    public void ReloadVew() => Invalidate();

    /// <summary>Whether a layout is loaded (Java <c>isLoaded()</c>).</summary>
    /// <returns><see langword="true"/> when a layout is loaded.</returns>
    public bool IsLoaded() => m_layout is not null;

    /// <summary>
    /// Whether the view is displayable (the ported <see cref="ILayoutView"/> requires it; the Java <c>View</c> does not
    /// declare it — see the class remarks).
    /// </summary>
    /// <returns><see langword="true"/> when a layout is loaded.</returns>
    public bool IsDisplayable() => m_layout is not null;

    /// <summary>Tests whether a clip rectangle intersects a page rectangle (Java <c>Rectangle.intersects</c>).</summary>
    /// <param name="bounds">the clip bounds.</param>
    /// <param name="rectangle">the page rectangle.</param>
    /// <returns><see langword="true"/> when they intersect.</returns>
    private static bool Intersects(RectangleF bounds, RectangleSpec rectangle)
        => bounds.IntersectsWith(new RectangleF(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height));

    /// <summary>
    /// GDI+ device layer: implements the ported <see cref="PrintSurface"/> (the substitute for
    /// <c>java.awt.Graphics2D</c>) on a WinForms <see cref="Graphics"/>.
    /// </summary>
    /// <remarks>
    /// This is the "device layer" the ported <see cref="PrintSurface"/> remarks anticipate. Conversions:
    /// <see cref="Rgb"/> → <see cref="Color"/>, <see cref="FontSpec"/> → <see cref="Font"/>,
    /// <see cref="StrokeSpec"/> → <see cref="Pen"/>, <see cref="PrintImage"/> → <see cref="Bitmap"/> (decoded once and
    /// cached). <c>Graphics2D.drawString</c> takes the baseline y, while <see cref="Graphics.DrawString(string, Font, Brush, float, float)"/>
    /// takes the top of the layout box, so the modelled ascent (0.8 em, the value of
    /// <see cref="PrintTextMetrics"/>) is subtracted; that is the one visible fidelity gap of this layer.
    /// </remarks>
    private sealed class GraphicsPrintSurface : PrintSurface
    {
        /// <summary>The wrapped GDI+ surface.</summary>
        private readonly Graphics m_graphics;

        /// <summary>The current colour.</summary>
        private Color m_color = Color.Black;

        /// <summary>The current font, or <see langword="null"/> for the default one.</summary>
        private Font? m_font;

        /// <summary>The current stroke.</summary>
        private StrokeSpec m_stroke = new(1F);

        /// <summary>Images decoded from <see cref="PrintImage"/> instances, by instance.</summary>
        private readonly Dictionary<PrintImage, Bitmap> m_images = [];

        /// <summary>Creates the surface (Java <c>Graphics2D</c>).</summary>
        /// <param name="graphics">the wrapped GDI+ surface.</param>
        internal GraphicsPrintSurface(Graphics graphics)
        {
            m_graphics = graphics;
        }

        /// <summary>The current colour (Java <c>Graphics.getColor</c>).</summary>
        private Color CurrentColor
        {
            get => m_color;
            set => m_color = value;
        }

        /// <inheritdoc />
        public override void SetColor(Rgb color) => CurrentColor = ToColor(color);

        /// <inheritdoc />
        public override void SetPaint(Rgb paint) => CurrentColor = ToColor(paint);

        /// <inheritdoc />
        public override void SetFont(FontSpec font)
        {
            m_font?.Dispose();
            m_font = ToFont(font);
        }

        /// <inheritdoc />
        public override void SetStroke(StrokeSpec stroke) => m_stroke = stroke;

        /// <inheritdoc />
        public override void DrawLine(int x1, int y1, int x2, int y2)
        {
            using var pen = CreatePen();
            m_graphics.DrawLine(pen, x1, y1, x2, y2);
        }

        /// <inheritdoc />
        public override void DrawRect(int x, int y, int width, int height)
        {
            using var pen = CreatePen();
            m_graphics.DrawRectangle(pen, x, y, width, height);
        }

        /// <inheritdoc />
        public override void FillRect(int x, int y, int width, int height)
        {
            using var brush = new SolidBrush(m_color);
            m_graphics.FillRectangle(brush, x, y, width, height);
        }

        /// <inheritdoc />
        public override void DrawOval(int x, int y, int width, int height)
        {
            using var pen = CreatePen();
            m_graphics.DrawEllipse(pen, x, y, width, height);
        }

        /// <inheritdoc />
        public override void FillOval(int x, int y, int width, int height)
        {
            using var brush = new SolidBrush(m_color);
            m_graphics.FillEllipse(brush, x, y, width, height);
        }

        /// <inheritdoc />
        public override void DrawRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
        {
            using var pen = CreatePen();
            using var path = CreateRoundRectPath(x, y, width, height, arcWidth, arcHeight);
            m_graphics.DrawPath(pen, path);
        }

        /// <inheritdoc />
        public override void FillRoundRect(int x, int y, int width, int height, int arcWidth, int arcHeight)
        {
            using var brush = new SolidBrush(m_color);
            using var path = CreateRoundRectPath(x, y, width, height, arcWidth, arcHeight);
            m_graphics.FillPath(brush, path);
        }

        /// <inheritdoc />
        public override void Draw3DRect(int x, int y, int width, int height, bool raised)
        {
            //	Java draws a one-pixel "highlight"/"shadow" pair; GDI+ has no draw3DRect, so the pair is drawn explicitly.
            var highlight = raised
                ? ControlPaint.Light(m_color)
                : ControlPaint.Dark(m_color);
            var shadow = raised
                ? ControlPaint.Dark(m_color)
                : ControlPaint.Light(m_color);
            using var highlightPen = new Pen(highlight);
            using var shadowPen = new Pen(shadow);
            m_graphics.DrawLine(highlightPen, x, y, x + width - 1, y);
            m_graphics.DrawLine(highlightPen, x, y, x, y + height - 1);
            m_graphics.DrawLine(shadowPen, x, y + height - 1, x + width - 1, y + height - 1);
            m_graphics.DrawLine(shadowPen, x + width - 1, y, x + width - 1, y + height - 1);
        }

        /// <inheritdoc />
        public override void Fill3DRect(int x, int y, int width, int height, bool raised)
        {
            FillRect(x, y, width, height);
            Draw3DRect(x, y, width, height, raised);
        }

        /// <inheritdoc />
        public override void DrawString(string text, float x, float y)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            var font = m_font ?? Control.DefaultFont;
            using var brush = new SolidBrush(m_color);
            //	Java draws at the baseline; GDI+ draws from the top of the box, so the modelled ascent is subtracted.
            var baselineOffset = 0.8F * font.Size;
            m_graphics.DrawString(text, font, brush, x, y - baselineOffset);
        }

        /// <inheritdoc />
        public override void DrawImage(PrintImage? image, float x, float y)
        {
            var bitmap = ToBitmap(image);
            if (bitmap is null)
            {
                return;
            }

            m_graphics.DrawImage(bitmap, x, y, bitmap.Width, bitmap.Height);
        }

        /// <inheritdoc />
        public override void DrawImage(PrintImage? image, float x, float y, float scale)
        {
            var bitmap = ToBitmap(image);
            if (bitmap is null)
            {
                return;
            }

            m_graphics.DrawImage(bitmap, x, y, bitmap.Width * scale, bitmap.Height * scale);
        }

        /// <inheritdoc />
        public override void Translate(float x, float y) => m_graphics.TranslateTransform(x, y);

        /// <inheritdoc />
        public override void Scale(float sx, float sy) => m_graphics.ScaleTransform(sx, sy);

        /// <inheritdoc />
        public override RectangleSpec? GetClip()
        {
            try
            {
                var bounds = m_graphics.ClipBounds;
                return new RectangleSpec((int)bounds.X, (int)bounds.Y, (int)bounds.Width, (int)bounds.Height);
            }
            catch (Exception)
            {
                //	No clip is available on some surfaces; Java returns null in that case too.
                return null;
            }
        }

        /// <inheritdoc />
        public override void SetClip(RectangleSpec? clip)
        {
            if (clip is null)
            {
                m_graphics.ResetClip();
                return;
            }

            m_graphics.SetClip(new Rectangle(clip.Value.X, clip.Value.Y, clip.Value.Width, clip.Value.Height));
        }

        /// <summary>Creates the pen for the current colour and stroke.</summary>
        /// <returns>the pen; the caller disposes it.</returns>
        private Pen CreatePen()
        {
            var pen = new Pen(m_color, Math.Max(0.1F, m_stroke.Width));
            var dashPattern = m_stroke.DashPattern;
            if (dashPattern is { Length: > 0 })
            {
                var dash = new float[dashPattern.Length];
                for (var i = 0; i < dashPattern.Length; i++)
                {
                    //	BasicStroke caps at 1; a GDI+ dash pattern must be strictly positive.
                    dash[i] = Math.Max(dashPattern[i], 0.01F);
                }

                pen.DashPattern = dash;
            }

            return pen;
        }

        /// <summary>Creates a rounded-rectangle path (Java <c>Graphics.drawRoundRect</c> geometry).</summary>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        /// <param name="arcWidth">the arc width.</param>
        /// <param name="arcHeight">the arc height.</param>
        /// <returns>the path; the caller disposes it.</returns>
        private static System.Drawing.Drawing2D.GraphicsPath CreateRoundRectPath(int x, int y, int width, int height,
            int arcWidth, int arcHeight)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            if (width <= 0 || height <= 0)
            {
                return path;
            }

            var diameterX = Math.Min(Math.Max(arcWidth, 1), width);
            var diameterY = Math.Min(Math.Max(arcHeight, 1), height);
            path.AddArc(x, y, diameterX, diameterY, 180, 90);
            path.AddArc(x + width - diameterX, y, diameterX, diameterY, 270, 90);
            path.AddArc(x + width - diameterX, y + height - diameterY, diameterX, diameterY, 0, 90);
            path.AddArc(x, y + height - diameterY, diameterX, diameterY, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Converts an <see cref="Rgb"/> to a <see cref="Color"/>.</summary>
        /// <param name="color">the colour.</param>
        /// <returns>the .NET colour.</returns>
        private static Color ToColor(Rgb color) => Color.FromArgb(color.Red, color.Green, color.Blue);

        /// <summary>Converts a <see cref="FontSpec"/> to a <see cref="Font"/>.</summary>
        /// <param name="font">the font specification.</param>
        /// <returns>the font.</returns>
        private static Font ToFont(FontSpec font)
        {
            var style = FontStyle.Regular;
            if (font.IsBold)
            {
                style |= FontStyle.Bold;
            }

            if (font.IsItalic)
            {
                style |= FontStyle.Italic;
            }

            //	A family the machine does not have falls back to Microsoft Sans Serif, which is the same substitution the Java
            //	logical fonts perform.
            return new Font(font.Family, font.Size, style);
        }

        /// <summary>Decodes (and caches) the bitmap of a <see cref="PrintImage"/>.</summary>
        /// <param name="image">the image.</param>
        /// <returns>the bitmap, or <see langword="null"/> when the image carries no encoded data.</returns>
        private Bitmap? ToBitmap(PrintImage? image)
        {
            if (image is null)
            {
                return null;
            }

            var data = image.EncodedData;
            if (data is null)
            {
                return null;
            }

            if (m_images.TryGetValue(image, out var cached))
            {
                return cached;
            }

            try
            {
                using var stream = new MemoryStream(data);
                using var decoded = Image.FromStream(stream);
                var bitmap = new Bitmap(decoded);
                m_images[image] = bitmap;
                return bitmap;
            }
            catch (Exception exception)
            {
                Log.Warning("decode image - " + exception.Message);
                return null;
            }
        }
    }
}
