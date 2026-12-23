using System.Text;
using System.Text.RegularExpressions;

namespace Compiere.Cm;

/// <summary>
/// String utilities (replace, split, remove, checksum).
/// Port of <c>org.compiere.cm.StringUtil</c>.
/// </summary>
/// <remarks>
/// Java's mutable <c>StringBuffer</c> maps to <see cref="StringBuilder"/>. The original quirks are preserved, e.g.
/// <c>count</c> only counts occurrences that start after position 0.
/// </remarks>
public static class StringUtil
{
    /// <summary>Replaces all occurrences (case sensitive).</summary>
    public static StringBuilder Replace(StringBuilder original, string search, string replace)
        => DoReplace(original, search, replace, false, true);

    /// <summary>Replaces all occurrences (case sensitive).</summary>
    public static string Replace(string? original, string search, string replace)
        => DoReplace(new StringBuilder(original ?? ""), search, replace, false, true).ToString();

    /// <summary>Replaces all occurrences of a character.</summary>
    public static string Replace(string? original, char search, string replace)
        => DoReplace(new StringBuilder(original ?? ""), search, replace, true).ToString();

    /// <summary>Replaces occurrences with optional case-insensitivity.</summary>
    public static StringBuilder Replace(StringBuilder original, string search, string replace, bool ignoreCase, bool allOccurences)
        => DoReplace(original, search, replace, ignoreCase, allOccurences);

    /// <summary>Replaces occurrences with optional case-insensitivity.</summary>
    public static string Replace(string? original, string search, string replace, bool ignoreCase, bool allOccurences)
        => Replace(new StringBuilder(original ?? ""), search, replace, ignoreCase, allOccurences).ToString();

    /// <summary>Replaces only the first occurrence.</summary>
    public static StringBuilder ReplaceOne(StringBuilder original, string search, string replace)
    {
        var index = original.ToString().IndexOf(search, StringComparison.Ordinal);
        if (index >= 0)
        {
            original.Remove(index, search.Length).Insert(index, replace);
        }

        return original;
    }

    /// <summary>Replaces only the first occurrence.</summary>
    public static string ReplaceOne(string? original, string search, string replace)
        => ReplaceOne(new StringBuilder(original ?? ""), search, replace).ToString();

    /// <summary>Replaces a regular expression.</summary>
    public static StringBuilder ReplaceRegex(StringBuilder original, string regex, string replace, bool caseInsensitive)
        => new(Regex.Replace(original.ToString(), regex, replace,
            caseInsensitive ? RegexOptions.IgnoreCase : RegexOptions.None));

    /// <summary>Replaces a regular expression.</summary>
    public static string ReplaceRegex(string original, string regex, string replace, bool caseInsensitive)
        => ReplaceRegex(new StringBuilder(original), regex, replace, caseInsensitive).ToString();

    /// <summary>Core replacement.</summary>
    private static StringBuilder DoReplace(StringBuilder? original, string? alt, string? neu, bool ignoreCase,
        bool allOccurences)
    {
        original ??= new StringBuilder("");
        alt ??= "";
        neu ??= "";
        var altNeuDiff = neu.Length - alt.Length;
        if (neu.LastIndexOf(alt, StringComparison.Ordinal) >= altNeuDiff)
        {
            altNeuDiff = neu.LastIndexOf(alt, StringComparison.Ordinal) + 1;
        }

        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var position = original.ToString().IndexOf(alt, comparison);
        while (position >= 0)
        {
            original.Remove(position, alt.Length).Insert(position, neu);
            var searchFrom = position + altNeuDiff;
            if (!allOccurences || searchFrom < 0 || searchFrom > original.Length)
            {
                break;
            }

            position = original.ToString().IndexOf(alt, searchFrom, comparison);
        }

        return original;
    }

    /// <summary>Core character replacement.</summary>
    private static StringBuilder DoReplace(StringBuilder? original, char alt, string neu, bool allOccurences)
    {
        original ??= new StringBuilder("");
        var altNeuDiff = neu.Length - 1;
        if (neu.LastIndexOf(alt) >= altNeuDiff)
        {
            altNeuDiff = neu.LastIndexOf(alt) + 1;
        }

        var position = original.ToString().IndexOf(alt);
        while (position >= 0)
        {
            original.Remove(position, 1).Insert(position, neu);
            var searchFrom = position + altNeuDiff;
            if (!allOccurences || searchFrom < 0 || searchFrom > original.Length)
            {
                break;
            }

            position = original.ToString().IndexOf(alt, searchFrom);
        }

        return original;
    }

    /// <summary>Splits the text on a separator.</summary>
    public static string[] Split(string searchIn, string splitter)
    {
        var results = new string[Count(searchIn, splitter) + 1];
        var position = 0;
        var i = 0;
        while (searchIn.IndexOf(splitter, position, StringComparison.Ordinal) >= 0)
        {
            var found = searchIn.IndexOf(splitter, position, StringComparison.Ordinal);
            var end = searchIn.IndexOf(splitter, position + 2, StringComparison.Ordinal);
            if (end < 0)
            {
                end = searchIn.Length;
            }

            results[i] = searchIn[position..end];
            position = found + 1;
            i++;
        }

        results[^1] = searchIn[position..];
        return results;
    }

    /// <summary>Removes all occurrences, or <see langword="null"/> when nothing is removed.</summary>
    public static string? Remove(string? original, string? toBeRemoved, bool ignoreCase)
    {
        if (toBeRemoved is not null && toBeRemoved != "")
        {
            return Replace(original, toBeRemoved, "", ignoreCase, true);
        }

        return null;
    }

    /// <summary>The first word of the text.</summary>
    public static string GetNextWord(string? tempStr)
    {
        tempStr ??= "";
        var index = tempStr.IndexOf(' ', StringComparison.Ordinal);
        return index >= 0 ? tempStr[..index] : tempStr;
    }

    /// <summary>Removes punctuation and collapses whitespace.</summary>
    public static string? RemoveSpecialChar(string? tempStr)
    {
        if (tempStr is not null)
        {
            foreach (var c in new[] { ",", ".", "!", "?", "'", ":", "(", ")", "+", "-", ">", "<", "/" })
            {
                tempStr = Replace(tempStr, c, "", true, true);
            }

            while (tempStr.IndexOf("  ", StringComparison.Ordinal) > 0)
            {
                tempStr = Replace(tempStr, "  ", " ", true, true);
            }

            tempStr = Replace(tempStr, "\t", " ", true, true);
        }

        return tempStr;
    }

    /// <summary>Counts the occurrences of <paramref name="find"/>.</summary>
    public static int Count(string orig, string find)
    {
        var retVal = 0;
        var pos = 0;
        while (orig.IndexOf(find, pos, StringComparison.Ordinal) > 0)
        {
            pos = orig.IndexOf(find, pos, StringComparison.Ordinal) + 1;
            retVal++;
        }

        return retVal;
    }

    /// <summary>Adler-32 checksum of the text.</summary>
    public static string Crc(string tempStr)
    {
        var bytes = Encoding.UTF8.GetBytes(tempStr);
        uint a = 1, b = 0;
        const uint mod = 65521;
        foreach (var value in bytes)
        {
            a = (a + value) % mod;
            b = (b + a) % mod;
        }

        return ((b << 16) | a).ToString();
    }
}
