namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The renderer for a cell of a <see cref="CheckboxTree"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> Companion type that replaces <c>javax.swing.tree.TreeCellRenderer</c> (via
/// <see cref="TreeCellRenderer"/>). Java re-declares <c>getTreeCellRendererComponent</c> only to document that an
/// implementor must display the checking/greying state; the port does not re-declare it because the inherited member has
/// exactly the same signature.
/// </para>
/// <para>
/// The state an implementor must display is read from the tree exactly as the Java Javadoc shows:
/// <c>((CheckboxTree)tree).getCheckingModel()</c>, then <c>tree.getPathForRow(row)</c>, then
/// <see cref="TreeCheckingModel.IsPathEnabled"/>, <see cref="TreeCheckingModel.IsPathChecked"/> and
/// <see cref="TreeCheckingModel.IsPathGreyed"/>.
/// </para>
/// </remarks>
public interface CheckboxTreeCellRenderer : TreeCellRenderer
{
    /// <summary>
    /// Returns whether the specified relative coordinates hit the intended checkbox control. A mouse listener uses it to
    /// decide whether to toggle the node or not (Java <c>isOnHotspot</c>).
    /// </summary>
    /// <param name="x">The x coordinate relative to the cell.</param>
    /// <param name="y">The y coordinate relative to the cell.</param>
    bool IsOnHotspot(int x, int y);
}
