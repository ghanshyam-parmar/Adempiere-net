namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The listener that is notified when a <see cref="TreeModel"/> changes.
/// </summary>
/// <remarks>
/// <b>Swing substitution.</b> Companion type that replaces <c>javax.swing.event.TreeModelListener</c>. The four
/// callbacks and their order are kept one-to-one so that <see cref="DefaultTreeCheckingModel"/> can keep its Java
/// logic for updating the checking state after structural changes.
/// </remarks>
public interface TreeModelListener
{
    /// <summary>Invoked after a node changed, e.g. its presentation value (Java <c>treeNodesChanged</c>).</summary>
    /// <param name="e">The model event.</param>
    void TreeNodesChanged(TreeModelEvent e);

    /// <summary>Invoked after nodes were inserted (Java <c>treeNodesInserted</c>).</summary>
    /// <param name="e">The model event.</param>
    void TreeNodesInserted(TreeModelEvent e);

    /// <summary>Invoked after nodes were removed (Java <c>treeNodesRemoved</c>).</summary>
    /// <param name="e">The model event.</param>
    void TreeNodesRemoved(TreeModelEvent e);

    /// <summary>Invoked after the tree structure below a path changed completely (Java <c>treeStructureChanged</c>).</summary>
    /// <param name="e">The model event.</param>
    void TreeStructureChanged(TreeModelEvent e);
}
