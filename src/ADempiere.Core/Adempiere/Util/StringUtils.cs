using System.Text;

namespace Adempiere.Util;

/// <summary>
/// String helpers used across ADempiere.
/// Port of <c>org.adempiere.util.StringUtils</c>.
/// </summary>
public static class StringUtils
{
    /// <summary>Maximum repeat count for the single-character padding shortcut.</summary>
    private const int PadLimit = 8192;

    /// <summary>The empty string.</summary>
    public const string Empty = "";

    /// <summary>Truncates <paramref name="str"/> to <paramref name="length"/> characters.</summary>
    /// <returns><see langword="null"/> when <paramref name="str"/> is <see langword="null"/>.</returns>
    public static string? Trunc(string? str, int length)
    {
        if (str is null)
        {
            return null;
        }

        if (str.Length <= length)
        {
            return str;
        }

        return str[..length];
    }

    /// <summary>Repeats <paramref name="str"/> <paramref name="repeat"/> times.</summary>
    /// <returns><see langword="null"/> when <paramref name="str"/> is <see langword="null"/>.</returns>
    public static string? Repeat(string? str, int repeat)
    {
        if (str is null)
        {
            return null;
        }

        if (repeat <= 0)
        {
            return Empty;
        }

        var inputLength = str.Length;
        if (repeat == 1 || inputLength == 0)
        {
            return str;
        }

        if (inputLength == 1 && repeat <= PadLimit)
        {
            return Padding(repeat, str[0]);
        }

        var builder = new StringBuilder(inputLength * repeat);
        for (var i = 0; i < repeat; i++)
        {
            builder.Append(str);
        }

        return builder.ToString();
    }

    /// <summary>Returns a string consisting of <paramref name="padChar"/> repeated <paramref name="repeat"/> times.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
    private static string Padding(int repeat, char padChar)
    {
        if (repeat < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(repeat), repeat, "Cannot pad a negative amount");
        }

        return new string(padChar, repeat);
    }

    /// <summary>
    /// Turns <paramref name="name"/> into an identifier prefix: every character that is not a letter or digit is
    /// replaced by an underscore.
    /// </summary>
    public static string MakePrefix(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var prefix = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            prefix.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        }

        return prefix.ToString();
    }
}
