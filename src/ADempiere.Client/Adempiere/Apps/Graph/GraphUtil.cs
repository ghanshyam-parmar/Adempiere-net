namespace Adempiere.Apps.Graph;

/// <summary>
/// Graphic utilities: foreground selection for a background colour, the column palette and the colour-picker helpers.
/// Port of <c>org.adempiere.apps.graph.GraphUtil</c> (169 Java lines).
/// </summary>
/// <remarks>
/// <para><b>No render dependency.</b> Java imports only <c>java.awt.Color</c>, <c>java.util.ArrayList</c> and the ported
/// <c>CLogger</c>; every method is plain colour arithmetic, so the class ports without any JFreeChart/Java2D gap. The
/// Java class is a static helper (private constructor does not exist, all members are <c>static</c>), so the port is a
/// static class as well.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Color</c> → <see cref="Color"/>: both are immutable-ish RGBA value holders; Java's
/// <c>new Color(r, g, b)</c> (opaque) → <see cref="Color.FromArgb(int, int, int)"/>,
/// <c>Color.white</c>/<c>Color.black</c> → <see cref="Color.White"/>/<see cref="Color.Black"/>, and
/// <c>getRed()</c>/<c>getGreen()</c>/<c>getBlue()</c> → <see cref="Color.R"/>/<see cref="Color.G"/>/<see cref="Color.B"/>
/// (0-255).</item>
/// <item><c>java.util.ArrayList&lt;Color&gt;</c> → <see cref="List{T}"/>; <c>s_colors.size()</c>/<c>get(i)</c> →
/// <see cref="List{T}.Count"/>/the indexer. The lazy palette growth loop is reproduced term for term.</item>
/// <item><c>Math.sqrt</c>/<c>Math.max</c>/<c>Math.min</c> → <see cref="Math.Sqrt(double)"/>/
/// <see cref="Math.Max(int, int)"/>/<see cref="Math.Min(int, int)"/>.</item>
/// <item><c>Color</c> is a value type in .NET, so Java's <c>background != null</c> guard in <c>getForeground</c> has no
/// counterpart and is dropped: a null colour cannot be passed to <see cref="GetForeground(Color)"/>.</item>
/// </list>
/// <para><b>Omitted member</b>: the private static <c>log</c> (<c>CLogger</c>, Java line 33) is declared but never used in
/// Java — every use is commented out — so it is omitted under the no-unused-members rule. <c>serialVersionUID</c> does not
/// exist in the Java source.</para>
/// <para><b>Java bug reproduced:</b> in <see cref="IsDark(Color)"/> the final test is <c>if (r+g+b == 1.0)</c> on
/// <c>float</c> increments of <c>1/255</c>; the sum is only ever exactly <c>1.0</c> for white and it is compared with a
/// <c>double</c> literal, so it never forces <c>dark = false</c> for a real colour. The same comparison is kept
/// verbatim.</para>
/// </remarks>
public static class GraphUtil
{
    /// <summary>Lazily filled column palette (Java <c>s_colors</c>).</summary>
    private static readonly List<Color> s_colors = [];

    /// <summary>
    /// Gets the readable foreground for a background colour — white for a dark background, black otherwise
    /// (Java <c>getForeground</c>).
    /// </summary>
    /// <param name="background">The background colour.</param>
    /// <returns>White or black.</returns>
    public static Color GetForeground(Color background)
    {
        if (IsDark(background))
        {
            return Color.White;
        }

        return Color.Black;
    }   //	getForeground

    /// <summary>
    /// Gets the column background colour for an index: the palette is grown on demand with Java's
    /// <c>(index+1)*47</c>/<c>100</c> rotation so the first <paramref name="index"/>+1 entries always match Java
    /// (Java <c>getBackground</c>).
    /// </summary>
    /// <param name="index">The column index.</param>
    /// <returns>The colour.</returns>
    public static Color GetBackground(int index)
    {
        while (s_colors.Count <= index)
        {
            var rr = (index + 1) * 47;
            var gg = 100;
            while (rr > 255)
            {
                rr -= 255;
                gg += 50;
            }

            while (gg > 255)
            {
                gg -= 255;
            }

            s_colors.Add(Color.FromArgb(255 - rr, gg, rr));
        }

        return s_colors[index];
    }   //	getBackGround

