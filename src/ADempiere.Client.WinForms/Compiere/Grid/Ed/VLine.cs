using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Horizontal line with a header text, used as a separator border in forms. Port of <c>org.compiere.grid.ed.VLine</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractBorder</c> and paints in <c>paintBorder</c>; the port extends <see cref="AbstractBorder"/> and
/// paints in <see cref="PaintBorder"/> with the same geometry (a dark line plus a white highlight, header above it).</para>
/// <para><b>Documented substitutions:</b> the Java <c>Graphics.create()/translate</c> copy becomes the explicit
/// <paramref name="x"/>/<paramref name="y"/> offsets, and <c>drawString</c>'s baseline coordinate (Java) becomes a top-left
/// coordinate adjusted by the font height (GDI+); the visible placement is the same.</para>
/// </remarks>
public class VLine : AbstractBorder
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -3510090015856709962L;

    /// <summary>Gap between elements (Java <c>GAP</c>).</summary>
    public const int GAP = 5;

    /// <summary>Space for characters below the line (Java <c>SPACE</c>; used in <c>VPanel</c>).</summary>
    public const int SPACE = 4;

    /// <summary>The header (Java <c>m_header</c>).</summary>
    private string m_header = string.Empty;

    /// <summary>The header font (Java <c>m_font</c>).</summary>
    private readonly Font m_font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();

    /// <summary>The header colour (Java <c>m_color</c>).</summary>
    private readonly Color m_color = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();

    /// <summary>Creates a line without a header (Java <c>VLine()</c>).</summary>
    public VLine()
        : this(string.Empty)
    {
    }

    /// <summary>Creates a line with a header (Java <c>VLine(String)</c>).</summary>
    /// <param name="header">the header; <c>_</c> is replaced by a space.</param>
    public VLine(string? header)
    {
        SetHeader(header);
    }

    /// <summary>Paints the line (Java <c>paintBorder</c>).</summary>
    /// <param name="c">the control.</param>
    /// <param name="g">the graphics.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
        => PaintLine(c, g, x, y, width, height);

    /// <summary>Paints the line and header (Java <c>paintLine</c>).</summary>
    /// <param name="c">the control.</param>
    /// <param name="g">the graphics.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    private void PaintLine(Control c, Graphics g, int x, int y, int w, int h)
    {
        var lineY = y + h - SPACE;
        //	Line.
        using (var dark = new Pen(Color.DarkGray))
        {
            g.DrawLine(dark, x + GAP, lineY, x + w - GAP, lineY);
        }

        using (var white = new Pen(Color.White))
        {
            g.DrawLine(white, x + GAP, lineY + 1, x + w - GAP, lineY + 1);	//	last part of line
        }

        if (m_header.Length == 0)
        {
            return;
        }

        //	Header text.
        using var brush = new SolidBrush(m_color);
        if (!Language.GetLoginLanguage().IsLeftToRight())
        {
            //	Java has an empty branch here; the text stays at the left.
        }

        g.DrawString(m_header, m_font, brush, x + GAP, lineY - 1 - m_font.Height);
        _ = c;
    }

    /// <summary>Sets the header; <c>_</c> becomes a space (Java <c>setHeader</c>).</summary>
    /// <param name="newHeader">the header.</param>
    public void SetHeader(string? newHeader) => m_header = (newHeader ?? string.Empty).Replace('_', ' ');

    /// <summary>The header (Java <c>getHeader</c>).</summary>
    /// <returns>the header.</returns>
    public string GetHeader() => m_header;
}
