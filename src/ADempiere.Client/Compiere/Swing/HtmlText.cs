using System.Net;
using System.Text;

namespace Compiere.Swing;

/// <summary>
/// Converts the HTML tab/page titles Adempiere's Java code builds (<c>Msg.getMsg(...)</c> values wrapped in
/// <c>&lt;html&gt;…&lt;br&gt;…&lt;/html&gt;</c> so Swing can break a long tab name over two lines) into the plain single-line text a
/// WinForms <see cref="TabPage"/> can show.
/// </summary>
/// <remarks>
/// <para>Java's <c>JTabbedPane</c> renders the markup; WinForms renders the string literally, so an unconverted title displays as
/// <c>&lt;html&gt;Business&lt;br&gt;Partner&lt;/html&gt;</c> in the tab strip. This helper keeps every word, turns the line break into a
/// space (a WinForms tab title is one line) and decodes the entities the Adempiere messages use.</para>
/// <para><c>ADialog.MaskHtml</c> is the opposite direction (text → markup) and is not reusable here.</para>
/// </remarks>
public static class HtmlText
{
    /// <summary>
    /// Returns the plain text of a (possibly HTML) title.
    /// </summary>
    /// <param name="title">the title, with or without HTML markup.</param>
    /// <returns>the title as one line of plain text; the input unchanged when it has no markup.</returns>
    public static string ToPlainText(string? title)
    {
        if (string.IsNullOrEmpty(title) || title.IndexOf('<') < 0)
        {
            return title ?? string.Empty;
        }

        var trimmed = title.Trim();
        var isHtml = trimmed.StartsWith("<html", StringComparison.OrdinalIgnoreCase);
        var text = new StringBuilder(title.Length);

        for (var i = 0; i < title.Length; i++)
        {
            var ch = title[i];
            if (ch != '<')
            {
                _ = text.Append(ch);
                continue;
            }

            //	A markup tag: line breaks become a space, everything else is dropped.
            var end = title.IndexOf('>', i + 1);
            if (end < 0)
            {
                //	Not a well-formed tag: keep the character (it may be a literal '<').
                _ = text.Append(ch);
                continue;
            }

            var tag = title.Substring(i + 1, end - i - 1).Trim();
            if (tag.StartsWith("br", StringComparison.OrdinalIgnoreCase))
            {
                _ = text.Append(' ');
            }

            i = end;
        }

        var plain = WebUtility.HtmlDecode(text.ToString());

        //	Collapse the whitespace the markup left behind (Java's HTML renderer did the same).
        var collapsed = new StringBuilder(plain.Length);
        var lastWasSpace = false;
        foreach (var ch in plain)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (!lastWasSpace && collapsed.Length > 0)
                {
                    _ = collapsed.Append(' ');
                }

                lastWasSpace = true;
                continue;
            }

            _ = collapsed.Append(ch);
            lastWasSpace = false;
        }

        var result = collapsed.ToString().Trim();
        if (result.Length == 0)
        {
            return isHtml ? string.Empty : title;
        }

        //	`<html>x&nbsp;</html>` is Adempiere's "one line, no break" idiom: the space is not part of the name.
        return result.TrimEnd();
    }
}
