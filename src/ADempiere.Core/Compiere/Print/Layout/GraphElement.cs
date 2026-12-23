using Compiere.Model;

namespace Compiere.Print.Layout;

/// <summary>
/// Graphic element.
/// Port of <c>org.compiere.print.layout.GraphElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.geom.Point2D</c> →
/// <see cref="PointSpec"/>; <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>org.compiere.print.MPrintGraph</c> → <see cref="MPrintGraph"/>.</item>
/// <item>The Java class is inert, and the port keeps that exactly: the constructor ignores its <c>MPrintGraph</c>
/// argument (its Java body is empty), <see cref="CalculateSize"/> returns <see langword="false"/> without setting
/// <c>p_width</c>/<c>p_height</c>, and <see cref="Paint"/> draws nothing. The actual chart drawing lived in
/// <c>MPrintGraph</c>'s iText graph layer (<c>com.itextpdf</c>), which is not part of this port; there is therefore no
/// geometry in this element to reproduce and no placeholder is invented for it.</item>
/// <item>A consequence of the Java <c>calculateSize</c> contract is preserved: because it returns
/// <see langword="false"/>, <see cref="PrintElement.GetWidth"/> / <see cref="PrintElement.GetHeight"/> keep calling it
/// on every access (<c>p_sizeCalculated</c> never becomes <see langword="true"/>), exactly as in Java.</item>
/// </list>
/// </remarks>
public class GraphElement : PrintElement
{
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="pg">graph model (unused, as in Java).</param>
    public GraphElement(MPrintGraph pg)
    {
        //	The Java constructor body is empty; the parameter is unused there as well.
        _ = pg;
    }   //	GraphElement

    /// <summary>
    /// Lays out and calculates the size (Java returns <see langword="false"/> and never sizes the element).
    /// </summary>
    /// <returns><see langword="false"/>.</returns>
    protected override bool CalculateSize()
    {
        return false;
    }   //	calculateSize

    /// <summary>
    /// Paints/prints the element (draws nothing, as in Java).
    /// </summary>
    /// <param name="g2D">graphics surface.</param>
    /// <param name="pageNo">page number for multi-page support (<c>0</c> = header/footer).</param>
    /// <param name="pageStart">top-left location of the page.</param>
    /// <param name="ctx">context.</param>
    /// <param name="isView">whether this is the online view (ids are links).</param>
    public override void Paint(PrintSurface g2D, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
    }   //	paint
}
