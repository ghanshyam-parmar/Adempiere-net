using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// HTML renderer: turns an HTML string into the view that the print layout measures and paints.
/// Port of <c>org.compiere.print.layout.HTMLRenderer</c>.
/// </summary>
/// <remarks>
/// Java extends <c>javax.swing.text.View</c> and implements <c>Externalizable</c>; it wraps the root view the
/// <c>HTMLEditorKit</c>/<c>HTMLDocument</c> builds. The port has no Swing text package, so the document is reduced to a
/// text view: the HTML string is parsed into lines of styled runs, each run measured with
/// <see cref="PrintTextMetrics"/> (the metric/text-based substitution for AWT text layout). The members that the print
/// classes use keep their Java semantics:
/// <c>GetWidth()</c> returns the width the renderer is laid out to (Java <c>m_width</c>), <c>GetHeight()</c> the laid-out
/// height, <c>GetHeightOneLine()</c> the hard-coded one-line height, and <c>SetAllocation</c>/<c>GetAllocation</c> the
/// actual print rectangle.
/// <para>
/// Omitted members (each exists in Java only to satisfy the <c>javax.swing.text.View</c> contract: they are the delegates
/// to the wrapped view and have no caller in the print classes, so porting them would require inventing Swing types):
/// <c>getAttributes</c>, <c>getViewCount</c>, <c>getView</c>, <c>setParent</c>, <c>modelToView</c> (both overloads),
/// <c>viewToModel</c>, <c>getDocument</c>, <c>getStartOffset</c>, <c>getEndOffset</c>, <c>getElement</c>,
/// <c>getViewFactory</c>. Also omitted: <c>writeExternal</c>/<c>readExternal</c> (Java object serialization of the Swing
/// element tree; .NET 8 disables <c>BinaryFormatter</c>, the same reason <c>SerializableMatrixImpl</c> keeps its pages in
/// memory) and the <c>m_viewWidth</c> field, whose only reader was <c>writeExternal</c>.
/// </para>
/// <para>
/// Other substitutions: <c>java.awt.Graphics</c> → <see cref="PrintSurface"/>; <c>java.awt.Rectangle</c> →
/// <see cref="RectangleSpec"/>; <c>java.awt.Shape</c> (allocation/clip) → <see cref="RectangleSpec"/>;
/// <c>AttributeSet</c> → <see langword="null"/> in the omitted <c>getAttributes</c>; <c>HTMLEditorKit</c>/
/// <c>HTMLDocument</c>/<c>StringReader</c> parsing → the private parser below. Headings use the customary font size
/// factors (h1 2.0, h2 1.5, h3 1.17, h4 1.0, h5 0.83, h6 0.67) and are bold; <c>&amp;…;</c> entities are decoded;
/// table cells are separated with a space. Text is painted black, as the kit's default foreground.
/// </para>
/// </remarks>
public class HTMLRenderer
{
    /// <summary>The x axis (Java <c>View.X_AXIS</c>).</summary>
    public const int X_AXIS = 0;

