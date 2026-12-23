using System.Text;

namespace Compiere.Print.Layout;

/// <summary>
/// HTML form print element.
/// Restrictions: label is not printed; alignment is ignored.
/// Port of <c>org.compiere.print.layout.HTMLElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.Rectangle</c> →
/// <see cref="RectangleSpec"/>; <c>java.awt.geom.Point2D</c> → <see cref="PointSpec"/> (see
/// <see cref="PrintElement"/>).</item>
/// <item>The actual HTML rendering lives in <see cref="HTMLRenderer"/>: Java extends
/// <c>javax.swing.text.View</c>, which has no counterpart in this port, so only the box layout (the allocation the
/// renderer reports and paints into) is calculated here and the renderer is delegated to by its own public API.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/>; <c>String.trim().toUpperCase()</c> →
/// <see cref="string.Trim()"/>/<see cref="string.ToUpperInvariant"/> (invariant casing; Java used the default
/// locale, which only matters for non-ASCII tags, and the test compares against the ASCII tag <c>&lt;HTML&gt;</c>).</item>
/// </list>
/// </remarks>
public class HTMLElement : PrintElement
{
    /// <summary>HTML string constructor.</summary>
    /// <param name="html">The html code.</param>
    /// <exception cref="ArgumentException">When <paramref name="html"/> is <see langword="null"/> or empty.</exception>
    public HTMLElement(string? html)
    {
        if (html is null || html.Length == 0)
        {
            throw new ArgumentException("HTMLElement is null");
        }

        log.Fine("Length=" + html.Length);
        //	Create View
        m_renderer = HTMLRenderer.Get(html);
    }

    /// <summary>View for printing (Java <c>m_renderer</c>).</summary>
    private HTMLRenderer m_renderer;

    /// <summary>
    /// Lays out and calculates the size, setting <see cref="PrintElement.p_width"/> and
    /// <see cref="PrintElement.p_height"/>.
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool CalculateSize()
    {
        if (p_sizeCalculated)
        {
            return true;
        }

        //
        p_height = m_renderer.GetHeight();
        p_width = m_renderer.GetWidth();

        //	Limits
        if (p_maxWidth != 0f)
        {
            p_width = p_maxWidth;
        }

        if (p_maxHeight != 0f)
        {
            if (p_maxHeight == -1f) //	one line only
            {
                p_height = m_renderer.GetHeightOneLine();
            }
            else
            {
                p_height = p_maxHeight;
            }
        }

        //	System.out.println("HTMLElement.calculate size - Width="
        //		+ p_width + "(" + p_maxWidth + ") - Height=" + p_height + "(" + p_maxHeight + ")");
        //
        m_renderer.SetAllocation((int)p_width, (int)p_height);
        return true;
    }

    /// <summary>
    /// Paints/prints the element and calculates the actual size.
    /// The text is printed in the topmost left position - i.e. the leading is below the line.
    /// </summary>
    /// <param name="surface">The device surface (Java <c>Graphics2D</c>).</param>
    /// <param name="pageNo">The page number for multi-page support (<c>0</c> = header/footer) - ignored.</param>
    /// <param name="pageStart">The top-left location of the page.</param>
    /// <param name="ctx">The print context.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    public override void Paint(PrintSurface surface, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        //	36.0/137.015625, Clip=java.awt.Rectangle[x=0,y=0,width=639,height=804], Translate=1.0/56.0, ...
        //	log.finest( "HTMLElement.paint", p_pageLocation.x + "/" + p_pageLocation.y
        //		+ ", Clip=" + g2D.getClip() ...);
        //
        PointSpec location = GetAbsoluteLocation(pageStart);
        //	log.finest( "HTMLElement.paint - PageStart=" + pageStart + ", Location=" + location);
        //
        RectangleSpec allocation = m_renderer.GetAllocation();
        surface.Translate((float)location.X, (float)location.Y);
        m_renderer.Paint(surface, allocation);
        surface.Translate((float)-location.X, (float)-location.Y);
    }

    /// <summary>String representation.</summary>
    /// <returns>The info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("HTMLElement[");
        sb.Append("Bounds=").Append(GetBounds())
            .Append(",Height=").Append(p_height).Append('(').Append(p_maxHeight)
            .Append("),Width=").Append(p_width).Append('(').Append(p_maxHeight)
            .Append("),PageLocation=").Append(p_pageLocation).Append(" - ");
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Whether the content is HTML.</summary>
    /// <param name="content">The content.</param>
    /// <returns><see langword="true"/> when the content is HTML.</returns>
    public static bool IsHTML(object? content)
    {
        if (content is null)
        {
            return false;
        }

        string s = content.ToString() ?? "";
        if (s.Length < 20) //	assumption
        {
            return false;
        }

        s = s.Trim().ToUpperInvariant();
        if (s.StartsWith("<HTML>", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }
}
