namespace Compiere.Swing;

/// <summary>
/// A raised or lowered 3D bevel. Port of <c>javax.swing.border.BevelBorder</c>.
/// </summary>
public class BevelBorder : AbstractBorder
{
    /// <summary>Raised bevel (Java <c>RAISED</c>).</summary>
    public const int RAISED = 0;

    /// <summary>Lowered bevel (Java <c>LOWERED</c>).</summary>
    public const int LOWERED = 1;

    private readonly int m_bevelType;
    private readonly Color? m_highlightOuterColor;
    private readonly Color? m_highlightInnerColor;
    private readonly Color? m_shadowOuterColor;
    private readonly Color? m_shadowInnerColor;

    /// <summary>Creates a bevel using the system colours (Java <c>BevelBorder(int)</c>).</summary>
    /// <param name="bevelType">the type.</param>
    public BevelBorder(int bevelType)
        : this(bevelType, null, null, null, null)
    {
    }

    /// <summary>Creates a bevel with explicit highlight/shadow colours (Java <c>BevelBorder(int, Color, Color)</c>).</summary>
    /// <param name="bevelType">the type.</param>
    /// <param name="highlight">the highlight colour.</param>
    /// <param name="shadow">the shadow colour.</param>
    public BevelBorder(int bevelType, Color highlight, Color shadow)
        : this(bevelType, highlight, highlight, shadow, shadow)
    {
    }

    /// <summary>Creates a fully specified bevel (Java <c>BevelBorder(int, Color, Color, Color, Color)</c>).</summary>
    /// <param name="bevelType">the type.</param>
    /// <param name="highlightOuterColor">outer highlight colour.</param>
    /// <param name="highlightInnerColor">inner highlight colour.</param>
    /// <param name="shadowOuterColor">outer shadow colour.</param>
    /// <param name="shadowInnerColor">inner shadow colour.</param>
    public BevelBorder(int bevelType, Color? highlightOuterColor, Color? highlightInnerColor, Color? shadowOuterColor,
        Color? shadowInnerColor)
    {
        m_bevelType = bevelType;
        m_highlightOuterColor = highlightOuterColor;
        m_highlightInnerColor = highlightInnerColor;
        m_shadowOuterColor = shadowOuterColor;
        m_shadowInnerColor = shadowInnerColor;
    }

    /// <summary>The bevel type (Java <c>getBevelType</c>).</summary>
    /// <returns>the type.</returns>
    public int GetBevelType() => m_bevelType;

    /// <summary>The outer highlight colour (Java <c>getHighlightOuterColor</c>).</summary>
    /// <param name="c">the control.</param>
    /// <returns>the colour.</returns>
    public Color GetHighlightOuterColor(Control? c) => m_highlightOuterColor ?? SystemColors.ControlLightLight;

    /// <summary>The inner highlight colour (Java <c>getHighlightInnerColor</c>).</summary>
    /// <param name="c">the control.</param>
    /// <returns>the colour.</returns>
    public Color GetHighlightInnerColor(Control? c) => m_highlightInnerColor ?? SystemColors.ControlLight;

    /// <summary>The outer shadow colour (Java <c>getShadowOuterColor</c>).</summary>
    /// <param name="c">the control.</param>
    /// <returns>the colour.</returns>
    public Color GetShadowOuterColor(Control? c) => m_shadowOuterColor ?? SystemColors.ControlDark;

    /// <summary>The inner shadow colour (Java <c>getShadowInnerColor</c>).</summary>
    /// <param name="c">the control.</param>
    /// <returns>the colour.</returns>
    public Color GetShadowInnerColor(Control? c) => m_shadowInnerColor ?? SystemColors.ControlDarkDark;

    /// <inheritdoc />
    public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
    {
        var raised = m_bevelType == RAISED;
        var topLeft = raised ? GetHighlightOuterColor(c) : GetShadowOuterColor(c);
        var topLeftInner = raised ? GetHighlightInnerColor(c) : GetShadowInnerColor(c);
        var bottomRight = raised ? GetShadowOuterColor(c) : GetHighlightOuterColor(c);
        var bottomRightInner = raised ? GetShadowInnerColor(c) : GetHighlightInnerColor(c);

        //	Outer edges.
        using (var pen = new Pen(topLeft))
        {
            g.DrawLine(pen, x, y, x + width - 1, y);
            g.DrawLine(pen, x, y, x, y + height - 1);
        }

        using (var pen = new Pen(bottomRight))
        {
            g.DrawLine(pen, x, y + height - 1, x + width - 1, y + height - 1);
            g.DrawLine(pen, x + width - 1, y, x + width - 1, y + height - 1);
        }

        //	Inner edges.
        using (var pen = new Pen(topLeftInner))
        {
            g.DrawLine(pen, x + 1, y + 1, x + width - 2, y + 1);
            g.DrawLine(pen, x + 1, y + 1, x + 1, y + height - 2);
        }

        using (var pen = new Pen(bottomRightInner))
        {
            g.DrawLine(pen, x + 1, y + height - 2, x + width - 2, y + height - 2);
            g.DrawLine(pen, x + width - 2, y + 1, x + width - 2, y + height - 2);
        }
    }

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c) => new(2);

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c, Padding insets) => new(2);

    /// <inheritdoc />
    public override bool IsBorderOpaque() => true;
}
