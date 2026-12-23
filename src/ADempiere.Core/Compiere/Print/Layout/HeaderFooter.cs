using Compiere.Model;

namespace Compiere.Print.Layout;

/// <summary>
/// Header/Footer content of a print layout: the print elements painted on every page (header and footer area).
/// Port of <c>org.compiere.print.layout.HeaderFooter</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.Rectangle</c> →
/// <see cref="RectangleSpec"/>; <c>java.awt.Point</c> → <see cref="PointSpec"/>; <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object.</item>
/// <item><c>java.util.ArrayList&lt;PrintElement&gt;</c> → <see cref="List{T}"/>; the cached
/// <c>PrintElement[] m_pe</c> remains a <c>PrintElement[]?</c> with the same invalidation rule
/// (<see cref="AddElement"/> clears it, <see cref="GetElements"/> rebuilds it).</item>
/// <item>Java's <c>m_ctx</c> is a <c>Properties</c> instance that the elements read; the port keeps the same
/// dictionary instance and passes it to <see cref="PrintElement.Paint"/> unchanged, so context edits made by the
/// layout engine are visible to the header/footer elements exactly as in Java.</item>
/// </list>
/// Like Java, this class is not a <see cref="PrintElement"/>: it groups elements and forwards the page paint to them
/// with page number <c>0</c> (header/footer), so page-dependent elements (e.g. <c>@Page@</c>) render their header form.
/// </remarks>
public class HeaderFooter
{
    /// <summary>Context (Java <c>m_ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Header/Footer content (Java <c>m_elements</c>).</summary>
    private readonly List<PrintElement> m_elements = [];

    /// <summary>Header/Footer content as array (Java <c>m_pe</c>).</summary>
    private PrintElement[]? m_pe;

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    public HeaderFooter(IDictionary<string, object?> ctx)
    {
        m_ctx = ctx;
    }   //	HeaderFooter

    /// <summary>
    /// Adds a print element to the header/footer.
    /// </summary>
    /// <param name="element">print element (ignored when <see langword="null"/>, as in Java).</param>
    public void AddElement(PrintElement? element)
    {
        if (element is not null)
        {
            m_elements.Add(element);
        }

        m_pe = null;
    }   //	addElement

    /// <summary>
    /// Gets the elements.
    /// </summary>
    /// <returns>array of elements.</returns>
    public PrintElement[] GetElements()
    {
        var elements = m_pe;
        if (elements is null)
        {
            elements = new PrintElement[m_elements.Count];
            m_elements.CopyTo(elements);
            m_pe = elements;
        }

        return elements;
    }   //	getElements

    /// <summary>
    /// Paints the page header/footer on the graphics surface in the bounds.
    /// </summary>
    /// <param name="g2D">graphics surface.</param>
    /// <param name="bounds">page bounds.</param>
    /// <param name="isView">whether this is the online view (ids are links).</param>
    public void Paint(PrintSurface g2D, RectangleSpec bounds, bool isView)
    {
        //	Java: Point pageStart = new Point(bounds.getLocation()) - a copy of the bounds origin.
        var pageStart = new PointSpec(bounds.X, bounds.Y);
        var elements = GetElements();
        for (var i = 0; i < elements.Length; i++)
        {
            elements[i].Paint(g2D, 0, pageStart, m_ctx, isView);
        }
    }   //	paint

    /// <summary>
    /// Gets the drill-down value.
    /// </summary>
    /// <param name="relativePoint">relative point.</param>
    /// <returns>the query when found, otherwise <see langword="null"/>.</returns>
    public MQuery? GetDrillDown(PointSpec relativePoint)
    {
        MQuery? retValue = null;
        for (var i = 0; i < m_elements.Count && retValue is null; i++)
        {
            var element = m_elements[i];
            retValue = element.GetDrillDown(relativePoint, 1);
        }

        return retValue;
    }   //	getDrillDown
}
