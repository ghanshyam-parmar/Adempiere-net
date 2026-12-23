using System.Globalization;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// A layout page: the elements printed on it, its background image and the print context values it sets.
/// Port of <c>org.compiere.print.layout.Page</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.Rectangle</c> →
/// <see cref="RectangleSpec"/>; <c>java.awt.Point</c>/<c>java.awt.geom.Point2D</c> → <see cref="PointSpec"/>;
/// <c>java.awt.Image</c> → <see cref="PrintImage"/>; <c>java.awt.Color</c> → <see cref="Rgb"/>.</item>
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object. The page writes its
/// context values with the same dictionary keys as Java (<c>Page.CONTEXT_*</c>); <c>Properties.put</c> and the indexer
/// are the same operation.</item>
/// <item><c>m_elements.stream().forEach(...)</c> → a <c>foreach</c> over the same <see cref="List{T}"/>.</item>
/// <item><c>String.valueOf(int)</c> → the invariant-culture <c>int.ToString</c> (Java is always invariant).</item>
/// </list>
/// </remarks>
public class Page
{
    /// <summary>Current page number (set here).</summary>
    public const string CONTEXT_PAGE = "*Page";

    /// <summary>Page count (set in the layout engine).</summary>
    public const string CONTEXT_PAGECOUNT = "*PageCount";

    /// <summary>Multi-page info (set here).</summary>
    public const string CONTEXT_MULTIPAGE = "*MultiPageInfo";

    /// <summary>Copy info (set here).</summary>
    public const string CONTEXT_COPY = "*CopyInfo";

    /// <summary>Report name (set in the layout engine).</summary>
    public const string CONTEXT_REPORTNAME = "*ReportName";

    /// <summary>Report header (set in the layout engine).</summary>
    public const string CONTEXT_HEADER = "*Header";

    /// <summary>Current date (set in the layout engine).</summary>
    public const string CONTEXT_DATE = "*CurrentDate";

    /// <summary>Current time (set in the layout engine).</summary>
    public const string CONTEXT_TIME = "*CurrentDateTime";

    /// <summary>Page number.</summary>
    private readonly int m_pageNo;

    /// <summary>Page count.</summary>
    private int m_pageCount = 1;

    /// <summary>Page info.</summary>
    private string? m_pageInfo;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Page content.</summary>
    private readonly List<PrintElement> m_elements = [];

    /// <summary>Background image.</summary>
    private PrintImage? m_image = null;

    /// <summary>Creates the layout for a page.</summary>
    /// <param name="ctx">The context.</param>
    /// <param name="pageNo">The page number.</param>
    public Page(IDictionary<string, object?> ctx, int pageNo)
    {
        m_ctx = ctx;
        m_pageNo = pageNo;
        if (m_pageInfo == null || m_pageInfo.Length == 0)
        {
            m_pageInfo = m_pageNo.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Gets the page number.</summary>
    /// <returns>The page number.</returns>
    public int GetPageNo()
    {
        return m_pageNo;
    }

    /// <summary>Gets the page info.</summary>
    /// <returns>The page info.</returns>
    public string? GetPageInfo()
    {
        return m_pageInfo;
    }

    /// <summary>Sets the page info (enhanced page number, e.g. <c>7(2,3)</c>).</summary>
    /// <param name="pageInfo">The page info.</param>
    public void SetPageInfo(string? pageInfo)
    {
        if (m_pageInfo == null || m_pageInfo.Length == 0)
        {
            m_pageInfo = m_pageNo.ToString(CultureInfo.InvariantCulture);
        }

        m_pageInfo = pageInfo;
    }

    /// <summary>Sets the page count.</summary>
    /// <param name="pageCount">The page count.</param>
    public void SetPageCount(int pageCount)
    {
        m_pageCount = pageCount;
    }

    /// <summary>Adds a print element to the page.</summary>
    /// <param name="element">The print element.</param>
    public void AddElement(PrintElement? element)
    {
        if (element != null)
        {
            m_elements.Add(element);
        }
    }

    /// <summary>Paints the page on the graphics surface within the bounds.</summary>
    /// <param name="g">The graphics surface.</param>
    /// <param name="bounds">The page bounds.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    /// <param name="isCopy">Whether this print is a copy.</param>
    public void Paint(PrintSurface g, RectangleSpec bounds, bool isView, bool isCopy)
    {
        m_ctx[CONTEXT_PAGE] = m_pageInfo;
        //
        var sb = new System.Text.StringBuilder();
        if (m_pageCount != 1) // Set to "Page 1 of 2".
        {
            sb.Append(Msg.GetMsg(m_ctx, "Page")).Append(' ')
                .Append(m_pageNo)
                .Append(' ').Append(Msg.GetMsg(m_ctx, "of")).Append(' ')
                .Append(m_pageCount);
        }
        else
        {
            sb.Append(' ');
        }

        m_ctx[CONTEXT_MULTIPAGE] = sb.ToString();
        //
        sb = new System.Text.StringBuilder();
        if (isCopy) // Set to "(Copy)".
        {
            sb.Append('(')
                .Append(Msg.GetMsg(m_ctx, "DocumentCopy"))
                .Append(')');
        }
        else
        {
            sb.Append(' ');
        }

        m_ctx[CONTEXT_COPY] = sb.ToString();

        // Paint background.
        g.SetColor(Rgb.White);
        g.FillRect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        //
        // Background image.
        if (m_image != null)
        {
            var x = (bounds.Width / 2) - (m_image.GetWidth(null) / 2);
            var y = (bounds.Height / 2) - (m_image.GetHeight(null) / 2);
            g.DrawImage(m_image, x, y);
        }

        //
        var pageStart = new PointSpec(bounds.X, bounds.Y);
        foreach (var printElement in m_elements)
        {
            printElement.Paint(g, m_pageNo, pageStart, m_ctx, isView);
        }
    }

    /// <summary>Gets the drill-down value.</summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <returns>The query when found, otherwise <see langword="null"/>.</returns>
    public MQuery? GetDrillDown(PointSpec relativePoint)
    {
        MQuery? retValue = null;
        for (var i = 0; i < m_elements.Count && retValue == null; i++)
        {
            var element = m_elements[i];
            retValue = element.GetDrillDown(relativePoint, m_pageNo);
        }

        return retValue;
    }

    /// <summary>Gets the drill-across value.</summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <returns>The query when found, otherwise <see langword="null"/>.</returns>
    public MQuery? GetDrillAcross(PointSpec relativePoint)
    {
        MQuery? retValue = null;
        for (var i = 0; i < m_elements.Count && retValue == null; i++)
        {
            var element = m_elements[i];
            retValue = element.GetDrillAcross(relativePoint, m_pageNo);
        }

        return retValue;
    }

    /// <summary>Sets the background image.</summary>
    /// <param name="image">The image.</param>
    public void SetBackgroundImage(PrintImage? image)
    {
        m_image = image;
    }

    /// <summary>Gets the background image.</summary>
    /// <returns>The background image, or <see langword="null"/>.</returns>
    public PrintImage? GetBackgroundImage()
    {
        return m_image;
    }

    /// <summary>String representation.</summary>
    /// <returns>The info.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("Page[");
        sb.Append(m_pageNo.ToString(CultureInfo.InvariantCulture)).Append(",Elements=").Append(m_elements.Count);
        sb.Append(']');
        return sb.ToString();
    }
}
