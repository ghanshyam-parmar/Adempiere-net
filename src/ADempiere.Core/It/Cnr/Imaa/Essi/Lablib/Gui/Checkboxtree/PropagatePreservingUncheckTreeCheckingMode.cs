namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A <see cref="TreeCheckingMode"/> with downward and upward recursion of the check when nodes are clicked.
/// </summary>
/// <remarks>
/// Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.PropagatePreservingUncheckTreeCheckingMode</c>. With regard to
/// descendants it behaves exactly like <see cref="PropagateTreeCheckingMode"/>; with regard to ancestors it
/// checks/unchecks them so that a node is unchecked if and only if all of its children are unchecked.
/// </remarks>
public class PropagatePreservingUncheckTreeCheckingMode : TreeCheckingMode
{
    internal PropagatePreservingUncheckTreeCheckingMode(DefaultTreeCheckingModel model)
        : base(model)
    {
    }

    /// <inheritdoc />
    public override void CheckPath(TreePath path)
    {
        // check is propagated to children
        m_checkingModel.CheckSubTree(path);
        // check all the ancestors with subtrees checked
        var parents = new TreePath[path.GetPathCount()];
        parents[0] = path;
        bool greyAll = false;
        for (int i = 1; i < parents.Length; i++)
        {
            parents[i] = parents[i - 1].GetParentPath()!;
            m_checkingModel.AddToCheckedPathsSet(parents[i]);
            if (greyAll)
            {
                m_checkingModel.AddToGreyedPathsSet(parents[i]);
            }
            else
            {
                switch (m_checkingModel.GetChildrenChecking(parents[i]))
                {
                    case DefaultTreeCheckingModel.ChildrenChecking.HalfChecked:
                        m_checkingModel.AddToGreyedPathsSet(parents[i]);
                        greyAll = true;
                        break;
                    case DefaultTreeCheckingModel.ChildrenChecking.AllUnchecked:
                        Console.Error.WriteLine("This should not happen (PropagatePreservingUncheckTreeCheckingMode)");
                        break;
                    case DefaultTreeCheckingModel.ChildrenChecking.AllChecked:
                        m_checkingModel.RemoveFromGreyedPathsSet(parents[i]);
                        break;
                    case DefaultTreeCheckingModel.ChildrenChecking.NoChildren:
                    default:
                        Console.Error.WriteLine("This should not happen (PropagatePreservingCheckTreeCheckingMode)");
                        break;
                }
            }
        }
    }

    /// <inheritdoc />
    public override void UncheckPath(TreePath path)
    {
        // uncheck is propagated to children
        m_checkingModel.UncheckSubTree(path);
        // check all the ancestors with subtrees checked
        TreePath? parentPath = path.GetParentPath();
        while (parentPath is not null)
        {
            switch (m_checkingModel.GetChildrenChecking(parentPath))
            {
                case DefaultTreeCheckingModel.ChildrenChecking.HalfChecked:
                    m_checkingModel.AddToCheckedPathsSet(parentPath);
                    m_checkingModel.AddToGreyedPathsSet(parentPath);
                    break;
                case DefaultTreeCheckingModel.ChildrenChecking.AllUnchecked:
                    m_checkingModel.RemoveFromCheckedPathsSet(parentPath);
                    m_checkingModel.RemoveFromGreyedPathsSet(parentPath);
                    break;
                case DefaultTreeCheckingModel.ChildrenChecking.AllChecked:
                    Console.Error.WriteLine("This should not happen (PropagatePreservingUncheckTreeCheckingMode)");
                    break;
                case DefaultTreeCheckingModel.ChildrenChecking.NoChildren:
                default:
                    Console.Error.WriteLine("This should not happen (PropagatePreservingCheckTreeCheckingMode)");
                    break;
            }

            parentPath = parentPath.GetParentPath();
        }
    }

    /// <inheritdoc />
    public override void UpdateCheckAfterChildrenInserted(TreePath parent)
    {
        if (m_checkingModel.IsPathChecked(parent))
        {
            m_checkingModel.CheckSubTree(parent);
        }
        else
        {
            m_checkingModel.UncheckSubTree(parent);
        }
    }

    /// <inheritdoc />
    public override void UpdateCheckAfterChildrenRemoved(TreePath parent)
    {
        if (m_checkingModel.IsPathChecked(parent))
        {
            if (m_checkingModel.GetChildrenPath(parent).Length != 0)
            {
                if (!m_checkingModel.PathHasChildrenWithValue(parent, true))
                {
                    UncheckPath(parent);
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
