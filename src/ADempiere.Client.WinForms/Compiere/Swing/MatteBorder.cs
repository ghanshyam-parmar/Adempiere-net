namespace Compiere.Swing;

/// <summary>
/// A border that fills its inset area with a solid colour or a tiled image. Port of
/// <c>javax.swing.border.MatteBorder</c>.
/// </summary>
public class MatteBorder : AbstractBorder
{
    private readonly Padding m_insets;
    private readonly Color? m_color;
    private readonly Image? m_tileIcon;

    /// <summary>Creates a solid matte border (Java <c>MatteBorder(int, int, int, int, Color)</c>).</summary>
    /// <param name="top">top inset.</param>
    /// <param name="left">left inset.</param>
    /// <param name="bottom">bottom inset.</param>
    /// <param name="right">right inset.</param>
    /// <param name="color">the colour.</param>
    public MatteBorder(int top, int left, int bottom, int right, Color color)
        : this(new Padding(left, top, right, bottom), color, null)
    {
    }

    /// <summary>Creates an image matte border (Java <c>MatteBorder(int, int, int, int, Icon)</c>).</summary>
    /// <param name="top">top inset.</param>
    /// <param name="left">left inset.</param>
    /// <param name="bottom">bottom inset.</param>
    /// <param name="right">right inset.</param>
    /// <param name="tileIcon">the tile image.</param>
    public MatteBorder(int top, int left, int bottom, int right, Image tileIcon)
        : this(new Padding(left, top, right, bottom), null, tileIcon)
    {
    }

    /// <summary>Creates a matte border (Java <c>MatteBorder(Insets, Color)</c>).</summary>
    /// <param name="insets">the insets.</param>
    /// <param name="color">the colour.</param>
    public MatteBorder(Padding insets, Color color)
        : this(insets, color, null)
    {
    }

    /// <summary>Creates a matte border (Java <c>MatteBorder(Insets, Icon)</c>).</summary>
    /// <param name="insets">the insets.</param>
    /// <param name="tileIcon">the tile image.</param>
    public MatteBorder(Padding insets, Image tileIcon)
        : this(insets, null, tileIcon)
    {
    }

    private MatteBorder(Padding insets, Color? color, Image? tileIcon)
    {
        m_insets = insets;
        m_color = color;
        m_tileIcon = tileIcon;
    }

    /// <summary>The border insets (Java <c>getBorderInsets</c>).</summary>
    /// <returns>the insets.</returns>
    public Padding GetMatteInsets() => m_insets;

    /// <summary>The matte colour, or <see langword="null"/> (Java <c>getMatteColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color? GetMatteColor() => m_color;

    /// <summary>The tile image, or <see langword="null"/> (Java <c>getTileIcon</c>).</summary>
    /// <returns>the image.</returns>
    public Image? GetTileIcon() => m_tileIcon;

    /// <inheritdoc />
    public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
    {
        var insets = m_insets;
        if (insets.Left < 0 || insets.Top < 0 || insets.Right < 0 || insets.Bottom < 0)
        {
            return;
        }

        if (m_tileIcon is not null)
        {
            using var brush = new TextureBrush(m_tileIcon);
            PaintAreas(g, brush, insets, x, y, width, height);
            return;
        }

        if (m_color is null)
        {
            return;
        }

        using var solid = new SolidBrush(m_color.Value);
        PaintAreas(g, solid, insets, x, y, width, height);
    }

    /// <summary>Fills the four matte areas.</summary>
    /// <param name="g">the graphics.</param>
    /// <param name="brush">the brush.</param>
    /// <param name="insets">the insets.</param>
    /// <param name="x">x position.</param>
    /// <param name="y">y position.</param>
    /// <param name="width">width.</param>
    /// <param name="height">height.</param>
    private static void PaintAreas(Graphics g, Brush brush, Padding insets, int x, int y, int width, int height)
    {
        g.FillRectangle(brush, x, y, width, insets.Top);										//	top
        g.FillRectangle(brush, x, y + height - insets.Bottom, width, insets.Bottom);			//	bottom
        g.FillRectangle(brush, x, y + insets.Top, insets.Left, height - insets.Top - insets.Bottom);	//	left
        g.FillRectangle(brush, x + width - insets.Right, y + insets.Top, insets.Right,
            height - insets.Top - insets.Bottom);											//	right
    }

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c) => m_insets;

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c, Padding insets) => m_insets;

    /// <inheritdoc />
    public override bool IsBorderOpaque() => true;
}
