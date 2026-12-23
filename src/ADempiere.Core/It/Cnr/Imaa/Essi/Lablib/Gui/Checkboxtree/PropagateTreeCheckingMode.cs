namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A <see cref="TreeCheckingMode"/> with downward recursion of the check when nodes are clicked.
/// </summary>
/// <remarks>
/// Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.PropagateTreeCheckingMode</c>. It toggles the just-clicked
/// checkbox and propagates the change down: if the clicked checkbox is checked all the descendants will be checked,
/// otherwise all the descendants will be unchecked.
/// </remarks>
public class PropagateTreeCheckingMode : TreeCheckingMode
{
    internal PropagateTreeCheckingMode(DefaultTreeCheckingModel model)
        : base(model)
    {
    }

    /// <inheritdoc />
    public override void CheckPath(TreePath path)
    {
        m_checkingModel.CheckSubTree(path);
        m_checkingModel.UpdatePathGreyness(path);
        m_checkingModel.UpdateAncestorsGreyness(path);
    }

    /// <inheritdoc />
    public override void UncheckPath(TreePath path)
    {
        m_checkingModel.UncheckSubTree(path);
        m_checkingModel.UpdatePathGreyness(path);
        m_checkingModel.UpdateAncestorsGreyness(path);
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
        m_checkingModel.UpdatePathGreyness(parent);
        m_checkingModel.UpdateAncestorsGreyness(parent);
    }

    /// <inheritdoc />
    public override void UpdateCheckAfterStructureChanged(TreePath parent)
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
}
