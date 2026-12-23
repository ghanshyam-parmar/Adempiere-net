using Compiere.Model.Core;

namespace Compiere.Grid.Tree;

/// <summary>
/// Drag-and-drop support for <see cref="VTreePanel"/>: builds a transferable from the dragged node, validates a drop and moves
/// the node in the dictionary tree. Port of <c>org.compiere.grid.tree.VTreeTransferHandler</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.TransferHandler</c>, which has no WinForms counterpart. The port keeps the same contract as
/// an ordinary helper object called from the panel's drag events:</para>
/// <list type="bullet">
/// <item><c>getSourceActions</c> → <see cref="GetSourceActions"/> (the <c>MOVE</c> flag).</item>
/// <item><c>createTransferable</c> → <see cref="CreateTransferable"/>, which packages the selected dictionary node.</item>
/// <item><c>exportDone</c> → <see cref="ExportDone"/>; a WinForms drop reports no child index, so the panel passes
/// <see cref="NONE"/> and the model move is what actually relocates the node (see <see cref="VTreePanel"/>'s remarks).</item>
/// <item><c>canImport</c>/<c>importData</c> → <see cref="CanImport"/>/<see cref="ImportData"/>, which move the node through
/// <see cref="AdempiereTreeModel"/> and persist it through the ported <see cref="MTree"/>.</item>
/// <item><c>DataFlavor</c>/<c>Transferable</c> → the port's <see cref="TransferableTreeNode"/> carried in a WinForms
/// <see cref="DataObject"/> (see <see cref="GetTransferable"/>).</item>
/// </list>
/// </remarks>
internal sealed class VTreeTransferHandler
{
    /// <summary>No action (Java <c>TransferHandler.NONE</c>).</summary>
    public const int NONE = 0;

    /// <summary>The move action (Java <c>TransferHandler.MOVE</c>).</summary>
    public const int MOVE = 1;

    /// <summary>Gets the drag actions supported by the source (Java <c>getSourceActions</c>).</summary>
    /// <param name="tree">the tree the drag starts in.</param>
    /// <returns><see cref="MOVE"/>.</returns>
    public int GetSourceActions(TreeView tree)
    {
        _ = tree;
        return MOVE;
    }

    /// <summary>Packages the selected node for the drag (Java <c>createTransferable</c>).</summary>
    /// <param name="tree">the tree the drag starts in.</param>
    /// <returns>the transferable, or <see langword="null"/> when no node is selected.</returns>
    public TransferableTreeNode? CreateTransferable(TreeView tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        //	Java took the selected MTreeNode itself; in the port the view node carries it as its payload.
        return AdempiereTreeModel.GetMTreeNode(tree.SelectedNode) is { } node ? new TransferableTreeNode(node) : null;
    }

    /// <summary>Completes a drag (Java <c>exportDone</c>).</summary>
    /// <param name="model">the tree model, or <see langword="null"/>.</param>
    /// <param name="transferable">the dragged node, or <see langword="null"/>.</param>
    /// <param name="action">the performed action.</param>
    public void ExportDone(AdempiereTreeModel? model, TransferableTreeNode? transferable, int action)
    {
        _ = model;
        _ = transferable;
        _ = action;
        //	A WinForms move is performed by the model (the tree re-parents the node), so nothing is removed here — Java's
        //	unconditional removal would delete the node that was just moved (documented deviation).
    }

    /// <summary>Whether the drop is acceptable (Java <c>canImport</c>).</summary>
    /// <param name="tree">the target tree.</param>
    /// <param name="transferable">the dragged node, or <see langword="null"/>.</param>
    /// <param name="parent">the target parent node, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the move is allowed.</returns>
    public bool CanImport(TreeView tree, TransferableTreeNode? transferable, TreeNode? parent)
    {
        ArgumentNullException.ThrowIfNull(tree);
        if (transferable?.Node is null || parent is null)
        {
            return false;
        }

        //	Java rejects dropping a node into itself or into its own subtree, and dropping into a leaf.
        if (ReferenceEquals(transferable.Node, parent))
        {
            return false;
        }

        return parent.Tag is MTreeNode payload ? payload.GetAllowsChildren() : parent.Nodes.Count > 0;
    }

    /// <summary>Moves the dragged node under the target parent (Java <c>importData</c>).</summary>
    /// <param name="model">the tree model.</param>
    /// <param name="tree">the target tree.</param>
    /// <param name="transferable">the dragged node.</param>
    /// <param name="parent">the target parent view node, or <see langword="null"/>.</param>
    /// <param name="isDrop">whether the move comes from a drop (port-only: distinguishes drop from cut/paste).</param>
    /// <returns><see langword="true"/> when the node was moved.</returns>
    public bool ImportData(AdempiereTreeModel model, TreeView tree, TransferableTreeNode transferable,
        TreeNode? parent, bool isDrop)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(transferable);

        var from = transferable.Node;
        MTreeNode to;
        int index;

        if (isDrop)
        {
            //	Java: to = ((JTree.DropLocation)info.getDropLocation()).getPath().getLastPathComponent() and
            //	index = getChildIndex(), where -1 means "insert as the first child". A WinForms drop carries no child index,
            //	so the node becomes the first child, exactly as Java did for -1.
            if (AdempiereTreeModel.GetMTreeNode(parent) is not { } dropParent)
            {
                return false;
            }

            if (ReferenceEquals(from, dropParent))
            {
                return false;
            }

            to = dropParent;
            index = 0;
        }
        else
        {
            //	Paste: insert after the selected leaf, or as the first child of the selected summary node. Java used
            //	MTreeNode.isLeaf()/getParent()/getIndex(); the port reads the same information from the view node.
            if (tree.SelectedNode is not { } selectedView)
            {
                return false;
            }

            if (selectedView.Nodes.Count == 0)
            {
                if (AdempiereTreeModel.GetMTreeNode(selectedView.Parent) is not { } selectedParent)
                {
                    return false;
                }

                to = selectedParent;
                index = selectedView.Index + 1;
            }
            else
            {
                if (AdempiereTreeModel.GetMTreeNode(selectedView) is not { } selectedNode)
                {
                    return false;
                }

                to = selectedNode;
                index = 0;
            }
        }

        model.InsertNodeInto(from, to, index);
        //	Java: tree.scrollPathToVisible(new TreePath(from.getPath())). The port selects the moved view node, which
        //	scrolls the tree to its new location.
        if (model.FindViewNode(from) is { } viewNode)
        {
            tree.SelectedNode = viewNode;
            viewNode.EnsureVisible();
        }

        model.SaveChangedNodes(from, to);
        return true;
    }

    /// <summary>Extracts the transferable from a WinForms data object (port-only bridge for <c>DataFlavor</c>).</summary>
    /// <param name="data">the data object, or <see langword="null"/>.</param>
    /// <returns>the transferable, or <see langword="null"/>.</returns>
    public static TransferableTreeNode? GetTransferable(IDataObject? data)
    {
        if (data is null)
        {
            return null;
        }

        try
        {
            return data.GetData(typeof(TransferableTreeNode)) as TransferableTreeNode;
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            //	The data object did not carry the port's format: nothing to drop (Java's DataFlavor mismatch).
            return null;
        }
    }
}
