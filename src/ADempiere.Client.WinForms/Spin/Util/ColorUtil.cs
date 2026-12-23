using System.Globalization;
using Compiere.Model;
using Compiere.Plaf;

namespace Spin.Util;

/// <summary>
/// Utility that turns an <c>AD_Color</c> record into the <see cref="CompiereColor"/> the Swing client painted with. Port of
/// <c>org.spin.util.ColorUtil</c>.
/// </summary>
/// <remarks>
/// <para>Java left the <c>java.awt.Color</c>/<c>CompiereColor</c> construction in this helper so that non-Swing callers (the
/// web/ZK layers) need not touch the view classes; the port keeps the split.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/> (the port's context type, as returned by <c>Compiere.Util.Env.GetCtx()</c>).</item>
/// <item><c>java.awt.Color</c> → <see cref="Color"/>.</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/> (<c>ImageAlpha</c>); <c>BigDecimal.floatValue()</c> →
/// the explicit <c>(float)</c> conversion.</item>
/// <item>The generated <c>X_AD_Color</c> getters replace Java's typed accessors one-for-one: <c>getColorType()</c> →
/// <see cref="MColor.ColorType"/>, <c>getRed()</c>/<c>getGreen()</c>/<c>getBlue()</c> →
/// <see cref="MColor.Red"/>/<see cref="MColor.Green"/>/<see cref="MColor.Blue"/>, the <c>_1</c> secondary variants, and
/// <c>getRepeatDistance()</c>/<c>getStartPoint()</c>/<c>getLineWidth()</c>/<c>getLineDistance()</c>/<c>getAD_Image_ID()</c>/
/// <c>getImageAlpha()</c> likewise.</item>
/// <item><c>MColor.get_ID()</c> (the <c>PO</c> member) → <see cref="PO.GetID"/>.</item>
/// <item><c>MImage.get(ctx, AD_Image_ID, null).getImageURL()</c>: the ported <see cref="MImage"/> does not expose
/// <c>getImageURL</c> as a method, so the value is read through the generated
/// <see cref="Adempiere.Core.Domains.Models.X_AD_Image.ImageURL"/> property of the same row.</item>
/// <item>Java returns <see langword="null"/> for an unset colour, an unknown colour type and a texture without a URL; the
/// port declares the returns nullable for that reason.</item>
/// </list>
/// </remarks>
public class ColorUtil
{
    /// <summary>Colour type token of a flat background (<see cref="CompiereColor.TYPE_FLAT"/>).</summary>
    private const string TYPE_FLAT = CompiereColor.TYPE_FLAT;

    /// <summary>Colour type token of a gradient background (<see cref="CompiereColor.TYPE_GRADIENT"/>).</summary>
    private const string TYPE_GRADIENT = CompiereColor.TYPE_GRADIENT;

    /// <summary>Colour type token of a line background (<see cref="CompiereColor.TYPE_LINES"/>).</summary>
    private const string TYPE_LINES = CompiereColor.TYPE_LINES;

    /// <summary>Colour type token of a texture background (<see cref="CompiereColor.TYPE_TEXTURE"/>).</summary>
    private const string TYPE_TEXTURE = CompiereColor.TYPE_TEXTURE;

    /// <summary>Default texture composite alpha (Java's literal <c>0.7f</c>).</summary>
    private const float DEFAULT_COMPOSITE_ALPHA = 0.7f;

    /// <summary>
    /// Returns the background colour of an <c>AD_Color</c> record (Java <c>getColor(Properties, int)</c>).
    /// </summary>
    /// <param name="context">the context.</param>
    /// <param name="colorId">the <c>AD_Color_ID</c>; <c>0</c> yields <see langword="null"/>.</param>
    /// <returns>the colour, or <see langword="null"/> when no colour is defined.</returns>
    public static CompiereColor? GetColor(IDictionary<string, object?> context, int colorId)
    {
        if (colorId == 0)
        {
            return null;
        }

        var mc = new MColor(context, colorId, null);
        return GetAdempiereColor(mc);
    }

    /// <summary>
    /// Returns the background colour of a colour record (Java <c>getAdempiereColor(MColor)</c>); the same conversion
    /// <c>org.compiere.grid.ed.VColor</c> uses.
    /// </summary>
    /// <param name="color">the colour record.</param>
    /// <returns>the colour, or <see langword="null"/> when the record is empty or its type cannot be painted.</returns>
    public static CompiereColor? GetAdempiereColor(MColor color)
    {
        ArgumentNullException.ThrowIfNull(color);
        if (color.GetID() == 0)
        {
            return null;
        }

        //  Color Type
        var colorType = color.ColorType;
        if (colorType is null)
        {
            return null;
        }

        CompiereColor? cc = null;
        //
        if (colorType.Equals(TYPE_FLAT, StringComparison.Ordinal))
        {
            cc = new CompiereColor(GetColor(color, true), true);
        }
        else if (colorType.Equals(TYPE_GRADIENT, StringComparison.Ordinal))
        {
            var repeatDistance = color.RepeatDistance;
            var startPointText = color.StartPoint;
            var startPoint = startPointText is null ? 0 : int.Parse(startPointText, CultureInfo.InvariantCulture);
            cc = new CompiereColor(GetColor(color, true), GetColor(color, false), startPoint, repeatDistance);
        }
        else if (colorType.Equals(TYPE_LINES, StringComparison.Ordinal))
        {
            var lineWidth = color.LineWidth;
            var lineDistance = color.LineDistance;
            cc = new CompiereColor(GetColor(color, false), GetColor(color, true), lineWidth, lineDistance);
        }
        else if (colorType.Equals(TYPE_TEXTURE, StringComparison.Ordinal))
        {
            var adImageId = color.AD_Image_ID;
            var url = GetURL(color, adImageId);
            if (url is null)
            {
                return null;
            }

            var imageAlpha = color.ImageAlpha;
            var compositeAlpha = imageAlpha is null ? DEFAULT_COMPOSITE_ALPHA : (float)imageAlpha.Value;
            cc = new CompiereColor(url, GetColor(color, true), compositeAlpha);
        }

        return cc;
    }

    /// <summary>Returns the primary or secondary colour of a colour record (Java <c>getColor(MColor, boolean)</c>).</summary>
    /// <param name="color">the colour record.</param>
    /// <param name="primary">whether the primary colour is wanted.</param>
    /// <returns>the colour.</returns>
    private static Color GetColor(MColor color, bool primary)
    {
        var red = primary ? color.Red : color.Red_1;
        var green = primary ? color.Green : color.Green_1;
        var blue = primary ? color.Blue : color.Blue_1;
        //
        return Color.FromArgb(red, green, blue);
    }

    /// <summary>
    /// Returns the URL of the texture image (Java <c>getURL(MColor, int)</c>).
    /// </summary>
    /// <param name="color">the colour record (also supplies the context).</param>
    /// <param name="adImageId">the <c>AD_Image_ID</c>; <c>0</c> yields <see langword="null"/>.</param>
    /// <returns>the image URL, or <see langword="null"/> when the record has no image.</returns>
    private static string? GetURL(MColor color, int adImageId)
    {
        if (adImageId == 0)
        {
            return null;
        }

        return MImage.Get(color.GetCtx(), adImageId, null).ImageURL;
    }
}
