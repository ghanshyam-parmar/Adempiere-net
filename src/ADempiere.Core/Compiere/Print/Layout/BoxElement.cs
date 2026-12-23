using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// Line/box element: draws the line, rectangle, 3D rectangle, oval or round rectangle of a print-format item.
/// Port of <c>org.compiere.print.layout.BoxElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.Color</c> → <see cref="Rgb"/>;
/// <c>java.awt.BasicStroke</c> → <see cref="StrokeSpec"/>; <c>java.awt.geom.Point2D</c> →
/// <see cref="PointSpec"/>. The graphics calls (<c>setColor</c>/<c>setStroke</c>/<c>drawLine</c>/<c>fillRect</c>/…)
/// keep their Java order and integer coordinates.</item>
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object.</item>
/// <item>Java compares <c>getPrintFormatType()</c>/<c>getShapeType()</c> with <c>String.equals</c>; the port compares
/// the same strings with <c>==</c> (value equality). Java would throw on a null print-format type, the port simply takes
/// the rectangle branch; both branches require the item to be a box, which guarantees the type is set.</item>
/// </list>
/// </remarks>
public class BoxElement : PrintElement
{
    /// <summary>The item.</summary>
    private MPrintFormatItem? m_item = null;

    /// <summary>The colour.</summary>
    private Rgb m_color = Rgb.Black;

    /// <summary>Creates a box element.</summary>
    /// <param name="item">The print-format item; ignored unless it is a line or rectangle.</param>
    /// <param name="color">The colour.</param>
    public BoxElement(MPrintFormatItem? item, Rgb color)
        : base()
    {
        if (item != null && item.IsTypeBox())
        {
            m_item = item;
            m_color = color;
        }
    }

    /// <summary>Calculates the size.</summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    protected override bool CalculateSize()
    {
        p_width = 0;
        p_height = 0;
        if (m_item == null)
        {
            return true;
        }

        p_width = m_item.MaxWidth;
        p_height = m_item.MaxHeight;
        return true;
    }

    /// <summary>Paints the element.</summary>
    /// <param name="g2D">The graphics surface.</param>
    /// <param name="pageNo">The page number.</param>
    /// <param name="pageStart">The start of the page.</param>
    /// <param name="ctx">The context.</param>
    /// <param name="isView">Whether this is the online view.</param>
    public override void Paint(PrintSurface g2D, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        if (m_item == null)
        {
            return;
        }

        //
        g2D.SetColor(m_color);
        var s = new StrokeSpec(m_item.LineWidth);
        g2D.SetStroke(s);
        //
        var location = GetAbsoluteLocation(pageStart);
        var x = (int)location.X;
        var y = (int)location.Y;

        var width = m_item.MaxWidth;
        var height = m_item.MaxHeight;

        if (m_item.PrintFormatType == MPrintFormatItem.PRINTFORMATTYPE_Line)
        {
            g2D.DrawLine(x, y, x + width, y + height);
        }
        else
        {
            DrawShape(g2D, x, y, width, height);
        }
    }

    /// <summary>Draws the element at an absolute position (used by the table element for inline boxes).</summary>
    /// <param name="g2D">The graphics surface.</param>
    /// <param name="x">The absolute x.</param>
    /// <param name="y">The absolute y.</param>
    public void Draw(PrintSurface g2D, int x, int y)
    {
        if (m_item == null)
        {
            return;
        }

        //
        g2D.SetColor(m_color);
        var s = new StrokeSpec(m_item.LineWidth);
        g2D.SetStroke(s);

        var width = m_item.MaxWidth;
        var height = m_item.MaxHeight;

        if (m_item.PrintFormatType == MPrintFormatItem.PRINTFORMATTYPE_Line)
        {
            g2D.DrawLine(x, y, x + width, y + height);
        }
        else
        {
            DrawShape(g2D, x, y, width, height);
        }
    }

    /// <summary>
    /// Draws the configured shape (Java's inline <c>else</c> branch of <c>paint</c>/<c>draw</c>, which is byte-for-byte
    /// identical in both Java methods).
    /// </summary>
    /// <param name="g2D">The graphics surface.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private void DrawShape(PrintSurface g2D, int x, int y, int width, int height)
    {
        var item = m_item!;
        var type = item.ShapeType ?? string.Empty;
        if (item.IsFilledRectangle == "Y")
        {
            if (type == MPrintFormatItem.SHAPETYPE_3DRectangle)
            {
                g2D.Fill3DRect(x, y, width, height, true);
            }
            else if (type == MPrintFormatItem.SHAPETYPE_Oval)
            {
                g2D.FillOval(x, y, width, height);
            }
            else if (type == MPrintFormatItem.SHAPETYPE_RoundRectangle)
            {
                g2D.FillRoundRect(x, y, width, height, item.ArcDiameter, item.ArcDiameter);
            }
            else
            {
                g2D.FillRect(x, y, width, height);
            }
        }
        else
        {
            if (type == MPrintFormatItem.SHAPETYPE_3DRectangle)
            {
                g2D.Draw3DRect(x, y, width, height, true);
            }
            else if (type == MPrintFormatItem.SHAPETYPE_Oval)
            {
                g2D.DrawOval(x, y, width, height);
            }
            else if (type == MPrintFormatItem.SHAPETYPE_RoundRectangle)
            {
                g2D.DrawRoundRect(x, y, width, height, item.ArcDiameter, item.ArcDiameter);
            }
            else
            {
                g2D.DrawRect(x, y, width, height);
            }
        }
    }
}
