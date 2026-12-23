using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Documented platform shim for <c>java.util.Properties</c>: a string key/value table that can be read from and written to
/// the line-oriented text file format Java defines for it (the format the ADempiere installer writes
/// <c>AdempiereEnv.properties</c> in).
/// </summary>
/// <remarks>
/// <para>
/// No BCL type reproduces the <c>java.util.Properties</c> file format. <see cref="Dictionary{TKey,TValue}"/> stores the
/// values, but it knows nothing about <c>key=value</c>/<c>key:value</c> lines, <c>#</c>/<c>!</c> comments, backslash
/// continuations or the Java escape sequences (<c>\\</c>, <c>\t</c>, <c>\n</c>, <c>\r</c>, <c>\f</c>, <c>\uXXXX</c>,
/// <c>\:</c>, <c>\=</c>, <c>\#</c>, <c>\!</c>, <c>\ </c>). This class is therefore the documented port of that format, so
/// the installer can produce and consume files that the Java tools read and write unchanged.
/// </para>
/// <para><b>Exact Java behaviour reproduced:</b></para>
/// <list type="bullet">
/// <item><c>load</c>: natural lines are read the way Java's internal <c>LineReader</c> reads them - leading blanks
/// (<c>' '</c>, <c>'\t'</c>, <c>'\f'</c>) are ignored, blank lines are skipped, a line whose first non-blank character is
/// <c>'#'</c> or <c>'!'</c> is a comment and is skipped, and a natural line ending in an <b>odd</b> number of backslashes
/// continues on the next natural line (one backslash is removed and the next line's leading blanks are ignored).</item>
/// <item><c>load</c> key/value split: the key ends at the first unescaped <c>'='</c>/<c>':'</c>/blank; after the key,
/// separators and blanks are skipped; a value may therefore itself contain <c>'='</c>/<c>':'</c>. A line without a
/// separator has the whole line as key and <c>""</c> as value (the key is put with the empty value, as Java does).</item>
/// <item><c>load</c> escapes: <c>\\</c>, <c>\t</c>, <c>\r</c>, <c>\n</c>, <c>\f</c>, <c>\uXXXX</c> (exactly four hex
/// digits) and "backslash + any other character means that character" (so <c>\:</c>, <c>\=</c>, <c>\#</c> and
/// <c>\ </c> work). A malformed <c>\u</c> escape throws the port's <see cref="ArgumentException"/> where Java throws
/// <c>IllegalArgumentException("Malformed \uxxxx encoding.")</c>.</item>
/// <item><c>store</c>: the comment block is written with a <c>'#'</c> at the start of every line (and non-Latin-1
/// comment characters escaped as <c>\uXXXX</c>), followed by a <c>'#'</c> date line; then one <c>key=value</c> line per
/// entry. Keys escape blank as <c>\ </c> / space-leading, and <c>\\</c>, <c>\t</c>, <c>\n</c>, <c>\r</c>, <c>\f</c>,
/// <c>\=</c>, <c>\:</c>, <c>\#</c>, <c>\!</c>; values escape the same characters except that only a leading blank is
/// escaped. With <c>escapeUnicode</c> every character outside <c>0x20..0x7E</c> becomes <c>\uXXXX</c> - that is the
/// escaping Java's <c>store(OutputStream, ...)</c> applies when it writes ISO-8859-1 bytes, and it is what keeps the
/// installer's file ASCII-clean.</item>
/// <item><c>setProperty</c> returns the previous value (Java's <c>Object</c>), <c>getProperty(key)</c> returns
/// <see langword="null"/> when absent, <c>getProperty(key, default)</c> returns the default, <c>get</c>/<c>put</c>/
/// <c>putAll</c>/<c>remove</c>/<c>clear</c>/<c>containsKey</c>/<c>size</c>/<c>keys</c>/<c>propertyNames</c> and
/// <c>toString</c> (<c>{key=value, ...}</c>) keep their Java contracts.</item>
/// </list>
/// <para><b>Documented deviations:</b></para>
/// <list type="bullet">
/// <item>The only overloads Java has for the defaults chain (<c>Properties(Properties defaults)</c>) and the
/// <c>list</c>/<c>stringPropertyNames</c>/<c>loadFromXML</c>/<c>storeToXML</c> members are not needed by the installer and
/// are not carried over. There is no defaults chain: <see cref="GetProperty(string)"/> looks only in this table.</item>
/// <item>The date comment line Java writes from <c>new Date().toString()</c> is written in ISO 8601 form here, because
/// <c>java.util.Date.toString()</c> is locale and time-zone dependent. The line is a comment and is ignored when the file
/// is read back.</item>
/// <item>Java's <c>Properties</c> extends the synchronized <c>Hashtable</c>; this shim is not synchronized. The installer
/// reads and writes the file on one thread, and the Java installer never relied on cross-thread mutation.</item>
/// <item>The insertion order of <see cref="Put"/> is the order <see cref="Store(TextWriter, string?)"/> writes; Java's
/// <c>Hashtable</c> iteration order is unspecified, so the produced file is only guaranteed to be a valid Java properties
/// file, not byte-identical to a particular JVM's hash order.</item>
/// </list>
/// </remarks>
public class Properties
{
    /// <summary>The property table (Java <c>Properties</c> extends <c>Hashtable</c>; the port uses a dictionary).</summary>
    private readonly Dictionary<string, string> m_map = new(StringComparer.Ordinal);

