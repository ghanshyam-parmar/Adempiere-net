namespace Compiere.Swing;

/// <summary>
/// A border made of an outer and an inner border. Port of <c>javax.swing.border.CompoundBorder</c>.
/// </summary>
public class CompoundBorder : AbstractBorder
{
    private readonly Border? m_outsideBorder;
    private readonly Border? m_insideBorder;

    /// <summary>Creates an empty compound border (Java <c>CompoundBorder()</c>).</summary>
    public CompoundBorder()
        : this(null, null)
    {
    }

    /// <summary>Creates a compound border (Java <c>CompoundBorder(Border, Border)</c>).</summary>
    /// <param name="outsideBorder">the outer border.</param>
    /// <param name="insideBorder">the inner border.</param>
    public CompoundBorder(Border? outsideBorder, Border? insideBorder)
    {
        m_outsideBorder = outsideBorder;
        m_insideBorder = insideBorder;
    }

    /// <summary>The outer border (Java <c>getOutsideBorder</c>).</summary>
    /// <returns>the border, or <see langword="null"/>.</returns>
    public Border? GetOutsideBorder() => m_outsideBorder;

    /// <summary>The inner border (Java <c>getInsideBorder</c>).</summary>
    /// <returns>the border, or <see langword="null"/>.</returns>
    public Border? GetInsideBorder() => m_insideBorder;

    /// <inheritdoc />
    public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
    {
        m_outsideBorder?.PaintBorder(c, g, x, y, width, height);
        if (m_insideBorder is null)
        {
            return;
        }

        var insets = GetBorderInsets(c);
        var state = g.Save();
        try
        {
            g.TranslateTransform(insets.Left, insets.Top);
            m_insideBorder.PaintBorder(c, g, x, y, width - insets.Horizontal, height - insets.Vertical);
        }
        finally
        {
            g.Restore(state);
        }
    }

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c)
    {
        var outside = m_outsideBorder?.GetBorderInsets(c) ?? Padding.Empty;
        if (m_insideBorder is null)
        {
            return outside;
        }

        var inside = m_insideBorder.GetBorderInsets(c);
        return new Padding(
            outside.Left + inside.Left,
            outside.Top + inside.Top,
            outside.Right + inside.Right,
            outside.Bottom + inside.Bottom);
    }

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c, Padding insets) => GetBorderInsets(c);

    /// <inheritdoc />
    public override bool IsBorderOpaque()
        => (m_outsideBorder?.IsBorderOpaque() ?? true) && (m_insideBorder?.IsBorderOpaque() ?? true);
}
