namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// Renders one cell of a <see cref="CheckboxTree"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> Companion type that replaces <c>javax.swing.tree.TreeCellRenderer</c>. Java returns a
/// <c>java.awt.Component</c> that Swing paints; the port has no drawing stack, so the renderer returns itself (an
/// opaque state object) and the actual drawing belongs to the UI layer. This is the documented drawing gap of the
/// whole library.
/// </para>
/// <para>
/// Java's parameter type <c>JTree</c> is narrowed to <see cref="CheckboxTree"/>, the only tree type of this library.
/// </para>
/// </remarks>
public interface TreeCellRenderer
{
    /// <summary>
    /// Configures the renderer for one node and returns the object that will be drawn.
    /// </summary>
    /// <param name="tree">The tree being rendered.</param>
    /// <param name="value">The node to render.</param>
    /// <param name="selected">Whether the row is selected.</param>
    /// <param name="expanded">Whether the node is expanded.</param>
    /// <param name="leaf">Whether the node is a leaf.</param>
    /// <param name="row">The visible row of the node.</param>
    /// <param name="hasFocus">Whether the tree has the focus.</param>
    object? GetTreeCellRendererComponent(CheckboxTree tree, object? value, bool selected, bool expanded, bool leaf, int row, bool hasFocus);
}
