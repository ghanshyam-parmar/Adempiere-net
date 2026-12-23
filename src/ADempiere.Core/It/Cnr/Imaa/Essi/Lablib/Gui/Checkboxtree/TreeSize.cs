namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A size, the port's substitute for <c>java.awt.Dimension</c>.
/// </summary>
/// <remarks>
/// <b>Swing substitution.</b> <c>java.awt.Dimension</c> is an AWT type, so the renderer and the checkbox return this
/// documented value type instead. It is only used for the preferred-size arithmetic of
/// <see cref="DefaultCheckboxTreeCellRenderer"/>; no drawing code exists in the port.
/// </remarks>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct TreeSize(int Width, int Height);
