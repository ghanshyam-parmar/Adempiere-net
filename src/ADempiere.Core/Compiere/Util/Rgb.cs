namespace Compiere.Util;

/// <summary>
/// An RGB colour value.
/// Stands in for <c>java.awt.Color</c> in the ported print classes.
/// </summary>
/// <remarks>
/// Java's print metadata stores colours as <c>java.awt.Color</c>. .NET has no base-framework equivalent on non-Windows
/// targets, so this small immutable value type is used instead; only the members the print classes need are provided.
/// </remarks>
public readonly record struct Rgb(int Red, int Green, int Blue)
{
    /// <summary>Black.</summary>
    public static readonly Rgb Black = new(0, 0, 0);

    /// <summary>White.</summary>
    public static readonly Rgb White = new(255, 255, 255);

    /// <summary>The RGB value packed as 0xRRGGBB.</summary>
    public int Rgba => (Red << 16) | (Green << 8) | Blue;

    /// <summary>Creates a colour from a packed RGB value.</summary>
    public static Rgb FromRgb(int rgb)
        => new((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

    /// <summary>Creates a colour from a packed ARGB value (alpha ignored).</summary>
    public static Rgb FromArgb(int argb) => FromRgb(argb & 0xFFFFFF);

    /// <summary>Whether this is a bold/bright variant (values &gt; 127).</summary>
    public bool IsBold => Red > 127 && Green > 127 && Blue > 127;

    /// <inheritdoc />
    public override string ToString() => "Color[r=" + Red + ",g=" + Green + ",b=" + Blue + "]";
}
