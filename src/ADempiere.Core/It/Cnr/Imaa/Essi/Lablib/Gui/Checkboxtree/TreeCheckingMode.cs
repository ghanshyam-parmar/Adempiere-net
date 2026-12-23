namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The strategy that decides how a checking change propagates through the tree.
/// </summary>
/// <remarks>
/// <para>
/// Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.TreeCheckingMode</c>. Java's Strategy Pattern is kept exactly:
/// each concrete mode receives the <see cref="DefaultTreeCheckingModel"/> and drives its package-private set
/// operations.
/// </para>
/// <para>
/// <b>Accessibility.</b> Java's constructor is package-private, so this port makes it <c>internal</c>: the five modes of
/// this folder can derive, code outside the assembly cannot — the same restriction as in Java.
/// </para>
/// </remarks>
public abstract class TreeCheckingMode
{
    /// <summary>The checking model this strategy belongs to (Java field <c>model</c>).</summary>
    protected readonly DefaultTreeCheckingModel m_checkingModel;

    internal TreeCheckingMode(DefaultTreeCheckingModel model)
    {
        m_checkingModel = model;
    }

    /// <summary>Checks the specified path and propagates the checking according to the strategy.</summary>
    /// <param name="path">The path to be added.</param>
    public abstract void CheckPath(TreePath path);

    /// <summary>Unchecks the specified path and propagates the checking according to the strategy.</summary>
    /// <param name="path">The path to be removed.</param>
    public abstract void UncheckPath(TreePath path);

    /// <summary>Updates the check of a path after the insertion of some of its children.</summary>
    /// <param name="path">The parent path.</param>
    public abstract void UpdateCheckAfterChildrenInserted(TreePath path);

    /// <summary>Updates the check of a path after the removal of some of its children.</summary>
    /// <param name="path">The parent path.</param>
    public abstract void UpdateCheckAfterChildrenRemoved(TreePath path);

    /// <summary>Updates the check of a path after a structure change.</summary>
    /// <param name="path">The parent path.</param>
    public abstract void UpdateCheckAfterStructureChanged(TreePath path);
}
