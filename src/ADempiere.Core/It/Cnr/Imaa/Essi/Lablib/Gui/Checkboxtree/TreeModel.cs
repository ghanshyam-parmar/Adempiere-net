namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The data model of a tree.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> Companion type that replaces <c>javax.swing.tree.TreeModel</c>. Nodes are represented
/// by plain <see cref="object"/> references ("generic object node representation"): the checking algorithms only ever
/// ask a model for its root, a child count and a child, so nothing Swing-specific is needed. The Swing listener
/// registration keeps its Java shape and uses the typed <see cref="TreeModelListener"/> / <see cref="TreeModelEvent"/>
/// companions declared in this folder.
/// </para>
/// <para>
/// <see cref="DefaultTreeCheckingModel"/> subscribes to these events to update the checking of newly inserted or
/// removed nodes, exactly as Java does.
/// </para>
/// </remarks>
public interface TreeModel
{
    /// <summary>The root of the tree, or <c>null</c> for an empty model (Java <c>getRoot</c>).</summary>
    object? GetRoot();

    /// <summary>The child at an index of a parent node (Java <c>getChild</c>).</summary>
    /// <param name="parent">The parent node.</param>
    /// <param name="index">The zero-based child index.</param>
    object? GetChild(object? parent, int index);

    /// <summary>The number of children of a node (Java <c>getChildCount</c>).</summary>
    /// <param name="parent">The node.</param>
    int GetChildCount(object? parent);

    /// <summary>Whether a node is a leaf (Java <c>isLeaf</c>).</summary>
    /// <param name="node">The node.</param>
    bool IsLeaf(object? node);

    /// <summary>
    /// Messaged when the user has altered the value of a path (Java <c>valueForPathChanged</c>). The port has no
    /// editable Swing cells, so an implementation may treat this as a no-op.
    /// </summary>
    /// <param name="path">The path whose value changed.</param>
    /// <param name="newValue">The new value.</param>
    void ValueForPathChanged(TreePath path, object? newValue);

    /// <summary>The index of a child inside its parent, or -1 when it is not a child (Java <c>getIndexOfChild</c>).</summary>
    /// <param name="parent">The parent node.</param>
    /// <param name="child">The child node.</param>
    int GetIndexOfChild(object? parent, object? child);

    /// <summary>Registers a listener notified of model changes (Java <c>addTreeModelListener</c>).</summary>
    /// <param name="l">The listener.</param>
    void AddTreeModelListener(TreeModelListener l);

    /// <summary>Unregisters a listener (Java <c>removeTreeModelListener</c>).</summary>
    /// <param name="l">The listener.</param>
    void RemoveTreeModelListener(TreeModelListener l);
}
