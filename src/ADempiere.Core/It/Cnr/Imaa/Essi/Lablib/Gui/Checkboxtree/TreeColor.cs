namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// An RGB colour, the port's substitute for <c>java.awt.Color</c>.
/// </summary>
/// <remarks>
/// <b>Swing substitution.</b> <c>java.awt.Color</c> and its subclass <c>javax.swing.plaf.ColorUIResource</c> are AWT/Swing
/// types. <see cref="IsUiResource"/> stands in for <c>ColorUIResource</c>, which
/// <see cref="DefaultCheckboxTreeCellRenderer.SetBackground"/> must translate to "unset" (Java does
/// <c>if (color instanceof ColorUIResource) color = null</c>). This keeps that rule intact while removing the
/// dependency on AWT.
/// </remarks>
/// <param name="R">The red component.</param>
/// <param name="G">The green component.</param>
/// <param name="B">The blue component.</param>
/// <param name="IsUiResource">Whether this colour is a Look-and-Feel colour resource (Java <c>ColorUIResource</c>).</param>
public readonly record struct TreeColor(byte R, byte G, byte B, bool IsUiResource = false);