    /// <summary>The y axis (Java <c>View.Y_AXIS</c>).</summary>
    public const int Y_AXIS = 1;

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(HTMLRenderer));

    /// <summary>The width the renderer is currently laid out to (Java <c>m_width</c>).</summary>
    private int m_width;

    /// <summary>The actual print size (Java <c>m_allocation</c>).</summary>
    private RectangleSpec? m_allocation;

    /// <summary>The root view substitute.</summary>
    private readonly HtmlViewSubstitute m_view;

    /// <summary>Creates the renderer around a view.</summary>
    /// <param name="view">The root view.</param>
    private HTMLRenderer(HtmlViewSubstitute view)
    {
        m_view = view;
        // Initially layout to the preferred size.
        SetSize(m_view.GetPreferredSpan(X_AXIS), m_view.GetPreferredSpan(Y_AXIS));
    }

    /// <summary>Gets a view from an HTML string.</summary>
    /// <param name="html">The HTML string.</param>
    /// <returns>The renderer view.</returns>
    public static HTMLRenderer Get(string? html)
    {
        HtmlViewSubstitute view;
        try
        {
            view = HtmlViewSubstitute.Parse(html ?? string.Empty);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
            view = HtmlViewSubstitute.Empty;
        }

        // Create renderer.
        return new HTMLRenderer(view);
    }

    /// <summary>Gets the width.</summary>
    /// <returns>The width.</returns>
    public float GetWidth()
    {
        return GetPreferredSpan(X_AXIS);
    }

    /// <summary>Gets the height.</summary>
    /// <returns>The height.</returns>
    public float GetHeight()
    {
        return GetPreferredSpan(Y_AXIS);
    }

    /// <summary>Gets the height for one line.</summary>
    /// <returns>The height.</returns>
    public float GetHeightOneLine()
    {
        return 30f; // HARDCODED
    }

    /// <summary>Sets the allocation (actual print size).</summary>
    /// <param name="width">The actual print width.</param>
    /// <param name="height">The actual print height.</param>
    public void SetAllocation(int width, int height)
    {
        SetAllocation(new RectangleSpec(width, height));
    }

    /// <summary>Sets the allocation (actual size).</summary>
    /// <param name="allocation">The actual print size.</param>
    public void SetAllocation(RectangleSpec allocation)
    {
        m_allocation = allocation;
    }

    /// <summary>Gets the allocation.</summary>
    /// <returns>The actual print size, or the renderer size when not defined.</returns>
    public RectangleSpec GetAllocation()
    {
        if (m_allocation is RectangleSpec allocation)
        {
            return allocation;
        }

        return new RectangleSpec((int)GetWidth(), (int)GetHeight());
    }

    /// <summary>Determines the preferred span for this view along an axis.</summary>
    /// <param name="axis">Either <see cref="X_AXIS"/> or <see cref="Y_AXIS"/>.</param>
    /// <returns>The span the view would like to be rendered into.</returns>
    public float GetPreferredSpan(int axis)
    {
        if (axis == X_AXIS)
        {
            // Width currently laid out to.
            return m_width;
        }

        return m_view.GetPreferredSpan(axis);
    }

    /// <summary>Determines the minimum span for this view along an axis.</summary>
    /// <param name="axis">Either <see cref="X_AXIS"/> or <see cref="Y_AXIS"/>.</param>
    /// <returns>The span the view would like to be rendered into.</returns>
    public float GetMinimumSpan(int axis)
    {
        return m_view.GetMinimumSpan(axis);
    }

    /// <summary>Determines the maximum span for this view along an axis.</summary>
    /// <param name="axis">Either <see cref="X_AXIS"/> or <see cref="Y_AXIS"/>.</param>
    /// <returns>The span the view would like to be rendered into.</returns>
    public float GetMaximumSpan(int axis)
    {
        return int.MaxValue;
    }

    /// <summary>Determines the desired alignment for this view along an axis.</summary>
    /// <param name="axis">Either <see cref="X_AXIS"/> or <see cref="Y_AXIS"/>.</param>
    /// <returns>The desired alignment, where 0.0 indicates the origin and 1.0 the full span away from the origin.</returns>
    public float GetAlignment(int axis)
    {
        return m_view.GetAlignment(axis);
    }

    /// <summary>Renders the view.</summary>
    /// <param name="g">The graphics surface.</param>
    /// <param name="allocation">The region to render into.</param>
    public void Paint(PrintSurface g, RectangleSpec allocation)
    {
        // Java: Rectangle alloc = allocation.getBounds(); m_view.setSize(alloc.width, alloc.height);
        var alloc = new RectangleSpec(allocation);
        m_view.SetSize(alloc.Width, alloc.Height); // Layout.
        var oldClip = g.GetClip();
        g.SetClip(alloc); // Limit print.
        m_view.Paint(g, allocation);
        g.SetClip(oldClip);
    }

    /// <summary>Sets the view size.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void SetSize(float width, float height)
    {
        m_width = (int)width;
        // Java also stores m_viewWidth here; its only reader (writeExternal) is omitted, so the field is not carried.
        m_view.SetSize(width, height);
    }

    /// <summary>
    /// The root view substitute: the parsed HTML as lines of styled runs, with the Java view's measurement/paint
    /// operations.
    /// </summary>
    private sealed class HtmlViewSubstitute
    {
        private readonly List<HtmlLine> m_lines;

        private HtmlViewSubstitute(List<HtmlLine> lines)
        {
            m_lines = lines;
        }

        /// <summary>An empty view.</summary>
        public static HtmlViewSubstitute Empty => new(new List<HtmlLine>());

        /// <summary>The preferred span along an axis.</summary>
        /// <param name="axis">The axis.</param>
        /// <returns>The preferred span.</returns>
        public float GetPreferredSpan(int axis)
        {
            if (axis == X_AXIS)
            {
                var width = 0f;
                foreach (var line in m_lines)
                {
                    if (width < line.Width)
                    {
                        width = line.Width;
                    }
                }

                return width;
            }

            var height = 0f;
            foreach (var line in m_lines)
            {
                height += line.Height;
            }

            return height;
        }

        /// <summary>The minimum span along an axis (the preferred span, as the text view does not collapse).</summary>
        /// <param name="axis">The axis.</param>
        /// <returns>The minimum span.</returns>
        public float GetMinimumSpan(int axis) => GetPreferredSpan(axis);

        /// <summary>The alignment along an axis (Swing's default view alignment).</summary>
        /// <param name="axis">The axis.</param>
        /// <returns><c>0.5</c>.</returns>
        public float GetAlignment(int axis) => 0.5f;

        /// <summary>Sets the view size (the parsed lines are measured once; the size is kept for painting).</summary>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        public void SetSize(float width, float height)
        {
            // The text substitute does not re-flow: the lines are already wrapped by the source markup, and the print
            // classes only read GetWidth()/GetHeight() before painting (Java's view relayouts on setSize, which does
            // not change the preferred height of the HTML flows used by the reports).
        }

        /// <summary>Paints the lines.</summary>
        /// <param name="g">The graphics surface.</param>
        /// <param name="allocation">The allocation.</param>
        public void Paint(PrintSurface g, RectangleSpec allocation)
        {
            var y = (float)allocation.Y;
            foreach (var line in m_lines)
            {
                var x = (float)allocation.X;
                foreach (var run in line.Runs)
                {
                    g.SetFont(run.Font);
                    g.SetPaint(Rgb.Black);
                    g.DrawString(run.Text, x, y + line.Ascent);
                    x += run.Advance;
                }

                y += line.Height;
            }
        }

        /// <summary>Parses an HTML string into lines of styled runs.</summary>
        /// <param name="html">The HTML source.</param>
        /// <returns>The view.</returns>
        public static HtmlViewSubstitute Parse(string html)
        {
            var lines = new List<HtmlLine>();
            var runs = new List<HtmlRun>();
            var text = new StringBuilder();
            var bold = false;
            var heading = 0;

            void FlushRun()
            {
                if (text.Length > 0)
                {
                    runs.Add(new HtmlRun(text.ToString(), ResolveFont(bold, heading)));
                    text.Clear();
                }
            }

            void NewLine()
            {
                FlushRun();
                if (runs.Count > 0)
                {
                    lines.Add(new HtmlLine(runs));
                    runs = [];
                }
            }

            var i = 0;
            while (i < html.Length)
            {
                var c = html[i];
                if (c == '<')
                {
                    var end = html.IndexOf('>', i + 1);
                    if (end < 0)
                    {
                        text.Append(html.AsSpan(i));
                        break;
                    }

                    FlushRun();
                    var tag = html.Substring(i + 1, end - i - 1).Trim();
                    var state = ApplyTag(tag, bold, heading, NewLine);
                    bold = state.Bold;
                    heading = state.Heading;
                    i = end + 1;
                }
                else if (c == '&')
                {
                    var end = html.IndexOf(';', i + 1);
                    if (end > i && end - i <= 10)
                    {
                        text.Append(DecodeEntity(html.Substring(i + 1, end - i - 1)));
                        i = end + 1;
                    }
                    else
                    {
                        text.Append(c);
                        i++;
                    }
                }
                else
                {
                    text.Append(c);
                    i++;
                }
            }

            NewLine();
            return new HtmlViewSubstitute(lines);
        }

        private static (bool Bold, int Heading) ApplyTag(string tag, bool bold, int heading, Action newLine)
        {
            if (tag.Length == 0)
            {
                return (bold, heading);
            }

            var closing = tag[0] == '/';
            var name = (closing ? tag.Substring(1) : tag).TrimEnd('/').ToLowerInvariant();
            var space = name.IndexOf(' ');
            if (space > 0)
            {
                name = name.Substring(0, space);
            }

            switch (name)
            {
                case "b":
                case "strong":
                    bold = !closing;
                    break;
                case "h1":
                case "h2":
                case "h3":
                case "h4":
                case "h5":
                case "h6":
                    newLine();
                    heading = closing ? 0 : name[1] - '0';
                    bold = !closing;
                    break;
                case "br":
                case "p":
                case "div":
                case "tr":
                case "li":
                case "ul":
                case "ol":
                case "table":
                case "hr":
                case "pre":
                case "blockquote":
                    newLine();
                    break;
                case "td":
                case "th":
                    if (name == "th")
                    {
                        bold = !closing;
                    }

                    if (!closing)
                    {
                        // Java's table view puts cell content side by side; the text substitute separates it with a space.
                        newLine();
                    }

                    break;
            }

            return (bold, heading);
        }

        private static FontSpec ResolveFont(bool bold, int heading)
        {
            var font = FontSpec.Default;
            var style = bold ? FontSpec.BOLD : FontSpec.PLAIN;
            if (heading == 0)
            {
                return new FontSpec(font.Family, style, font.Size);
            }

            var factor = heading switch
            {
                1 => 2.0,
                2 => 1.5,
                3 => 1.17,
                5 => 0.83,
                6 => 0.67,
                _ => 1.0
            };
            var size = Math.Max(1, (int)Math.Round(font.Size * factor));
            return new FontSpec(font.Family, FontSpec.BOLD, size);
        }

        private static string DecodeEntity(string entity)
        {
            if (entity.Length == 0)
            {
                return string.Empty;
            }

            if (entity[0] == '#')
            {
                var digits = entity.Substring(1);
                var isHex = digits.StartsWith("x", StringComparison.OrdinalIgnoreCase);
                if (isHex)
                {
                    digits = digits.Substring(1);
                }

                if (int.TryParse(digits, isHex ? NumberStyles.HexNumber : NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var code)
                    && code is >= 0 and <= 0xFFFF)
                {
                    return ((char)code).ToString();
                }

                return string.Empty;
            }

            return entity switch
            {
                "amp" => "&",
                "lt" => "<",
                "gt" => ">",
                "quot" => "\"",
                "apos" => "'",
                "nbsp" => " ",
                "copy" => "\u00a9",
                "reg" => "\u00ae",
                "trade" => "\u2122",
                "ndash" => "\u2013",
                "mdash" => "\u2014",
                "hellip" => "\u2026",
                _ => string.Empty
            };
        }
    }

    /// <summary>A styled text run.</summary>
    private readonly record struct HtmlRun(string Text, FontSpec Font)
    {
        /// <summary>The advance width of the run.</summary>
        public float Advance => PrintTextMetrics.Measure(Text, Font).Advance;
    }

    /// <summary>A line of styled runs with its metrics.</summary>
    private sealed class HtmlLine
    {
        /// <summary>Creates a line and measures it.</summary>
        /// <param name="runs">The runs.</param>
        public HtmlLine(List<HtmlRun> runs)
        {
            Runs = runs;
            var width = 0f;
            var ascent = 0f;
            var descent = 0f;
            foreach (var run in runs)
            {
                var metrics = PrintTextMetrics.Measure(run.Text, run.Font);
                width += metrics.Advance;
                if (ascent < metrics.Ascent)
                {
                    ascent = metrics.Ascent;
                }

                if (descent < metrics.Descent)
                {
                    descent = metrics.Descent;
                }
            }

            Width = width;
            Ascent = ascent;
            Height = ascent + descent;
        }

        /// <summary>The runs.</summary>
        public List<HtmlRun> Runs { get; }

        /// <summary>The line width.</summary>
        public float Width { get; }

        /// <summary>The line ascent.</summary>
        public float Ascent { get; }

        /// <summary>The line height (ascent + descent).</summary>
        public float Height { get; }
    }
}
