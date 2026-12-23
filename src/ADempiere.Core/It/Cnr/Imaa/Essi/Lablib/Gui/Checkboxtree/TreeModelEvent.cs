namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// Describes a change of a <see cref="TreeModel"/>.
/// </summary>
/// <remarks>
/// <b>Swing substitution.</b> Companion type that replaces <c>javax.swing.event.TreeModelEvent</c> (a Swing type).
/// Java's <c>java.util.EventObject</c> base is not needed: <see cref="Source"/> carries the same information and the
/// listeners only read the path. The port keeps Java's payload, i.e. the parent path plus the optional child indices
/// and children.
/// </remarks>
public sealed class TreeModelEvent
{
    /// <summary>Creates a model event.</summary>
    /// <param name="source">The model that fired the event.</param>
    /// <param name="path">The path of the parent whose children changed.</param>
    /// <param name="childIndices">The indices of the affected children, or <c>null</c>.</param>
    /// <param name="children">The affected children, or <c>null</c>.</param>
    public TreeModelEvent(TreeModel source, TreePath path, int[]? childIndices = null, object?[]? children = null)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        Path = path ?? throw new ArgumentNullException(nameof(path));
        ChildIndices = childIndices;
        Children = children;
    }

    /// <summary>The model that fired the event (Java <c>EventObject.getSource</c>).</summary>
    public TreeModel Source { get; }

    /// <summary>The path of the changed parent (Java <c>getTreePath</c>/<c>getPath</c>).</summary>
    public TreePath Path { get; }

    /// <summary>The indices of the affected children, or <c>null</c> (Java <c>getChildIndices</c>).</summary>
    public int[]? ChildIndices { get; }

    /// <summary>The affected children, or <c>null</c> (Java <c>getChildren</c>).</summary>
    public object?[]? Children { get; }

    /// <summary>The path of the changed parent, the accessor the checking model uses (Java <c>getTreePath</c>).</summary>
    public TreePath GetTreePath() => Path;
}
