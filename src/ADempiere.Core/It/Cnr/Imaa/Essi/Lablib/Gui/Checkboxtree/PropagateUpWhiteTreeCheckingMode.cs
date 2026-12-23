namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A <see cref="TreeCheckingMode"/> with downward recursion of the check when nodes are clicked and upward recursion only
/// when unchecking.
/// </summary>
/// <remarks>
/// Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.PropagateUpWhiteTreeCheckingMode</c>. The check is propagated to
/// descendants like <see cref="PropagateTreeCheckingMode"/>; if a user unchecks a checkbox the uncheck is also propagated
/// to ancestors.
/// </remarks>
public class PropagateUpWhiteTreeCheckingMode : TreeCheckingMode
{
    internal PropagateUpWhiteTreeCheckingMode(DefaultTreeCheckingModel model)
        : base(model)
    {
    }

    /// <inheritdoc />
    public override void CheckPath(TreePath path)
    {
        // check is propagated to children
        m_checkingModel.CheckSubTree(path);
        // Java also allocated a "parents" array here whose single assignment (parents[0] = path) was never read; it is
        // omitted so the port has no dead local.
        // check all the ancestors with subtrees checked
        TreePath? parentPath = path.GetParentPath();
        while (parentPath is not null)
        {
            m_checkingModel.UpdatePathGreyness(parentPath);
            parentPath = parentPath.GetParentPath();
        }
    }

    /// <inheritdoc />
    public override void UncheckPath(TreePath path)
    {
        // uncheck is propagated to children
        m_checkingModel.UncheckSubTree(path);
        // uncheck is propagated to parents, too
        TreePath? parentPath = path.GetParentPath();
        while (parentPath is not null)
        {
            m_checkingModel.RemoveFromCheckedPathsSet(parentPath);
            m_checkingModel.UpdatePathGreyness(parentPath);
            parentPath = parentPath.GetParentPath();
        }
    }

    /// <inheritdoc />
    public override void UpdateCheckAfterChildrenInserted(TreePath parent)
    {
        if (m_checkingModel.IsPathChecked(parent))
        {
            CheckPath(parent);
        }
        else
        {
            UncheckPath(parent);
        }
    }

    /// <inheritdoc />
    public override void UpdateCheckAfterChildrenRemoved(TreePath parent)
    {
        if (!m_checkingModel.IsPathChecked(parent))
        {
            if (m_checkingModel.GetChildrenPath(parent).Length != 0)
            {
                if (!m_checkingModel.PathHasChildrenWithValue(parent, false))
                {
                    CheckPath(parent);
                }
            }
        }

        m_checkingModel.UpdatePathGreyness(parent);
        m_checkingModel.UpdateAncestorsGreyness(parent);
    }

    /// <inheritdoc />
    public override void UpdateCheckAfterStructureChanged(TreePath parent)
    {
        if (m_checkingModel.IsPathChecked(parent))
        {
            CheckPath(parent);
        }
        else
        {
            UncheckPath(parent);
        }
    }
}
