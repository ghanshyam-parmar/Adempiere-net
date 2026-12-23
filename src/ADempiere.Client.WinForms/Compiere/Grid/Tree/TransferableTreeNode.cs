using Compiere.Model.Core;

namespace Compiere.Grid.Tree;

/// <summary>
/// Carries an <see cref="MTreeNode"/> as the drag &amp; drop payload of the tree. Port of
/// <c>org.compiere.grid.tree.TransferableTreeNode</c>.
/// </summary>
/// <remarks>
/// <para>Java implements <c>java.awt.datatransfer.Transferable</c> and wraps the node in a single
/// <c>DataFlavor</c> whose representation class is <c>MTreeNode</c>. The port keeps the same data contract over the
/// WinForms clipboard/drag-drop primitives:</para>
/// <list type="bullet">
/// <item><c>DataFlavor</c> → the format name <see cref="TREE_NODE_FLAVOR"/>. A WinForms
/// <see cref="DataObject"/> identifies a format by a string (and optionally a type), so the Java
/// <c>DataFlavor(MTreeNode.class, "Tree Path")</c> becomes the constant <c>"Tree Path"</c> and the flavor array becomes a
/// <see cref="string"/> array.</item>
/// <item><c>getTransferDataFlavors</c>/<c>isDataFlavorSupported</c>/<c>getTransferData</c> keep their names and argument
/// order; <c>UnsupportedFlavorException</c> → <see cref="NotSupportedException"/> and the Java <c>Object</c> result is typed
/// as <see cref="MTreeNode"/>.</item>
/// <item><c>synchronized</c> → <c>lock (this)</c>, the same monitor the Java methods used.</item>
/// <item><c>TransferHandler</c> (the Java drag source) is replaced by <see cref="Control.DoDragDrop"/> and the
/// <c>ItemDrag</c>/<c>DragEnter</c>/<c>DragDrop</c> events; <see cref="ToDataObject"/> is the port-only bridge a drag
/// source needs, because WinForms starts a drag with a <see cref="DataObject"/> and not with a <c>Transferable</c>. The
/// Java drag &amp; drop handler itself (<c>VTreeTransferHandler</c>) is not part of this slice.</item>
/// <item>Java's package-private class is <see langword="internal"/> here, exactly as Java's package visibility.</item>
/// </list>
/// </remarks>
internal sealed class TransferableTreeNode
{
    /// <summary>
    /// The drag &amp; drop format of the tree node (Java <c>TREE_NODE_FLAVOR</c> = <c>new DataFlavor(MTreeNode.class,
    /// "Tree Path")</c>).
    /// </summary>
    public const string TREE_NODE_FLAVOR = "Tree Path";

    /// <summary>The registered flavors (Java <c>flavors</c>).</summary>
    private readonly string[] flavors = [TREE_NODE_FLAVOR];

    /// <summary>The wrapped node (Java <c>node</c>).</summary>
    private readonly MTreeNode node;

    /// <summary>Creates the payload (Java <c>TransferableTreeNode(MTreeNode)</c>).</summary>
    /// <param name="node">the node to drag.</param>
    public TransferableTreeNode(MTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        this.node = node;
    }

    /// <summary>The wrapped node (Java field <c>node</c>).</summary>
    public MTreeNode Node => node;

    /// <summary>The supported flavors (Java <c>getTransferDataFlavors</c>).</summary>
    /// <returns>the flavors.</returns>
    public string[] GetTransferDataFlavors()
    {
        lock (this)
        {
            return flavors;
        }
    }

    /// <summary>
    /// Whether a flavor is supported (Java <c>isDataFlavorSupported</c>). Java compared the flavor's representation
    /// class with <c>MTreeNode.class</c>; the port has no representation-class member, so the format name is compared.
    /// </summary>
    /// <param name="flavor">the format name.</param>
    /// <returns>the flag.</returns>
    public bool IsDataFlavorSupported(string flavor) => flavor == TREE_NODE_FLAVOR;

    /// <summary>Returns the wrapped node (Java <c>getTransferData</c>).</summary>
    /// <param name="flavor">the requested flavor.</param>
    /// <returns>the node.</returns>
    /// <exception cref="NotSupportedException">the flavor is not supported (Java
    /// <c>UnsupportedFlavorException</c>).</exception>
    public MTreeNode GetTransferData(string flavor)
    {
        lock (this)
        {
            if (IsDataFlavorSupported(flavor))
            {
                return node;
            }

            throw new NotSupportedException("Unsupported flavor: " + flavor);
        }
    }

    /// <summary>
    /// Wraps the payload in a <see cref="DataObject"/> for <see cref="Control.DoDragDrop"/> (port-only bridge, see the
    /// class remarks).
    /// </summary>
    /// <returns>a data object carrying the node under <see cref="TREE_NODE_FLAVOR"/>.</returns>
    public DataObject ToDataObject() => new(TREE_NODE_FLAVOR, node);
}
