using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// A font specification (family, style, size).
/// Stands in for <c>java.awt.Font</c> in the ported print classes.
/// </summary>
/// <remarks>
/// Java stores print fonts as <c>java.awt.Font</c> strings of the form <c>family-STYLE-size</c>. .NET has no
/// base-framework equivalent that can be decoded this way on non-Windows targets, so this immutable value type provides
/// the members the print classes need.
/// </remarks>
public sealed record FontSpec(string Family, int Style, int Size)
{
    /// <summary>Plain style.</summary>
    public const int PLAIN = 0;
    /// <summary>Bold style.</summary>
    public const int BOLD = 1;
    /// <summary>Italic style.</summary>
    public const int ITALIC = 2;

    /// <summary>The default font (dialog, plain, 12).</summary>
    public static readonly FontSpec Default = new("Dialog", PLAIN, 12);

    /// <summary>Whether the font is bold.</summary>
    public bool IsBold => (Style & BOLD) != 0;

    /// <summary>Whether the font is italic.</summary>
    public bool IsItalic => (Style & ITALIC) != 0;

    /// <summary>The PostScript name (the family, as Java uses for logical fonts).</summary>
    public string GetPSName() => Family;

    /// <summary>The font name (family plus style hints, as Java's logical fonts report).</summary>
    public string GetName() => Family;

    /// <summary>
    /// Decodes a <c>family-STYLE-size</c> string (Java's <c>Font.decode</c>).
    /// </summary>
    public static FontSpec Decode(string? code)
    {
        if (string.IsNullOrEmpty(code) || code == ".")
        {
            return Default;
        }

        // fontfamilyname-style-pointsize
        var parts = code.Split('-');
        if (parts.Length < 3)
        {
            return Default;
        }

        var family = parts[0];
        var styleName = parts[1].ToUpperInvariant();
        var style = styleName switch
        {
            "BOLD" => BOLD,
            "ITALIC" => ITALIC,
            "BOLDITALIC" => BOLD + ITALIC,
            _ => PLAIN
        };
        var size = int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 12;
        return new FontSpec(family, style, size);
    }

    /// <summary>Encodes the font as <c>family-STYLE-size</c> (Java's <c>Font</c> string form).</summary>
    public string Encode()
    {
        var styleName = Style switch
        {
            PLAIN => "PLAIN",
            BOLD => "BOLD",
            ITALIC => "ITALIC",
            BOLD + ITALIC => "BOLDITALIC",
            _ => "PLAIN"
        };
        return Family + "-" + styleName + "-" + Size.ToString(CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public override string ToString() => "Font[" + Family + "," + Style + "," + Size + "]";
}
