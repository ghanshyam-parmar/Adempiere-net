using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Date input model: validates the typed date against the field's date pattern and jumps over the format's delimiters.
/// Port of <c>org.compiere.grid.ed.MDocDate</c> (<c>@see VDate</c> in Java).
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.text.PlainDocument</c> and implements <c>CaretListener</c>; Swing calls
/// <c>insertString</c>/<c>remove</c> for every edit, so the document — not the field — is what validates the input. A WinForms
/// <see cref="TextBox"/> owns its text buffer and exposes no document model (the same substitution <see cref="CTextField"/>
/// records), so this class cannot be installed on a control as a document. Its complete algorithm — the date mask built
/// from the pattern, the "first digit seeds the field with today's date", the delimiter jumps, the deletion rules and the
/// caret jumps — is kept as a helper that takes the current text and returns the text Java's document would hold plus the
/// caret it would place, which is exactly the work <c>insertString</c>/<c>remove</c>/<c>caretUpdate</c> did; a caller attaches
/// it to the field's key events. This is the substitution <see cref="MDocNumber"/> and <see cref="MDocTime"/> record.</para>
/// <para><b>Documented substitutions (the document-model gap):</b></para>
/// <list type="bullet">
/// <item><c>extends PlainDocument</c> → no base type. There is no document model in WinForms, so the class becomes a
/// validator/helper instead of a document and does <b>not</b> declare a fake document type.</item>
/// <item><c>insertString(int offset, String string, AttributeSet attr)</c> → <see cref="InsertString"/>(<c>currentText</c>,
/// <c>offset</c>, <c>text</c>, <c>out result</c>, <c>out caretPosition</c>): <c>currentText</c> is the document content Java
/// read from itself, the <c>AttributeSet</c> is dropped (it only carried character attributes), <c>result</c> is the text the
/// field holds afterwards and <c>caretPosition</c> is the position Java pushed into the component with
/// <c>m_tc.setCaretPosition(...)</c>, or <b>-1</b> when Java left the caret alone.</item>
/// <item><c>remove(int offset, int length)</c> → <see cref="Remove"/>(<c>currentText</c>, <c>offset</c>, <c>length</c>,
/// <c>out result</c>, <c>out caretPosition</c>), the same two results for the deletion path.</item>
/// <item><c>caretUpdate(CaretEvent e)</c> → <see cref="CaretUpdate"/>(<c>currentText</c>, <c>dot</c>, <c>mark</c>), returning
/// the new caret position (or <b>-1</b>) and keeping Java's <c>m_lastDot</c> field, so the delimiter jump knows the
/// direction of travel exactly as in Java.</item>
/// <item><c>super.insertString</c>/<c>super.remove</c> (the <c>PlainDocument</c> operations) become the private
/// <see cref="InsertText"/>/<see cref="RemoveText"/> helpers, which clamp the offset/length the way a text box's buffer
/// cannot receive an out-of-range edit (Java's <c>BadLocationException</c> path — including the <c>super.remove(offset, 1)</c>
/// of the replaced position — therefore cannot occur; the teo_sarca [ 1660595 ] paste guard is unchanged).</item>
/// <item><c>getText()</c> (the private view of the content, read with <c>getContent().getString(0, length-1)</c>) → the
/// private <see cref="GetText"/> helper: Java's content ends with the <c>CR</c> the Swing model appends and its private
/// <c>getText</c> strips that last character, while a <see cref="TextBox"/>'s text has no such terminator (one trailing
/// <c>'\r'</c> is stripped when a caller passes Java-style text).</item>
/// <item><c>JTextComponent m_tc</c> → <see cref="TextBoxBase"/> (the ported <see cref="CTextField"/> derives from it).
/// Java's field is <b>not</b> mutated for the characters (the caller applies the returned text); the instance is needed for
/// the calendar dialog's owner window in <see cref="StartDateDialog"/> and for the caret positions, which are returned
/// instead.</item>
/// <item><c>m_tc.addCaretListener(this)</c> (constructor) → the caller drives <see cref="CaretUpdate"/> from the field's
/// key/mouse events; a WinForms <see cref="TextBox"/> has no caret-listener list. The constructor therefore validates only
/// that it has a component (Java dereferenced it without a null check — the NPE becomes
/// <see cref="ArgumentNullException"/>).</item>
/// <item><c>SimpleDateFormat.setLenient(false)</c> → nothing to call: the ported <see cref="SimpleDateFormat"/> always parses
/// strictly (it uses <c>DateTime.TryParseExact</c>), which is exactly the semantics Java enabled here. When Java's
/// <c>format</c> argument is <see langword="null"/> it builds <c>new SimpleDateFormat()</c> (the default-locale SHORT
/// pattern); the ported <see cref="SimpleDateFormat"/> requires a pattern, so
/// <see cref="Compiere.Util.DisplayType.GetDateFormat(int)"/> of the display type is used — the field's own locale pattern,
/// documented instead of an arbitrary literal.</item>
/// <item><c>ADialog.beep()</c> is not declared by the ported <see cref="Compiere.Apps.ADialog"/> (only
/// <c>Info</c>/<c>Warn</c>/<c>Error</c>/<c>Ask</c> are), so the signal is reported through
/// <see cref="MDocDateResult.RejectedWithBeep"/> and the caller beeps — the same substitution <c>MDocNumber</c> uses.</item>
/// <item><c>java.sql.Timestamp</c>/<c>java.util.Date</c> → <see cref="DateTime"/> (<see cref="DateTime.Now"/> for
/// <c>System.currentTimeMillis()</c>); <c>VDate.startCalendar(...)</c> → <see cref="VDate.StartCalendar"/> (the ported static
/// calendar dialog), whose <see langword="null"/> result is the Java "cleared" value. Java's
/// <c>m_format.format(ts)</c> would throw on that <see langword="null"/>; the port writes the empty text instead (documented
/// guard — the method is unused by the Java code path anyway, see the last item).</item>
/// <item><c>startDateDialog()</c> is dead code in Java: the only call in <c>insertString</c> is commented out
/// ("hengsin, [ 1660175 ] Date field - anoying popup"). It is ported in full and its contract kept — including the
/// documented <see langword="null"/> guard — but it is not invoked from <see cref="InsertString"/>, exactly as in the
/// source.</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/> with <see cref="CLogger"/>; the <c>public final</c> class
/// becomes <see langword="sealed"/>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// </remarks>
public sealed class MDocDate
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8453168098223574265L;

    /// <summary>Marker for a format delimiter in the mask (Java <c>DELIMITER</c>).</summary>
    private const char DELIMITER = '^';

    /// <summary>The characters of the date pattern that accept a digit (Java's <c>"Mdy"</c> test).</summary>
    private const string EDITABLE_PATTERN_CHARS = "Mdy";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MDocDate));

    /// <summary>The 'owning' text component (Java <c>m_tc</c>).</summary>
    private readonly TextBoxBase m_tc;

    /// <summary>The date format (Java <c>m_format</c>).</summary>
    private readonly SimpleDateFormat m_format;

    /// <summary>The mask built from the pattern, with every non-<c>Mdy</c> character replaced by
    /// <see cref="DELIMITER"/> (Java <c>m_mask</c>).</summary>
    private readonly string m_mask;

    /// <summary>The title for the calendar dialog (Java <c>m_title</c>).</summary>
    private readonly string m_title;

    /// <summary>The display type (Java <c>m_displayType</c>).</summary>
    private readonly int m_displayType;

    /// <summary>The last caret position seen by <see cref="CaretUpdate"/> (Java <c>m_lastDot</c>).</summary>
    private int m_lastDot;

    /// <summary>
    /// Creates the date model for a field (Java
    /// <c>MDocDate(int displayType, SimpleDateFormat format, JTextComponent tc, String title)</c>).
    /// </summary>
    /// <param name="displayType">the display type (used by the calendar dialog).</param>
    /// <param name="format">the field's date format, or <see langword="null"/> to use the display type's pattern.</param>
    /// <param name="textComponent">the field the date is edited in.</param>
    /// <param name="title">the calendar dialog title, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">when <paramref name="textComponent"/> is <see langword="null"/> — Java's
    /// unchecked <c>NullPointerException</c> on <c>m_tc.addCaretListener(this)</c>.</exception>
    public MDocDate(int displayType, SimpleDateFormat? format, TextBoxBase? textComponent, string? title)
    {
        m_displayType = displayType;
        m_tc = textComponent ?? throw new ArgumentNullException(nameof(textComponent));
        //	Java: m_tc.addCaretListener(this) — the caller drives CaretUpdate instead (type remarks).
        //
        m_format = format ?? global::Compiere.Util.DisplayType.GetDateFormat(displayType);
        //	Java: m_format.setLenient(false) — the ported SimpleDateFormat always parses strictly (type remarks).

        //	Mark delimiters as '^' in Pattern.
        var pattern = m_format.ToPattern().ToCharArray();
        for (var i = 0; i < pattern.Length; i++)
        {
            //	do we have a delimiter?
            if (!EDITABLE_PATTERN_CHARS.Contains(pattern[i]))
            {
                pattern[i] = DELIMITER;
            }
        }

        m_mask = new string(pattern);
        //
        m_title = title ?? string.Empty;
    }

    /// <summary>The date format (Java <c>m_format</c>).</summary>
    public SimpleDateFormat Format => m_format;

    /// <summary>The mask built from the pattern (Java <c>m_mask</c>).</summary>
    public string Mask => m_mask;

    /// <summary>The display type (Java <c>m_displayType</c>).</summary>
    public int DisplayType => m_displayType;

    /// <summary>The calendar dialog title (Java <c>m_title</c>).</summary>
    public string Title => m_title;

    /// <summary>The text component the model belongs to (Java <c>m_tc</c>).</summary>
    public TextBoxBase TextComponent => m_tc;

    /// <summary>The last caret position seen (Java <c>m_lastDot</c>).</summary>
    public int LastDot => m_lastDot;

    /// <summary>
    /// Validates an insertion and returns the resulting text and caret (Java <c>insertString(int, String, AttributeSet)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content).</param>
    /// <param name="offset">the insertion offset.</param>
    /// <param name="text">the inserted string.</param>
    /// <param name="result">the text the field holds afterwards (the unchanged text when the insertion was rejected).</param>
    /// <param name="caretPosition">the caret Java placed with <c>m_tc.setCaretPosition(...)</c>, or <b>-1</b> when it did not
    /// move it.</param>
    /// <returns><see cref="MDocDateResult.Inserted"/> when Java inserted the text,
    /// <see cref="MDocDateResult.Rejected"/> when it returned without inserting, and
    /// <see cref="MDocDateResult.RejectedWithBeep"/> when Java additionally reached <c>ADialog.beep()</c>.</returns>
    public MDocDateResult InsertString(string? currentText, int offset, string? text, out string? result,
        out int caretPosition)
    {
        var insert = text ?? string.Empty;
        var content = GetText(currentText);
        result = currentText;
        caretPosition = -1;

        log.Finest("Offset=" + offset + ",String=" + insert
                   + ",OldText=" + content + ",OldLength=" + content.Length);

        //	manual entry — DBTextDataBinder.updateText sends stuff at once (length=8).
        if (insert.Length == 1)
        {
            //	ignore if too long.
            if (offset >= m_mask.Length)
            {
                return MDocDateResult.Rejected;
            }

            //	is it an empty field?
            var length = content.Length;
            if (offset == 0 && length == 0)
            {
                var today = DateTime.Now;
                var dateStr = m_format.Format(today);
                //	Java: super.insertString(0, string + dateStr.substring(1), attr).
                result = InsertText(content, 0, insert + (dateStr.Length > 1 ? dateStr[1..] : string.Empty));
                //	Java: m_tc.setCaretPosition(1).
                caretPosition = 1;
                return MDocDateResult.Inserted;
            }

            //	is it a digit ? Java: Integer.parseInt(string) in a try/catch.
            if (!int.TryParse(insert, out _))
            {
                //	hengsin, [ 1660175 ] Date field - anoying popup.
                //	startDateDialog() is commented out in Java as well.
                return MDocDateResult.RejectedWithBeep;
            }

            //	positioned before the delimiter - jump over delimiter.
            if (offset != m_mask.Length - 1 && m_mask[offset + 1] == DELIMITER)
            {
                //	Java: m_tc.setCaretPosition(offset+2).
                caretPosition = offset + 2;
            }

            //	positioned at the delimiter.
            if (m_mask[offset] == DELIMITER)
            {
                offset++;
                //	Java: m_tc.setCaretPosition(offset+1).
                caretPosition = offset + 1;
            }

            //	Java: super.remove(offset, 1) — replace current position.
            content = RemoveText(content, offset, 1);
        }

        //	Set new character — Java: super.insertString(offset, string, attr).
        content = InsertText(content, offset, insert);
        result = content;
        //	New value set Cursor.
        if (offset == 0 && insert.Length > 1)
        {
            //	Java: m_tc.setCaretPosition(0).
            caretPosition = 0;
        }

        return MDocDateResult.Inserted;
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
    public void Remove(string? currentText, int offset, int length, out string? result, out int caretPosition)
    {
        var content = GetText(currentText);
        result = currentText;
        caretPosition = -1;

        log.Finest("Offset=" + offset + ",Length=" + length);

        //	begin of string.
        if (offset == 0 || length == 0)
        {
            //	empty the field — if the length is 0 or greater or equal with the mask length.
            //	teo_sarca, [ 1660595 ] Date field: incorrect functionality on paste.
            if (length >= m_mask.Length || length == 0)
            {
                result = RemoveText(content, offset, length);
            }

            return;
        }

        //	one position behind delimiter.
        if (offset - 1 >= 0 && offset - 1 < m_mask.Length && m_mask[offset - 1] == DELIMITER)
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
    /// Keeps the caret off the format's delimiters, jumping over them in the direction of travel (Java
    /// <c>caretUpdate(CaretEvent)</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content).</param>
    /// <param name="dot">the caret position (Java <c>e.getDot()</c>).</param>
    /// <param name="mark">the selection mark (Java <c>e.getMark()</c>).</param>
    /// <returns>the caret position Java pushed into the component, or <b>-1</b> when it did not move the caret.</returns>
    public int CaretUpdate(string? currentText, int dot, int mark)
    {
        log.Finest("Dot=" + dot + ",Last=" + m_lastDot + ", Mark=" + mark);
        //	Selection.
        if (dot != mark)
        {
            m_lastDot = dot;
            return -1;
        }

        //
        //	Is the current position a fixed character?
        if (dot + 1 > m_mask.Length || m_mask[dot] != DELIMITER)
        {
            m_lastDot = dot;
            return -1;
        }

        //	Direction?
        int newDot;
        if (m_lastDot > dot)				//	<-
        {
            newDot = dot - 1;
        }
        else								//	-> (or same)
        {
            newDot = dot + 1;
        }

        if (dot == 0)						//	first
        {
            newDot = 1;
        }
        else if (dot == m_mask.Length - 1)	//	last
        {
            newDot = dot - 1;
        }

        //
        log.Fine("OnFixedChar=" + m_mask[dot]
                 + ", newDot=" + newDot + ", last=" + m_lastDot);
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
    /// Calls the calendar dialog, formats its result and returns the text (Java <c>startDateDialog</c>).
    /// </summary>
    /// <param name="currentText">the current field text (the document content).</param>
    /// <returns>the text Java would write back into the document.</returns>
    /// <remarks>
    /// Java removes the old content with <c>super.remove(0, getText().length())</c> and inserts the formatted result; the port
    /// returns that final text. The <see langword="null"/> a cleared calendar produces cannot be formatted by
    /// <see cref="SimpleDateFormat.Format(DateTime)"/> (Java would throw), so the empty text is written instead — a
    /// documented guard. Java's method is unreachable from <see cref="InsertString"/> (the call is commented out), so this
    /// guard cannot change the field's behaviour; the method is private here exactly as in Java.
    /// </remarks>
    private string StartDateDialog(string? currentText)
    {
        log.Config(string.Empty);

        //	Date Dialog.
        var text = GetText(currentText);
        DateTime timestamp;
        try
        {
            timestamp = m_format.Parse(text);
        }
        catch (Exception)
        {
            //	Java: catch (Exception pe) { ts = new Timestamp(System.currentTimeMillis()); }
            timestamp = DateTime.Now;
        }

        var selected = VDate.StartCalendar(m_tc, timestamp, m_format, m_displayType, m_title);
        if (selected is null)
        {
            //	Java would throw a NullPointerException in m_format.format(ts) — see the remarks.
            return string.Empty;
        }

        var result = m_format.Format(selected.Value);

        //	move to field — Java catches BadLocationException here; a text box cannot throw it.
        return result;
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
/// Outcome of <see cref="MDocDate.InsertString"/>: the three ways the Java document model's <c>insertString</c> could
/// finish. Port-only type (Java signalled them by returning, by beeping, or by inserting).
/// </summary>
public enum MDocDateResult
{
    /// <summary>Java reached <c>super.insertString</c> (and, for a manual single character, the
    /// <c>super.remove</c>/<c>super.insertString</c> pair).</summary>
    Inserted,

    /// <summary>Java returned without inserting anything.</summary>
    Rejected,

    /// <summary>Java reached <c>ADialog.beep()</c> (no insert); the caller signals it.</summary>
    RejectedWithBeep,
}
