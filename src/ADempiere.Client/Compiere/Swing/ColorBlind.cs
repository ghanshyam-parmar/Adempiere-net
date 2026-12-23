namespace Compiere.Swing;

/// <summary>
/// Colour-blind simulation utilities: they rewrite a colour as a protanope, deuteranope or tritanope would see it.
/// Port of <c>org.compiere.swing.ColorBlind</c>.
/// </summary>
/// <remarks>
/// <para>Created by Thomas Wolfmaier (HCIRN); the port keeps the same matrices, the same order of operations and the same
/// rounding, so a colour rendered by the Java client in a simulation mode is reproduced exactly.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Color</c>/<c>javax.swing.plaf.ColorUIResource</c> are both <see cref="Color"/>; the two
/// <c>getDichromatColorUIResource</c> overloads are kept under their Java names and return that type.</item>
/// <item>The final <c>new Color(float, float, float)</c> is reproduced by clamping each channel to 0…1 (Java throws for
/// out-of-range values, but its own arithmetic correction can overshoot by a rounding step) and converting to 8-bit
/// with the same round-half-up rule.</item>
/// <item>Logging uses the ported <see cref="Compiere.Util.CLogger"/> instead of <c>java.util.logging.Logger</c>.</item>
/// </list>
/// </remarks>
public class ColorBlind
{
    /// <summary>Colour-blindness type names, indexed like <see cref="GetColorType"/> (Java <c>COLORBLIND_TYPE</c>).</summary>
    public static readonly string[] COLORBLIND_TYPE = ["", "Protanopia", "Deuteranopia", "Tritanopia"];

    /// <summary>No conversion (Java <c>NORMAL</c>).</summary>
    public const int NORMAL = 0;

    /// <summary>Protanopia, red-blind (Java <c>PROTANOPIA</c>).</summary>
    public const int PROTANOPIA = 1;

    /// <summary>Deuteranopia, green-blind (Java <c>DEUTERANOPIA</c>).</summary>
    public const int DEUTERANOPIA = 2;

    /// <summary>Tritanopia, blue-blind (Java <c>TRITANOPIA</c>).</summary>
    public const int TRITANOPIA = 3;

    private static readonly double[][] ConfusionPoints =
    [
        [0.735, 0.265],
        [1.140, -0.140],
        [0.171, -0.003],
    ];

    private static readonly double[][][] ColorAxes =
    [
        [[0.115807, 0.073581], [0.471899, 0.527051]],
        [[0.102776, 0.102864], [0.505845, 0.493211]],
        [[0.045391, 0.294976], [0.665764, 0.334011]],
    ];

    private static readonly double[][] RgbToXyzMatrix =
    [
        [0.430574, 0.341550, 0.178325],
        [0.222015, 0.706655, 0.071330],
        [0.020183, 0.129553, 0.939180],
    ];

    private static readonly double[][] XyzToRgbMatrix =
    [
        [3.063218, -1.393325, -0.475802],
        [-0.969243, 1.875966, 0.041555],
        [0.067871, -0.228834, 1.069251],
    ];

    private static readonly double[] WhitePoint = [0.312713, 0.329016, 0.358271];

    private const double Gamma = 2.2;

    private static int sColorType = NORMAL;

    private static readonly Compiere.Util.CLogger Log =
        Compiere.Util.CLogger.GetCLogger(typeof(ColorBlind));

    /// <summary>Sets the simulation mode; anything outside 1…3 means no conversion (Java <c>setColorType</c>).</summary>
    /// <param name="colorType">the mode.</param>
    public static void SetColorType(int colorType)
    {
        sColorType = colorType > 0 && colorType < 4 ? colorType : 0;
        if (sColorType != 0)
        {
            Log.Config(COLORBLIND_TYPE[colorType]);
        }
    }

    /// <summary>The simulation mode (Java <c>getColorType</c>).</summary>
    /// <returns>0 for none, else 1…3.</returns>
    public static int GetColorType() => sColorType;

    /// <summary>
    /// Converts a colour using the current simulation mode and returns it as a UI resource colour (Java
    /// <c>getDichromatColorUIResource(ColorUIResource)</c>). Kept under its Java name for call-site fidelity; the return
    /// is a <see cref="Color"/>, which is what the port's UI resources are.
    /// </summary>
    /// <param name="color">the colour.</param>
    /// <returns>the converted colour.</returns>
    public static Color GetDichromatColorUIResource(Color color)
    {
        if (sColorType == NORMAL)
        {
            return color;
        }

        return GetDichromatColorUIResource(color, sColorType);
    }

    /// <summary>
    /// Converts a colour for the given simulation mode (Java <c>getDichromatColorUIResource(ColorUIResource, int)</c>).
    /// </summary>
    /// <param name="color">the colour.</param>
    /// <param name="colorType">the mode.</param>
    /// <returns>the converted colour.</returns>
    public static Color GetDichromatColorUIResource(Color color, int colorType)
    {
        if (sColorType == NORMAL)
        {
            return color;
        }

        return GetDichromatColor(color, sColorType);
    }

    /// <summary>
    /// Converts a colour using the current simulation mode (Java <c>getDichromatColor(Color)</c>).
    /// </summary>
    /// <param name="color">the colour.</param>
    /// <returns>the converted colour.</returns>
    public static Color GetDichromatColor(Color color)
    {
        if (sColorType == NORMAL)
        {
            return color;
        }

        return GetDichromatColor(color, sColorType);
    }

