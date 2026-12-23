using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Time model that validates the input of an hour or minute field. Port of <c>org.compiere.grid.ed.MDocTime</c>
/// (<c>@see VDate</c> in Java).
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.text.PlainDocument</c> and overrides <c>insertString</c>/<c>remove</c>; Swing then
/// calls it for every keystroke, so the document, not the field, filters the input. A WinForms
/// <see cref="TextBox"/> owns its text buffer and exposes no document model — the ported
/// <see cref="Compiere.Swing.CTextField"/> records the same substitution for its Java <c>Document</c> — so this class cannot
/// be installed on a control. The complete filtering logic is kept as a helper that takes the current text and returns the
/// accepted result, which is the work <c>insertString</c> did; a caller attaches it to a field's key events.</para>
/// <para><b>Documented substitutions (the document-model gap):</b></para>
/// <list type="bullet">
/// <item><c>extends PlainDocument</c> → no base type. There is no document model in WinForms, so the class becomes a plain
/// validator/helper instead of a document. <see cref="InsertString"/> takes the current text explicitly and returns the
/// text Java's document would hold; <see cref="Remove"/> does the same for the deletion path.</item>
/// <item><c>insertString(int offset, String string, AttributeSet attr)</c> → <see cref="InsertString"/>(<c>currentText</c>,
/// <c>offset</c>, <c>text</c>, <c>out result</c>): the added <c>currentText</c> parameter is the document content Java read
/// from itself, the <c>AttributeSet</c> is accepted as unused (it only carried character attributes), and the
/// <see langword="bool"/> result tells the caller whether Java would have inserted (<see langword="true"/>) or returned
/// without inserting (<see langword="false"/>).</item>
/// <item><c>remove(int offset, int length)</c> → <see cref="Remove"/>(<c>currentText</c>, <c>offset</c>, <c>length</c>),
/// returning the text after the deletion.</item>
/// <item><c>getText()</c> (the private two-character padded view of the content, built from
/// <c>getContent().getString(0, length-1)</c>) → the private <see cref="GetText"/> helper. The Java document content ends
/// with the <c>CR</c> the Swing model appends; the port strips one trailing <c>'\r'</c> when the caller passes Java-style
/// text without it, and pads to two characters at the front exactly as Java does.</item>
/// <item><c>Integer.parseInt</c> → <see cref="int.Parse(string, IFormatProvider)"/>; Java's
/// <c>NumberFormatException</c>/<c>Exception</c> catch is kept as a catch of <see cref="FormatException"/> and
/// <see cref="OverflowException"/> (both leave the parsed value at 0, as Java's catch does).</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/> with <see cref="CLogger"/>.</item>
/// </list>
/// <para><b>Documented behaviours of the Java code that the helper reproduces:</b> only single-character insertions are
/// validated; an insertion past offset 2 is ignored; a non-digit is ignored; minutes are limited to 59, a 12-hour clock to
/// 12 and a 24-hour clock to 24 (a negative result is rejected too, although a digit can never produce one). Everything
/// else is inserted unchanged. Java's <c>cc[offset] = …</c> relied on the document's trailing <c>CR</c> for the
/// <c>offset == 2</c> case; the port grows the working array with spaces instead of throwing
/// <see cref="IndexOutOfRangeException"/>.</para>
/// </remarks>
public sealed class MDocTime
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 5359545674957190259L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MDocTime));

    /// <summary>Whether the field is the hour field (Java <c>m_isHour</c>).</summary>
    private readonly bool m_isHour;

    /// <summary>Whether the field uses the 12-hour format (Java <c>m_is12Hour</c>).</summary>
    private readonly bool m_is12Hour;

    /// <summary>Creates the model for an hour or minute field (Java <c>MDocTime(boolean, boolean)</c>).</summary>
    /// <param name="isHour">whether this is the hour field.</param>
    /// <param name="is12Hour">whether the hour field uses a 12-hour clock.</param>
    public MDocTime(bool isHour, bool is12Hour)
    {
        m_isHour = isHour;
        m_is12Hour = is12Hour;
    }

    /// <summary>Whether this models the hour field (Java <c>m_isHour</c>).</summary>
    public bool IsHour => m_isHour;

    /// <summary>Whether the hour field uses the 12-hour format (Java <c>m_is12Hour</c>).</summary>
    public bool Is12Hour => m_is12Hour;

    /// <summary>
    /// Validates an insertion and returns the resulting text (Java <c>insertString(int, String, AttributeSet)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the Java document content).</param>
    /// <param name="offset">the insertion offset.</param>
    /// <param name="text">the inserted string.</param>
    /// <param name="result">the resulting text when accepted; the unchanged text when rejected.</param>
    /// <returns><see langword="true"/> when the insertion is accepted (<c>super.insertString</c> in Java);
    /// <see langword="false"/> when Java's method returns without inserting.</returns>
    public bool InsertString(string? currentText, int offset, string? text, out string? result)
    {
        //	Java: manual entry. DBTextDataBinder.updateText sends stuff at once, so only single characters are checked.
        if (text is not null && text.Length == 1)
        {
            //	Ignore if too long (Java: if (offset > 2) return).
            if (offset > 2)
            {
                result = currentText;
                return false;
            }

            //	Is it a digit?
            if (!char.IsDigit(text[0]))
            {
                log.Config("No Digit=" + text);
                result = currentText;
                return false;
            }

            //	Resulting string (Java: char[] cc = getText().toCharArray(); cc[offset] = string.charAt(0)).
            var cc = GetText(currentText).ToCharArray();
            if (offset >= cc.Length)
            {
                //	Java's document kept a trailing CR that this offset used; the port grows the array with spaces.
                Array.Resize(ref cc, offset + 1);
                for (var slot = GetText(currentText).Length; slot < cc.Length; slot++)
                {
                    cc[slot] = ' ';
                }
            }

            cc[offset] = text[0];
            var candidate = new string(cc);

            var i = 0;
            try
            {
                i = int.Parse(candidate.Trim(), CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (e is FormatException or OverflowException)
            {
                //	Java: catch (Exception e) { log.log(Level.SEVERE, e.toString()); }
                log.Log(LogLevel.Severe, e.ToString());
            }

            if (i < 0)
            {
                log.Config("Invalid value: " + i);
                result = currentText;
                return false;
            }

            //	Minutes
            if (!m_isHour && i > 59)
            {
                log.Config("Invalid minute value: " + i);
                result = currentText;
                return false;
            }

            //	Hour
            if (m_isHour && m_is12Hour && i > 12)
            {
                log.Config("Invalid 12 hour value: " + i);
                result = currentText;
                return false;
            }

            if (m_isHour && !m_is12Hour && i > 24)
            {
                log.Config("Invalid 24 hour value: " + i);
                result = currentText;
                return false;
            }

            //	Java's commented-out super.remove(offset, 1) (replace current position) is not part of the port either.
        }

        //	Set new character (Java: super.insertString(offset, string, attr)).
        result = InsertText(currentText, offset, text);
        return true;
    }

    /// <summary>
    /// Applies a deletion and returns the resulting text (Java <c>remove(int, int)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the Java document content).</param>
    /// <param name="offset">the deletion offset.</param>
    /// <param name="length">the number of characters to delete.</param>
    /// <returns>the text after the deletion.</returns>
    /// <remarks>
    /// Java's body only delegates to <c>super.remove(offset, length)</c>, which throws <c>BadLocationException</c> for an
    /// out-of-range offset/length. A WinForms text box cannot request an out-of-range deletion, so the port clamps both
    /// values to the text instead of throwing — the documented counterpart of the exception.
    /// </remarks>
    public string Remove(string? currentText, int offset, int length)
    {
        var source = currentText ?? string.Empty;
        var position = Math.Clamp(offset, 0, source.Length);
        var count = Math.Clamp(length, 0, source.Length - position);
        return count == 0 ? source : source.Remove(position, count);
    }

    /// <summary>
    /// The full text, always at least two characters wide and front-padded with spaces, as Java's private
    /// <c>getText()</c> builds it from the document content.
    /// </summary>
    /// <param name="currentText">the current field text.</param>
    /// <returns>the padded two-character (or longer) view.</returns>
    private static string GetText(string? currentText)
    {
        var source = currentText ?? string.Empty;

        //	Java reads the content minus its trailing CR: getContent().getString(0, getContent().length()-1).
        if (source.EndsWith('\r'))
        {
            source = source[..^1];
        }

        var sb = new StringBuilder(source);

        //	Java pads at the front: while (sb.length() < 2) sb.insert(0, ' ');
        while (sb.Length < 2)
        {
            _ = sb.Insert(0, ' ');
        }

        return sb.ToString();
    }

    /// <summary>
    /// Inserts text at an offset, the work Java's <c>super.insertString(offset, string, attr)</c> did.
    /// </summary>
    /// <param name="currentText">the current text.</param>
    /// <param name="offset">the offset.</param>
    /// <param name="text">the text to insert.</param>
    /// <returns>the resulting text.</returns>
    private static string InsertText(string? currentText, int offset, string? text)
    {
        var source = currentText ?? string.Empty;
        if (text is null || text.Length == 0)
        {
            return source;
        }

        var position = Math.Clamp(offset, 0, source.Length);
        return source[..position] + text + source[position..];
    }
}