    /// <summary>
    /// Whether a colour is dark by comparing its distance to white and to black (Java <c>isDark(Color)</c>).
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <returns><see langword="true"/> when the colour is closer to black.</returns>
    public static bool IsDark(Color color)
    {
        var r = color.R / 255.0f;
        var g = color.G / 255.0f;
        var b = color.B / 255.0f;
        var whiteDistance = ColorDistance(r, g, b, 1.0, 1.0, 1.0);
        var blackDistance = ColorDistance(r, g, b, 0.0, 0.0, 0.0);
        var dark = blackDistance < whiteDistance;
        if (r + g + b == 1.0)
        {
            dark = false;
        }

        return dark;
    }   //	isDark

    /// <summary>
    /// Whether the rgb triple is closer to black than to white (Java overload <c>isDark(double, double, double)</c>).
    /// </summary>
    /// <param name="r">Red (0..1).</param>
    /// <param name="g">Green (0..1).</param>
    /// <param name="b">Blue (0..1).</param>
    /// <returns><see langword="true"/> when the colour is dark.</returns>
    public static bool IsDark(double r, double g, double b)
    {
        var whiteDistance = ColorDistance(r, g, b, 1.0, 1.0, 1.0);
        var blackDistance = ColorDistance(r, g, b, 0.0, 0.0, 0.0);
        return blackDistance < whiteDistance;
    }   //	isDark

    /// <summary>
    /// Simple 3d colour distance for relative comparisons (Java <c>colorDistance</c>). Java's <c>+0.1</c> offset on every
    /// component is reproduced so the ordering of any two results is identical.
    /// </summary>
    /// <param name="r1">First red.</param>
    /// <param name="g1">First green.</param>
    /// <param name="b1">First blue.</param>
    /// <param name="r2">Second red.</param>
    /// <param name="g2">Second green.</param>
    /// <param name="b2">Second blue.</param>
    /// <returns>The 3d distance.</returns>
    public static double ColorDistance(double r1, double g1, double b1,
        double r2, double g2, double b2)
    {
        var a = (r2 - r1) + 0.1;
        var b = (g2 - g1) + 0.1;
        var c = (b2 - b1) + 0.1;
        return Math.Sqrt((a * a) + (b * b) + (c * c));
    }   //	colorDistance

    /// <summary>
    /// Gets a darker variant of a colour (Java <c>darker</c>); a factor outside 0..1 falls back to Java's AWT default
    /// <c>0.7</c>.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <param name="factor">Factor 0..1; the smaller, the darker.</param>
    /// <returns>The darker colour.</returns>
    public static Color Darker(Color color, double factor)
    {
        if (factor < 0.0)
        {
            factor = 0.7;
        }
        else if (factor > 1.0)
        {
            factor = 0.7;
        }

        return Color.FromArgb(
            255,
            Math.Max((int)(color.R * factor), 0),
            Math.Max((int)(color.G * factor), 0),
            Math.Max((int)(color.B * factor), 0));
    }   //	darker

    /// <summary>
    /// Gets a brighter variant of a colour (Java <c>brighter</c>); a factor outside 0..1 falls back to Java's AWT default
    /// <c>0.7</c>.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <param name="factor">Factor 0..1; the smaller, the lighter.</param>
    /// <returns>The brighter colour.</returns>
    public static Color Brighter(Color color, double factor)
    {
        if (factor < 0.0)
        {
            factor = 0.7;
        }
        else if (factor > 1.0)
        {
            factor = 0.7;
        }

        return Color.FromArgb(
            255,
            Math.Min((int)(color.R / factor), 255),
            Math.Min((int)(color.G / factor), 255),
            Math.Min((int)(color.B / factor), 255));
    }   //	brighter
}
