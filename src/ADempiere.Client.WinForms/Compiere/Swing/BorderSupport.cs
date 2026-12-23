namespace Compiere.Swing;

/// <summary>
/// Paints the border of a control. The .NET counterpart of the <c>JComponent</c> border painting the port's controls call
/// when a <see cref="Border"/> is set.
/// </summary>
/// <remarks>
/// Java's <c>JComponent</c> owns a single <c>border</c> field and paints it in <c>paintComponent</c>/<c>paintBorder</c>.
/// The ported controls keep that field through <c>SetBorder</c>/<c>GetBorder</c>, set <see cref="Control.Padding"/> from the
/// border insets (so layout honours them, as Swing's insets do) and attach a <c>Paint</c> handler through this class (so
/// the border is drawn over the control, as Swing draws it over the component).
/// </remarks>
internal static class BorderSupport
{
    /// <summary>
    /// Attaches a paint handler that draws whatever border <paramref name="borderAccessor"/> returns.
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="borderAccessor">reads the current border (may be <see langword="null"/>).</param>
    public static void Attach(Control control, Func<Border?> borderAccessor)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(borderAccessor);

        control.Paint += (_, e) =>
            borderAccessor()?.PaintBorder(control, e.Graphics, 0, 0, control.Width, control.Height);
    }

    /// <summary>Applies a border: stores it, sets the padding from its insets and invalidates the control.</summary>
    /// <param name="control">the control.</param>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public static void Apply(Control control, Border? border)
    {
        ArgumentNullException.ThrowIfNull(control);

        control.Padding = border?.GetBorderInsets(control) ?? Padding.Empty;
        control.Invalidate();
    }
}
