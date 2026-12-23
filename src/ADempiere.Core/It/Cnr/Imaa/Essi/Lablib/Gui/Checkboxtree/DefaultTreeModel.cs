namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A mutable in-memory <see cref="TreeModel"/> whose nodes are plain objects.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> Companion type that replaces <c>javax.swing.tree.DefaultTreeModel</c>. Swing's model is
/// built from <c>TreeNode</c> instances; the port represents a node as an arbitrary <see cref="object"/> and stores the
/// parent/child relation itself (reference identity, like a tree of distinct objects), which is the "generic object
/// node representation" the checking algorithms work on.
/// </para>
/// <para>
/// The class exists for two reasons: <see cref="CheckboxTree"/>'s GUI-builder constructor needs a sample model (Java
/// calls <c>JTree.getDefaultTreeModel()</c>), and the model events that drive
/// <see cref="DefaultTreeCheckingModel"/>'s automatic re-checking must be fireable from a portable model. The
/// insert/remove methods therefore fire the same <see cref="TreeModelListener"/> callbacks as Java.
/// </para>
/// <para>
/// Omitted Java members: the <c>asksAllowsChildren</c> flag, node user objects and the reload helpers (all
/// <c>TreeNode</c>-specific or drawing-related).
/// </para>
/// </remarks>
public sealed class DefaultTreeModel : TreeModel
{
    private readonly object? m_root;
    private readonly Dictionary<object, List<object?>> m_children = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<object, object> m_parents = new(ReferenceEqualityComparer.Instance);
    private readonly List<TreeModelListener> m_listenerList = [];

    /// <summary>Creates a model with a root node, which may be <c>null</c> for an empty tree.</summary>
    /// <param name="root">The root node.</param>
    public DefaultTreeModel(object? root) => m_root = root;

    /// <inheritdoc />
    public object? GetRoot() => m_root;

    /// <inheritdoc />
    public int GetChildCount(object? parent)
    {
        if (parent is null)
        {
            return 0;
        }

        return m_children.TryGetValue(parent, out var children) ? children.Count : 0;
    }

    /// <inheritdoc />
    public object? GetChild(object? parent, int index)
    {
        ArgumentNullException.ThrowIfNull(parent);
        return GetChildren(parent)[index];
    }

    /// <inheritdoc />
    public int GetIndexOfChild(object? parent, object? child)
    {
        if (parent is null)
        {
            return -1;
        }

        return GetChildren(parent).IndexOf(child);
    }

    /// <inheritdoc />
    public bool IsLeaf(object? node) => GetChildCount(node) == 0;

    /// <summary>
    /// Messaged when the user altered the value of a path (Java <c>valueForPathChanged</c>). The port has no editable
    /// cells, so this is a no-op.
    /// </summary>
    /// <param name="path">The path whose value changed.</param>
    /// <param name="newValue">The new value.</param>
    public void ValueForPathChanged(TreePath path, object? newValue)
    {
    }

    /// <inheritdoc />
    public void AddTreeModelListener(TreeModelListener l)
    {
        ArgumentNullException.ThrowIfNull(l);
        m_listenerList.Add(l);
    }

    /// <inheritdoc />
    public void RemoveTreeModelListener(TreeModelListener l)
    {
        ArgumentNullException.ThrowIfNull(l);
        for (int i = 0; i < m_listenerList.Count; i++)
        {
            if (ReferenceEquals(m_listenerList[i], l))
            {
                m_listenerList.RemoveAt(i);
                return;
            }
        }
    }

    /// <summary>Appends a child to a parent and fires <see cref="TreeModelListener.TreeNodesInserted"/>.</summary>
    /// <param name="parent">The parent node; must not be <c>null</c>.</param>
    /// <param name="child">The child node.</param>
    public void AddChild(object? parent, object? child) => InsertChild(parent, GetChildCount(parent), child);

    /// <summary>
    /// Inserts a child at an index and fires <see cref="TreeModelListener.TreeNodesInserted"/>, like Java's
    /// <c>DefaultTreeModel.insertNodeInto</c>.
    /// </summary>
    /// <param name="parent">The parent node; must not be <c>null</c>.</param>
    /// <param name="index">The insertion index.</param>
    /// <param name="child">The child node.</param>
    public void InsertChild(object? parent, int index, object? child)
    {
        ArgumentNullException.ThrowIfNull(parent);
        GetOrCreateChildren(parent).Insert(index, child);
        if (child is not null)
        {
            m_parents[child] = parent;
        }

        FireTreeNodesInserted(parent, [index], [child]);
    }

    /// <summary>
    /// Removes the child at an index and fires <see cref="TreeModelListener.TreeNodesRemoved"/>, like Java's
    /// <c>DefaultTreeModel.removeNodeFromParent</c> / <c>removeNodeFromParent</c>.
    /// </summary>
    /// <param name="parent">The parent node; must not be <c>null</c>.</param>
    /// <param name="index">The index of the child to remove.</param>
    /// <returns>The removed child.</returns>
    public object? RemoveChild(object? parent, int index)
    {
        ArgumentNullException.ThrowIfNull(parent);
        var children = GetOrCreateChildren(parent);
        object? child = children[index];
        children.RemoveAt(index);
        if (child is not null)
        {
            m_parents.Remove(child);
        }

        FireTreeNodesRemoved(parent, [index], [child]);
        return child;
    }

    /// <summary>
    /// The path from the root down to a node. This is a helper of the substitute model (Swing computes it inside
    /// <c>DefaultTreeModel</c>) that is needed to build model events; it is not part of the Java API.
    /// </summary>
    /// <param name="node">The node; a node unknown to this model yields a path containing only itself.</param>
    public TreePath GetPathTo(object? node)
    {
        var components = new List<object?>();
        object? current = node;
        while (current is not null)
        {
            components.Add(current);
            current = m_parents.TryGetValue(current, out var parent) ? parent : null;
        }

        if (components.Count == 0)
        {
            components.Add(null);
        }

        components.Reverse();
        return new TreePath([.. components]);
    }

    private List<object?> GetChildren(object? parent)
        => parent is not null && m_children.TryGetValue(parent, out var children) ? children : [];

    private List<object?> GetOrCreateChildren(object parent)
    {
        if (!m_children.TryGetValue(parent, out var children))
        {
            children = [];
            m_children[parent] = children;
        }

        return children;
    }

    private void FireTreeNodesInserted(object? parent, int[] childIndices, object?[] children)
    {
        var e = new TreeModelEvent(this, GetPathTo(parent), childIndices, children);
        // Java's EventListenerList notifies the listeners last to first; keep that order.
        for (int i = m_listenerList.Count - 1; i >= 0; i--)
        {
            m_listenerList[i].TreeNodesInserted(e);
        }
    }

    private void FireTreeNodesRemoved(object? parent, int[] childIndices, object?[] children)
    {
        var e = new TreeModelEvent(this, GetPathTo(parent), childIndices, children);
        for (int i = m_listenerList.Count - 1; i >= 0; i--)
        {
            m_listenerList[i].TreeNodesRemoved(e);
        }
    }
}
