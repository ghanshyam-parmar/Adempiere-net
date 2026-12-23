using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// Stand-in for <c>java.text.DecimalFormat</c>.
/// </summary>
/// <remarks>
/// ADempiere uses it as an opaque configured formatter: <c>applyPattern</c>, the digit/fraction limits and
/// <c>setParseIntegerOnly</c>. This port keeps those settings and formats with a .NET custom pattern built from them.
/// Java's grouping/decimal separators are taken from the locale; the port uses the language's
/// <see cref="CultureInfo"/>.
/// </remarks>
public sealed class DecimalFormat
{
    private string? pattern;

    /// <summary>Maximum number of integer digits (Java default 309).</summary>
    public int MaximumIntegerDigits { get; set; } = 309;

    /// <summary>Maximum number of fraction digits (Java default 3).</summary>
    public int MaximumFractionDigits { get; set; } = 3;

    /// <summary>Minimum number of fraction digits (Java default 0).</summary>
    public int MinimumFractionDigits { get; set; }

    /// <summary>Whether only the integer part is parsed.</summary>
    public bool ParseIntegerOnly { get; set; }

    /// <summary>The culture supplying separators.</summary>
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;

    /// <summary>The Java pattern, if one was applied.</summary>
    public string? Pattern => pattern;

    /// <summary>Applies a Java number pattern such as <c>#,##0.00</c>.</summary>
    public void ApplyPattern(string newPattern)
        => pattern = string.IsNullOrEmpty(newPattern) ? null : newPattern;

    /// <summary>Formats <paramref name="value"/>.</summary>
    public string Format(decimal value)
    {
        var netPattern = pattern is not null
            ? Translate(pattern)
            : BuildPattern();

        return value.ToString(netPattern, Culture);
    }

    /// <inheritdoc />
    public override string ToString() => pattern ?? BuildPattern();

    /// <summary>Builds a .NET pattern from the digit settings when no Java pattern was applied.</summary>
    private string BuildPattern()
    {
        var minimum = Math.Max(MinimumFractionDigits, 0);
        var maximum = Math.Max(MaximumFractionDigits, minimum);

        // .NET trims trailing zeros for '#', so encode the minimum with '0' and the rest with '#'.
        var fraction = new string('0', minimum) + new string('#', maximum - minimum);

        return fraction.Length > 0 ? "#,##0." + fraction : "#,##0";
    }

    /// <summary>Java and .NET number patterns agree on the characters ADempiere uses.</summary>
    private static string Translate(string javaPattern) => javaPattern;
}
