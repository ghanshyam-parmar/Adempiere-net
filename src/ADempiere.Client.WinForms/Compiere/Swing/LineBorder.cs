using System.Drawing.Drawing2D;

namespace Compiere.Swing;

/// <summary>
/// A line border. Port of <c>javax.swing.border.LineBorder</c>.
/// </summary>
public class LineBorder : AbstractBorder
{
    /// <summary>The thickness (Java <c>thickness</c>).</summary>
    private readonly int m_thickness;

    /// <summary>The line colour (Java <c>lineColor</c>).</summary>
    private readonly Color m_lineColor;

    /// <summary>Whether corners are rounded (Java <c>roundedCorners</c>).</summary>
    private readonly bool m_roundedCorners;

    /// <summary>Creates a one-pixel black border (Java <c>LineBorder(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public LineBorder(Color color)
        : this(color, 1, false)
    {
    }

    /// <summary>Creates a border (Java <c>LineBorder(Color, int)</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <param name="thickness">the thickness.</param>
    public LineBorder(Color color, int thickness)
        : this(color, thickness, false)
    {
    }

    /// <summary>Creates a border (Java <c>LineBorder(Color, int, boolean)</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <param name="thickness">the thickness.</param>
    /// <param name="roundedCorners">whether corners are rounded.</param>
    public LineBorder(Color color, int thickness, bool roundedCorners)
    {
        m_lineColor = color;
        m_thickness = thickness;
        m_roundedCorners = roundedCorners;
    }

    /// <summary>The line colour (Java <c>getLineColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color GetLineColor() => m_lineColor;

    /// <summary>The thickness (Java <c>getThickness</c>).</summary>
    /// <returns>the thickness.</returns>
    public int GetThickness() => m_thickness;

    /// <summary>Whether corners are rounded (Java <c>getRoundedCorners</c>).</summary>
    /// <returns>the flag.</returns>
    public bool GetRoundedCorners() => m_roundedCorners;

    /// <inheritdoc />
    public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
    {
        if (m_thickness <= 0 || width <= 0 || height <= 0)
        {
            return;
        }

        var half = m_thickness / 2f;
        using var pen = new Pen(m_lineColor, m_thickness);
        if (!m_roundedCorners)
        {
            g.DrawRectangle(pen, x + half, y + half, width - m_thickness, height - m_thickness);
            return;
        }

        //	Java rounds with a diameter of 2*thickness.
        var diameter = Math.Max(1, m_thickness * 2);
        using var path = new GraphicsPath();
        path.AddArc(x + half, y + half, diameter, diameter, 180, 90);
        path.AddArc(x + width - diameter - half, y + half, diameter, diameter, 270, 90);
        path.AddArc(x + width - diameter - half, y + height - diameter - half, diameter, diameter, 0, 90);
        path.AddArc(x + half, y + height - diameter - half, diameter, diameter, 90, 90);
        path.CloseFigure();
        g.DrawPath(pen, path);
    }

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c) => new(m_thickness);

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c, Padding insets) => new(m_thickness);

    /// <inheritdoc />
    public override bool IsBorderOpaque() => m_thickness > 0;
}
