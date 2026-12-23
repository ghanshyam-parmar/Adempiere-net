using System.Collections;
using System.Text;
using Adempiere.Exceptions;

namespace Compiere.Util;

/// <summary>
/// General string and byte utilities.
/// Port of <c>org.compiere.util.Util</c>.
/// </summary>
/// <remarks>
/// Two members are not ported because they depend on the Java UI toolkit and have no meaning outside Swing:
/// <c>printActionInputMap(JComponent)</c> and <c>getIterator(AttributedString, Attribute[])</c>. The test
/// <c>main</c> is omitted as well. Everything else follows the Java implementation, including its quirks:
/// <list type="bullet">
/// <item><see cref="MaskHtml"/> falls through from the <c>'\n'</c> case, so masking a CR appends both
/// <c>&lt;br&gt;</c> and the original newline.</item>
/// <item><see cref="StripDigits"/> keeps every character that is not a digit, because Java's condition is
/// <c>isLetter(c) || !isDigit(c)</c>.</item>
/// <item><see cref="Assume"/> throws with the original <c>"Assumtion failure: "</c> spelling.</item>
/// </list>
/// </remarks>
public static class Util
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Util));

    /// <summary>Replaces every occurrence of <paramref name="oldPart"/>.</summary>
    public static string? Replace(string? value, string? oldPart, string? newPart)
    {
        if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(oldPart))
        {
            return value;
        }

        var oldPartLength = oldPart!.Length;
        var oldValue = value!;
        var retValue = new StringBuilder();
        var pos = oldValue.IndexOf(oldPart, StringComparison.Ordinal);
        while (pos != -1)
        {
            retValue.Append(oldValue[..pos]);
            if (!string.IsNullOrEmpty(newPart))
            {
                retValue.Append(newPart);
            }

            oldValue = oldValue[(pos + oldPartLength)..];
            pos = oldValue.IndexOf(oldPart, StringComparison.Ordinal);
        }

        retValue.Append(oldValue);
        return retValue.ToString();
    }

    /// <summary>Removes CR and LF characters.</summary>
    public static string RemoveCRLF(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var output = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            if (c is not ('\n' or '\r'))
            {
                output.Append(c);
            }
        }

        return output.ToString();
    }

    /// <summary>Returns the digits of <paramref name="text"/>, or <see langword="null"/>.</summary>
    public static string? GetDigits(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var builder = new StringBuilder();
        foreach (var c in text)
        {
            if (char.IsDigit(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    /// <summary>Returns <paramref name="text"/> without its digits, or <see langword="null"/>.</summary>
    public static string? StripDigits(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var output = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            // Java: isLetter(c) || !isDigit(c) — which keeps everything except digits.
            if (char.IsLetter(c) || !char.IsDigit(c))
            {
                output.Append(c);
            }
        }

        return output.ToString();
    }

    /// <summary>Collapses every run of whitespace into a single space.</summary>
    public static string CleanWhitespace(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var output = new StringBuilder(input.Length);
        var lastWasSpace = false;
        foreach (var c in input)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace)
                {
                    output.Append(' ');
                }

                lastWasSpace = true;
            }
            else
            {
                output.Append(c);
                lastWasSpace = false;
            }
        }

        return output.ToString();
    }

    /// <summary>Removes leading whitespace.</summary>
    public static string CleanBeginWhitespace(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var len = input.Length;
        var st = 0;
        while (st < len && input[st] <= ' ')
        {
            st++;
        }

        return st > 0 ? input[st..len] : input;
    }

    /// <summary>Left-pads <paramref name="value"/> with zeros to <paramref name="size"/> characters.</summary>
    public static string LpadZero(string? value, int size, string? description)
    {
        if (value is null)
        {
            throw new ArgumentException("value is null");
        }

        var valueFixed = value.Trim();

        if (valueFixed.Length > size)
        {
            throw new AdempiereException($"value='{valueFixed}' of '{description}' is bigger than {size} characters");
        }

        var s = "0000000000000000000" + valueFixed;
        return s[(s.Length - size)..];
    }

    /// <summary>Masks HTML content, leaving CR alone.</summary>
    public static string? MaskHtml(string? content) => MaskHtml(content, false);

    /// <summary>Masks HTML content, optionally turning CR into <c>&lt;br&gt;</c>.</summary>
    public static string? MaskHtml(string? content, bool maskCr)
    {
        if (content is null)
        {
            return null;
        }

        var output = new StringBuilder();
        foreach (var c in content)
        {
            switch (c)
            {
                case '<':
                    output.Append("&lt;");
                    break;
                case '>':
                    output.Append("&gt;");
                    break;
                case '&':
                    output.Append("&amp;");
                    break;
                case '"':
                    output.Append("&quot;");
                    break;
                case '\'':
                    output.Append("&#039;");
                    break;
                case '\n':
                    if (maskCr)
                    {
                        output.Append("<br>");
                    }

                    // Java falls through to default here, emitting the raw newline as well.
                    goto default;
                default:
                    if (c > 255)
                    {
                        output.Append("&#").Append((int)c).Append(';');
                    }
                    else
                    {
                        output.Append(c);
                    }

                    break;
            }
        }

        return output.ToString();
    }

    /// <summary>Counts occurrences of <paramref name="countChar"/>.</summary>
    public static int GetCount(string? str, char countChar)
    {
        if (string.IsNullOrEmpty(str))
        {
            return 0;
        }

        var counter = 0;
        foreach (var c in str!)
        {
            if (c == countChar)
            {
                counter++;
            }
        }

        return counter;
    }

    /// <summary>Returns whether <paramref name="str"/> is null or empty.</summary>
    public static bool IsEmpty(string? str) => IsEmpty(str, false);

    /// <summary>Returns whether <paramref name="str"/> is null or empty, optionally trimming whitespace.</summary>
    public static bool IsEmpty(string? str, bool trimWhitespaces)
    {
        if (str is null)
        {
            return true;
        }

        return trimWhitespaces ? str.Trim().Length == 0 : str.Length == 0;
    }

    /// <summary>Finds <paramref name="search"/>, ignoring content in parentheses and quoted text.</summary>
    public static int FindIndexOf(string? str, char search) => FindIndexOf(str, search, search);

    /// <summary>Finds either search character, ignoring parentheses and quoted text.</summary>
    public static int FindIndexOf(string? str, char search1, char search2)
    {
        if (str is null)
        {
            return -1;
        }

        var endIndex = -1;
        var parCount = 0;
        var ignoringText = false;
        var size = str.Length;
        while (++endIndex < size)
        {
            var c = str[endIndex];
            if (c == '\'')
            {
                ignoringText = !ignoringText;
            }
            else if (!ignoringText)
            {
                if (parCount == 0 && (c == search1 || c == search2))
                {
                    return endIndex;
                }
                else if (c == ')')
                {
                    parCount--;
                }
                else if (c == '(')
                {
                    parCount++;
                }
            }
        }

        return -1;
    }

    /// <summary>Finds <paramref name="search"/>, ignoring parentheses and quoted text.</summary>
    public static int FindIndexOf(string? str, string? search)
    {
        if (str is null || string.IsNullOrEmpty(search))
        {
            return -1;
        }

        var endIndex = -1;
        var parCount = 0;
        var ignoringText = false;
        var size = str.Length;
        while (++endIndex < size)
        {
            var c = str[endIndex];
            if (c == '\'')
            {
                ignoringText = !ignoringText;
            }
            else if (!ignoringText)
            {
                if (parCount == 0 && c == search![0])
                {
                    if (str[endIndex..].StartsWith(search, StringComparison.Ordinal))
                    {
                        return endIndex;
                    }
                }
                else if (c == ')')
                {
                    parCount--;
                }
                else if (c == '(')
                {
                    parCount++;
                }
            }
        }

        return -1;
    }

    /// <summary>Returns the hex representation of the low byte of <paramref name="b"/>.</summary>
    public static string ToHex(byte b)
    {
        const string HexDigits = "0123456789abcdef";
        return string.Concat(HexDigits[(b >> 4) & 0x0f], HexDigits[b & 0x0f]);
    }

    /// <summary>Returns the two-byte hex representation of <paramref name="c"/>.</summary>
    public static string ToHex(char c)
    {
        var hi = (byte)(c >> 8);
        var lo = (byte)(c & 0xff);
        return ToHex(hi) + ToHex(lo);
    }

    /// <summary>Capitalizes the first letter of every word and lowercases the rest.</summary>
    public static string? InitCap(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var capitalize = true;
        var data = input!.ToCharArray();
        for (var i = 0; i < data.Length; i++)
        {
            if (data[i] == ' ' || char.IsWhiteSpace(data[i]))
            {
                capitalize = true;
            }
            else if (capitalize)
            {
                data[i] = char.ToUpperInvariant(data[i]);
                capitalize = false;
            }
            else
            {
                data[i] = char.ToLowerInvariant(data[i]);
            }
        }

        return new string(data);
    }

    /// <summary>Prints a map's entries to the console.</summary>
    public static void Dump(IDictionary map)
    {
        ArgumentNullException.ThrowIfNull(map);

        Console.WriteLine("Dump Map - size=" + map.Count);
        foreach (DictionaryEntry entry in map)
        {
            Console.WriteLine(entry.Key + "=" + entry.Value);
        }
    }

    /// <summary>Returns whether every character is at most 255.</summary>
    public static bool Is8Bit(string? str)
    {
        if (string.IsNullOrEmpty(str))
        {
            return true;
        }

        foreach (var c in str!)
        {
            if (c > 255)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Removes the first <c>&amp;</c> shortcut marker when it does not precede a space.</summary>
    public static string? CleanAmp(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var pos = input!.IndexOf('&', StringComparison.Ordinal);
        if (pos == -1)
        {
            return input;
        }

        if (pos + 1 < input.Length && input[pos + 1] != ' ')
        {
            input = input[..pos] + input[(pos + 1)..];
        }

        return input;
    }

    /// <summary>Trims <paramref name="str"/> to at most <paramref name="length"/> characters.</summary>
    public static string? TrimLength(string? str, int length)
    {
        if (str is null)
        {
            return null;
        }

        if (length <= 0)
        {
            throw new ArgumentException("Trim length invalid: " + length);
        }

        return str.Length > length ? str[..length] : str;
    }

    /// <summary>Returns the size of <paramref name="str"/> in UTF-8 bytes.</summary>
    public static int Size(string? str)
    {
        if (str is null)
        {
            return 0;
        }

        return Encoding.UTF8.GetByteCount(str);
    }

    /// <summary>Trims <paramref name="str"/> to at most <paramref name="size"/> UTF-8 bytes.</summary>
    public static string? TrimSize(string? str, int size)
    {
        if (str is null)
        {
            return null;
        }

        if (size <= 0)
        {
            throw new ArgumentException("Trim size invalid: " + size);
        }

        var length = str.Length;
        if (length < size / 2)
        {
            return str;
        }

        try
        {
            var bytes = Encoding.UTF8.GetBytes(str);
            if (bytes.Length <= size)
            {
                return str;
            }

            // May cut the last character in half; UTF-8 decoding replaces the partial sequence.
            var result = new byte[size];
            Array.Copy(bytes, result, size);
            return Encoding.UTF8.GetString(result);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, str, ex);
        }

        return str;
    }

    /// <summary>Returns <paramref name="s"/> unchanged (Java 5 behaviour).</summary>
    public static string? StripDiacritics(string? s) => s;

    /// <summary>Throws <see cref="AdempiereException"/> when <paramref name="cond"/> is false.</summary>
    public static void Assume(bool cond, string? errMsg)
    {
        if (!cond)
        {
            throw new AdempiereException("Assumtion failure: " + errMsg);
        }
    }
}
