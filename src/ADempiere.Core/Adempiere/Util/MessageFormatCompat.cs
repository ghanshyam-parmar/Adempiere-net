using System.Globalization;
using System.Text.RegularExpressions;

namespace Adempiere.Util;

/// <summary>
/// Minimal stand-in for <c>java.text.MessageFormat</c>.
/// Supports <c>{n}</c>, <c>{n,type}</c> and <c>{n,type,style}</c> placeholders as well as the
/// <c>''</c> escape for a literal quote.
/// </summary>
/// <remarks>
/// Deviation from Java: the format type/style of a placeholder is dropped and the argument is formatted with its
/// own <see cref="IFormattable"/> implementation, so <c>{0,number,#,##0.00}</c> renders the raw value rather than
/// applying the pattern. Literal text quoted with single quotes is not protected from substitution.
/// </remarks>
public static class MessageFormatCompat
{
    private static readonly Regex Placeholder = new(@"\{(\d+)(?:,[^{}]*)?\}", RegexOptions.Compiled);

    /// <summary>Formats <paramref name="pattern"/> with <paramref name="arguments"/>.</summary>
    public static string Format(string pattern, params object?[] arguments)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        if (arguments is null || arguments.Length == 0)
        {
            return pattern;
        }

        var composite = Placeholder.Replace(
            pattern.Replace("''", "'", StringComparison.Ordinal),
            match => "{" + match.Groups[1].Value + "}");

        return string.Format(CultureInfo.CurrentCulture, composite, arguments);
    }
}
