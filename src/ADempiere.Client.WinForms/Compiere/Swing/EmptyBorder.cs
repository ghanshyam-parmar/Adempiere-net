namespace Compiere.Swing;

/// <summary>
/// A border that paints nothing but reserves space. Port of <c>javax.swing.border.EmptyBorder</c>.
/// </summary>
public class EmptyBorder : AbstractBorder
{
    private readonly Padding m_insets;

    /// <summary>Creates a border with the same inset on all sides (Java <c>EmptyBorder(int)</c>).</summary>
    /// <param name="border">the inset.</param>
    public EmptyBorder(int border)
        : this(new Padding(border))
    {
    }

    /// <summary>Creates a border with the given insets (Java <c>EmptyBorder(int, int, int, int)</c>).</summary>
    /// <param name="top">top inset.</param>
    /// <param name="left">left inset.</param>
    /// <param name="bottom">bottom inset.</param>
    /// <param name="right">right inset.</param>
    public EmptyBorder(int top, int left, int bottom, int right)
        : this(new Padding(left, top, right, bottom))
    {
    }

    /// <summary>Creates a border from padding (Java <c>EmptyBorder(Insets)</c>; <c>Insets</c> is <see cref="Padding"/>).</summary>
    /// <param name="insets">the insets.</param>
    public EmptyBorder(Padding insets) => m_insets = insets;

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c) => m_insets;

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c, Padding insets) => m_insets;

    /// <inheritdoc />
    public override bool IsBorderOpaque() => false;
}