    /// <summary>The number of properties (Java <c>size()</c>).</summary>
    public int Count => m_map.Count;

    /// <summary>Whether the table is empty (Java <c>isEmpty()</c>).</summary>
    public bool IsEmpty => m_map.Count == 0;

    /// <summary>
    /// All keys (Java <c>keys()</c>). The returned collection is a live view of the table, as Java's enumeration is.
    /// </summary>
    public ICollection<string> Keys => m_map.Keys;

    /// <summary>
    /// All property names (Java <c>propertyNames()</c>); identical to <see cref="Keys"/> because this shim has no defaults
    /// chain.
    /// </summary>
    public ICollection<string> PropertyNames => m_map.Keys;

    /// <summary>Whether the key is present (Java <c>containsKey</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns><see langword="true"/> when the key is present.</returns>
    public bool ContainsKey(string key) => m_map.ContainsKey(key);

    /// <summary>Returns the value for a key, or <see langword="null"/> (Java <c>get</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public string? Get(string key) => m_map.TryGetValue(key, out var value) ? value : null;

    /// <summary>Stores a value (Java <c>put</c>; Java's <c>Hashtable.put</c> rejects a null value with a
    /// <c>NullPointerException</c>, which the port reports as <see cref="ArgumentNullException"/>).</summary>
    /// <param name="key">the key.</param>
    /// <param name="value">the value; must not be <see langword="null"/>.</param>
    public void Put(string key, string value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);
        m_map[key] = value;
    }

    /// <summary>Copies every entry of another table into this one, overwriting equal keys (Java <c>putAll</c>).</summary>
    /// <param name="other">the source table.</param>
    public void PutAll(Properties other)
    {
        ArgumentNullException.ThrowIfNull(other);
        foreach (var (key, value) in other.m_map)
        {
            m_map[key] = value;
        }
    }

    /// <summary>Removes a key, returning its old value or <see langword="null"/> (Java <c>remove</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the removed value, or <see langword="null"/>.</returns>
    public string? Remove(string key)
    {
        if (!m_map.Remove(key, out var value))
        {
            return null;
        }

        return value;
    }

    /// <summary>Removes every entry (Java <c>clear</c>).</summary>
    public void Clear() => m_map.Clear();

    /// <summary>Stores a value, returning the previous value or <see langword="null"/> (Java <c>setProperty</c>).</summary>
    /// <param name="key">the key.</param>
    /// <param name="value">the value; must not be <see langword="null"/> (Java's <c>setProperty</c> calls <c>put</c>).</param>
    /// <returns>the previous value, or <see langword="null"/>.</returns>
    public string? SetProperty(string key, string value)
    {
        var old = Get(key);
        Put(key, value);
        return old;
    }

    /// <summary>Returns the value for a key, or <see langword="null"/> when absent (Java <c>getProperty</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public string? GetProperty(string key) => Get(key);

    /// <summary>Returns the value for a key, or the supplied default when absent (Java <c>getProperty(key, default)</c>).</summary>
    /// <param name="key">the key.</param>
    /// <param name="defaultValue">the value to return when the key is absent; Java returns this value unchanged, so a
    /// <see langword="null"/> default yields <see langword="null"/>.</param>
    /// <returns>the value or <paramref name="defaultValue"/>.</returns>
    public string? GetProperty(string key, string? defaultValue)
        => m_map.TryGetValue(key, out var value) ? value : defaultValue;

    /// <summary>
    /// Loads the properties from a file, reading it as ISO-8859-1 like Java's <c>load(InputStream)</c> does (all non-ASCII
    /// characters must be <c>\uXXXX</c>-escaped in the file).
    /// </summary>
    /// <param name="fileName">the file to read.</param>
    /// <exception cref="IOException">the file cannot be read.</exception>
    /// <exception cref="ArgumentException">a <c>\u</c> escape is malformed.</exception>
    public void Load(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        using var stream = File.OpenRead(fileName);
        using var reader = new StreamReader(stream, Encoding.Latin1);
        Load(reader);
    }

    /// <summary>
    /// Loads the properties from a text reader, appending to the existing entries (Java <c>load(Reader)</c>).
    /// </summary>
    /// <param name="reader">the source of the property text.</param>
    /// <exception cref="ArgumentException">a <c>\u</c> escape is malformed.</exception>
    public void Load(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        string? line;
        while ((line = ReadLogicalLine(reader)) is not null)
        {
            ParseLine(line);
        }
    }

    /// <summary>
    /// Writes the properties in the Java properties format (Java <c>store(Writer, comments)</c>): the comment block, a
    /// date comment line, then one <c>key=value</c> line per entry, with characters outside ASCII written literally.
    /// </summary>
    /// <param name="writer">the destination writer; it is not disposed.</param>
    /// <param name="comments">the file comment, or <see langword="null"/> for no comment block.</param>
    public void Store(TextWriter writer, string? comments) => Store(writer, comments, escapeUnicode: false);

    /// <summary>
    /// Writes the properties in the Java properties format, optionally escaping every non-ASCII character as
    /// <c>\uXXXX</c>. Java's <c>store(OutputStream, comments)</c> writes ISO-8859-1 and therefore always escapes; its
    /// <c>store(Writer, comments)</c> does not - the boolean selects that behaviour.
    /// </summary>
    /// <param name="writer">the destination writer; it is not disposed.</param>
    /// <param name="comments">the file comment, or <see langword="null"/> for no comment block.</param>
    /// <param name="escapeUnicode"><see langword="true"/> to escape every character outside <c>0x20..0x7E</c>.</param>
    public void Store(TextWriter writer, string? comments, bool escapeUnicode)
    {
        ArgumentNullException.ThrowIfNull(writer);

        if (comments is not null)
        {
            WriteComments(writer, comments);
        }

        //	Java: bw.write("#" + new Date().toString()); bw.newLine(); - the port writes an ISO 8601 timestamp
        //	because java.util.Date.toString() is locale/time-zone dependent (documented in the type remarks).
        writer.Write('#');
        writer.Write(DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));
        writer.WriteLine();

        foreach (var (key, value) in m_map)
        {
            writer.Write(SaveConvert(key, escapeSpace: true, escapeUnicode));
            writer.Write('=');
            writer.Write(SaveConvert(value, escapeSpace: false, escapeUnicode));
            writer.WriteLine();
        }
    }

    /// <summary>Returns the Java <c>Hashtable.toString()</c> form, <c>{key=value, key2=value2}</c>.</summary>
    /// <returns>the table as text.</returns>
    public override string ToString()
    {
        if (m_map.Count == 0)
        {
            return "{}";
        }

        var builder = new StringBuilder();
        builder.Append('{');
        var first = true;
        foreach (var (key, value) in m_map)
        {
            if (!first)
            {
                builder.Append(", ");
            }

            builder.Append(key).Append('=').Append(value);
            first = false;
        }

        return builder.Append('}').ToString();
    }

    /// <summary>
    /// Reads one logical line the way Java's internal <c>LineReader</c> does: skips blank and comment lines, strips the
    /// leading blanks and joins backslash-continued natural lines.
    /// </summary>
    /// <param name="reader">the source.</param>
    /// <returns>the logical line, or <see langword="null"/> at end of input.</returns>
    private static string? ReadLogicalLine(TextReader reader)
    {
        while (true)
        {
            var natural = reader.ReadLine();
            if (natural is null)
            {
                return null;
            }

            var offset = 0;
            while (offset < natural.Length && IsBlank(natural[offset]))
            {
                offset++;
            }

            //	Java's LineReader resets on an empty line and skips a line whose first non-blank character is
            //	'#' or '!'.
            if (offset >= natural.Length || natural[offset] == '#' || natural[offset] == '!')
            {
                continue;
            }

            var builder = new StringBuilder(natural.Length);
            builder.Append(natural, offset, natural.Length - offset);

            //	A natural line ends in an odd number of backslashes -> continuation: drop one backslash and append the
            //	next natural line without its leading blanks.
            while (EndsWithOddBackslashes(builder))
            {
                builder.Length--;
                var next = reader.ReadLine();
                if (next is null)
                {
                    break;
                }

                var nextOffset = 0;
                while (nextOffset < next.Length && IsBlank(next[nextOffset]))
                {
                    nextOffset++;
                }

                builder.Append(next, nextOffset, next.Length - nextOffset);
            }

            return builder.ToString();
        }
    }

    /// <summary>Whether a natural line ends in an odd number of backslashes (continuation marker).</summary>
    /// <param name="builder">the logical line being built.</param>
    /// <returns><see langword="true"/> when the line continues.</returns>
    private static bool EndsWithOddBackslashes(StringBuilder builder)
    {
        var count = 0;
        for (var i = builder.Length - 1; i >= 0 && builder[i] == '\\'; i--)
        {
            count++;
        }

        return (count & 1) == 1;
    }

    /// <summary>Whether a character is one of Java's property-file blanks (<c>' '</c>, <c>'\t'</c>, <c>'\f'</c>).</summary>
    /// <param name="value">the character.</param>
    /// <returns><see langword="true"/> for a blank.</returns>
    private static bool IsBlank(char value) => value is ' ' or '\t' or '\f';

    /// <summary>
    /// Splits and unescapes one logical line and stores the entry, exactly as Java's <c>Properties.load0</c> does.
    /// </summary>
    /// <param name="line">the logical line.</param>
    private void ParseLine(string line)
    {
        var limit = line.Length;
        var keyLen = 0;
        var valueStart = limit;
        var hasSep = false;
        var precedingBackslash = false;

        while (keyLen < limit)
        {
            var c = line[keyLen];
            if ((c == '=' || c == ':') && !precedingBackslash)
            {
                valueStart = keyLen + 1;
                hasSep = true;
                break;
            }

            if (IsBlank(c) && !precedingBackslash)
            {
                valueStart = keyLen + 1;
                break;
            }

            precedingBackslash = c == '\\' ? !precedingBackslash : false;
            keyLen++;
        }

        while (valueStart < limit)
        {
            var c = line[valueStart];
            if (!IsBlank(c))
            {
                if (!hasSep && (c == '=' || c == ':'))
                {
                    hasSep = true;
                }
                else
                {
                    break;
                }
            }

            valueStart++;
        }

        var key = LoadConvert(line, 0, keyLen);
        var value = LoadConvert(line, valueStart, limit);
        Put(key, value);
    }

    /// <summary>
    /// Undoes the Java escape sequences of a substring (Java's <c>loadConvert</c>): <c>\t</c>, <c>\r</c>, <c>\n</c>,
    /// <c>\f</c>, <c>\uXXXX</c>, and "backslash + character" for every other character.
    /// </summary>
    /// <param name="value">the line being unescaped.</param>
    /// <param name="offset">first character of the substring.</param>
    /// <param name="end">one past the last character of the substring.</param>
    /// <returns>the unescaped text.</returns>
    /// <exception cref="ArgumentException">a <c>\u</c> escape is malformed.</exception>
    private static string LoadConvert(string value, int offset, int end)
    {
        var builder = new StringBuilder(end - offset);
        while (offset < end)
        {
            var c = value[offset++];
            if (c != '\\')
            {
                builder.Append(c);
                continue;
            }

            if (offset >= end)
            {
                //	Java would read past the logical line (ArrayIndexOutOfBoundsException); the port reports the same
                //	malformed escape as the named Java error.
                throw new ArgumentException("Malformed \\uxxxx encoding.", nameof(value));
            }

            c = value[offset++];
            if (c == 'u')
            {
                var code = 0;
                for (var i = 0; i < 4; i++)
                {
                    if (offset >= end)
                    {
                        throw new ArgumentException("Malformed \\uxxxx encoding.", nameof(value));
                    }

                    var digit = value[offset++];
                    code = digit switch
                    {
                        >= '0' and <= '9' => (code << 4) + (digit - '0'),
                        >= 'a' and <= 'f' => (code << 4) + (digit - 'a') + 10,
                        >= 'A' and <= 'F' => (code << 4) + (digit - 'A') + 10,
                        _ => throw new ArgumentException("Malformed \\uxxxx encoding.", nameof(value)),
                    };
                }

                builder.Append((char)code);
                continue;
            }

            builder.Append(c switch
            {
                't' => '\t',
                'r' => '\r',
                'n' => '\n',
                'f' => '\f',
                _ => c,
            });
        }

        return builder.ToString();
    }

    /// <summary>
    /// Escapes one key or value for output (Java's <c>saveConvert</c>).
    /// </summary>
    /// <param name="value">the text to escape.</param>
    /// <param name="escapeSpace">whether every blank is escaped (keys) or only a leading one (values).</param>
    /// <param name="escapeUnicode">whether characters outside <c>0x20..0x7E</c> become <c>\uXXXX</c>.</param>
    /// <returns>the escaped text.</returns>
    private static string SaveConvert(string value, bool escapeSpace, bool escapeUnicode)
    {
        var builder = new StringBuilder(value.Length * 2);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];

            //	Java handles the common case (ASCII outside the special characters) first.
            if (c > 61 && c < 127)
            {
                if (c == '\\')
                {
                    builder.Append('\\').Append('\\');
                    continue;
                }

                builder.Append(c);
                continue;
            }

            switch (c)
            {
                case ' ':
                    if (i == 0 || escapeSpace)
                    {
                        builder.Append('\\');
                    }

                    builder.Append(' ');
                    break;
                case '\t':
                    builder.Append('\\').Append('t');
                    break;
                case '\n':
                    builder.Append('\\').Append('n');
                    break;
                case '\r':
                    builder.Append('\\').Append('r');
                    break;
                case '\f':
                    builder.Append('\\').Append('f');
                    break;
                case '=':
                case ':':
                case '#':
                case '!':
                    builder.Append('\\').Append(c);
                    break;
                default:
                    if ((c < 0x0020 || c > 0x007E) && escapeUnicode)
                    {
                        builder.Append('\\').Append('u')
                            .Append(ToHexDigit((c >> 12) & 0x0F))
                            .Append(ToHexDigit((c >> 8) & 0x0F))
                            .Append(ToHexDigit((c >> 4) & 0x0F))
                            .Append(ToHexDigit(c & 0x0F));
                    }
                    else
                    {
                        builder.Append(c);
                    }

                    break;
            }
        }

        return builder.ToString();
    }

    /// <summary>Writes a comment block, prefixing every line with <c>'#'</c> (Java's <c>writeComments</c>).</summary>
    /// <param name="writer">the destination writer.</param>
    /// <param name="comments">the comment text.</param>
    private static void WriteComments(TextWriter writer, string comments)
    {
        writer.Write('#');
        var current = 0;
        var last = 0;
        while (current < comments.Length)
        {
            var c = comments[current];
            if (c > '\u00ff' || c == '\n' || c == '\r')
            {
                if (last != current)
                {
                    //	Note: TextWriter has no Write(string, int, int) overload (only Write(char[], int, int)); passing
                    //	the bounds to the string overload would resolve to Write(string, object, object) - the format
                    //	string overload - and write the whole comment. Substring is explicit and safe.
                    writer.Write(comments.Substring(last, current - last));
                }

                if (c > '\u00ff')
                {
                    writer.Write('\\');
                    writer.Write('u');
                    writer.Write(ToHexDigit((c >> 12) & 0x0F));
                    writer.Write(ToHexDigit((c >> 8) & 0x0F));
                    writer.Write(ToHexDigit((c >> 4) & 0x0F));
                    writer.Write(ToHexDigit(c & 0x0F));
                }
                else
                {
                    writer.WriteLine();
                    if (c == '\r' && current != comments.Length - 1 && comments[current + 1] == '\n')
                    {
                        current++;
                    }

                    if (current == comments.Length - 1
                        || (comments[current + 1] != '#' && comments[current + 1] != '!'))
                    {
                        writer.Write('#');
                    }
                }

                last = current + 1;
            }

            current++;
        }

        if (last != current)
        {
            writer.Write(comments.Substring(last, current - last));
        }

        writer.WriteLine();
    }

    /// <summary>Returns the upper-case hexadecimal digit for a 4-bit value (Java's <c>toHex</c>).</summary>
    /// <param name="value">a value in <c>0..15</c>.</param>
    /// <returns>the hexadecimal character.</returns>
    private static char ToHexDigit(int value) => "0123456789ABCDEF"[value & 0x0F];
}
