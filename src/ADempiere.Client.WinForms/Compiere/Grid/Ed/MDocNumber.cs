using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Number document model: locale-independent editing of numbers, which removes the thousands separators while typing and
/// treats <c>.</c>/<c>,</c> as the decimal separator; the final formatting is done in <see cref="VNumber.SetValue"/>.
/// Port of <c>org.compiere.grid.ed.MDocNumber</c> (<c>@see VNumber</c> in Java).
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.text.PlainDocument</c> and overrides <c>insertString</c>/<c>remove</c>; Swing calls
/// those for every keystroke, so the document — not the field — is what filters the input. A WinForms
/// <see cref="TextBox"/> owns its text buffer and exposes no document model (the same substitution the ported
/// <see cref="CTextField"/> and <see cref="MDocTime"/> record), so this class cannot be installed on a control as a
/// document. The complete filtering/validation algorithm is kept as a helper that takes the current text and returns the
/// text Java's document would hold, which is exactly the work <c>insertString</c>/<c>remove</c> did; a caller attaches it to
/// the field's <see cref="Control.KeyPress"/> (characters, <see cref="InsertString"/>) and
/// <see cref="Control.KeyDown"/> (<c>Back</c>/<c>Delete</c>, <see cref="Remove"/>) handlers.</para>
/// <para><b>Documented substitutions (the document-model gap):</b></para>
/// <list type="bullet">
/// <item><c>extends PlainDocument</c> → no base type. There is no document model in WinForms, so the class becomes a
/// validator/helper instead of a document and does <b>not</b> declare a fake document type.</item>
/// <item><c>insertString(int offset, String string, AttributeSet attr)</c> → <see cref="InsertString"/>(<c>currentText</c>,
/// <c>offset</c>, <c>text</c>, <c>out result</c>, <c>out caretPosition</c>): <c>currentText</c> is the document content
/// Java read from itself (the port's field text), the <c>AttributeSet</c> is dropped (it only carried character
/// attributes), <c>result</c> is the text the document/field holds afterwards, and <c>caretPosition</c> is the position
/// Java pushed into the component with <c>m_tc.setCaretPosition(...)</c> or <b>-1</b> when Java left the caret alone.</item>
/// <item><c>remove(int offset, int length)</c> → <see cref="Remove"/>(<c>currentText</c>, <c>offset</c>, <c>length</c>,
/// <c>out result</c>, <c>out caretPosition</c>), the same two results for the deletion path.</item>
/// <item><c>super.insertString</c>/<c>super.remove</c> (the <c>PlainDocument</c> operations) become the private
/// <see cref="InsertText"/>/<see cref="RemoveText"/> helpers, which clamp the offset/length the way a text box's buffer
/// cannot receive an out-of-range edit (Java's <c>BadLocationException</c> path therefore cannot occur).</item>
/// <item><c>getText()</c> (the private view of the content, read with <c>getContent().getString(0, length-1)</c>) → the
/// value is the caller's <c>currentText</c>: Java's content ends with the <c>CR</c> the Swing model appends and its private
/// <c>getText</c> strips that last character, while a <see cref="TextBox"/>'s text has no such terminator.</item>
/// <item><c>JTextComponent</c> → <see cref="TextBox"/> (the ported <see cref="CTextField"/> derives from it). Java's field
/// is <b>not</b> mutated here for the characters (the caller applies the returned text); the instance is needed for
/// Java's two side effects — the calculator owner window (<see cref="VNumber.StartCalculator"/>) and the tool-tip/title of
/// that dialog.</item>
/// <item><c>DecimalFormatSymbols</c> (<c>getDecimalSeparator</c>/<c>getGroupingSeparator</c>/<c>getMinusSign</c>) →
/// <see cref="CultureInfo.NumberFormat"/> of the ported <see cref="DecimalFormat"/>, whose
/// <see cref="DecimalFormat.Culture"/> plays the role of the format symbols; the first character of each culture string is
/// taken because Java's symbols are single characters.</item>
/// <item><c>DecimalFormat.parse(String)</c> → the private <see cref="TryParse"/> with
/// <see cref="NumberStyles.Number"/>, <see cref="DecimalFormat.Culture"/> and <see cref="DecimalFormat.MaximumFractionDigits"/>;
/// Java's <c>ParseException</c> becomes the <see langword="false"/> result (the same catch-and-log path).</item>
/// <item><c>BigDecimal</c> arithmetic (`/100` with <c>setScale(maxFractionDigits, HALF_UP)</c>) → <see langword="decimal"/>
/// with <see cref="Math.Round(decimal, int, MidpointRounding)"/> and
/// <see cref="MidpointRounding.AwayFromZero"/> (both round a half away from zero).</item>
/// <item><c>ADialog.beep()</c> is not declared by the ported <see cref="Compiere.Apps.ADialog"/> (only
/// <c>Info</c>/<c>Warn</c>/<c>Error</c>/<c>Ask</c> are), so the signal is reported through
/// <see cref="MDocNumberResult.RejectedWithBeep"/> and the caller beeps; <c>Toolkit.beep</c> has no counterpart either
/// (the port's own dialogs use <see cref="System.Media.SystemSounds"/>).</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/> with <see cref="CLogger"/>.</item>
/// <item>Java's <c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET); the
/// <c>public final</c> class becomes <see langword="sealed"/>.</item>
/// </list>
/// <para><b>Documented behaviour of the Java algorithm that the helper reproduces unchanged:</b> only single-character
/// insertions are validated (a longer string — the <c>DataBinder</c> bulk path — is inserted verbatim); all thousands
/// separators are removed first and the caret is adjusted; digits are inserted; a decimal/thousand character is ignored on
/// an <see cref="global::Compiere.Util.DisplayType.Integer"/> field and otherwise inserted once (further decimals are removed); a minus sign at
/// offset 0 is only allowed on non-integer fields and is inserted as <c>'-'</c> at the start; a percent sign behind the
/// first character divides the value by 100 and reformats it; any other character of <c>=+-/*%</c> (or of any character
/// when <see cref="VNumber.AUTO_POPUP"/> is on) starts the calculator and replaces the text with its result. Everything
/// else is rejected with the beep.</para>
/// </remarks>
public sealed class MDocNumber
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 2586631851842406102L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MDocNumber));

    /// <summary>DisplayType used (Java <c>m_displayType</c>).</summary>
    private readonly int m_displayType;

    /// <summary>Number format (Java <c>m_format</c>).</summary>
    private readonly DecimalFormat m_format;

    /// <summary>The 'owning' component (Java <c>m_tc</c>); used for the calculator's owner window.</summary>
    private readonly TextBox m_tc;

    /// <summary>Title for the calculator (Java <c>m_title</c>).</summary>
    private readonly string m_title;

    /// <summary>Decimal separator (Java <c>m_decimalSeparator</c>).</summary>
    private readonly char m_decimalSeparator = '.';

    /// <summary>Grouping separator (Java <c>m_groupingSeparator</c>).</summary>
    private readonly char m_groupingSeparator = ',';

    /// <summary>Minus sign (Java <c>m_minusSign</c>).</summary>
    private readonly char m_minusSign = '-';

    /// <summary>Percent sign (Java <c>m_percentSign</c>).</summary>
    private readonly char m_percentSign = '%';

    /// <summary>
    /// Creates the number helper for the field it filters (Java <c>MDocNumber(int displayType, DecimalFormat format,
    /// JTextComponent tc, String title)</c>).
    /// </summary>
    /// <param name="displayType">the display type; <see cref="global::Compiere.Util.DisplayType.Integer"/> suppresses decimals and the
    /// minus sign.</param>
    /// <param name="format">the number format of the field (the source of the separators and of the percent
    /// reformatting).</param>
    /// <param name="textComponent">the field the number is edited in (the owner of the calculator window).</param>
    /// <param name="title">the calculator title.</param>
    /// <exception cref="ArgumentNullException">when one of the three parameters is <see langword="null"/> — Java's
    /// <c>IllegalArgumentException("Invalid argument")</c>.</exception>
    public MDocNumber(int displayType, DecimalFormat? format, TextBox? textComponent, string? title)
    {
        m_format = format ?? throw new ArgumentNullException(nameof(format), "Invalid argument");
        m_tc = textComponent ?? throw new ArgumentNullException(nameof(textComponent), "Invalid argument");
        m_title = title ?? throw new ArgumentNullException(nameof(title), "Invalid argument");
        m_displayType = displayType;

        //	Java: DecimalFormatSymbols sym = m_format.getDecimalFormatSymbols().
        var symbols = m_format.Culture.NumberFormat;
        m_decimalSeparator = FirstCharacter(symbols.NumberDecimalSeparator, '.');
        m_groupingSeparator = FirstCharacter(symbols.NumberGroupSeparator, ',');
        m_minusSign = FirstCharacter(symbols.NegativeSign, '-');
    }

    /// <summary>The display type the helper was created for (Java <c>m_displayType</c>).</summary>
    public int DisplayType => m_displayType;

    /// <summary>The number format the helper was created for (Java <c>m_format</c>).</summary>
    public DecimalFormat Format => m_format;

    /// <summary>The field the helper filters (Java <c>m_tc</c>).</summary>
    public TextBox TextComponent => m_tc;

    /// <summary>The calculator title (Java <c>m_title</c>).</summary>
    public string Title => m_title;

    /// <summary>The decimal separator taken from the format's culture (Java <c>m_decimalSeparator</c>).</summary>
    public char DecimalSeparator => m_decimalSeparator;

    /// <summary>The grouping separator taken from the format's culture (Java <c>m_groupingSeparator</c>).</summary>
    public char GroupingSeparator => m_groupingSeparator;

    /// <summary>The minus sign taken from the format's culture (Java <c>m_minusSign</c>).</summary>
    public char MinusSign => m_minusSign;

    /// <summary>The percent sign (Java <c>m_percentSign</c>).</summary>
    public char PercentSign => m_percentSign;

    /// <summary>
    /// Filters an insertion and returns the resulting text (Java <c>insertString(int, String, AttributeSet)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content Java read from itself).</param>
    /// <param name="offset">the insertion offset (the caret position).</param>
    /// <param name="text">the inserted string.</param>
    /// <param name="result">the text the field holds after Java's insertion; when the outcome is
    /// <see cref="MDocNumberResult.Rejected"/> it is the text after the thousands-separator cleanup (usually
    /// <paramref name="currentText"/>). The caller applies it whenever it differs from <paramref name="currentText"/>.</param>
    /// <param name="caretPosition">the caret Java placed with <c>m_tc.setCaretPosition(...)</c>, or <b>-1</b> when Java did
    /// not move it.</param>
    /// <returns><see cref="MDocNumberResult.Inserted"/> when Java inserted/formatted the text,
    /// <see cref="MDocNumberResult.Rejected"/> when Java returned without inserting, and
    /// <see cref="MDocNumberResult.RejectedWithBeep"/> when Java additionally reached <c>ADialog.beep()</c>.</returns>
    /// <exception cref="ArgumentException">when <paramref name="offset"/> is negative or <paramref name="text"/> is
    /// <see langword="null"/> — Java's <c>IllegalArgumentException("Invalid argument")</c>.</exception>
    public MDocNumberResult InsertString(string? currentText, int offset, string? text, out string? result,
        out int caretPosition)
    {
        log.Finest("Offset=" + offset + " String=" + text + " Length=" + (text?.Length ?? 0));
        if (offset < 0 || text is null)
        {
            throw new ArgumentException("Invalid argument", nameof(text));
        }

        result = currentText;
        caretPosition = -1;

        var position = offset;
        var length = text.Length;
        var content = currentText ?? string.Empty;

        //	From DataBinder (assuming correct format).
        if (length != 1)
        {
            result = InsertText(content, position, text);
            return MDocNumberResult.Inserted;
        }

        //	Manual entry: remove all thousands.
        if (content.IndexOf(m_groupingSeparator) != -1)
        {
            var builder = new StringBuilder(content.Length);
            for (var i = 0; i < content.Length; i++)
            {
                if (content[i] == m_groupingSeparator)
                {
                    if (i < position)
                    {
                        position--;
                    }
                }
                else
                {
                    _ = builder.Append(content[i]);
                }
            }

            content = builder.ToString();

            //	Java: m_tc.setCaretPosition(offset).
            caretPosition = position;
            result = content;
        }

        //	Check character entered.
        var c = text[0];
        if (char.IsDigit(c))
        {
            result = InsertText(content, position, text);
            return MDocNumberResult.Inserted;
        }

        //	Decimal - remove other decimals. Thousand - treat as decimal.
        if (c == m_decimalSeparator || c == m_groupingSeparator || c == '.' || c == ',')
        {
            //	No decimals on integers.
            if (m_displayType == global::Compiere.Util.DisplayType.Integer)
            {
                return MDocNumberResult.Rejected;
            }

            var pos = content.IndexOf(m_decimalSeparator);

            //	Put decimal in.
            var @decimal = m_decimalSeparator.ToString();
            content = InsertText(content, position, @decimal);
            result = content;

            //	Remove other decimals.
            if (pos != 0)
            {
                var builder = new StringBuilder(content.Length);
                var correction = 0;
                for (var i = 0; i < content.Length; i++)
                {
                    if (content[i] == m_decimalSeparator)
                    {
                        if (i == position)
                        {
                            _ = builder.Append(content[i]);
                        }
                        else if (i < position)
                        {
                            correction++;
                        }
                    }
                    else
                    {
                        _ = builder.Append(content[i]);
                    }
                }

                content = builder.ToString();
                result = content;

                //	Java: m_tc.setCaretPosition(offset-correction+1).
                caretPosition = position - correction + 1;
            }

            return MDocNumberResult.Inserted;
        }

        //	Something else.
        if (VNumber.AUTO_POPUP || "=+-/*%".IndexOf(c, StringComparison.Ordinal) > -1)
        {
            //	Minus - put minus on start of string.
            if (c == m_minusSign && position == 0)
            {
                //	No minus possible.
                if (m_displayType == global::Compiere.Util.DisplayType.Integer)
                {
                    return MDocNumberResult.Rejected;
                }

                //	Add at start of string (Java: super.insertString(0, "-", attr)).
                result = InsertText(content, 0, "-");
                return MDocNumberResult.Inserted;
            }

            log.Fine("Input=" + c + " (" + (int)c + ")");
            if (c == m_percentSign && position > 0)
            {
                //	Don't convert integers to percent. 1% = 0?
                if (m_displayType == global::Compiere.Util.DisplayType.Integer)
                {
                    return MDocNumberResult.Rejected;
                }

                //	Divide by 100.
                var value = content;
                if (!string.IsNullOrEmpty(value))
                {
                    if (!TryParse(value, out var number))
                    {
                        //	Java: catch (ParseException pe) { log.info("InvalidEntry - " + pe.getMessage()); }
                        log.Info("InvalidEntry - could not parse " + value);
                        return MDocNumberResult.Rejected;
                    }

                    var percentValue = Math.Round(number / 100m, m_format.MaximumFractionDigits,
                        MidpointRounding.AwayFromZero);

                    //	Java: m_tc.setText(m_format.format(percentValue)).
                    result = m_format.Format(percentValue);
                    return MDocNumberResult.Inserted;
                }

                //	Java's empty-value branch leaves the text untouched.
                return MDocNumberResult.Rejected;
            }

            //	Start the calculator with the current text and the entered operator, then show its result.
            result = VNumber.StartCalculator(m_tc, content, m_format, m_displayType, m_title, c);
            caretPosition = -1;
            return MDocNumberResult.Inserted;
        }

        //	Java: ADialog.beep() — the caller signals it (see the class remarks).
        return MDocNumberResult.RejectedWithBeep;
    }

    /// <summary>
    /// Applies a deletion and returns the resulting text (Java <c>remove(int, int)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content).</param>
    /// <param name="origOffset">the deletion offset.</param>
    /// <param name="length">the number of characters to delete.</param>
    /// <param name="result">the text after the deletion.</param>
    /// <param name="caretPosition">the caret Java placed with <c>m_tc.setCaretPosition(...)</c> after removing the
    /// thousands separators, or <b>-1</b> when it did not move it.</param>
    /// <exception cref="ArgumentException">when the offset or the length is negative — Java's
    /// <c>IllegalArgumentException("MDocNumber.remove - invalid argument")</c>.</exception>
    public void Remove(string? currentText, int origOffset, int length, out string? result, out int caretPosition)
    {
        log.Finest("Offset=" + origOffset + " Length=" + length);
        if (origOffset < 0 || length < 0)
        {
            throw new ArgumentException("MDocNumber.remove - invalid argument", nameof(origOffset));
        }

        var offset = origOffset;
        var content = currentText ?? string.Empty;
        result = content;
        caretPosition = -1;

        if (length != 1)
        {
            result = RemoveText(content, offset, length);
            return;
        }

        //	Manual entry: remove all thousands.
        if (content.IndexOf(m_groupingSeparator) != -1)
        {
            var builder = new StringBuilder(content.Length);
            for (var i = 0; i < content.Length; i++)
            {
                if (content[i] == m_groupingSeparator && i != origOffset)
                {
                    if (i < offset)
                    {
                        offset--;
                    }
                }
                else
                {
                    _ = builder.Append(content[i]);
                }
            }

            content = builder.ToString();

            //	Java: m_tc.setCaretPosition(offset).
            result = content;
            caretPosition = offset;
        }

        result = RemoveText(content, offset, length);
    }

    /// <summary>
    /// Parses a number with the format's culture and number grammar (Java <c>m_format.parse(value)</c>).
    /// </summary>
    /// <param name="value">the text.</param>
    /// <param name="number">the parsed value.</param>
    /// <returns><see langword="true"/> when the text parsed.</returns>
    private bool TryParse(string value, out decimal number)
        => decimal.TryParse(value, NumberStyles.Number, m_format.Culture, out number);

    /// <summary>
    /// Returns the first character of a culture pattern string, or <paramref name="fallback"/> when it is empty.
    /// </summary>
    /// <param name="value">the culture string.</param>
    /// <param name="fallback">the fallback character.</param>
    /// <returns>the character.</returns>
    private static char FirstCharacter(string? value, char fallback)
        => string.IsNullOrEmpty(value) ? fallback : value[0];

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
        if (string.IsNullOrEmpty(text))
        {
            return source;
        }

        var position = Math.Clamp(offset, 0, source.Length);
        return source[..position] + text + source[position..];
    }

    /// <summary>
    /// Removes text at an offset, the work Java's <c>super.remove(offset, length)</c> did. Java throws
    /// <c>BadLocationException</c> for an out-of-range request; a text box cannot produce one, so both values are clamped
    /// (documented substitution).
    /// </summary>
    /// <param name="currentText">the current text.</param>
    /// <param name="offset">the offset.</param>
    /// <param name="length">the number of characters to delete.</param>
    /// <returns>the resulting text.</returns>
    private static string RemoveText(string? currentText, int offset, int length)
    {
        var source = currentText ?? string.Empty;
        var position = Math.Clamp(offset, 0, source.Length);
        var count = Math.Clamp(length, 0, source.Length - position);
        return count == 0 ? source : source.Remove(position, count);
    }
}

/// <summary>
/// Outcome of <see cref="MDocNumber.InsertString"/>: the three ways the Java document model's <c>insertString</c> could
/// finish. Port-only type (Java signalled them by returning, by beeping, or by inserting).
/// </summary>
public enum MDocNumberResult
{
    /// <summary>Java inserted the character / set the formatted text (<c>super.insertString</c> or <c>m_tc.setText</c>).</summary>
    Inserted,

    /// <summary>Java returned without inserting anything.</summary>
    Rejected,

    /// <summary>Java reached <c>ADialog.beep()</c> (no insert); the caller signals it.</summary>
    RejectedWithBeep,
}
