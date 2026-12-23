namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A <see cref="TreeCheckingMode"/> without recursion: the check state always changes only the current node.
/// </summary>
/// <remarks>
/// Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.SimpleTreeCheckingMode</c>. The three "after children
/// changed" callbacks only refresh the greyness, exactly as in Java.
/// </remarks>
public class SimpleTreeCheckingMode : TreeCheckingMode
{
    internal SimpleTreeCheckingMode(DefaultTreeCheckingModel model)
        : base(model)
    {
    }

    /// <inheritdoc />
    public override void CheckPath(TreePath path)
    {
        m_checkingModel.AddToCheckedPathsSet(path);
        m_checkingModel.UpdatePathGreyness(path);
        m_checkingModel.UpdateAncestorsGreyness(path);
    }

    /// <inheritdoc />
    public override void UncheckPath(TreePath path)
    {
        m_checkingModel.RemoveFromCheckedPathsSet(path);
        m_checkingModel.UpdatePathGreyness(path);
        m_checkingModel.UpdateAncestorsGreyness(path);
    }

    /// <inheritdoc />
    public override void UpdateCheckAfterChildrenInserted(TreePath parent)
    {
        m_checkingModel.UpdatePathGreyness(parent);
        m_checkingModel.UpdateAncestorsGreyness(parent);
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
        m_checkingModel.UpdatePathGreyness(parent);
        m_checkingModel.UpdateAncestorsGreyness(parent);
    }
}
