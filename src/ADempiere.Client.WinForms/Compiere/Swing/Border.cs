namespace Compiere.Swing;

/// <summary>
/// A border around a control. Port of <c>javax.swing.border.Border</c>.
/// </summary>
/// <remarks>
/// <para>Java paints a border through the component's <c>JComponent.paintBorder</c>, and its insets take part in the
/// component's layout. WinForms has no per-control border object for arbitrary borders, so the port keeps the same border
/// model and applies it two ways: the control's <see cref="Control.Padding"/> receives the insets, and the border is painted
/// in the control's <c>Paint</c> handler (see <see cref="BorderSupport"/>).</para>
/// <para>Coordinates are control-relative: <paramref name="x"/>/<paramref name="y"/> are the top-left of the border
/// rectangle, which is the control's client origin for the ported controls.</para>
/// </remarks>
public interface Border
{
    /// <summary>Paints the border (Java <c>paintBorder</c>).</summary>
    /// <param name="c">the control being painted.</param>
    /// <param name="g">the graphics.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    void PaintBorder(Control c, Graphics g, int x, int y, int width, int height);

    /// <summary>The border insets (Java <c>getBorderInsets(Component)</c>).</summary>
    /// <param name="c">the control, or <see langword="null"/>.</param>
    /// <returns>the insets as padding.</returns>
    Padding GetBorderInsets(Control? c);

    /// <summary>The border insets, reusing the caller's values (Java <c>getBorderInsets(Component, Insets)</c>).</summary>
    /// <param name="c">the control, or <see langword="null"/>.</param>
    /// <param name="insets">the values to reuse.</param>
    /// <returns>the insets.</returns>
    Padding GetBorderInsets(Control? c, Padding insets);

    /// <summary>Whether the border fills its area completely (Java <c>isBorderOpaque</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsBorderOpaque();
}
