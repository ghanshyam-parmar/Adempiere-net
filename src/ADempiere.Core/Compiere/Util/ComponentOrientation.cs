using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// Stand-in for <c>java.awt.ComponentOrientation</c>.
/// </summary>
/// <remarks>
/// ADempiere uses only <c>getOrientation(locale).isLeftToRight()</c>. The Java implementation derives the direction
/// from the locale, treating <c>ar</c>, <c>fa</c>, <c>iw</c>/<c>he</c> and <c>ur</c> as right-to-left; the port uses
/// the same rule and its own <see cref="CultureInfo"/>-based equivalent.
/// </remarks>
public sealed class ComponentOrientation
{
    private static readonly ComponentOrientation LeftToRightOrientation = new(true);
    private static readonly ComponentOrientation RightToLeftOrientation = new(false);

    private static readonly HashSet<string> RightToLeftLanguages =
        new(StringComparer.OrdinalIgnoreCase) { "ar", "fa", "iw", "he", "ur" };

    private ComponentOrientation(bool leftToRight) => IsLeftToRightOrientation = leftToRight;

    /// <summary>Whether the orientation is left-to-right (Java's <c>isLeftToRight()</c>).</summary>
    public bool IsLeftToRightOrientation { get; }

    /// <summary>Returns the orientation for <paramref name="culture"/>.</summary>
    public static ComponentOrientation GetOrientation(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        return RightToLeftLanguages.Contains(culture.TwoLetterISOLanguageName)
            ? RightToLeftOrientation
            : LeftToRightOrientation;
    }
}
