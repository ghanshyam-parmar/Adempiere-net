using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// String input verification model: the field is masked to the <c>AD_Field</c> format (fixed characters plus the
/// letters/digits/spaces the format allows) and every typed character is validated against it. Port of
/// <c>org.compiere.grid.ed.MDocString</c> (<c>@see VString</c> in Java).
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.text.PlainDocument</c> and implements <c>CaretListener</c>; Swing then calls
/// <c>insertString</c>/<c>remove</c> for every edit, so the document — not the field — is what masks and filters the input.
/// A WinForms <see cref="TextBox"/> owns its text buffer and exposes no document model (the same substitution
/// <see cref="CTextField"/> records), so this class cannot be installed on a control as a document. The complete masking
/// and validation algorithm is kept as a helper that takes the current text and returns the text Java's document would
/// hold plus the caret it would place, which is exactly the work <c>insertString</c>/<c>remove</c>/<c>caretUpdate</c> did; a
/// caller attaches it to the field's <see cref="Control.KeyPress"/> (characters, <see cref="InsertString"/>),
/// <see cref="Control.KeyDown"/> (<c>Back</c>/<c>Delete</c>, <see cref="Remove"/>) and
/// <see cref="Control.KeyUp"/>/<see cref="Control.MouseUp"/> (caret, <see cref="CaretUpdate"/>) handlers. This is the same
/// substitution <see cref="MDocNumber"/> and <see cref="MDocTime"/> record.</para>
/// <para><b>Documented substitutions (the document-model gap):</b></para>
/// <list type="bullet">
/// <item><c>extends PlainDocument</c> → no base type. There is no document model in WinForms, so the class becomes a
/// validator/helper instead of a document and does <b>not</b> declare a fake document type.</item>
/// <item><c>insertString(int offset, String string, AttributeSet attr)</c> → <see cref="InsertString"/>(<c>currentText</c>,
/// <c>offset</c>, <c>text</c>, <c>out result</c>, <c>out caretPosition</c>): <c>currentText</c> is the document content Java
/// read from itself (the port's field text), the <c>AttributeSet</c> is dropped (it only carried character attributes),
/// <c>result</c> is the text the document/field holds afterwards and <c>caretPosition</c> is the position Java pushed into
/// the component with <c>m_tc.setCaretPosition(...)</c>, or <b>-1</b> when Java left the caret alone. <b>The caller must
/// apply <c>result</c> and <c>caretPosition</c> even when the return value is <see cref="MDocStringResult.Rejected"/>:</b>
/// Java's <c>insertString</c> applies the mask (and moves the caret) <i>before</i> it validates the character, so a rejected
/// keystroke still leaves the masked text behind.</item>
/// <item><c>remove(int offset, int length)</c> → <see cref="Remove"/>(<c>currentText</c>, <c>offset</c>, <c>length</c>,
/// <c>out result</c>, <c>out caretPosition</c>), the same two results for the deletion path.</item>
/// <item><c>caretUpdate(CaretEvent e)</c> → <see cref="CaretUpdate"/>(<c>currentText</c>, <c>dot</c>, <c>mark</c>), returning
/// the new caret position (or <b>-1</b>) and keeping Java's <c>m_lastDot</c> field, so the jump over a fixed character
/// knows the direction of travel exactly as in Java.</item>
/// <item><c>super.insertString</c>/<c>super.remove</c> (the <c>PlainDocument</c> operations) become the private
/// <see cref="InsertText"/>/<see cref="RemoveText"/> helpers, which clamp the offset/length the way a text box's buffer
/// cannot receive an out-of-range edit (Java's <c>BadLocationException</c> path therefore cannot occur).</item>
/// <item><c>getText()</c> (the private view of the content, read with <c>getContent().getString(0, length-1)</c>) → the
/// private <see cref="GetText"/> helper over the caller's <c>currentText</c>: Java's content ends with the <c>CR</c> the
/// Swing model appends and its private <c>getText</c> strips that last character, while a <see cref="TextBox"/>'s text has
/// no such terminator (one trailing <c>'\r'</c> is stripped when a caller does pass Java-style text).</item>
/// <item><c>JTextComponent m_tc</c> → <see cref="TextBoxBase"/> (the ported <see cref="CTextField"/> and
/// <see cref="Compiere.Swing.CPassword"/> derive from it). Java's field is <b>not</b> mutated for the characters (the
/// caller applies the returned text); the instance is needed for Java's side effects — the caret position (returned here
/// instead) and the overwrite caret installed by <see cref="SetFormat"/>.</item>
/// <item><c>m_tc.addCaretListener(this)</c> (constructor) → the caller drives <see cref="CaretUpdate"/> from the field's
/// key/mouse events; a WinForms <see cref="TextBox"/> has no caret-listener list. The registration itself is what Java's
/// constructor did, so nothing else is added to the helper.</item>
/// <item><c>remove</c>'s <c>m_mask.charAt(offset-1)</c> → an explicit <c>offset-1 &lt; m_mask.Length</c> bound: whenever the
/// text is longer than the mask (a bulk paste that the <c>string.length() != 1</c> branch inserted verbatim) Java throws
/// <c>StringIndexOutOfBoundsException</c> out of the document event; the port clamps the test instead of throwing — the
/// documented counterpart of that unchecked failure.</item>
/// <item><c>m_tc.getCaret() instanceof VOvrCaret</c> (the guard before <c>setCaret(new VOvrCaret())</c>) → the port-only
/// <see cref="CaretInstalled"/> flag: a WinForms text box has no caret object to test, so the install state is tracked
/// here. Note that Java's constructor calls <c>setFormat</c> <b>before</b> it assigns <c>m_tc</c>, so the constructor never
/// installs the overwrite caret (the null-component guard returns first); the port keeps that call order exactly.</item>
/// <item><c>Character.isLetter</c>/<c>Character.isDigit</c> → <c>char.IsLetter</c>/<c>char.IsDigit</c>;
/// <c>Character.isSpaceChar</c> → <c>char.IsSeparator</c>, which covers the same Unicode separator categories (Zs/Zl/Zp)
/// and — unlike <c>char.IsWhiteSpace</c> — does not treat tab/new-line as a space, exactly as Java's method.</item>
/// <item><c>String.toUpperCase</c> (the <c>C</c>, <c>A</c>, <c>L</c>, <c>O</c> and <c>Z</c> conversions) →
/// <c>char.ToUpperInvariant</c>: Java upper-cases with the default locale, the port uses the invariant culture, which is the
/// same substitution the rest of the client uses.</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/> with <see cref="CLogger"/>; Java's <c>final</c> class becomes
/// <see langword="sealed"/>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// <para><b>Mask reference (unchanged from Java):</b> <c>(space)</c> any character, <c>_</c> fixed space,
/// <c>l</c> letter without space, <c>L</c> letter without space upper-cased, <c>o</c> letter or space, <c>O</c> letter or
/// space upper-cased, <c>0</c> digit without space, <c>9</c> digit or space, <c>a</c> letter/digit without space,
/// <c>A</c> letter/digit without space upper-cased, <c>c</c> letter/digit or space, <c>C</c> letter/digit or space
/// upper-cased, <c>Z</c> any character upper-cased.</para>
/// </remarks>
public sealed class MDocString
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -1714289669663890694L;

    /// <summary>Space — the mask character that accepts a user character (Java <c>SPACE</c>).</summary>
    private const char SPACE = ' ';

    /// <summary>Space indicator in the format — a fixed space (Java <c>SPACE_IND</c>).</summary>
    private const char SPACE_IND = '_';

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MDocString));

    /// <summary>Value format string (Java <c>m_VFormat</c>).</summary>
    private string m_VFormat;

    /// <summary>Fixed elements — the format with the user-position letters replaced by spaces (Java <c>m_mask</c>).</summary>
    private string m_mask = string.Empty;

    /// <summary>The column's field length (Java <c>m_fieldLength</c>).</summary>
    private readonly int m_fieldLength;

    /// <summary>The effective maximum length — the field length capped to the format length (Java <c>m_maxLength</c>).</summary>
    private int m_maxLength;

    /// <summary>The 'owning' text component, or <see langword="null"/> (Java <c>m_tc</c>).</summary>
    private TextBoxBase? m_tc;

    /// <summary>The last caret position seen by <see cref="CaretUpdate"/> (Java <c>m_lastDot</c>).</summary>
    private int m_lastDot;

    /// <summary>Port-only: whether the overwrite caret was installed (stands in for Java's
    /// <c>m_tc.getCaret() instanceof VOvrCaret</c> test).</summary>
    private bool m_caretInstalled;

    /// <summary>
    /// Creates the string model for a field (Java <c>MDocString(String VFormat, int fieldLength, JTextComponent tc)</c>).
    /// </summary>
    /// <param name="VFormat">the field's value format/mask, or <see langword="null"/> for none.</param>
    /// <param name="fieldLength">the column's field length.</param>
    /// <param name="textComponent">the field the string is edited in, or <see langword="null"/>.</param>
    /// <remarks>
    /// Java's order is preserved on purpose: <c>setFormat</c> runs while <c>m_tc</c> is still <see langword="null"/>, so the
    /// constructor does <b>not</b> install the overwrite caret (see the type remarks).
    /// </remarks>
    public MDocString(string? VFormat, int fieldLength, TextBoxBase? textComponent)
    {
        m_fieldLength = fieldLength;
        m_VFormat = string.Empty;
        SetFormat(VFormat);
        m_tc = textComponent;
        //	Java: if (tc != null) m_tc.addCaretListener(this) — the caller drives CaretUpdate instead (type remarks).
    }

    /// <summary>The value format/mask (Java <c>m_VFormat</c>).</summary>
    public string VFormat => m_VFormat;

    /// <summary>The mask — the format with the user-position letters replaced by spaces (Java <c>m_mask</c>).</summary>
    public string Mask => m_mask;

    /// <summary>The column's field length (Java <c>m_fieldLength</c>).</summary>
    public int FieldLength => m_fieldLength;

    /// <summary>The effective maximum length (Java <c>m_maxLength</c>).</summary>
    public int MaxLength => m_maxLength;

    /// <summary>The text component the model belongs to, or <see langword="null"/> (Java <c>m_tc</c>).</summary>
    public TextBoxBase? TextComponent => m_tc;

    /// <summary>The last caret position seen (Java <c>m_lastDot</c>).</summary>
    public int LastDot => m_lastDot;

    /// <summary>Whether the overwrite caret was installed (port-only stand-in for Java's caret test).</summary>
    public bool CaretInstalled => m_caretInstalled;

    /// <summary>
    /// Sets the format, derives the mask and the maximum length, and installs the overwrite caret (Java <c>setFormat</c>).
    /// </summary>
    /// <param name="VFormat">the value format/mask, or <see langword="null"/> for none.</param>
    public void SetFormat(string? VFormat)
    {
        m_VFormat = VFormat ?? string.Empty;
        m_mask = m_VFormat;
        //	Set Length
        m_maxLength = m_fieldLength;
        if (m_VFormat.Length == 0)
        {
            return;
        }

        //
        log.Fine(VFormat ?? string.Empty);
        if (m_maxLength > m_VFormat.Length)
        {
            m_maxLength = m_VFormat.Length;
        }

        //	Create Mask
        m_mask = m_mask.Replace('c', SPACE);		//	c	any Letter or Digit or space
        m_mask = m_mask.Replace('C', SPACE);		//	C	any Letter or Digit or space converted to upper case
        m_mask = m_mask.Replace('a', SPACE);		//	a	any Letters or Digits NO space
        m_mask = m_mask.Replace('A', SPACE);		//	A	any Letters or Digits NO space converted to upper case
        m_mask = m_mask.Replace('l', SPACE);		//	l	any Letter a..Z NO space
        m_mask = m_mask.Replace('L', SPACE);		//	L	any Letter a..Z NO space converted to upper case
        m_mask = m_mask.Replace('o', SPACE);		//	o	any Letter a..Z or space
        m_mask = m_mask.Replace('O', SPACE);		//	O	any Letter a..Z or space converted to upper case
        m_mask = m_mask.Replace('0', SPACE);		//	0	Digits 0..9 NO space
        m_mask = m_mask.Replace('9', SPACE);		//	9	Digits 0..9 or space
        //	Feature Request [1707462] — convert any to Upper case.
        m_mask = m_mask.Replace('Z', SPACE);		//	Z	any character converted to upper case

        //	Check Caret — Java: if (m_tc == null || m_tc.getCaret() instanceof VOvrCaret) return; else setCaret(new VOvrCaret()).
        if (m_tc is null || m_caretInstalled)
        {
            return;
        }

        new VOvrCaret().Install(m_tc);
        m_caretInstalled = true;
    }

    /// <summary>
    /// Filters an insertion and returns the resulting text and caret (Java <c>insertString(int, String, AttributeSet)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content Java read from itself).</param>
    /// <param name="offset">the insertion offset (the caret position).</param>
    /// <param name="text">the inserted string.</param>
    /// <param name="result">the text the field holds afterwards. Java applies the mask before validating the character, so
    /// this may differ from <paramref name="currentText"/> even when the result is
    /// <see cref="MDocStringResult.Rejected"/>; the caller applies it whenever it differs.</param>
    /// <param name="caretPosition">the caret Java placed with <c>m_tc.setCaretPosition(...)</c>, or <b>-1</b> when it did not
    /// move it.</param>
    /// <returns><see cref="MDocStringResult.Inserted"/> when Java reached the final
    /// <c>super.remove</c>/<c>super.insertString</c> pair, <see cref="MDocStringResult.Rejected"/> when it returned before
    /// that point.</returns>
    public MDocStringResult InsertString(string? currentText, int offset, string? text, out string? result,
        out int caretPosition)
    {
        var insert = text ?? string.Empty;
        var content = GetText(currentText);
        result = currentText;
        caretPosition = -1;

        //	Max Length
        if (m_VFormat.Length == 0)
        {
            //	Non formatted strings — @Trifon - [ 1718897 ] user can enter more characters than max size field.
            if (content.Length + insert.Length > m_maxLength)
            {
                return MDocStringResult.Rejected;
            }
        }
        else
        {
            //	Formatted strings — globalqss - Carlos Ruiz [ 1766180 ] formatted field input bug.
            if (offset >= m_maxLength)
            {
                return MDocStringResult.Rejected;
            }
        }

        //	We have no Format or inserted not manually (assuming correct Format).
        if (m_VFormat.Length == 0 || insert.Length != 1)
        {
            log.Finest("Offset=" + offset + " String=" + insert);
            result = InsertText(content, offset, insert);
            return MDocStringResult.Inserted;
        }

        //	Formatting required.
        log.Finest("Offset=" + offset
                   + ", String=" + insert + ", MaxLength=" + m_maxLength
                   + ", Format=" + m_VFormat + ", Mask=" + m_mask
                   + ", Text=" + content + ", Length=" + content.Length);

        var working = content;

        //	Apply Mask, if not target length.
        if (m_VFormat.Length != working.Length)
        {
            var chars = m_mask.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (chars[i] == SPACE && working.Length > i)
                {
                    chars[i] = working[i];
                }
                else if (chars[i] == SPACE_IND)
                {
                    chars[i] = SPACE;
                }
            }

            //
            //	Java: super.remove(0, text.length()); super.insertString(0, new String(result), attr).
            working = new string(chars);
            //	Java: m_tc.setCaretPosition(offset).
            caretPosition = offset;
            result = working;
        }

        //	positioned before a mask character - jump over it.
        if (offset + 1 < working.Length && m_mask[offset + 1] != SPACE)
        {
            if (offset + 2 < working.Length)
            {
                //	Java: m_tc.setCaretPosition(offset+2).
                caretPosition = offset + 2;
            }
        }

        //	positioned at the mask character.
        if (m_mask[offset] != SPACE)
        {
            if (offset + 1 == m_mask.Length)
            {
                return MDocStringResult.Rejected;
            }

            offset++;
            //	Java: m_tc.setCaretPosition(offset+1).
            caretPosition = offset + 1;
        }

        //	Conversion.
        var c = insert[0];
        var cmd = m_VFormat[offset];
        log.Fine("char=" + c + ", cmd=" + cmd);
        switch (cmd)
        {
            case 'c':		//	c	any Letter or Digits or space
                if (!char.IsLetter(c) && !char.IsDigit(c) && !char.IsSeparator(c))
                {
                    return MDocStringResult.Rejected;
                }

                break;
            //
            case 'C':		//	C	any Letter or Digits or space converted to upper case
                if (!char.IsLetter(c) && !char.IsDigit(c) && !char.IsSeparator(c))
                {
                    return MDocStringResult.Rejected;
                }

                insert = ToUpper(insert);
                break;
            //
            case 'a':		//	a	any Letter or Digits NO space
                if (!char.IsLetter(c) && !char.IsDigit(c))
                {
                    return MDocStringResult.Rejected;
                }

                break;
            //
            case 'A':		//	A	any Letter or Digits NO space converted to upper case
                if (!char.IsLetter(c) && !char.IsDigit(c))
                {
                    return MDocStringResult.Rejected;
                }

                insert = ToUpper(insert);
                break;
            //  ----
            case 'l':		//	l	any Letter a..Z NO space
                if (!char.IsLetter(c))
                {
                    return MDocStringResult.Rejected;
                }

                break;
            //
            case 'L':		//	L	any Letter a..Z NO space converted to upper case
                if (!char.IsLetter(c))
                {
                    return MDocStringResult.Rejected;
                }

                insert = ToUpper(insert);
                break;
            //
            case 'o':		//	o	any Letter a..Z or space
                if (!char.IsLetter(c) && !char.IsSeparator(c))
                {
                    return MDocStringResult.Rejected;
                }

                break;
            //
            case 'O':		//	O	any Letter a..Z or space converted to upper case
                if (!char.IsLetter(c) && !char.IsSeparator(c))
                {
                    return MDocStringResult.Rejected;
                }

                insert = ToUpper(insert);
                break;
            //  ----
            case '9':		//	9	Digits 0..9 or space
                if (!char.IsDigit(c) && !char.IsSeparator(c))
                {
                    return MDocStringResult.Rejected;
                }

                break;
            //
            case '0':		//	0	Digits 0..9 NO space
                if (!char.IsDigit(c))
                {
                    return MDocStringResult.Rejected;
                }

                break;
            //
            case SPACE:		//	any character
                break;
            //
            //	Feature Request [1707462] — convert any to Upper case.
            case 'Z':		//	Z	any character converted to upper case
                insert = ToUpper(insert);
                break;
            //  ----
            default:		//	other
                return MDocStringResult.Rejected;
        }

        //	Java: super.remove(offset, 1) (replace current position), then super.insertString(offset, string, attr).
        working = RemoveText(working, offset, 1);
        working = InsertText(working, offset, insert);
        result = working;
        return MDocStringResult.Inserted;
    }

    /// <summary>
    /// Applies a deletion and returns the resulting text and caret (Java <c>remove(int, int)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content).</param>
    /// <param name="offset">the deletion offset.</param>
    /// <param name="length">the number of characters to delete.</param>
    /// <param name="result">the text after the deletion; the unchanged text when Java only moved the caret.</param>
    /// <param name="caretPosition">the caret Java placed with <c>m_tc.setCaretPosition(...)</c>, or <b>-1</b> when it did not
    /// move it.</param>
    /// <remarks>
    /// Java's deletion of a single character in a <i>formatted</i> field does <b>not</b> delete anything (it moves the caret
    /// one position back so the next keystroke overwrites); only an unformatted field, a bulk deletion or the
    /// "empty the whole field" case changes the text. The port keeps that behaviour.
    /// </remarks>
    public void Remove(string? currentText, int offset, int length, out string? result, out int caretPosition)
    {
        var content = GetText(currentText);
        result = currentText;
        caretPosition = -1;

        //	No format or non manual entry.
        if (m_VFormat.Length == 0 || length != 1)
        {
            log.Finest("Offset=" + offset + " Length=" + length);
            result = RemoveText(content, offset, length);
            return;
        }

        //	begin of string.
        if (offset == 0)
        {
            //	empty the field.
            if (length == m_mask.Length)
            {
                result = RemoveText(content, offset, length);
            }

            return;
        }

        //	one position behind delimiter.
        if (offset - 1 >= 0 && offset - 1 < m_mask.Length && m_mask[offset - 1] != SPACE)
        {
            if (offset - 2 >= 0)
            {
                //	Java: m_tc.setCaretPosition(offset-2).
                caretPosition = offset - 2;
            }

            return;
        }

        //	Java: m_tc.setCaretPosition(offset-1).
        caretPosition = offset - 1;
    }

    /// <summary>
    /// Keeps the caret off fixed mask characters, jumping over them in the direction of travel (Java
    /// <c>caretUpdate(CaretEvent)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content).</param>
    /// <param name="dot">the caret position (Java <c>e.getDot()</c>).</param>
    /// <param name="mark">the selection mark (Java <c>e.getMark()</c>).</param>
    /// <returns>the caret position Java pushed into the component, or <b>-1</b> when it did not move the caret.</returns>
    public int CaretUpdate(string? currentText, int dot, int mark)
    {
        //	No Format; format error - all fixed characters.
        if (m_VFormat.Length == 0 || string.Equals(m_VFormat, m_mask, StringComparison.Ordinal))
        {
            return -1;
        }

        //	Selection.
        if (dot != mark)
        {
            m_lastDot = dot;
            return -1;
        }

        //	Is the current position a fixed character?
        if (dot + 1 > m_mask.Length || m_mask[dot] == SPACE)
        {
            m_lastDot = dot;
            return -1;
        }

        //	Direction?
        int newDot;
        if (m_lastDot > dot)			//	<-
        {
            newDot = dot - 1;
        }
        else							//	-> (or same)
        {
            newDot = dot + 1;
        }

        //
        if (dot == 0)						//	first
        {
            newDot = 1;
        }
        else if (dot == m_mask.Length - 1)	//	last
        {
            newDot = dot - 1;
        }

        //
        m_lastDot = dot;
        var content = GetText(currentText);
        if (newDot >= 0 && newDot < content.Length)
        {
            return newDot;
        }

        return -1;
    }

    /// <summary>
    /// The full text as Java's private <c>getText()</c> reads it: the document content without the trailing <c>CR</c>.
    /// </summary>
    /// <param name="currentText">the current field text.</param>
    /// <returns>the text without a trailing carriage return.</returns>
    private static string GetText(string? currentText)
    {
        var source = currentText ?? string.Empty;
        //	Java reads the content minus its trailing CR: getContent().getString(0, getContent().length()-1).
        return source.EndsWith('\r') ? source[..^1] : source;
    }

    /// <summary>
    /// Upper-cases a single-character insertion (Java <c>String.toUpperCase</c>, invariant culture in the port).
    /// </summary>
    /// <param name="value">the text.</param>
    /// <returns>the upper-cased text.</returns>
    private static string ToUpper(string value)
        => value.Length == 0 ? value : char.ToUpperInvariant(value[0]).ToString();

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
/// Outcome of <see cref="MDocString.InsertString"/>: the two ways the Java document model's <c>insertString</c> could finish.
/// Port-only type (Java signalled them by returning early or by reaching the final <c>super.insertString</c>).
/// </summary>
public enum MDocStringResult
{
    /// <summary>Java reached <c>super.remove(offset, 1)</c> and <c>super.insertString(offset, string, attr)</c>.</summary>
    Inserted,

    /// <summary>Java returned before inserting the character (the mask may still have been applied — see the remarks).</summary>
    Rejected,
}
