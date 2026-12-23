namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The model for checking/unchecking the nodes of a <see cref="CheckboxTree"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> Companion type that replaces <c>javax.swing.tree.TreeCheckingModel</c>'s Swing
/// dependencies only: every <c>TreePath</c> is the port's <see cref="TreePath"/>, the tree model is
/// <see cref="TreeModel"/> and the listener is the typed <see cref="TreeCheckingListener"/>. The Java method set is
/// kept one-to-one.
/// </para>
/// <para>
/// <b>Enum placement.</b> Java declares <c>CheckingMode</c> as a nested enum of this interface
/// (<c>TreeCheckingModel.CheckingMode</c>); the port declares <see cref="CheckingMode"/> as a sibling type in this
/// file, so the qualified name is just <c>CheckingMode</c>.
/// </para>
/// </remarks>
public interface TreeCheckingModel
{
    /// <summary>Returns whether the specified path is checked.</summary>
    /// <param name="path">The path.</param>
    bool IsPathChecked(TreePath path);

    /// <summary>Returns whether the specified path participates in the check-box bookkeeping.</summary>
    /// <param name="path">The path.</param>
    bool IsPathCheckBox(TreePath path);

    /// <summary>Returns whether the specified path is enabled.</summary>
    /// <param name="path">The path.</param>
    bool IsPathEnabled(TreePath path);

    /// <summary>Returns whether the specified path is greyed (indeterminate).</summary>
    /// <param name="path">The path.</param>
    bool IsPathGreyed(TreePath path);

    /// <summary>
    /// Alters (checks/unchecks) the checking state of the specified path if possible and also propagates the new state
    /// if needed by the mode.
    /// </summary>
    /// <param name="path">The path to toggle.</param>
    void ToggleCheckingPath(TreePath path);

    /// <summary>Adds a path to the checked paths set.</summary>
    /// <param name="path">The path to be added.</param>
    void AddCheckingPath(TreePath path);

    /// <summary>Adds paths to the checked paths set.</summary>
    /// <param name="paths">The paths to be added.</param>
    void AddCheckingPaths(TreePath[] paths);

    /// <summary>Removes a path from the checked paths set.</summary>
    /// <param name="path">The path to be removed.</param>
    void RemoveCheckingPath(TreePath path);

    /// <summary>Removes paths from the checked paths set.</summary>
    /// <param name="paths">The paths to be removed.</param>
    void RemoveCheckingPaths(TreePath[] paths);

    /// <summary>Sets whether the path is enabled.</summary>
    /// <param name="path">The path to enable/disable.</param>
    /// <param name="enable">The new enabled state.</param>
    void SetPathEnabled(TreePath path, bool enable);

    /// <summary>Sets whether the paths are enabled.</summary>
    /// <param name="paths">The paths to enable/disable.</param>
    /// <param name="enable">The new enabled state.</param>
    void SetPathsEnabled(TreePath[] paths, bool enable);

    /// <summary>Returns the paths that are in the checking set.</summary>
    TreePath[] GetCheckingPaths();

    /// <summary>Returns the paths that are in the checking set and are the (upper) roots of checked trees.</summary>
    TreePath[] GetCheckingRoots();

    /// <summary>Returns the paths that are in the greying set.</summary>
    TreePath[] GetGreyingPaths();

    /// <summary>Sets the checking to paths.</summary>
    /// <param name="paths">The paths to check.</param>
    void SetCheckingPaths(TreePath[] paths);

    /// <summary>Sets the checking to one path.</summary>
    /// <param name="path">The path to check.</param>
    void SetCheckingPath(TreePath path);

    /// <summary>Clears the checking.</summary>
    void ClearChecking();

    /// <summary>Sets the checking mode.</summary>
    /// <param name="mode">The checking mode to set.</param>
    void SetCheckingMode(CheckingMode mode);

    /// <summary>Returns the checking mode, or <c>null</c> for a custom strategy (Java returns <c>null</c> too).</summary>
    CheckingMode? GetCheckingMode();

    /// <summary>Returns the listener for the model events posted after the tree changes.</summary>
    [Obsolete("Use GetTreeModel/SetTreeModel instead")]
    TreeModelListener? GetTreeModelListener();

    /// <summary>Adds a listener notified each time the set of checking paths changes.</summary>
    /// <param name="x">The new listener to be added.</param>
    void AddTreeCheckingListener(TreeCheckingListener x);

    /// <summary>Removes a listener notified each time the set of checking paths changes.</summary>
    /// <param name="x">The listener to remove.</param>
    void RemoveTreeCheckingListener(TreeCheckingListener x);

    /// <summary>Returns the tree model this checking model is bound to, or <c>null</c> if not set.</summary>
    TreeModel? GetTreeModel();

    /// <summary>
    /// Sets the tree model this checking model is (possibly) bound to. The current checking is cleared.
    /// </summary>
    /// <param name="model">The new tree model.</param>
    void SetTreeModel(TreeModel? model);
}

/// <summary>
/// The checking behaviours provided by <see cref="DefaultTreeCheckingModel"/>.
/// </summary>
/// <remarks>Java declares this as the nested enum <c>TreeCheckingModel.CheckingMode</c>.</remarks>
public enum CheckingMode
{
    /// <summary>The check is not propagated at all; toggles the just-clicked checkbox only.</summary>
    Simple,

    /// <summary>
    /// Toggles the just-clicked checkbox and propagates the change down. If the clicked checkbox is checked all the
    /// descendants will be checked, otherwise all the descendants will be unchecked.
    /// </summary>
    Propagate,

    /// <summary>
    /// The check is propagated to descendants like <see cref="Propagate"/>; if a user unchecks a checkbox the uncheck is
    /// also propagated to ancestors.
    /// </summary>
    PropagateUpUncheck,

    /// <summary>
    /// Propagates the change not only to descendants but also to ancestors, so that a node is unchecked if and only if
    /// all of its children are unchecked.
    /// </summary>
    PropagatePreservingUncheck,

    /// <summary>
    /// Propagates the change not only to descendants but also to ancestors, so that a node is checked if and only if all
    /// of its children are checked.
    /// </summary>
    PropagatePreservingCheck,
}
