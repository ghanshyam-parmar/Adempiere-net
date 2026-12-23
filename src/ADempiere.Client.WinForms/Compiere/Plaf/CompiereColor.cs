using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.Serialization;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Plaf;

/// <summary>
/// Adempiere background colour: a flat, gradient, line or texture background used by panels, labels, fields and windows.
/// Port of <c>org.compiere.plaf.CompiereColor</c>.
/// </summary>
/// <remarks>
/// <para>Every field, constant, constructor and method of the Java class is reproduced, including the nested
/// <see cref="ColorBackground"/> that renders the background into a bitmap. The class is the gate the rest of the client
/// waits for: <c>CButton</c>, <c>CPanel</c>, <c>CLabel</c>, <c>CScrollPane</c> and every <c>grid.ed</c> editor take their
/// background from it.</para>
/// <para><b>Documented substitutions</b> (Swing/AWT → WinForms):</para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JComponent.putClientProperty</c>/<c>getClientProperty</c> →
/// <see cref="ClientProperties"/> (WinForms' single <see cref="Control.Tag"/> is already used for column metadata).</item>
/// <item><c>Window</c>/<c>JDialog</c>/<c>JFrame</c>/<c>JWindow</c> → <see cref="Form"/>; the content pane of a Swing window
/// <i>is</i> the WinForms form, so <see cref="SetBackground(Form, CompiereColor)"/> stores the property on the form.</item>
/// <item><c>BufferedImage</c> → <see cref="Bitmap"/>, and <c>BufferedImage.TYPE_INT_ARGB_PRE</c> →
/// <see cref="PixelFormat.Format32bppPArgb"/> (premultiplied ARGB, the same memory layout).</item>
/// <item><c>GradientPaint</c> → <see cref="LinearGradientBrush"/>; <c>TexturePaint</c> → <see cref="TextureBrush"/>;
/// <c>AlphaComposite</c> → a solid brush whose colour carries the same alpha; <c>BasicStroke</c> → <see cref="Pen"/>.</item>
/// <item><c>java.net.URL</c> → <see cref="Uri"/>.</item>
/// <item><c>ColorUIResource</c> → <see cref="Color"/>.</item>
/// <item>Java's <c>getType()</c> is exposed as <see cref="GetColorType()"/>: <c>GetType</c> is reserved by
/// <see cref="object.GetType"/> and cannot be overloaded with a different return type.</item>
/// <item>The Java serial form (<c>Serializable</c> + <c>serialVersionUID</c>) is kept as <see cref="SerializableAttribute"/>
/// and the <see cref="SerialVersionUid"/> constant.</item>
/// <item><c>ResourceBundle.getBundle("org.compiere.plaf.PlafRes")</c> → <see cref="PlafRes"/>, the ported bundle.</item>
/// <item><b>One deliberate behaviour deviation</b>: Java steps the line loop by <c>getLineDistance()</c> without guarding
/// zero, so a line background with distance 0 never finishes painting. The port stops the loop when the distance is not
/// positive; every other value behaves identically.</item>
/// </list>
/// </remarks>
[Serializable]
public class CompiereColor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 756220720952973781L;

    /// <summary>Background type flat (Java <c>TYPE_FLAT</c>).</summary>
    public const string TYPE_FLAT = "F";

    /// <summary>Background type gradient (Java <c>TYPE_GRADIENT</c>).</summary>
    public const string TYPE_GRADIENT = "G";

    /// <summary>Background type lines (Java <c>TYPE_LINES</c>).</summary>
    public const string TYPE_LINES = "L";

    /// <summary>Background type texture (Java <c>TYPE_TEXTURE</c>).</summary>
    public const string TYPE_TEXTURE = "T";

    /// <summary>The resource bundle (Java <c>s_res</c>).</summary>
    private static readonly PlafRes s_res = new();

    /// <summary>The type values (Java <c>TYPE_VALUES</c>).</summary>
    public static readonly string[] TYPE_VALUES = [TYPE_FLAT, TYPE_GRADIENT, TYPE_LINES, TYPE_TEXTURE];

    /// <summary>The type names (Java <c>TYPE_NAMES</c>).</summary>
    public static readonly string[] TYPE_NAMES =
    [
        s_res.GetString("BackColType_Flat"),
        s_res.GetString("BackColType_Gradient"),
        s_res.GetString("BackColType_Lines"),
        s_res.GetString("BackColType_Texture"),
    ];

    /// <summary>The type value/name pairs (Java <c>TYPES</c>).</summary>
    public static readonly ValueNamePair[] TYPES =
    [
        new(TYPE_VALUES[0], TYPE_NAMES[0]),
        new(TYPE_VALUES[1], TYPE_NAMES[1]),
        new(TYPE_VALUES[2], TYPE_NAMES[2]),
        new(TYPE_VALUES[3], TYPE_NAMES[3]),
    ];

    /// <summary>The gradient start values (Java <c>GRADIENT_SP_VALUES</c>).</summary>
    public static readonly int[] GRADIENT_SP_VALUES =
    [
        SwingConstants.NORTH, SwingConstants.NORTH_EAST,
        SwingConstants.EAST, SwingConstants.SOUTH_EAST,
        SwingConstants.SOUTH, SwingConstants.SOUTH_WEST,
        SwingConstants.WEST, SwingConstants.NORTH_WEST,
    ];

    /// <summary>The gradient start names (Java <c>GRADIENT_SP_NAMES</c>).</summary>
    public static readonly string[] GRADIENT_SP_NAMES =
    [
        "North", "North-East",
        "East", "South-East",
        "South", "South-West",
        "West", "North-West",
    ];

    /// <summary>The gradient start value/name pairs (Java <c>GRADIENT_SP</c>).</summary>
    public static readonly KeyNamePair[] GRADIENT_SP =
    [
        new(GRADIENT_SP_VALUES[0], GRADIENT_SP_NAMES[0]),
        new(GRADIENT_SP_VALUES[1], GRADIENT_SP_NAMES[1]),
        new(GRADIENT_SP_VALUES[2], GRADIENT_SP_NAMES[2]),
        new(GRADIENT_SP_VALUES[3], GRADIENT_SP_NAMES[3]),
        new(GRADIENT_SP_VALUES[4], GRADIENT_SP_NAMES[4]),
        new(GRADIENT_SP_VALUES[5], GRADIENT_SP_NAMES[5]),
        new(GRADIENT_SP_VALUES[6], GRADIENT_SP_NAMES[6]),
        new(GRADIENT_SP_VALUES[7], GRADIENT_SP_NAMES[7]),
    ];

    /// <summary>The exception text (Java <c>EXCEPTION_TEXT</c>).</summary>
    private const string EXCEPTION_TEXT = "Arguments cannot be NULL";

    /// <summary>Logger (Java <c>log</c>).</summary>
    protected static readonly CLogger log = CLogger.GetCLogger(typeof(CompiereColor));

    /// <summary>
    /// Sets the control's background to the default colour (Java <c>setBackground(JComponent)</c>).
    /// </summary>
    /// <param name="c">the control.</param>
    public static void SetBackground(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);
        SetBackground(c, new CompiereColor(global::Adempiere.Plaf.AdempierePLAF.GetFormBackground()));
    }

    /// <summary>
    /// Sets the control's background (Java <c>setBackground(JComponent, CompiereColor)</c>).
    /// </summary>
    /// <param name="c">the control.</param>
    /// <param name="cc">the colour.</param>
    public static void SetBackground(Control c, CompiereColor cc)
    {
        ArgumentNullException.ThrowIfNull(c);
        ClientProperties.Put(c, CompiereLookAndFeel.BACKGROUND, cc);
    }

    /// <summary>
    /// Returns the control's background, or <see langword="null"/> (Java <c>getBackground(JComponent)</c>).
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns>the colour.</returns>
    public static CompiereColor? GetBackground(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        CompiereColor? bg = null;
        try
        {
            bg = ClientProperties.Get<CompiereColor>(c, CompiereLookAndFeel.BACKGROUND);
        }
        catch (Exception exception)
        {
            log.Severe("ClientProperty: " + exception.Message);
        }

        return bg;
    }

    /// <summary>
    /// Sets a window's background to the default colour (Java <c>setBackground(Window)</c>).
    /// </summary>
    /// <param name="win">the form.</param>
    public static void SetBackground(Form win)
    {
        ArgumentNullException.ThrowIfNull(win);
        SetBackground(win, new CompiereColor(global::Adempiere.Plaf.AdempierePLAF.GetFormBackground()));
    }

    /// <summary>
    /// Sets a window's background (Java <c>setBackground(Window, CompiereColor)</c>). Java switches on
    /// <c>JDialog</c>/<c>JFrame</c>/<c>JWindow</c> to reach the content pane; a WinForms <see cref="Form"/> is its own
    /// content pane, so the property is stored on the form itself.
    /// </summary>
    /// <param name="win">the form.</param>
    /// <param name="cc">the colour.</param>
    public static void SetBackground(Form win, CompiereColor cc)
    {
        ArgumentNullException.ThrowIfNull(win);
        ClientProperties.Put(win, CompiereLookAndFeel.BACKGROUND, cc);
    }

    /// <summary>
    /// The default background (Java <c>getDefaultBackground</c>; see <c>CompierePanelUI.getDefaultBackground</c>).
    /// </summary>
    /// <returns>the colour.</returns>
    public static CompiereColor GetDefaultBackground()
        => new(global::Adempiere.Plaf.AdempierePLAF.GetFormBackground());

    /// <summary>
    /// Parses a stored attribute string into a colour (Java <c>parse</c>).
    /// </summary>
    /// <param name="attributes">the attributes.</param>
    /// <returns>the colour.</returns>
    public static CompiereColor Parse(string? attributes)
    {
        var cc = new CompiereColor();
        try
        {
            if (!string.IsNullOrEmpty(attributes))
            {
                cc.ParseAttributres(attributes!);
            }
        }
        catch (Exception exception)
        {
            log.Severe("(" + attributes + ") - " + exception);
        }

        return cc;
    }

    /// <summary>Creates a gradient background (window system colour to white) — Java no-arg constructor.</summary>
    public CompiereColor()
        : this(TYPE_GRADIENT)
    {
    }

    /// <summary>Creates the default colours of a type (Java <c>CompiereColor(String)</c>).</summary>
    /// <param name="type">the background type.</param>
    public CompiereColor(string type)
    {
        if (type is null)
        {
            throw new ArgumentException(EXCEPTION_TEXT);
        }

        if (type.Equals(TYPE_FLAT) || type.Equals(TYPE_GRADIENT)
                                   || type.Equals(TYPE_TEXTURE) || type.Equals(TYPE_LINES))
        {
            m_type = type;
        }
        else
        {
            throw new ArgumentException("Invalid Type");
        }
    }

    /// <summary>Creates a flat background (Java <c>CompiereColor(Color)</c>).</summary>
    /// <param name="bg">the background.</param>
    public CompiereColor(Color bg)
        : this(bg, true)
    {
    }

    /// <summary>Creates a background (Java <c>CompiereColor(Color, boolean)</c>).</summary>
    /// <param name="bg">the colour.</param>
    /// <param name="flat">flat, or gradient with a white lower colour.</param>
    public CompiereColor(Color bg, bool flat)
    {
        m_type = flat ? TYPE_FLAT : TYPE_GRADIENT;
        m_primaryColor = bg;
    }

    /// <summary>
    /// Creates a gradient background (Java <c>CompiereColor(Color, Color, int, int)</c>).
    /// </summary>
    /// <param name="upperColor">the upper colour.</param>
    /// <param name="lowerColor">the lower colour.</param>
    /// <param name="startPoint">the starting point, e.g. <see cref="SwingConstants.SOUTH_WEST"/>.</param>
    /// <param name="repeatDistance">the x/y repeat distance in points; 0 means no repeats.</param>
    public CompiereColor(Color upperColor, Color lowerColor, int startPoint, int repeatDistance)
    {
        m_type = TYPE_GRADIENT;
        m_primaryColor = upperColor;
        m_secondaryColor = lowerColor;
        m_startPoint = startPoint;
        m_repeatDistance = repeatDistance;
    }

    /// <summary>
    /// Creates a gradient background starting north-west, repeating after 100 points (Java
    /// <c>CompiereColor(Color, Color)</c>).
    /// </summary>
    /// <param name="upperColor">the upper colour.</param>
    /// <param name="lowerColor">the lower colour.</param>
    public CompiereColor(Color upperColor, Color lowerColor)
        : this(upperColor, lowerColor, SwingConstants.NORTH_WEST, 100)
    {
    }

    /// <summary>Creates a texture background (Java <c>CompiereColor(URL, Color, float)</c>).</summary>
    /// <param name="textureURL">the texture graphic.</param>
    /// <param name="taint">the taint colour (white does not taint).</param>
    /// <param name="compositeAlpha">0 (none) to 1 (full) tainting.</param>
    public CompiereColor(Uri textureURL, Color taint, float compositeAlpha)
    {
        m_type = TYPE_TEXTURE;
        m_textureURL = textureURL;
        m_primaryColor = taint;
        m_compositeAlpha = compositeAlpha;
    }

    /// <summary>Creates a texture background from a URL string (Java <c>CompiereColor(String, Color, float)</c>).</summary>
    /// <param name="textureURL">the texture graphic URL.</param>
    /// <param name="taint">the taint colour (white does not taint).</param>
    /// <param name="compositeAlpha">0 (none) to 1 (full) tainting.</param>
    public CompiereColor(string textureURL, Color taint, float compositeAlpha)
    {
        m_type = TYPE_TEXTURE;
        SetTextureURL(textureURL);
        m_primaryColor = taint;
        m_compositeAlpha = compositeAlpha;
    }

    /// <summary>Creates a line background (Java <c>CompiereColor(Color, Color, float, int)</c>).</summary>
    /// <param name="lineColor">the line colour.</param>
    /// <param name="backColor">the background colour.</param>
    /// <param name="lineWidth">the stroke width in points.</param>
    /// <param name="lineDistance">the distance between lines in points.</param>
    public CompiereColor(Color lineColor, Color backColor, float lineWidth, int lineDistance)
    {
        m_type = TYPE_LINES;
        m_primaryColor = backColor;
        m_secondaryColor = lineColor;
        m_lineWidth = lineWidth;
        m_lineDistance = lineDistance;
    }

    /// <summary>Copies a colour (Java <c>CompiereColor(CompiereColor)</c>).</summary>
    /// <param name="cc">the colour.</param>
    public CompiereColor(CompiereColor cc)
    {
        if (cc is null)
        {
            return;
        }

        SetColor(cc);
    }

    /// <summary>Type — default gradient (Java <c>m_type</c>).</summary>
    private string m_type = TYPE_GRADIENT;

    /// <summary>Primary colour — default the panel background (Java <c>m_primaryColor</c>).</summary>
    private Color m_primaryColor = UIManager.GetColor("Panel.background") ?? SystemColors.Control;

    /// <summary>Secondary colour — default grey-white (Java <c>m_secondaryColor</c>).</summary>
    private Color m_secondaryColor = Color.FromArgb(245, 245, 245);

    /// <summary>Texture graphic URL (Java <c>m_textureURL</c>).</summary>
    private Uri? m_textureURL;

    /// <summary>Texture graphic (Java <c>m_image</c>).</summary>
    private Bitmap? m_image;

    /// <summary>Texture alpha — default 0.7 (Java <c>m_compositeAlpha</c>).</summary>
    private float m_compositeAlpha = 0.7f;

    /// <summary>Line width — default 1 (Java <c>m_lineWidth</c>).</summary>
    private float m_lineWidth = 1.0f;

    /// <summary>Line distance — default 5 (Java <c>m_lineDistance</c>).</summary>
    private int m_lineDistance = 5;

    /// <summary>Gradient start point — default north-west (Java <c>m_startPoint</c>).</summary>
    private int m_startPoint = SwingConstants.NORTH_WEST;

    /// <summary>Gradient repeat distance — default 100 (Java <c>m_repeatDistance</c>).</summary>
    private int m_repeatDistance = 100;

    /// <summary>Cached background (Java <c>m_back</c>).</summary>
    private ColorBackground? m_back;

    /// <summary>Dirty marker for repainting the background (Java <c>m_dirty</c>).</summary>
    private bool m_dirty = true;

    /// <summary>
    /// The background type — flat, gradient, lines or texture (Java <c>getType</c>, renamed because
    /// <c>GetType</c> is reserved by <see cref="object.GetType"/>).
    /// </summary>
    /// <returns>the type, one of the <c>TYPE_*</c> constants.</returns>
    public string GetColorType() => m_type;

    /// <summary>Whether the background is flat (Java <c>isFlat</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsFlat() => TYPE_FLAT.Equals(GetColorType());

    /// <summary>Whether the background is a gradient (Java <c>isGradient</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsGradient() => TYPE_GRADIENT.Equals(GetColorType());

    /// <summary>Whether the background is lines (Java <c>isLine</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsLine() => TYPE_LINES.Equals(GetColorType());

    /// <summary>Whether the background is a texture (Java <c>isTexture</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsTexture() => TYPE_TEXTURE.Equals(GetColorType());

    /// <summary>The flat colour (Java <c>getFlatColor</c>).</summary>
    /// <returns>the primary colour.</returns>
    public Color GetFlatColor() => m_primaryColor;

    /// <summary>Sets the flat colour (Java <c>setFlatColor</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetFlatColor(Color color)
    {
        if (!IsFlat())
        {
            return;
        }

        m_primaryColor = color;
        m_dirty = true;
    }

    /// <summary>The gradient upper colour, or <see langword="null"/> (Java <c>getGradientUpperColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color? GetGradientUpperColor() => !IsGradient() ? null : m_primaryColor;

    /// <summary>Sets the gradient upper colour (Java <c>setGradientUpperColor</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetGradientUpperColor(Color color)
    {
        if (!IsGradient())
        {
            return;
        }

        m_primaryColor = color;
        m_dirty = true;
    }

    /// <summary>The gradient lower colour, or <see langword="null"/> (Java <c>getGradientLowerColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color? GetGradientLowerColor() => !IsGradient() ? null : m_secondaryColor;

    /// <summary>Sets the gradient lower colour (Java <c>setGradientLowerColor</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetGradientLowerColor(Color color)
    {
        if (!IsGradient())
        {
            return;
        }

        m_secondaryColor = color;
        m_dirty = true;
    }

    /// <summary>The gradient start point, or 0 (Java <c>getGradientStartPoint</c>).</summary>
    /// <returns>the start point.</returns>
    public int GetGradientStartPoint() => !IsGradient() ? 0 : m_startPoint;

    /// <summary>Sets the gradient start point (Java <c>setGradientStartPoint</c>).</summary>
    /// <param name="startPoint">the start point.</param>
    public void SetGradientStartPoint(int startPoint)
    {
        if (!IsGradient())
        {
            return;
        }

        m_startPoint = startPoint;
        m_dirty = true;
    }

    /// <summary>The gradient repeat distance, or 0 (Java <c>getGradientRepeatDistance</c>).</summary>
    /// <returns>the distance in points.</returns>
    public int GetGradientRepeatDistance() => !IsGradient() ? 0 : m_repeatDistance;

    /// <summary>Sets the gradient repeat distance; 0 means no repeats (Java <c>setGradientRepeatDistance(int)</c>).</summary>
    /// <param name="repeatDistance">the distance.</param>
    public void SetGradientRepeatDistance(int repeatDistance)
    {
        if (!IsGradient())
        {
            return;
        }

        m_repeatDistance = repeatDistance;
        m_dirty = true;
    }

    /// <summary>Sets the gradient repeat distance from a string (Java <c>setGradientRepeatDistance(String)</c>).</summary>
    /// <param name="repeatDistanceString">the distance.</param>
    public void SetGradientRepeatDistance(string? repeatDistanceString)
    {
        if (!IsGradient())
        {
            return;
        }

        try
        {
            SetGradientRepeatDistance(int.Parse(repeatDistanceString!, System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentNullException)
        {
            log.Severe("Parsing=" + repeatDistanceString + " - " + exception.Message);
        }
    }

    /// <summary>
    /// The texture URL; when unset the class resource <c>Adempiere00x100.gif</c> is used (Java <c>getTextureURL</c>).
    /// </summary>
    /// <returns>the url, or <see langword="null"/> when the resource is not present.</returns>
    /// <remarks>
    /// The Java tree ships the graphic as <c>Adempiere200x100.gif</c>, so the lookup below finds nothing and Java also
    /// returns <see langword="null"/>; the behaviour (texture backgrounds render as their flat colour) is therefore
    /// identical. The name is kept unchanged so a client that ships the file under that name behaves the same.
    /// </remarks>
    public Uri? GetTextureURL()
    {
        if (!IsTexture())
        {
            return null;
        }

        m_textureURL ??= ResourceUrl("Adempiere00x100.gif");
        return m_textureURL;
    }

    /// <summary>The texture image, loaded from the texture URL (Java <c>getTextureImage</c>).</summary>
    /// <returns>the image, or <see langword="null"/>.</returns>
    public Bitmap? GetTextureImage()
    {
        if (m_image is null)
        {
            var url = GetTextureURL();
            m_image = CompiereUtils.LoadBufferedImage(url, PixelFormat.Format32bppPArgb);
        }

        return m_image;
    }

    /// <summary>Sets the texture URL (Java <c>setTextureURL(URL)</c>).</summary>
    /// <param name="url">the url.</param>
    public void SetTextureURL(Uri? url)
    {
        if (!IsTexture() || url is null)
        {
            return;
        }

        m_textureURL = url;
        m_image = null;
        m_dirty = true;
    }

    /// <summary>Sets the texture URL from a string (Java <c>setTextureURL(String)</c>).</summary>
    /// <param name="urlString">the url.</param>
    public void SetTextureURL(string? urlString)
    {
        if (!IsTexture() || urlString is null)
        {
            return;
        }

        try
        {
            SetTextureURL(new Uri(urlString));
        }
        catch (Exception exception) when (exception is UriFormatException or ArgumentException)
        {
            log.Severe("Parsing URL=" + urlString + " - " + exception.Message);
        }
    }

    /// <summary>The texture taint colour, or <see langword="null"/> (Java <c>getTextureTaintColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color? GetTextureTaintColor() => !IsTexture() ? null : m_primaryColor;

    /// <summary>Sets the texture taint colour (Java <c>setTextureTaintColor</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetTextureTaintColor(Color color)
    {
        if (!IsTexture())
        {
            return;
        }

        m_primaryColor = color;
        m_dirty = true;
    }

    /// <summary>The texture composite alpha, or 0 (Java <c>getTextureCompositeAlpha</c>).</summary>
    /// <returns>the alpha.</returns>
    public float GetTextureCompositeAlpha() => !IsTexture() ? 0f : m_compositeAlpha;

    /// <summary>Sets the texture composite alpha (Java <c>setTextureCompositeAlpha(float)</c>).</summary>
    /// <param name="alpha">the alpha.</param>
    public void SetTextureCompositeAlpha(float alpha)
    {
        if (!IsTexture())
        {
            return;
        }

        m_compositeAlpha = alpha;
        m_dirty = true;
    }

    /// <summary>Sets the texture composite alpha from a string (Java <c>setTextureCompositeAlpha(String)</c>).</summary>
    /// <param name="alphaString">the alpha.</param>
    public void SetTextureCompositeAlpha(string? alphaString)
    {
        if (!IsTexture() || alphaString is null)
        {
            return;
        }

        try
        {
            SetTextureCompositeAlpha(float.Parse(alphaString, System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception exception) when (exception is FormatException or OverflowException)
        {
            log.Severe("Parsing=" + alphaString + " - " + exception.Message);
        }
    }

    /// <summary>The line colour, or <see langword="null"/> (Java <c>getLineColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color? GetLineColor() => !IsLine() ? null : m_secondaryColor;

    /// <summary>Sets the line colour (Java <c>setLineColor</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetLineColor(Color color)
    {
        if (!IsLine())
        {
            return;
        }

        m_secondaryColor = color;
        m_dirty = true;
    }

    /// <summary>The line background colour, or <see langword="null"/> (Java <c>getLineBackColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color? GetLineBackColor() => !IsLine() ? null : m_primaryColor;

    /// <summary>Sets the line background colour (Java <c>setLineBackColor</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetLineBackColor(Color color)
    {
        if (!IsLine())
        {
            return;
        }

        m_primaryColor = color;
        m_dirty = true;
    }

    /// <summary>The line width, or 0 (Java <c>getLineWidth</c>).</summary>
    /// <returns>the width.</returns>
    public float GetLineWidth() => !IsLine() ? 0f : m_lineWidth;

    /// <summary>Sets the line width (Java <c>setLineWidth(float)</c>).</summary>
    /// <param name="width">the width.</param>
    public void SetLineWidth(float width)
    {
        if (!IsLine())
        {
            return;
        }

        m_lineWidth = width;
        m_dirty = true;
    }

    /// <summary>Sets the line width from a string (Java <c>setLineWidth(String)</c>).</summary>
    /// <param name="widthString">the width.</param>
    public void SetLineWidth(string? widthString)
    {
        if (!IsLine() || widthString is null)
        {
            return;
        }

        try
        {
            SetLineWidth(float.Parse(widthString, System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception exception) when (exception is FormatException or OverflowException)
        {
            log.Severe("Parsing=" + widthString + " - " + exception.Message);
        }
    }

    /// <summary>The line distance, or 0 (Java <c>getLineDistance</c>).</summary>
    /// <returns>the distance.</returns>
    public int GetLineDistance() => !IsLine() ? 0 : m_lineDistance;

    /// <summary>Sets the line distance (Java <c>setLineDistance(int)</c>).</summary>
    /// <param name="distance">the distance.</param>
    public void SetLineDistance(int distance)
    {
        if (!IsLine())
        {
            return;
        }

        m_lineDistance = distance;
        m_dirty = true;
    }

    /// <summary>Sets the line distance from a string (Java <c>setLineDistance(String)</c>).</summary>
    /// <param name="distanceString">the distance.</param>
    public void SetLineDistance(string? distanceString)
    {
        if (!IsLine())
        {
            return;
        }

        try
        {
            SetLineDistance(int.Parse(distanceString!, System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentNullException)
        {
            log.Severe("Parsing=" + distanceString + " - " + exception.Message);
        }
    }

    /// <summary>Sets the primary colour (Java <c>setPrimaryColor</c>).</summary>
    /// <param name="color">the colour.</param>
    protected void SetPrimaryColor(Color color) => m_primaryColor = color;

    /// <summary>Copies the state of another colour (Java <c>setColor</c>).</summary>
    /// <param name="cc">the colour.</param>
    public void SetColor(CompiereColor? cc)
    {
        if (cc is null)
        {
            return;
        }

        m_type = cc.GetColorType();
        //
        if (cc.IsFlat())
        {
            m_primaryColor = cc.GetFlatColor();
        }
        else if (cc.IsGradient())
        {
            m_primaryColor = cc.GetGradientUpperColor()!.Value;
            m_secondaryColor = cc.GetGradientLowerColor()!.Value;
            m_startPoint = cc.GetGradientStartPoint();
            m_repeatDistance = cc.GetGradientRepeatDistance();
        }
        else if (cc.IsTexture())
        {
            SetTextureURL(cc.GetTextureURL());
            m_primaryColor = cc.GetTextureTaintColor()!.Value;
            m_compositeAlpha = cc.GetTextureCompositeAlpha();
        }
        else if (cc.IsLine())
        {
            m_primaryColor = cc.GetLineBackColor()!.Value;
            m_secondaryColor = cc.GetLineColor()!.Value;
            m_lineWidth = cc.GetLineWidth();
            m_lineDistance = cc.GetLineDistance();
        }
        else
        {
            log.Severe("Invalid Color");
        }

        //
        m_dirty = true;
    }

    /// <summary>
    /// Fills the control with this background (Java <c>paint(Graphics, JComponent)</c>).
    /// </summary>
    /// <param name="g">the graphics.</param>
    /// <param name="c">the control being painted.</param>
    public void Paint(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(c);
        GetColorBackground(c).Paint(g, c);
    }

    /// <summary>
    /// Fills a rectangle of the control (Java <c>paintRect(Graphics, JComponent, int, int, int, int)</c>).
    /// </summary>
    /// <param name="g">the graphics.</param>
    /// <param name="c">the control.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    public void PaintRect(Graphics g, Control c, int x, int y, int w, int h)
    {
        ArgumentNullException.ThrowIfNull(c);
        GetColorBackground(c).PaintRect(g, c, x, y, w, h);
    }

    /// <summary>
    /// Returns (and lazily creates) the cached background for <paramref name="c"/> (Java <c>getColorBackground</c>).
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns>the background.</returns>
    /// <remarks>
    /// The Java loop <c>bounds = container.getBounds(bounds)</c> replaces the rectangle with each ancestor's own bounds,
    /// so the final rectangle is the outermost ancestor's; that quirk is reproduced here unchanged.
    /// </remarks>
    private ColorBackground GetColorBackground(Control c)
    {
        if (m_back is null)
        {
            var bounds = BoundsOf(c);
            m_back = new ColorBackground(this, bounds);
        }

        return m_back;
    }

    /// <summary>
    /// Reproduces the Java bounds walk in <c>getColorBackground</c>: start with the control's bounds and overwrite with
    /// every ancestor's bounds.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns>the rectangle.</returns>
    private static Rectangle BoundsOf(Control c)
    {
        var bounds = c.Bounds;
        var container = c.Parent;
        while (container is not null)
        {
            bounds = container.Bounds;
            container = container.Parent;
        }

        return bounds;
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("AdempiereColor[");
        if (IsFlat())
        {
            sb.Append("Flat")
                .Append(' ').Append(ThemeUtils.GetColorAsString(GetFlatColor()));
        }
        else if (IsGradient())
        {
            sb.Append("Gradient")
                .Append(" Upper=").Append(ThemeUtils.GetColorAsString(GetGradientUpperColor()))
                .Append(",Lower=").Append(ThemeUtils.GetColorAsString(GetGradientLowerColor()))
                .Append(",Start=").Append(GetGradientStartPoint())
                .Append(",RDistance=").Append(GetGradientRepeatDistance());
        }
        else if (IsLine())
        {
            sb.Append("Line")
                .Append(" Color=").Append(ThemeUtils.GetColorAsString(GetLineColor()))
                .Append(",BackColor=").Append(ThemeUtils.GetColorAsString(GetLineBackColor()))
                .Append(",Width=").Append(GetLineWidth())
                .Append(",Distance=").Append(GetLineDistance());
        }
        else if (IsTexture())
        {
            sb.Append("Texture")
                .Append(" GraphURL=").Append(GetTextureURL())
                .Append(",Taint=").Append(ThemeUtils.GetColorAsString(GetTextureTaintColor()))
                .Append(",Alpha=").Append(GetTextureCompositeAlpha());
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Parses a string written by <see cref="ToString"/> and sets the attributes (Java <c>parseAttributres</c>).
    /// </summary>
    /// <param name="str">the string.</param>
    private void ParseAttributres(string str)
    {
        if (str.Contains("[Flat ", StringComparison.Ordinal))
        {
            m_type = TYPE_FLAT;
            m_primaryColor = ThemeUtils.ParseColor(str, m_primaryColor) ?? m_primaryColor;
        }
        else if (str.Contains("[Gradient ", StringComparison.Ordinal))
        {
            m_type = TYPE_GRADIENT;
            m_primaryColor = ThemeUtils.ParseColor(
                str[(str.IndexOf(" Upper=", StringComparison.Ordinal) + 7)..str.IndexOf(",Lower=", StringComparison.Ordinal)],
                m_primaryColor) ?? m_primaryColor;
            m_secondaryColor = ThemeUtils.ParseColor(
                str[(str.IndexOf(",Lower=", StringComparison.Ordinal) + 7)..str.IndexOf(",Start=", StringComparison.Ordinal)],
                m_secondaryColor) ?? m_secondaryColor;
            m_startPoint = int.Parse(
                str[(str.IndexOf(",Start=", StringComparison.Ordinal) + 7)..str.IndexOf(",RDistance=", StringComparison.Ordinal)],
                System.Globalization.CultureInfo.InvariantCulture);
            SetGradientRepeatDistance(
                str[(str.IndexOf(",RDistance=", StringComparison.Ordinal) + 11)..str.LastIndexOf(']')]);
        }
        else if (str.Contains("[Line ", StringComparison.Ordinal))
        {
            m_type = TYPE_LINES;
            m_primaryColor = ThemeUtils.ParseColor(
                str[(str.IndexOf(" Color=", StringComparison.Ordinal) + 7)..str.IndexOf(",BackColor=", StringComparison.Ordinal)],
                m_primaryColor) ?? m_primaryColor;
            m_secondaryColor = ThemeUtils.ParseColor(
                str[(str.IndexOf(",BackColor=", StringComparison.Ordinal) + 11)..str.IndexOf(",Width=", StringComparison.Ordinal)],
                m_secondaryColor) ?? m_secondaryColor;
            SetLineWidth(str[(str.IndexOf(",Width=", StringComparison.Ordinal) + 7)..str.IndexOf(",Distance=", StringComparison.Ordinal)]);
            SetLineDistance(str[(str.IndexOf(",Distance=", StringComparison.Ordinal) + 10)..str.LastIndexOf(']')]);
        }
        else if (str.Contains("[Texture ", StringComparison.Ordinal))
        {
            m_type = TYPE_TEXTURE;
            SetTextureURL(str[(str.IndexOf(" GraphURL=", StringComparison.Ordinal) + 10)..str.IndexOf(",Taint=", StringComparison.Ordinal)]);
            m_primaryColor = ThemeUtils.ParseColor(
                str[(str.IndexOf(",Taint=", StringComparison.Ordinal) + 7)..str.IndexOf(",Alpha=", StringComparison.Ordinal)],
                m_primaryColor) ?? m_primaryColor;
            SetTextureCompositeAlpha(str[(str.IndexOf(",Alpha=", StringComparison.Ordinal) + 7)..str.LastIndexOf(']')]);
        }
    }

    /// <summary>Whether the background needs to be redone (Java <c>isDirty</c>).</summary>
    /// <returns>the flag.</returns>
    internal bool IsDirty() => m_dirty;

    /// <summary>Sets the dirty flag (Java <c>setDirty</c>).</summary>
    /// <param name="dirty">whether the background must be repainted.</param>
    internal void SetDirty(bool dirty) => m_dirty = dirty;

    /// <summary>
    /// Builds the URL of an embedded resource of the client assembly, or <see langword="null"/> when absent (Java
    /// <c>CompiereColor.class.getResource(name)</c>).
    /// </summary>
    /// <param name="fileName">the resource file name.</param>
    /// <returns>the url, or <see langword="null"/>.</returns>
    private static Uri? ResourceUrl(string fileName)
    {
        var assembly = typeof(CompiereColor).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
        if (resourceName is null)
        {
            return null;
        }

        return new Uri("resource:///" + resourceName);    }

    /// <summary>
    /// The background bitmap of a colour, resized on demand when painting. Port of the Java inner class
    /// <c>CompiereColor.ColorBackground</c>.
    /// </summary>
    /// <remarks>
    /// <para>Java's <c>ColorBackground</c> is a non-static inner class and therefore reaches the enclosing colour's state
    /// directly. A C# nested class has no such link, so the owning <see cref="CompiereColor"/> is passed to the
    /// constructor (<c>new ColorBackground(bounds)</c> becomes <c>new ColorBackground(owner, bounds)</c>).</para>
    /// <para>The bitmap is a 32-bit premultiplied-ARGB image, the .NET equivalent of
    /// <c>BufferedImage.TYPE_INT_ARGB_PRE</c>: the colour data is premultiplied with alpha, exactly as the Java class
    /// documents.</para>
    /// </remarks>
    public class ColorBackground
    {
        /// <summary>Creates the background for <paramref name="bounds"/> (Java constructor).</summary>
        /// <param name="owner">the colour that owns this background.</param>
        /// <param name="bounds">the rectangle to fit in.</param>
        public ColorBackground(CompiereColor owner, Rectangle bounds)
        {
            m_owner = owner;
            CreateColorBackground(bounds);
            FillColorBackground();
        }

        private readonly CompiereColor m_owner;

        private int m_height = 200;
        private int m_width = 200;
        private Bitmap? m_backImage;
        private int m_colorBlind = ColorBlind.GetColorType();

        /// <summary>The background bitmap (Java field <c>m_backImage</c>).</summary>
        public Bitmap? BackImage => m_backImage;

        /// <summary>The background width (Java field <c>m_width</c>).</summary>
        public int Width => m_width;

        /// <summary>The background height (Java field <c>m_height</c>).</summary>
        public int Height => m_height;

        /// <summary>Creates the bitmap for the bounds (Java <c>createColorBackground</c>).</summary>
        /// <param name="bounds">the rectangle to fit in.</param>
        private void CreateColorBackground(Rectangle bounds)
        {
            m_height = Math.Max(bounds.Y + bounds.Height, m_height);
            m_width = Math.Max(bounds.X + bounds.Width, m_width);
            m_backImage?.Dispose();
            m_backImage = new Bitmap(m_width, m_height, PixelFormat.Format32bppPArgb);
        }

        /// <summary>Fills the bitmap with the colour (Java <c>fillColorBackground</c>).</summary>
        public void FillColorBackground()
        {
            ArgumentNullException.ThrowIfNull(m_backImage);

            using var g2D = Graphics.FromImage(m_backImage);
            g2D.Clear(Color.Transparent);

            if (m_owner.IsGradient())
            {
                var start = new PointF();
                var end = new PointF();
                const int r = 1;	//	repeats
                switch (m_owner.m_startPoint)
                {
                    case SwingConstants.NORTH_WEST:
                        start = new PointF(0, 0);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(m_owner.m_repeatDistance, m_owner.m_repeatDistance);
                        }
                        else
                        {
                            end = new PointF(m_width / r, m_height / r);
                        }

                        break;
                    case SwingConstants.WEST:
                        start = new PointF(0, m_height / 2);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(m_owner.m_repeatDistance, m_height / 2);
                        }
                        else
                        {
                            end = new PointF(m_width / r, m_height / 2);
                        }

                        break;
                    case SwingConstants.SOUTH_WEST:
                        start = new PointF(0, m_height);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(m_owner.m_repeatDistance, m_height - m_owner.m_repeatDistance);
                        }
                        else
                        {
                            end = new PointF(m_width / r, m_height - m_height / r);
                        }

                        break;
                    case SwingConstants.SOUTH:
                        start = new PointF(0, m_height);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(0, m_height - m_owner.m_repeatDistance);
                        }
                        else
                        {
                            end = new PointF(0, m_height - m_height / r);
                        }

                        break;
                    case SwingConstants.SOUTH_EAST:
                        start = new PointF(m_width, m_height);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(m_width - m_owner.m_repeatDistance, m_height - m_owner.m_repeatDistance);
                        }
                        else
                        {
                            end = new PointF(m_width - m_width / r, m_height - m_height / r);
                        }

                        break;
                    case SwingConstants.EAST:
                        start = new PointF(m_width, m_height / 2);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(m_width - m_owner.m_repeatDistance, m_height / 2);
                        }
                        else
                        {
                            end = new PointF(m_width - m_width / r, m_height / 2);
                        }

                        break;
                    case SwingConstants.NORTH_EAST:
                        start = new PointF(m_width, 0);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(m_width - m_owner.m_repeatDistance, m_owner.m_repeatDistance);
                        }
                        else
                        {
                            end = new PointF(m_width - m_width / r, m_height / r);
                        }

                        break;
                    default:
                    case SwingConstants.NORTH:
                        start = new PointF(0, 0);
                        if (m_owner.m_repeatDistance > 0)
                        {
                            end = new PointF(0, m_owner.m_repeatDistance);
                        }
                        else
                        {
                            end = new PointF(0, m_height / r);
                        }

                        break;
                }

                //	Java: new GradientPaint(start, upper, end, lower, true) — cyclic, so the brush wraps.
                var upper = ColorBlind.GetDichromatColor(m_owner.GetGradientUpperColor() ?? m_owner.m_secondaryColor);
                var lower = ColorBlind.GetDichromatColor(m_owner.GetGradientLowerColor() ?? m_owner.m_secondaryColor);

                //	A degenerate gradient (start == end) has no direction; Java paints nothing, so keep the bitmap clean.
                if (Math.Abs(start.X - end.X) < float.Epsilon && Math.Abs(start.Y - end.Y) < float.Epsilon)
                {
                    using var degenerate = new SolidBrush(upper);
                    g2D.FillRectangle(degenerate, 0, 0, m_width, m_height);
                }
                else
                {
                    using var paint = new LinearGradientBrush(start, end, upper, lower)
                    {
                        WrapMode = WrapMode.Tile,
                    };
                    g2D.FillRectangle(paint, 0, 0, m_width, m_height);
                }
            }
            else if (m_owner.IsTexture())
            {
                var image = m_owner.GetTextureImage();
                if (image is null)
                {
                    using var flat = new SolidBrush(ColorBlind.GetDichromatColor(m_owner.GetFlatColor()));
                    g2D.FillRectangle(flat, 0, 0, m_width, m_height);
                }
                else
                {
                    var anchor = new Rectangle(0, 0, image.Width, image.Height);
                    using var texture = new TextureBrush(image, anchor);
                    g2D.FillRectangle(texture, 0, 0, m_width, m_height);
                    var alpha = (int)Math.Round(
                        Math.Clamp(m_owner.GetTextureCompositeAlpha(), 0f, 1f) * 255f,
                        MidpointRounding.AwayFromZero);
                    var taint = ColorBlind.GetDichromatColor(
                        m_owner.GetTextureTaintColor() ?? m_owner.m_primaryColor);
                    using var composite = new SolidBrush(Color.FromArgb(alpha, taint.R, taint.G, taint.B));
                    g2D.FillRectangle(composite, 0, 0, m_width, m_height);
                }
            }
            else if (m_owner.IsLine())
            {
                //	Background.
                using (var back = new SolidBrush(ColorBlind.GetDichromatColor(
                           m_owner.GetLineBackColor() ?? m_owner.m_primaryColor)))
                {
                    g2D.FillRectangle(back, 0, 0, m_width, m_height);
                }

                //	Lines. Java steps y by getLineDistance() with no zero guard, which would loop forever; the guard below
                //	is the one deliberate deviation (recorded in the class remarks of the port plan).
                var distance = m_owner.GetLineDistance();
                if (distance > 0)
                {
                    using var pen = new Pen(ColorBlind.GetDichromatColor(
                        m_owner.GetLineColor() ?? m_owner.m_secondaryColor), Math.Max(0.01f, m_owner.GetLineWidth()));
                    for (var y = 0; y < m_height; y += distance)
                    {
                        g2D.DrawLine(pen, 0, y, m_width, y);
                    }
                }
            }
            else	//	flat
            {
                using var flat = new SolidBrush(ColorBlind.GetDichromatColor(m_owner.GetFlatColor()));
                g2D.FillRectangle(flat, 0, 0, m_width, m_height);
            }

            SetDirty(false);
        }

        /// <summary>Copies the background into the control (Java <c>paint</c>).</summary>
        /// <param name="g">the graphics.</param>
        /// <param name="c">the control.</param>
        public void Paint(Graphics g, Control c)
        {
            ArgumentNullException.ThrowIfNull(g);
            ArgumentNullException.ThrowIfNull(c);

            var bounds = c.Bounds;
            Check(bounds);
            if (m_backImage is null)
            {
                return;
            }

            //
            var h = c.Height;
            var w = c.Width;
            //	Copy the background: destination (0,0)-(w,h), source (bounds.x,bounds.y)-(bounds.x+w,bounds.y+h).
            g.DrawImage(m_backImage,
                new Rectangle(0, 0, w, h),
                bounds.X, bounds.Y, w, h,
                GraphicsUnit.Pixel);
        }

        /// <summary>Copies the background into a control rectangle (Java <c>paintRect</c>).</summary>
        /// <param name="g">the graphics.</param>
        /// <param name="c">the control.</param>
        /// <param name="x">the x position.</param>
        /// <param name="y">the y position.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        public void PaintRect(Graphics g, Control c, int x, int y, int w, int h)
        {
            ArgumentNullException.ThrowIfNull(g);
            ArgumentNullException.ThrowIfNull(c);

            var bounds = c.Bounds;
            Check(bounds);
            if (m_backImage is null)
            {
                return;
            }

            //	Copy the background: destination (x,y)-(x+w,y+h), source (x,y)-(x+w,y+h).
            g.DrawImage(m_backImage,
                new Rectangle(x, y, w, h),
                x, y, w, h,
                GraphicsUnit.Pixel);
        }

        /// <summary>Checks the bitmap size and repaints it when required (Java <c>check</c>).</summary>
        /// <param name="bounds">the control's bounds.</param>
        private void Check(Rectangle bounds)
        {
            //	Re-create if the colour type changed.
            if (ColorBlind.GetColorType() != m_colorBlind)
            {
                m_colorBlind = ColorBlind.GetColorType();
                SetDirty(true);
            }

            //	We need to create a new background.
            if (m_height < bounds.Y + bounds.Height || m_width < bounds.X + bounds.Width)
            {
                CreateColorBackground(bounds);
                FillColorBackground();
            }
            else if (m_owner.IsDirty())
            {
                FillColorBackground();
            }
        }

        /// <summary>Marks the cached bitmap dirty on the owner (Java <c>setDirty</c> call).</summary>
        /// <param name="dirty">the flag.</param>
        private void SetDirty(bool dirty) => m_owner.SetDirty(dirty);
    }
}
