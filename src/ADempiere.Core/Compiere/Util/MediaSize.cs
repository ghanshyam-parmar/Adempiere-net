namespace Compiere.Util;

/// <summary>
/// Stand-in for <c>javax.print.attribute.standard.MediaSize</c>.
/// </summary>
/// <remarks>
/// Java's type is a print attribute carrying a category and a unit. ADempiere only uses the two constants below
/// (as the default page size on a <see cref="Language"/>), so the port models the name and dimensions in points and
/// keeps Java's nested <c>ISO</c>/<c>NA</c> shape.
/// </remarks>
public sealed class MediaSize
{
    private MediaSize(string name, double widthPoints, double heightPoints)
    {
        Name = name;
        WidthPoints = widthPoints;
        HeightPoints = heightPoints;
    }

    /// <summary>Media name, e.g. <c>iso-a4</c>.</summary>
    public string Name { get; }

    /// <summary>Width in 1/72 inch.</summary>
    public double WidthPoints { get; }

    /// <summary>Height in 1/72 inch.</summary>
    public double HeightPoints { get; }

    /// <summary>ISO sizes (Java's <c>MediaSize.ISO</c>).</summary>
    public static class ISO
    {
        /// <summary>ISO A4, 210 × 297 mm.</summary>
        public static readonly MediaSize A4 = new("iso-a4", 595, 842);
    }

    /// <summary>North American sizes (Java's <c>MediaSize.NA</c>).</summary>
    public static class NA
    {
        /// <summary>US Letter, 8.5 × 11 in.</summary>
        public static readonly MediaSize LETTER = new("na-letter", 612, 792);
    }

    /// <inheritdoc />
    public override string ToString() => Name;
}
