using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Minimal stand-in for <c>java.text.SimpleDateFormat</c>.
/// </summary>
/// <remarks>
/// Java's class is built on <c>Calendar</c> and carries a time zone and lenient-parsing state. This port keeps the
/// pattern, formatting and strict parsing only, because that is all ADempiere's <c>Language</c> uses. Pattern letters
/// are translated from Java to .NET where the letters differ (<c>a</c> → <c>tt</c>).
/// </remarks>
public sealed class SimpleDateFormat
{
    private string pattern;

    /// <summary>Creates a format for <paramref name="pattern"/>.</summary>
    public SimpleDateFormat(string pattern) => this.pattern = pattern ?? throw new ArgumentNullException(nameof(pattern));

    /// <summary>The Java-style pattern (Java's <c>toPattern()</c>).</summary>
    public string Pattern => pattern;

    /// <summary>Creates a format with <paramref name="pattern"/> (Java's <c>applyPattern</c>).</summary>
    public void ApplyPattern(string newPattern)
        => pattern = newPattern ?? throw new ArgumentNullException(nameof(newPattern));

    /// <summary>Returns the Java-style pattern (Java's <c>toPattern()</c>).</summary>
    public string ToPattern() => pattern;

    /// <summary>Formats <paramref name="value"/>.</summary>
    public string Format(DateTime value) => value.ToString(ToNetPattern(pattern), CultureInfo.InvariantCulture);

    /// <summary>Parses <paramref name="value"/>.</summary>
    public DateTime Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (DateTime.TryParseExact(
                value,
                ToNetPattern(pattern),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var result))
        {
            return result;
        }

        throw new FormatException($"Text '{value}' could not be parsed with pattern '{pattern}'.");
    }

    /// <inheritdoc />
    public override string ToString() => pattern;

    /// <summary>Translates the Java pattern letters that differ from .NET's.</summary>
    private static string ToNetPattern(string javaPattern)
    {
        var builder = new StringBuilder(javaPattern.Length + 2);
        var quoted = false;

        foreach (var ch in javaPattern)
        {
            if (ch == '\'')
            {
                quoted = !quoted;
                builder.Append(ch);
                continue;
            }

            if (quoted)
            {
                builder.Append(ch);
                continue;
            }

            switch (ch)
            {
                case 'a':
                    // Java AM/PM marker.
                    builder.Append("tt");
                    break;

                case 'S':
                    // Java milliseconds (S) and .NET fractional seconds (f) are equivalent for this port.
                    builder.Append('f');
                    break;

                case 'z':
                case 'Z':
                    // Time zone names; .NET uses zzz/zz.
                    builder.Append("zzz");
                    break;

                default:
                    builder.Append(ch);
                    break;
            }
        }

        return builder.ToString();
    }
}
