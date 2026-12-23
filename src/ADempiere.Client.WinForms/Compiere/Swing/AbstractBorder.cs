namespace Compiere.Swing;

/// <summary>
/// Base class for borders with default behaviour. Port of <c>javax.swing.border.AbstractBorder</c>.
/// </summary>
public abstract class AbstractBorder : Border
{
    /// <summary>Paints nothing (Java <c>paintBorder</c> default).</summary>
    /// <param name="c">the control.</param>
    /// <param name="g">the graphics.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    public virtual void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
    {
    }

    /// <summary>No insets (Java <c>getBorderInsets</c> default).</summary>
    /// <param name="c">the control.</param>
    /// <returns>empty padding.</returns>
    public virtual Padding GetBorderInsets(Control? c) => Padding.Empty;

    /// <summary>No insets (Java <c>getBorderInsets(Component, Insets)</c> default).</summary>
    /// <param name="c">the control.</param>
    /// <param name="insets">the values to reuse.</param>
    /// <returns>empty padding.</returns>
    public virtual Padding GetBorderInsets(Control? c, Padding insets) => GetBorderInsets(c);

    /// <summary>Not opaque (Java <c>isBorderOpaque</c> default).</summary>
    /// <returns><see langword="false"/>.</returns>
    public virtual bool IsBorderOpaque() => false;
}
