namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The bounds of one visible tree row (or of a checkbox inside one), the port's substitute for
/// <c>java.awt.Rectangle</c>.
/// </summary>
/// <remarks>
/// <b>Swing substitution.</b> <c>java.awt.Rectangle</c> is an AWT type, so the hotspot hit-testing of
/// <see cref="CheckboxTree"/> and <see cref="DefaultCheckboxTreeCellRenderer"/> uses this documented value type. Only
/// <see cref="Contains(int, int)"/> is needed, and it reproduces Java's
/// <c>Rectangle.contains(int, int)</c> exactly (left/top inclusive, right/bottom exclusive).
/// </remarks>
/// <param name="X">The x coordinate of the left edge.</param>
/// <param name="Y">The y coordinate of the top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct TreeRowBounds(int X, int Y, int Width, int Height)
{
    /// <summary>Whether a point lies inside the bounds, like Java's <c>Rectangle.contains(int, int)</c>.</summary>
    /// <param name="x">The x coordinate, relative to the same origin as <see cref="X"/>.</param>
    /// <param name="y">The y coordinate, relative to the same origin as <see cref="Y"/>.</param>
    public bool Contains(int x, int y) => x >= X && y >= Y && x < X + Width && y < Y + Height;
}