    /// <summary>
    /// Converts a colour for the given simulation mode (Java <c>getDichromatColor(Color, int)</c>).
    /// </summary>
    /// <param name="color">the colour.</param>
    /// <param name="colorType">the mode: 1=protanopia, 2=deuteranopia, 3=tritanopia.</param>
    /// <returns>the converted colour, or the original when no conversion applies.</returns>
    public static Color GetDichromatColor(Color color, int colorType)
    {
        var type = colorType > 0 && colorType < 4 ? colorType : 0;
        if (type == 0)
        {
            return color;
        }

        //	Correct to zero-based.
        type--;

        //	White and black are not converted.
        if (color.ToArgb() == Color.Black.ToArgb() || color.ToArgb() == Color.White.ToArgb())
        {
            return color;
        }

        double red = color.R;
        double green = color.G;
        double blue = color.B;

        var x = RgbToXyzMatrix[0][0] * Math.Pow(red / 255.0, Gamma) +
                RgbToXyzMatrix[0][1] * Math.Pow(green / 255.0, Gamma) +
                RgbToXyzMatrix[0][2] * Math.Pow(blue / 255.0, Gamma);
        var y = RgbToXyzMatrix[1][0] * Math.Pow(red / 255.0, Gamma) +
                RgbToXyzMatrix[1][1] * Math.Pow(green / 255.0, Gamma) +
                RgbToXyzMatrix[1][2] * Math.Pow(blue / 255.0, Gamma);
        var z = RgbToXyzMatrix[2][0] * Math.Pow(red / 255.0, Gamma) +
                RgbToXyzMatrix[2][1] * Math.Pow(green / 255.0, Gamma) +
                RgbToXyzMatrix[2][2] * Math.Pow(blue / 255.0, Gamma);

        double xChromatic = 0.0;
        double yChromatic = 0.0;

        if (x + y + z != 0.0)
        {
            xChromatic = x / (x + y + z);
            yChromatic = y / (x + y + z);
        }

        var yn = y;
        var xn = WhitePoint[0] * yn / WhitePoint[1];
        var zn = WhitePoint[2] * yn / WhitePoint[1];

        var xc = ConfusionPoints[type][0];
        var yc = ConfusionPoints[type][1];

        var x1 = ColorAxes[type][0][0];
        var y1 = ColorAxes[type][0][1];
        var x2 = ColorAxes[type][1][0];
        var y2 = ColorAxes[type][1][1];

        var ap = (y2 - y1) / (x2 - x1);
        var bp = y1 - x1 * ap;

        double a;
        if (xChromatic < xc)
        {
            a = (yc - yChromatic) / (xc - xChromatic);
        }
        else
        {
            a = (yChromatic - yc) / (xChromatic - xc);
        }

        var b = yChromatic - xChromatic * a;

        xChromatic = (bp - b) / (a - ap);
        yChromatic = a * xChromatic + b;

        x = 0.0;
        z = 0.0;
        if (yChromatic != 0)
        {
            x = xChromatic * (y / yChromatic);
            z = (1 - xChromatic - yChromatic) * (y / yChromatic);
        }

        red = XyzToRgbMatrix[0][0] * x + XyzToRgbMatrix[0][1] * y + XyzToRgbMatrix[0][2] * z;
        green = XyzToRgbMatrix[1][0] * x + XyzToRgbMatrix[1][1] * y + XyzToRgbMatrix[1][2] * z;
        blue = XyzToRgbMatrix[2][0] * x + XyzToRgbMatrix[2][1] * y + XyzToRgbMatrix[2][2] * z;

        var redDiff = XyzToRgbMatrix[0][0] * (xn - x) +
                      XyzToRgbMatrix[0][1] * (yn - y) +
                      XyzToRgbMatrix[0][2] * (zn - z);
        var greenDiff = XyzToRgbMatrix[1][0] * (xn - x) +
                        XyzToRgbMatrix[1][1] * (yn - y) +
                        XyzToRgbMatrix[1][2] * (zn - z);
        var blueDiff = XyzToRgbMatrix[2][0] * (xn - x) +
                       XyzToRgbMatrix[2][1] * (yn - y) +
                       XyzToRgbMatrix[2][2] * (zn - z);

        var cr = ((red < 0.0 ? 0.0 : 1.0) - red) / redDiff;
        var cg = ((green < 0.0 ? 0.0 : 1.0) - green) / greenDiff;
        var cb = ((blue < 0.0 ? 0.0 : 1.0) - blue) / blueDiff;

        var c1 = cr < 0 || cr > 1 ? 0 : cr;
        var c2 = cg < 0 || cg > 1 ? 0 : cg;
        var c3 = cb < 0 || cb > 1 ? 0 : cb;
        var c = Math.Max(c1, Math.Max(c2, c3));

        red += c * redDiff;
        green += c * greenDiff;
        blue += c * blueDiff;

        red = Math.Pow(red, 1.0 / Gamma);
        green = Math.Pow(green, 1.0 / Gamma);
        blue = Math.Pow(blue, 1.0 / Gamma);

        var retValue = Color.FromArgb(255,
            ToByte(red),
            ToByte(green),
            ToByte(blue));

        Log.Fine("Color " + color.R + "-" + color.G + "-" + color.B
                 + " -> " + retValue.R + "-" + retValue.G + "-" + retValue.B + " <- " + COLORBLIND_TYPE[colorType]);

        return retValue;
    }

    /// <summary>
    /// Converts a 0…1 channel to 8 bits the way <c>new Color(float, float, float)</c> does: clamp, then round half up.
    /// </summary>
    /// <param name="value">the channel.</param>
    /// <returns>the 8-bit value.</returns>
    private static int ToByte(double value)
    {
        var clamped = Math.Clamp(value, 0.0, 1.0);
        return (int)Math.Round(clamped * 255.0, MidpointRounding.AwayFromZero);
    }
}
