namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The default tree checking model: it stores the checked, greyed, disabled and check-box paths and delegates the
/// propagation to the current <see cref="TreeCheckingMode"/> (Strategy Pattern).
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.DefaultTreeCheckingModel</c> (749 Java
/// lines). Nothing Swing is referenced: <c>TreePath</c> is the port's <see cref="TreePath"/>, <c>HashSet&lt;TreePath&gt;</c>
/// stays a <see cref="HashSet{T}"/>, and the <c>javax.swing.event.EventListenerList</c> is replaced by a typed
/// <see cref="List{T}"/> of <see cref="TreeCheckingListener"/> plus the retained Java notification order (last listener
/// first). <see cref="PropagateCheckingListener"/> implements the port's <see cref="TreeModelListener"/> so that the
/// checking still reacts to model changes exactly as in Java.
/// </para>
/// <para>
/// <b>What is preserved.</b> The four path sets, the path-based (not TreeNode-based) implementation, every traversal
/// (<see cref="CheckSubTree"/>, <see cref="UncheckSubTree"/>, <see cref="UngreySubTree"/>, greyness up/down, checking
/// roots, children-checking classification), the listener wiring in <see cref="SetTreeModel"/>, the mode strategy
/// switch and both <see cref="ToString()"/> descriptions.
/// </para>
/// <para>
/// <b>Dead code of the original.</b> <c>updatePathGreyness</c> had two never-read locals and a commented-out greyness
/// computation, <c>updateSubTreeGreyness</c> is entirely commented out, and Java's
/// <c>getTreeModelListener()</c> is deprecated and returns <c>null</c>. The locals are dropped (unused variables), the
/// commented-out bodies are kept only as comments, and the deprecated accessor is kept returning <c>null</c>.
/// </para>
/// <para>
/// <b>Model nullability.</b> Java allows the bound tree model to be <c>null</c>
/// (<c>CheckboxTree.setCheckingModel</c> does <c>oldCheckingModel.setTreeModel(null)</c>). The field and setter are
/// nullable; the traversals mark the dereference with <c>!</c> exactly where Java would throw a
/// <c>NullPointerException</c>.
/// </para>
/// </remarks>
public class DefaultTreeCheckingModel : TreeCheckingModel
{
    private HashSet<TreePath> m_checkedPathsSet;
    private HashSet<TreePath> m_greyedPathsSet;
    private HashSet<TreePath> m_disabledPathsSet;
    private HashSet<TreePath> m_checkBoxPathsSet;
    private readonly PropagateCheckingListener m_propagateCheckingListener;

    /// <summary>The current checking strategy (Java field <c>checkingMode</c>).</summary>
    protected TreeCheckingMode m_checkingMode;

    /// <summary>The tree model this checking model is bound to; may be <c>null</c> (Java field <c>model</c>).</summary>
    protected TreeModel? m_model;

    /// <summary>The checking listeners (Java <c>EventListenerList</c>).</summary>
    protected readonly List<TreeCheckingListener> m_listenerList = [];

    /// <summary>Creates a <see cref="DefaultTreeCheckingModel"/> with the <see cref="CheckingMode.Propagate"/> mode.</summary>
    /// <param name="model">The tree model to bind, or <c>null</c>.</param>
    public DefaultTreeCheckingModel(TreeModel? model)
    {
        m_model = model;
        m_checkedPathsSet = [];
        m_greyedPathsSet = [];
        m_disabledPathsSet = [];
        m_checkBoxPathsSet = [];
        m_propagateCheckingListener = new PropagateCheckingListener(this);
        // Java calls setCheckingMode(CheckingMode.PROPAGATE); assigning the strategy directly is the same statement and
        // lets the non-nullable field be definitely assigned.
        m_checkingMode = new PropagateTreeCheckingMode(this);
    }

    /// <summary>Returns the listener for the model events posted after the tree changes; always <c>null</c> (deprecated in Java too).</summary>
    [Obsolete("Use GetTreeModel/SetTreeModel instead")]
    public TreeModelListener? GetTreeModelListener() => null;

    /// <summary>Replaces the checked paths set.</summary>
    /// <param name="checkedPathsSet">The new set.</param>
    public void SetCheckedPathsSet(HashSet<TreePath> checkedPathsSet)
    {
        m_checkedPathsSet = checkedPathsSet ?? throw new ArgumentNullException(nameof(checkedPathsSet));
    }

    /// <summary>Replaces the greyed paths set.</summary>
    /// <param name="greyedPathsSet">The new set.</param>
    public void SetGreyedPathsSet(HashSet<TreePath> greyedPathsSet)
    {
        m_greyedPathsSet = greyedPathsSet ?? throw new ArgumentNullException(nameof(greyedPathsSet));
    }

    /// <summary>Replaces the disabled paths set.</summary>
    /// <param name="disabledPathsSet">The new set.</param>
    public void SetDisabledPathsSet(HashSet<TreePath> disabledPathsSet)
    {
        m_disabledPathsSet = disabledPathsSet ?? throw new ArgumentNullException(nameof(disabledPathsSet));
    }

    /// <summary>Replaces the check-box paths set.</summary>
    /// <param name="checkBoxPathsSet">The new set.</param>
    public void SetCheckBoxPathsSet(HashSet<TreePath> checkBoxPathsSet)
    {
        m_checkBoxPathsSet = checkBoxPathsSet ?? throw new ArgumentNullException(nameof(checkBoxPathsSet));
    }

    /// <summary>
    /// Updates the consistency of the checking; it is based on the paths' greyness.
    /// </summary>
    public void UpdateCheckingConsistency()
    {
        UpdateSubTreeCheckingConsistency(new TreePath(m_model!.GetRoot()));
    }

    /// <summary>
    /// Updates the consistency of the checking of the sub-tree starting at a path. It is based on the paths' greyness.
    /// </summary>
    /// <param name="path">The root of the sub-tree to be grey-updated.</param>
    public void UpdateSubTreeCheckingConsistency(TreePath path)
    {
        if (IsPathGreyed(path))
        {
            // greyed
            foreach (TreePath childPath in GetChildrenPath(path))
            {
                UpdateSubTreeCheckingConsistency(childPath);
            }

            UpdatePathGreyness(path);
        }
        else
        {
            // not greyed
            if (IsPathChecked(path))
            {
                CheckSubTree(path);
            }
            else
            {
                UncheckSubTree(path);
            }
        }
    }

    /// <inheritdoc />
    public bool IsPathCheckBox(TreePath path) => m_checkBoxPathsSet.Contains(path);

    /// <inheritdoc />
    public bool IsPathChecked(TreePath path) => m_checkedPathsSet.Contains(path);

    /// <inheritdoc />
    public bool IsPathEnabled(TreePath path) => !m_disabledPathsSet.Contains(path);

    /// <inheritdoc />
    public bool IsPathGreyed(TreePath path) => m_greyedPathsSet.Contains(path);

    internal void AddToGreyedPathsSet(TreePath path) => m_greyedPathsSet.Add(path);

    internal void RemoveFromGreyedPathsSet(TreePath path) => m_greyedPathsSet.Remove(path);

    /// <inheritdoc />
    public void SetPathEnabled(TreePath path, bool enable)
    {
        if (enable)
        {
            m_disabledPathsSet.Remove(path);
        }
        else
        {
            m_disabledPathsSet.Add(path);
        }
    }

    /// <inheritdoc />
    public void SetPathsEnabled(TreePath[] paths, bool enable)
    {
        foreach (TreePath path in paths)
        {
            SetPathEnabled(path, enable);
        }
    }

    /// <summary>Registers a path in the check-box paths set.</summary>
    /// <param name="path">The path to register.</param>
    public void AddToCheckBoxPathsSet(TreePath path) => m_checkBoxPathsSet.Add(path);

    internal void AddToCheckedPathsSet(TreePath path) => m_checkedPathsSet.Add(path);

    internal void RemoveFromCheckedPathsSet(TreePath path) => m_checkedPathsSet.Remove(path);

    /// <summary>Ungreys the sub-tree with the given root.</summary>
    /// <param name="path">The root of the tree to be un-greyed.</param>
    public void UngreySubTree(TreePath path)
    {
        RemoveFromGreyedPathsSet(path);
        foreach (TreePath childPath in GetChildrenPath(path))
        {
            UngreySubTree(childPath);
        }
    }

    /// <summary>Checks the sub-tree with the given root.</summary>
    /// <param name="path">The root of the tree to be checked.</param>
    public void CheckSubTree(TreePath path)
    {
        AddToCheckedPathsSet(path);
        RemoveFromGreyedPathsSet(path);
        object? node = path.GetLastPathComponent();
        int childrenNumber = m_model!.GetChildCount(node);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
            CheckSubTree(childPath);
        }
    }

    /// <summary>Unchecks the sub-tree with the given root.</summary>
    /// <param name="path">The root of the tree to be unchecked.</param>
    public void UncheckSubTree(TreePath path)
    {
        RemoveFromCheckedPathsSet(path);
        RemoveFromGreyedPathsSet(path);
        object? node = path.GetLastPathComponent();
        int childrenNumber = m_model!.GetChildCount(node);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
            UncheckSubTree(childPath);
        }
    }

    /// <inheritdoc />
    /// <remarks>Delegates to the current checking mode, using the Strategy Pattern.</remarks>
    public void ToggleCheckingPath(TreePath path)
    {
        if (!IsPathEnabled(path))
        {
            return;
        }

        if (IsPathChecked(path))
        {
            RemoveCheckingPath(path);
        }
        else
        {
            AddCheckingPath(path);
        }
    }

    /// <inheritdoc />
    public void SetCheckingPath(TreePath path)
    {
        ClearChecking();
        AddCheckingPath(path);
    }

    /// <inheritdoc />
    public void SetCheckingPaths(TreePath[] paths)
    {
        ClearChecking();
        foreach (TreePath path in paths)
        {
            AddCheckingPath(path);
        }
    }

    /// <inheritdoc />
    public void ClearChecking()
    {
        m_checkedPathsSet.Clear();
        m_greyedPathsSet.Clear();
        FireValueChanged(new TreeCheckingEvent(new TreePath(m_model!.GetRoot())));
    }

    /// <inheritdoc />
    public TreePath[] GetGreyingPaths() => [.. m_greyedPathsSet];

    /// <inheritdoc />
    public TreePath[] GetCheckingPaths() => [.. m_checkedPathsSet];

    /// <inheritdoc />
    public TreePath[] GetCheckingRoots()
    {
        List<TreePath> roots = GetCheckingRoots(new TreePath(m_model!.GetRoot()));
        return [.. roots];
    }

    private List<TreePath> GetCheckingRoots(TreePath path)
    {
        object? node = path.GetLastPathComponent();
        var roots = new List<TreePath>();
        if (!IsPathGreyed(path))
        {
            if (IsPathChecked(path))
            {
                roots.Add(path);
            }

            return roots;
        }

        // path is greyed
        int childrenNumber = m_model!.GetChildCount(node);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
            roots.AddRange(GetCheckingRoots(childPath));
        }

        return roots;
    }

    /// <inheritdoc />
    public CheckingMode? GetCheckingMode()
    {
        if (m_checkingMode is SimpleTreeCheckingMode)
        {
            return CheckingMode.Simple;
        }

        if (m_checkingMode is PropagateTreeCheckingMode)
        {
            return CheckingMode.Propagate;
        }

        if (m_checkingMode is PropagatePreservingCheckTreeCheckingMode)
        {
            return CheckingMode.PropagatePreservingCheck;
        }

        if (m_checkingMode is PropagatePreservingUncheckTreeCheckingMode)
        {
            return CheckingMode.PropagatePreservingUncheck;
        }

        if (m_checkingMode is PropagateUpWhiteTreeCheckingMode)
        {
            return CheckingMode.PropagateUpUncheck;
        }

        return null;
    }

    /// <summary>
    /// Sets the specified checking mode. The consistency of the existing checking is not enforced nor controlled.
    /// </summary>
    /// <param name="mode">The checking mode to set.</param>
    public void SetCheckingMode(CheckingMode mode)
    {
        // CheckingMode implements the toggle path method; the Strategy Pattern is used.
        switch (mode)
        {
            case CheckingMode.Simple:
                m_checkingMode = new SimpleTreeCheckingMode(this);
                break;
            case CheckingMode.Propagate:
                m_checkingMode = new PropagateTreeCheckingMode(this);
                break;
            case CheckingMode.PropagatePreservingCheck:
                m_checkingMode = new PropagatePreservingCheckTreeCheckingMode(this);
                break;
            case CheckingMode.PropagatePreservingUncheck:
                m_checkingMode = new PropagatePreservingUncheckTreeCheckingMode(this);
                break;
            case CheckingMode.PropagateUpUncheck:
                m_checkingMode = new PropagateUpWhiteTreeCheckingMode(this);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Sets the specified checking mode. The consistency of the existing checking is not enforced nor controlled.
    /// </summary>
    /// <param name="mode">The checking strategy to set.</param>
    public void SetCheckingMode(TreeCheckingMode mode)
    {
        m_checkingMode = mode ?? throw new ArgumentNullException(nameof(mode));
    }

    /// <inheritdoc />
    public void AddCheckingPaths(TreePath[] paths)
    {
        foreach (TreePath path in paths)
        {
            AddCheckingPath(path);
        }
    }

    /// <inheritdoc />
    public void AddCheckingPath(TreePath path)
    {
        m_checkingMode.CheckPath(path);
        FireValueChanged(new TreeCheckingEvent(path));
    }

    /// <inheritdoc />
    public void RemoveCheckingPath(TreePath path)
    {
        m_checkingMode.UncheckPath(path);
        FireValueChanged(new TreeCheckingEvent(path));
    }

    /// <inheritdoc />
    public void RemoveCheckingPaths(TreePath[] paths)
    {
        foreach (TreePath path in paths)
        {
            RemoveCheckingPath(path);
        }
    }

    /// <summary>
    /// Notifies all listeners registered for tree checking events on this object. Java's <c>EventListenerList</c> is
    /// processed last to first; the order is kept.
    /// </summary>
    /// <param name="e">The event to fire.</param>
    protected internal void FireValueChanged(TreeCheckingEvent e)
    {
        for (int i = m_listenerList.Count - 1; i >= 0; i--)
        {
            m_listenerList[i].ValueChanged(e);
        }
    }

    /// <inheritdoc />
    public void AddTreeCheckingListener(TreeCheckingListener x)
    {
        ArgumentNullException.ThrowIfNull(x);
        m_listenerList.Add(x);
    }

    /// <inheritdoc />
    public void RemoveTreeCheckingListener(TreeCheckingListener x)
    {
        ArgumentNullException.ThrowIfNull(x);
        for (int i = 0; i < m_listenerList.Count; i++)
        {
            if (ReferenceEquals(m_listenerList[i], x))
            {
                m_listenerList.RemoveAt(i);
                return;
            }
        }
    }

    /// <summary>
    /// Updates the greyness value for the given path. Java's body is mostly commented out and its two local variables are
    /// never read, so the port keeps the remaining active statement: a path that is not yet in the check-box set is
    /// registered and the method returns.
    /// </summary>
    /// <remarks>
    /// The commented-out Java greyness computation (compare every child's greyness and checked state, then add/remove the
    /// ancestor from the greyed set) is reproduced as a comment below so the algorithm remains visible in the port.
    /// </remarks>
    /// <param name="ancestor">The path to be grey-updated.</param>
    protected internal void UpdatePathGreyness(TreePath ancestor)
    {
        if (!IsPathCheckBox(ancestor))
        {
            AddToCheckBoxPathsSet(ancestor);
            return;
        }

        /* Java's greyness computation is commented out in the original source:
        boolean value = isPathChecked(ancestor);
        int childrenNumber = this.model.getChildCount(ancestorNode);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++) {
            Object childNode = this.model.getChild(ancestorNode, childIndex);
            TreePath childPath = ancestor.pathByAddingChild(childNode);
            if (isPathGreyed(childPath)) {
                addToGreyedPathsSet(ancestor);
                return;
            }
            if (isPathChecked(childPath) != value) {
                addToGreyedPathsSet(ancestor);
                return;
            }
        }
        removeFromGreyedPathsSet(ancestor);
        */
    }

    /// <summary>
    /// Updates the greyness of the sub-tree starting at a path. Java's whole body is commented out, so the method is a
    /// no-op in the original too; it is kept because it is part of the public API and its callers
    /// (<see cref="UpdateTreeGreyness"/> and <see cref="PropagateCheckingListener"/>) still invoke it.
    /// </summary>
    /// <param name="path">The root of the sub-tree to be grey-updated.</param>
    public void UpdateSubTreeGreyness(TreePath path)
    {
    }

    /// <summary>Updates the greyness state of the entire tree.</summary>
    public void UpdateTreeGreyness()
    {
        UpdateSubTreeGreyness(new TreePath(m_model!.GetRoot()));
    }

    /// <summary>The classification of the children of a node with respect to the checking state.</summary>
    public enum ChildrenChecking
    {
        /// <summary>Every child is checked.</summary>
        AllChecked,

        /// <summary>Some children are checked and some are not (or a child is greyed).</summary>
        HalfChecked,

        /// <summary>Every child is unchecked.</summary>
        AllUnchecked,

        /// <summary>The node has no children.</summary>
        NoChildren,
    }

    /// <summary>Classifies the children of a path with respect to the checking state.</summary>
    /// <param name="path">The parent path.</param>
    public ChildrenChecking GetChildrenChecking(TreePath path)
    {
        object? node = path.GetLastPathComponent();
        int childrenNumber = m_model!.GetChildCount(node);
        bool someChecked = false;
        bool someUnchecked = false;
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
            if (IsPathGreyed(childPath))
            {
                return ChildrenChecking.HalfChecked;
            }

            // not greyed
            if (IsPathChecked(childPath))
            {
                if (someUnchecked)
                {
                    return ChildrenChecking.HalfChecked;
                }

                someChecked = true;
            }
            else
            {
                if (someChecked)
                {
                    return ChildrenChecking.HalfChecked;
                }

                someUnchecked = true;
            }
        }

        if (someChecked)
        {
            return ChildrenChecking.AllChecked;
        }

        if (someUnchecked)
        {
            return ChildrenChecking.AllUnchecked;
        }

        return ChildrenChecking.NoChildren;
    }

    /// <summary>
    /// Whether an unchecked node exists in the sub-tree of a path. The checking and the greyness of the children must be
    /// consistent for this to work properly.
    /// </summary>
    /// <param name="path">The root of the sub-tree to be checked.</param>
    public bool PathHasUncheckedChildren(TreePath path)
    {
        object? node = path.GetLastPathComponent();
        int childrenNumber = m_model!.GetChildCount(node);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
            // Java uses the non-short-circuit "|" here; the port keeps it.
            if (IsPathGreyed(childPath) | !IsPathChecked(childPath))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a checked node exists in the sub-tree of a path.</summary>
    /// <param name="path">The root of the sub-tree to be checked.</param>
    public bool PathHasCheckedChildren(TreePath path) => PathHasChildrenWithValue(path, true);

    /// <summary>
    /// Whether a node with the given checked status exists in the sub-tree of a path. Java only inspects the direct
    /// children in the first loop and then recurses in the second one; the two-pass order is preserved.
    /// </summary>
    /// <param name="path">The root of the sub-tree to be searched.</param>
    /// <param name="value">The value to be found.</param>
    protected internal bool PathHasChildrenWithValue(TreePath path, bool value)
    {
        object? node = path.GetLastPathComponent();
        int childrenNumber = m_model!.GetChildCount(node);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
            if (IsPathChecked(childPath) == value)
            {
                return true;
            }
        }

        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
            if (PathHasChildrenWithValue(childPath, value))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a child of the node has a value different from the node itself.</summary>
    /// <param name="path">The root path of the tree to be checked.</param>
    public bool HasDifferentChildren(TreePath path) => PathHasChildrenWithValue(path, !IsPathChecked(path));

    /// <summary>
    /// Updates the greyness of the parents of a path. The greyness and checking of the other nodes (not ancestors) must be
    /// consistent.
    /// </summary>
    /// <param name="path">The tree path containing the ancestors to be grey-updated.</param>
    public void UpdateAncestorsGreyness(TreePath path)
    {
        var parents = new TreePath[path.GetPathCount()];
        parents[0] = path;
        bool greyAll = IsPathGreyed(path);
        for (int i = 1; i < parents.Length; i++)
        {
            parents[i] = parents[i - 1].GetParentPath()!;
            if (greyAll)
            {
                AddToGreyedPathsSet(parents[i]);
            }
            else
            {
                UpdatePathGreyness(parents[i]);
                greyAll = IsPathGreyed(parents[i]);
            }
        }
    }

    /// <summary>
    /// Returns the paths that are children of the given path, using the methods of <see cref="TreeModel"/>; the nodes do
    /// not have to be <c>TreeNode</c> instances.
    /// </summary>
    /// <param name="path">The parent path.</param>
    protected internal TreePath[] GetChildrenPath(TreePath path)
    {
        object? node = path.GetLastPathComponent();
        int childrenNumber = m_model!.GetChildCount(node);
        var childrenPath = new TreePath[childrenNumber];
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            childrenPath[childIndex] = path.PathByAddingChild(m_model!.GetChild(node, childIndex));
        }

        return childrenPath;
    }

    /// <inheritdoc />
    public TreeModel? GetTreeModel() => m_model;

    /// <summary>Sets the specified tree model; the current checking is cleared.</summary>
    /// <param name="newModel">The new tree model, or <c>null</c> to unbind.</param>
    public void SetTreeModel(TreeModel? newModel)
    {
        TreeModel? oldModel = m_model;
        if (oldModel is not null)
        {
            oldModel.RemoveTreeModelListener(m_propagateCheckingListener);
        }

        m_model = newModel;
        if (newModel is not null)
        {
            newModel.AddTreeModelListener(m_propagateCheckingListener);
        }

        ClearChecking();
    }

    /// <inheritdoc />
    public override string ToString() => ToString(new TreePath(m_model!.GetRoot()));

    /// <summary>Convenience method for a string that describes the tree starting at a path.</summary>
    /// <param name="path">The tree path root of the tree.</param>
    private string ToString(TreePath path)
    {
        string checkString = "n";
        string greyString = "n";
        string enableString = "n";
        if (IsPathChecked(path))
        {
            checkString = "y";
        }

        if (IsPathEnabled(path))
        {
            enableString = "y";
        }

        if (IsPathGreyed(path))
        {
            greyString = "y";
        }

        string description = "Path checked: " + checkString + " greyed: " + greyString + " enabled: " + enableString + " Name: "
            + path + "\n";
        foreach (TreePath childPath in GetChildrenPath(path))
        {
            description += ToString(childPath);
        }

        return description;
    }

    /// <summary>
    /// Updates the check of the just inserted nodes and the greyness after model changes.
    /// </summary>
    /// <remarks>
    /// Java's <c>PropagateCheckingListener</c> is an inner class of the checking model; in C# it is a nested class holding
    /// the owner reference, which keeps the same access to the private/protected members.
    /// </remarks>
    private sealed class PropagateCheckingListener(DefaultTreeCheckingModel owner) : TreeModelListener
    {
        /// <summary>Updates the check of the just inserted nodes.</summary>
        /// <param name="e">The model event.</param>
        public void TreeNodesInserted(TreeModelEvent e)
        {
            TreePath path = e.GetTreePath();
            owner.m_checkingMode.UpdateCheckAfterChildrenInserted(path);
        }

        /// <summary>Updates the check after nodes were removed.</summary>
        /// <param name="e">The model event.</param>
        public void TreeNodesRemoved(TreeModelEvent e)
        {
            TreePath path = e.GetTreePath();
            owner.m_checkingMode.UpdateCheckAfterChildrenRemoved(path);
        }

        /// <summary>Updates the tree greyness in case of node changes.</summary>
        /// <param name="e">The model event.</param>
        public void TreeNodesChanged(TreeModelEvent e)
        {
            TreePath path = e.GetTreePath();
            owner.UpdateSubTreeGreyness(path);
            owner.UpdateAncestorsGreyness(path);
        }

        /// <summary>Updates the tree greyness in case of structure changes.</summary>
        /// <param name="e">The model event.</param>
        public void TreeStructureChanged(TreeModelEvent e)
        {
            TreePath path = e.GetTreePath();
            owner.m_checkingMode.UpdateCheckAfterStructureChanged(path);
        }
    }
}
