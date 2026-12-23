using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Grid.Tree;

/// <summary>
/// Persistable tree model over an <see cref="MTree"/>: keeps the tree nodes in a WinForms
/// <see cref="TreeNode"/> tree and writes the moved nodes back to the tree table. Port of
/// <c>org.compiere.grid.tree.AdempiereTreeModel</c> (141 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.tree.DefaultTreeModel</c>, i.e. the model <i>is</i> the tree: its nodes are
/// <c>MTreeNode</c>s and <c>DefaultMutableTreeNode</c> supplies the parent/child structure. The port keeps the WinForms
/// <see cref="TreeNode"/> tree as the authoritative structure (the mapping this port uses for
/// <c>JTree</c>/<c>TreeModel</c>) and carries the Java node object in <see cref="TreeNode.Tag"/>; the model maps every
/// payload node to its view node, so the <c>DefaultTreeModel</c> operations the Java callers use
/// (<c>insertNodeInto</c>, <c>removeNodeFromParent</c>, <c>getRoot</c>/<c>setRoot</c>, <c>nodeChanged</c>,
/// <c>reload</c>) are reproduced over that winforms tree.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DefaultTreeModel</c> → this class with the same operations; <c>TreeNode</c> → <see cref="TreeNode"/>
/// (<see cref="System.Windows.Forms"/>) and <c>MTreeNode</c> nodes become the <see cref="TreeNode.Tag"/> payload
/// (<see cref="GetMTreeNode"/>, <see cref="FindViewNode"/>). The Java tree shows the <c>MTreeNode</c> itself, so
/// <see cref="TreeNode.Text"/> is seeded with <see cref="MTreeNode.Name"/> and <see cref="TreeNode.Name"/> with
/// <c>"N" + node id</c>.</item>
/// <item><c>DefaultTreeModel(TreeNode)</c> → <see cref="AdempiereTreeModel(TreeNode)"/>;
/// <c>DefaultTreeModel(TreeNode, boolean asksAllowsChildren)</c> → <see cref="AdempiereTreeModel(MTreeNode, bool)"/>
/// (<see cref="AsksAllowsChildren"/> keeps the flag — a WinForms <see cref="TreeNode"/> decides leaf-hood from its
/// <see cref="TreeNode.Nodes"/> count and has no such setting).</item>
/// <item><c>insertNodeInto</c>/<c>removeNodeFromParent</c> → <see cref="InsertNodeInto"/>/<see cref="RemoveNodeFromParent"/>;
/// the payload <see cref="MTreeNode"/> tree is kept in step as far as its API allows. Java's
/// <c>DefaultMutableTreeNode.insert(child, index)</c> has no port counterpart on <c>MTreeNode</c> (it only offers
/// <see cref="MTreeNode.Add"/>, which appends), so the payload children stay in append order while the view node keeps the
/// drop index — and <see cref="SaveChangedNodes"/> reads the view order, because that is the order Java persists.</item>
/// <item><c>TreeModelListener</c>/<c>fireTreeNodesChanged</c> notification → the <see cref="TreeChanged"/> event
/// (<see cref="NodeChanged"/>, <see cref="Reload"/>); a <see cref="TreeView"/> binds to <see cref="GetRoot"/> and
/// re-reads the model when the event fires.</item>
/// <item><c>MTreeNode.getChildCount()</c>/<c>getChildAt(int)</c> are read through the view nodes (the Java source used
/// them on the model nodes); the ported <see cref="MTreeNode"/> exposes <see cref="MTreeNode.PreorderEnumeration"/> and
/// <see cref="MTreeNode.GetChildCount"/> but no direct-children accessor, so the children are taken from
/// <see cref="TreeNode.Nodes"/>.</item>
/// <item><c>MTree.getAD_Tree_ID()</c>, <c>getParent_Column_ID()</c> and <c>getAD_Table_ID()</c> are not declared by the
/// ported <see cref="MTree"/>; they are read from the record with <c>Get_ValueAsInt(GetColumnIndex(name))</c> (the
/// repository's column-accessor gap, see <see cref="GetInt"/>).</item>
/// <item><c>PO.get_ValueAsInt(String)</c> is not declared by the ported <see cref="PO"/> (only the <c>int</c> index
/// overload), so <see cref="GetInt"/> wraps the index lookup.</item>
/// <item><c>PO.get_ID()</c> → <see cref="PO.GetID"/>, the accessor the ported <see cref="PO"/> declares.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> are not used here; the single-row loads go through
/// <see cref="MTable.GetPO(string?,string?)"/> exactly as Java did.</item>
/// <item><c>Trx</c> handling, the FR [ 729 ] parent-column update and the log statements are ported verbatim, including
/// the severe-severity <c>"move"</c> log and the rollback on failure.</item>
/// </list>
/// </remarks>
public class AdempiereTreeModel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8503954687681402088L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(AdempiereTreeModel));

    /// <summary>The tree definition this model persists to (Java <c>m_MTree</c>).</summary>
    private MTree? m_MTree;

    /// <summary>The root of the WinForms tree (Java <c>DefaultTreeModel.root</c>).</summary>
    private TreeNode m_root;

    /// <summary>Maps each payload node to its view node (port-only index of the Java node identity).</summary>
    private readonly Dictionary<MTreeNode, TreeNode> m_viewNodes = new();

    /// <summary>
    /// Whether a node's <c>getAllowsChildren</c> decides leaf-hood (Java
    /// <c>DefaultTreeModel.asksAllowsChildren</c>).
    /// </summary>
    public bool AsksAllowsChildren { get; }

    /// <summary>
    /// Creates the model over a WinForms tree whose nodes carry the <see cref="MTreeNode"/> payload in
    /// <see cref="TreeNode.Tag"/> (Java <c>DefaultTreeModel(TreeNode root)</c>, used by
    /// <c>AdempiereTreeModel(TreeNode root)</c>).
    /// </summary>
    /// <param name="root">the root view node.</param>
    public AdempiereTreeModel(TreeNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        m_root = root;
        RegisterSubtree(root);
    }

    /// <summary>
    /// Creates the model from a dictionary tree node, building the WinForms tree from the payload's children
    /// (Java <c>AdempiereTreeModel(MTreeNode root, boolean b)</c>).
    /// </summary>
    /// <param name="root">the dictionary root node (Java's <c>javax.swing.tree.TreeNode</c> root).</param>
    /// <param name="asksAllowsChildren">Java's <c>asksAllowsChildren</c> flag.</param>
    public AdempiereTreeModel(MTreeNode root, bool asksAllowsChildren)
    {
        ArgumentNullException.ThrowIfNull(root);
        AsksAllowsChildren = asksAllowsChildren;
        m_root = CreateViewNode(root);
    }

    /// <summary>
    /// Sets the tree definition whose node table receives the moved nodes (Java <c>setMTree</c>).
    /// </summary>
    /// <param name="tree">the tree.</param>
    public void SetMTree(MTree tree) => m_MTree = tree;

    /// <summary>The model root (Java <c>DefaultTreeModel.getRoot</c>).</summary>
    /// <returns>the root view node.</returns>
    public TreeNode GetRoot() => m_root;

    /// <summary>
    /// The dictionary node of the model root (Java's <c>(MTreeNode) getRoot()</c>).
    /// </summary>
    /// <returns>the payload, or <see langword="null"/> when the root carries none.</returns>
    public MTreeNode? GetRootNode() => GetMTreeNode(m_root);

    /// <summary>
    /// Replaces the model root (Java <c>DefaultTreeModel.setRoot</c>, which throws
    /// <c>IllegalArgumentException</c> for <see langword="null"/>).
    /// </summary>
    /// <param name="root">the new root view node.</param>
    public void SetRoot(TreeNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        m_viewNodes.Clear();
        m_root = root;
        RegisterSubtree(root);
        OnTreeChanged();
    }

    /// <summary>
    /// The payload of a view node (port-only bridge between <see cref="TreeNode"/> and
    /// <see cref="MTreeNode"/>).
    /// </summary>
    /// <param name="viewNode">the view node, or <see langword="null"/>.</param>
    /// <returns>the payload, or <see langword="null"/>.</returns>
    public static MTreeNode? GetMTreeNode(TreeNode? viewNode) => viewNode?.Tag as MTreeNode;

    /// <summary>
    /// Finds the view node that carries a payload (port-only counterpart of Java's node identity: the
    /// <c>MTreeNode</c> was the tree node itself).
    /// </summary>
    /// <param name="node">the payload node, or <see langword="null"/>.</param>
    /// <returns>the view node, or <see langword="null"/> when the node is not part of this model.</returns>
    public TreeNode? FindViewNode(MTreeNode? node)
    {
        if (node is null)
        {
            return null;
        }

        if (m_viewNodes.TryGetValue(node, out var viewNode))
        {
            return viewNode;
        }

        return FindInSubtree(m_root, node);
    }

    /// <summary>
    /// Inserts a payload node into a parent at an index, re-parenting it (Java <c>DefaultTreeModel.insertNodeInto</c>).
    /// </summary>
    /// <param name="child">the node to insert.</param>
    /// <param name="parent">the parent node.</param>
    /// <param name="index">the child index (clamped to the parent's child range).</param>
    public void InsertNodeInto(MTreeNode child, MTreeNode parent, int index)
    {
        ArgumentNullException.ThrowIfNull(child);
        ArgumentNullException.ThrowIfNull(parent);

        var parentView = FindViewNode(parent)
            ?? throw new ArgumentException("Parent node is not part of this model.", nameof(parent));
        if (!m_viewNodes.TryGetValue(child, out var childView))
        {
            //	Java always inserts a node of its own tree; a node from outside is materialized first.
            childView = CreateViewNode(child);
        }

        childView.Remove();
        parentView.Nodes.Insert(Math.Clamp(index, 0, parentView.Nodes.Count), childView);

        //	Keep the payload tree in step: MTreeNode has Add (append) but no index-based insert.
        parent.Add(child);
        OnTreeChanged();
    }

    /// <summary>
    /// Removes a node from its parent (Java <c>DefaultTreeModel.removeNodeFromParent</c>, which throws
    /// <c>IllegalArgumentException</c> for a node without parent).
    /// </summary>
    /// <param name="node">the node to remove.</param>
    public void RemoveNodeFromParent(MTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        var viewNode = FindViewNode(node);
        var parentView = viewNode?.Parent;
        if (viewNode is null || parentView is null)
        {
            throw new ArgumentException("Node does not have a parent.", nameof(node));
        }

        parentView.Nodes.Remove(viewNode);
        node.RemoveFromParent();
        OnTreeChanged();
    }

    /// <summary>
    /// Refreshes the view node of a changed payload node and notifies the listeners (Java
    /// <c>DefaultTreeModel.nodeChanged</c>).
    /// </summary>
    /// <param name="node">the changed node.</param>
    public void NodeChanged(MTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (FindViewNode(node) is { } viewNode)
        {
            viewNode.Text = node.Name;
            OnTreeChanged();
        }
    }

    /// <summary>
    /// Rebuilds the WinForms tree from the root payload and notifies the listeners (Java
    /// <c>DefaultTreeModel.reload</c>).
    /// </summary>
    public void Reload()
    {
        if (GetRootNode() is { } rootNode)
        {
            m_viewNodes.Clear();
            m_root = CreateViewNode(rootNode);
        }

        OnTreeChanged();
    }

    /// <summary>Raised when the structure or a node changed (Java's <c>TreeModelListener</c> notification).</summary>
    public event EventHandler? TreeChanged;

    /// <summary>
    /// Saves the changed nodes of a move: re-parents and re-numbers the children of <paramref name="from"/> and of
    /// <paramref name="to"/> in the tree table and updates the FR [ 729 ] parent column (Java
    /// <c>saveChangedNodes(MTreeNode from, MTreeNode to)</c>).
    /// </summary>
    /// <param name="from">the moved node.</param>
    /// <param name="to">the new parent.</param>
    public void SaveChangedNodes(MTreeNode from, MTreeNode to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        //	Java dereferences m_MTree here (a NullPointerException outside the try block when no tree was set).
        var mTree = m_MTree!;
        var adTreeId = GetInt(mTree, "AD_Tree_ID");
        var trx = Trx.Get(Trx.CreateTrxName("AdempiereTreeModel"), createNew: true)!;
        try
        {
            var fromChildren = GetChildren(from);
            for (var i = 0; i < fromChildren.Count; i++)
            {
                var nd = fromChildren[i];
                var whereClause = "AD_Tree_ID=" + adTreeId + " AND Node_ID=" + nd.GetNode_ID();
                var tree = MTable.Get(Env.GetCtx(), mTree.GetNodeTableName())!.GetPO(whereClause, trx.TrxName)!;
                if (GetInt(tree, "Parent_ID") != from.GetNode_ID() || GetInt(tree, "SeqNo") != i)
                {
                    tree.Set_CustomColumn("Parent_ID", from.GetNode_ID());
                    tree.Set_CustomColumn("SeqNo", i);
                    tree.SaveEx();
                }
            }

            if (!ReferenceEquals(from, to))
            {
                //	Renumber and set parent ID for the children of the 'to' node.
                var nextSeqNo = 0;
                foreach (var nd in GetChildren(to))
                {
                    //	Skip the entry of the 'from' node to avoid duplication
                    //	if (i == Integer.parseInt(from.getSeqNo())) continue;

                    var whereClause = "AD_Tree_ID=" + adTreeId + " AND Node_ID=" + nd.GetNode_ID();
                    var tree = MTable.Get(Env.GetCtx(), mTree.GetNodeTableName())!.GetPO(whereClause, trx.TrxName)!;
                    if (GetInt(tree, "Parent_ID") != to.GetNode_ID() || GetInt(tree, "SeqNo") < nextSeqNo)
                    {
                        tree.Set_CustomColumn("Parent_ID", to.GetNode_ID());
                        tree.Set_CustomColumn("SeqNo", nextSeqNo++);
                        tree.SaveEx();
                    }
                    else
                    {
                        nextSeqNo = GetInt(tree, "SeqNo") + 1;
                    }
                }

                //	FR [ 729 ]: Update the business table when the tree has a parent column.
                if (GetInt(mTree, "Parent_Column_ID") > 0)
                {
                    var parentColumnId = GetInt(mTree, "Parent_Column_ID");
                    var parentColumn = MColumn.Get(Env.GetCtx(), parentColumnId);
                    var treeTable = MTable.Get(Env.GetCtx(), GetInt(mTree, "AD_Table_ID"))!;
                    var keyColumns = treeTable.GetKeyColumns();
                    if (keyColumns.Length > 0)
                    {
                        var whereClause = keyColumns[0] + "=" + from.GetNode_ID();
                        var table = MTable
                            .Get(Env.GetCtx(), MTable.GetTableName(Env.GetCtx(), GetInt(mTree, "AD_Table_ID")))!
                            .GetPO(whereClause, trx.TrxName)!;
                        if (table.GetID() > 0)
                        {
                            if (to.GetNode_ID() > 0)
                            {
                                table.Set_ValueOfColumn(parentColumn.GetColumnName(), to.GetNode_ID());
                            }
                            else
                            {
                                table.Set_ValueOfColumn(parentColumn.GetColumnName(), null);
                            }

                            table.SaveEx();
                        }
                    }
                }
            }

            trx.Commit(true);
        }
        catch (Exception e)
        {
            trx.Rollback();
            log.Log(LogLevel.Severe, "move", e);
        }

        trx.Close();
        log.Config("complete");
    }

    /// <summary>Raises <see cref="TreeChanged"/>.</summary>
    private void OnTreeChanged() => TreeChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// The direct children of a payload node, taken from its view node in tree order (Java
    /// <c>MTreeNode.getChildCount()</c>/<c>getChildAt(int)</c>, which <see cref="SaveChangedNodes"/> used).
    /// </summary>
    /// <param name="node">the parent payload node.</param>
    /// <returns>the children, in the order the view tree shows them.</returns>
    private List<MTreeNode> GetChildren(MTreeNode node)
    {
        var retValue = new List<MTreeNode>();
        if (FindViewNode(node) is not { } viewNode)
        {
            return retValue;
        }

        foreach (TreeNode childView in viewNode.Nodes)
        {
            if (childView.Tag is MTreeNode payload)
            {
                retValue.Add(payload);
            }
        }

        return retValue;
    }

    /// <summary>
    /// Reads an integer column of a record (Java's <c>po.get_ValueAsInt(String)</c>; the ported
    /// <see cref="PO"/> only declares the <c>int</c> index overload).
    /// </summary>
    /// <param name="po">the record.</param>
    /// <param name="columnName">the column name.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetInt(PO po, string columnName)
        => po.Get_ValueAsInt(po.GetColumnIndex(columnName));

    /// <summary>Registers an existing view subtree in the payload index.</summary>
    /// <param name="viewNode">the subtree root.</param>
    private void RegisterSubtree(TreeNode viewNode)
    {
        if (viewNode.Tag is MTreeNode payload)
        {
            m_viewNodes[payload] = viewNode;
        }

        foreach (TreeNode child in viewNode.Nodes)
        {
            RegisterSubtree(child);
        }
    }

    /// <summary>Builds a view node (and its subtree) for a payload node.</summary>
    /// <param name="node">the payload node.</param>
    /// <returns>the view node.</returns>
    private TreeNode CreateViewNode(MTreeNode node)
    {
        var viewNode = new TreeNode(node.Name) { Tag = node, Name = "N" + node.GetNode_ID() };
        m_viewNodes[node] = viewNode;
        foreach (var child in DirectChildren(node))
        {
            viewNode.Nodes.Add(CreateViewNode(child));
        }

        return viewNode;
    }

    /// <summary>
    /// Finds a view node in the subtree by payload reference (fallback for nodes that were added directly to the
    /// WinForms tree).
    /// </summary>
    /// <param name="viewNode">the subtree root.</param>
    /// <param name="node">the payload.</param>
    /// <returns>the view node, or <see langword="null"/>.</returns>
    private static TreeNode? FindInSubtree(TreeNode viewNode, MTreeNode node)
    {
        if (ReferenceEquals(viewNode.Tag, node))
        {
            return viewNode;
        }

        foreach (TreeNode child in viewNode.Nodes)
        {
            if (FindInSubtree(child, node) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// The direct children of a payload node (Java's <c>getChildAt(int)</c>); the ported
    /// <see cref="MTreeNode"/> exposes no direct-children accessor, so they are the pre-order descendants one level
    /// below it.
    /// </summary>
    /// <param name="node">the parent payload node.</param>
    /// <returns>the children, in tree order.</returns>
    private static IEnumerable<MTreeNode> DirectChildren(MTreeNode node)
    {
        var childLevel = node.GetLevel() + 1;
        foreach (var child in node.PreorderEnumeration())
        {
            if (!ReferenceEquals(child, node) && child.GetLevel() == childLevel)
            {
                yield return child;
            }
        }
    }
}
