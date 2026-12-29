using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.SimpleTreeModel</c> (Java 302 lines): the tree data model over
/// <see cref="SimpleTreeNode"/>s (root/children, parent, path, find by MTreeNode id, add/remove, draggable flag, drop
/// listeners, render and the MTree-based <c>initADTree</c>/<c>createFrom</c> factories). <c>initADTree</c> builds the
/// model from the MTree, attaches the drop listener when editable, adds the default Treecols when the tree has none and
/// sets the tree's renderer/model (which materialises the tree items in the ported <see cref="Tree"/>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK <c>SimpleTreeModel</c>'s <c>getPath</c>/<c>isLeaf</c>/<c>getChildCount</c>/<c>fireEvent</c> (TreeDataEvent)
/// â†’ the port provides <see cref="getPath"/>, <see cref="isLeaf"/> and <see cref="getChildCount"/>; the ZK tree data
/// events are not ported (the ported <see cref="Tree"/> rebuilds its items from the model when its model is set or when
/// a path cannot be resolved).</item>
/// <item><c>find(SimpleTreeNode, int)</c> compares the <see cref="MTreeNode"/> data's node id (Java
/// <c>data.getNode_ID()</c>); nodes without MTreeNode data fall back to <see cref="SimpleTreeNode.recordId"/>.</item>
/// <item><c>MTreeNode</c>/<c>MTree</c> â†’ the ported Core classes; <c>Env.parseContext</c> â†’
/// <see cref="Env.ParseContext(IDictionary{string,object?}?, int, string?, bool, bool)"/>; <c>Util.isEmpty</c> â†’
/// <see cref="Util.IsEmpty(string?, bool)"/>.</item>
/// <item><c>Treeitem/Treerow/Treecell</c> rendering â†’ the ported component stand-ins; <see cref="render"/> sets the
/// tree row/cell/value and the draggable/droppable attributes.</item>
/// </list>
/// </remarks>
public class SimpleTreeModel : org.adempiere.webui.util.ITreeModel
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(SimpleTreeModel));

    private SimpleTreeNode? root;

    /// <summary>Java <c>onDropListners</c>: the drop listeners of the tree.</summary>
    private readonly List<object?> onDropListeners = [];

    /// <summary>The tree data listeners (Java ZK <c>SimpleTreeModel</c> TreeDataListener list).</summary>
    private readonly List<org.zkoss.zul.@event.TreeDataListener> treeDataListeners = [];

    /// <summary>Java <c>addTreeDataListener(TreeDataListener listener)</c>.</summary>
    public void addTreeDataListener(org.zkoss.zul.@event.TreeDataListener listener)
    {
        if (listener != null && !treeDataListeners.Contains(listener))
        {
            treeDataListeners.Add(listener);
        }
    }

    /// <summary>Java <c>removeTreeDataListener(TreeDataListener listener)</c>.</summary>
    public void removeTreeDataListener(org.zkoss.zul.@event.TreeDataListener listener)
        => treeDataListeners.Remove(listener);

    /// <summary>Java ZK <c>fireEvent(SimpleTreeNode parent, int index0, int index1, int type)</c>: notifies the tree
    /// data listeners with a <see cref="org.zkoss.zul.@event.TreeDataEvent"/>.</summary>
    protected void fireEvent(SimpleTreeNode parent, int index0, int index1, int type)
    {
        var evt = new org.zkoss.zul.@event.TreeDataEvent(this, type, index0, index1);
        foreach (var listener in treeDataListeners)
        {
            listener.onChange(evt);
        }
    }

    /// <summary><see cref="org.adempiere.webui.util.ITreeModel"/>: Java <c>getChildCount(Object)</c>.</summary>
    int org.adempiere.webui.util.ITreeModel.GetChildCount(object? parent) => getChildCount(parent as SimpleTreeNode);

    /// <summary><see cref="org.adempiere.webui.util.ITreeModel"/>: Java <c>getChild(Object, int)</c>.</summary>
    object? org.adempiere.webui.util.ITreeModel.GetChild(object? parent, int index) => getChild(parent, index);

    /// <summary><see cref="org.adempiere.webui.util.ITreeModel"/>: Java <c>getRoot()</c>.</summary>
    object? org.adempiere.webui.util.ITreeModel.GetRoot() => getRoot();

    /// <summary>Java <c>SimpleTreeModel(SimpleTreeNode root)</c>.</summary>
    public SimpleTreeModel(SimpleTreeNode? root)
    {
        this.root = root;
    }

    /// <summary>The root (Java getRoot).</summary>
    public virtual SimpleTreeNode? getRoot() => root;

    /// <summary>The child at index (Java getChild).</summary>
    public virtual SimpleTreeNode? getChild(object? parent, int index)
    {
        var node = parent as SimpleTreeNode ?? root;
        return node is not null && index >= 0 && index < node.Children.Count ? node.Children[index] : null;
    }

    /// <summary>Java <c>getChildCount(SimpleTreeNode)</c>: the number of children of the node.</summary>
    public int getChildCount(SimpleTreeNode? node) => node?.Children.Count ?? 0;

    /// <summary>Java <c>isLeaf(SimpleTreeNode)</c>: whether the node has no children.</summary>
    public bool isLeaf(SimpleTreeNode? node) => getChildCount(node) == 0;

    /// <summary>
    /// Java ZK <c>getPath(SimpleTreeNode root, SimpleTreeNode node)</c>: the child-index path from the root to the node
    /// (empty for the root itself), or <see langword="null"/> when the node is not in the tree.
    /// </summary>
    public int[]? getPath(SimpleTreeNode? rootNode, SimpleTreeNode? node)
    {
        if (rootNode is null || node is null)
        {
            return null;
        }

        if (ReferenceEquals(rootNode, node))
        {
            return [];
        }

        var path = new List<int>();
        return findPath(rootNode, node, path) ? [.. path] : null;
    }

    private bool findPath(SimpleTreeNode current, SimpleTreeNode target, List<int> path)
    {
        for (var i = 0; i < current.Children.Count; i++)
        {
            path.Add(i);
            if (ReferenceEquals(current.Children[i], target))
            {
                return true;
            }

            if (findPath(current.Children[i], target, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    /// <summary>Java <c>addNode(SimpleTreeNode newNode)</c>: appends to the root's children.</summary>
    public virtual void addNode(SimpleTreeNode newNode)
    {
        root ??= newNode;
        root.Children.Add(newNode);
        fireEvent(root, root.Children.Count - 1, root.Children.Count - 1,
            org.zkoss.zul.@event.TreeDataEvent.INTERVAL_ADDED);
    }

    /// <summary>Java <c>addNode(SimpleTreeNode newParent, SimpleTreeNode newNode, int index)</c>: inserts into the
    /// parent's children.</summary>
    public virtual void addNode(SimpleTreeNode newParent, SimpleTreeNode newNode, int index)
    {
        if (index < 0 || index > newParent.Children.Count)
        {
            index = newParent.Children.Count;
        }

        newParent.Children.Insert(index, newNode);
        fireEvent(newParent, index, index, org.zkoss.zul.@event.TreeDataEvent.INTERVAL_ADDED);
    }

    /// <summary>Java <c>removeNode(SimpleTreeNode)</c>.</summary>
    public virtual void removeNode(SimpleTreeNode treeNode)
    {
        var path = getPath(getRoot(), treeNode);
        if (path != null && path.Length > 0)
        {
            var parentNode = getRoot();
            var index = path.Length - 1;
            for (var i = 0; i < index; i++)
            {
                parentNode = getChild(parentNode, path[i]);
            }

            parentNode!.Children.RemoveAt(path[index]);
            fireEvent(parentNode, path[index], path[index],
                org.zkoss.zul.@event.TreeDataEvent.INTERVAL_REMOVED);
        }
    }

    /// <summary>Java <c>getParent(SimpleTreeNode)</c>: the parent folder of the node (null for root/unknown).</summary>
    public virtual SimpleTreeNode? getParent(SimpleTreeNode treeNode)
    {
        foreach (var child in allNodes())
        {
            if (child.Children.Contains(treeNode))
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Java <c>find(SimpleTreeNode fromNode, int recordId)</c>: depth-first search by the MTreeNode node id
    /// (or the ported <see cref="SimpleTreeNode.recordId"/> when the node has no MTreeNode data).</summary>
    public virtual SimpleTreeNode? find(SimpleTreeNode? fromNode, int recordId)
    {
        var start = fromNode ?? root;
        if (start is null)
        {
            return null;
        }

        if (start.Data is MTreeNode mtn)
        {
            if (mtn.GetNode_ID() == recordId)
            {
                return start;
            }
        }
        else if (start.recordId == recordId)
        {
            return start;
        }

        if (isLeaf(start))
        {
            return null;
        }

        for (var i = 0; i < getChildCount(start); i++)
        {
            var child = getChild(start, i);
            var found = find(child, recordId);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Java <c>setItemDraggable(boolean)</c>.</summary>
    public virtual void setItemDraggable(bool b) => itemDraggable = b;

    /// <summary>Java <c>isItemDraggable()</c>.</summary>
    public virtual bool isItemDraggable() => itemDraggable;

    /// <summary>The draggable flag.</summary>
    public bool itemDraggable { get; private set; }

    private IEnumerable<SimpleTreeNode> allNodes()
    {
        if (root is null)
        {
            yield break;
        }

        var stack = new Stack<SimpleTreeNode>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            yield return node;
            foreach (var child in node.Children)
            {
                stack.Push(child);
            }
        }
    }

    /// <summary>Java <c>initADTree(Tree tree, int treeId, int windowNo, String whereClause)</c>.</summary>
    public static SimpleTreeModel initADTree(object? tree, int treeId, int windowNo, string? whereClause)
        => initADTree(tree, treeId, windowNo, true, whereClause, null);

    /// <summary>
    /// Java <c>initADTree(Tree tree, int AD_Tree_ID, int windowNo, boolean editable, String whereClause,
    /// String trxName)</c>: parses the where clause in the window context, loads the MTree, builds the model from its
    /// root, attaches the drop listener when editable, adds the default Treecols when absent, sets page size -1 and the
    /// tree renderer/model.
    /// </summary>
    public static SimpleTreeModel initADTree(object? tree, int adTreeId, int windowNo, bool editable, string? whereClause, string? trxName)
    {
        //  Change to where clause
        if (!Util.IsEmpty(whereClause))
        {
            whereClause = Env.ParseContext(Env.GetCtx(), windowNo, whereClause, false, false);
        }

        var vTree = new MTree(Env.GetCtx(), adTreeId, editable, true, whereClause, trxName);
        var rootNode = vTree.GetRoot();
        var treeModel = rootNode is null ? new SimpleTreeModel(null) : createFrom(rootNode);
        treeModel.setItemDraggable(editable);
        if (editable)
        {
            treeModel.addOnDropEventListener(new ADTreeOnDropListener(tree, treeModel, vTree, windowNo));
        }

        if (tree is Tree zkTree)
        {
            if (zkTree.getTreecols() == null)
            {
                var treeCols = new Treecols();
                zkTree.appendChild(treeCols);
                var treeCol = new Treecol();
                treeCols.appendChild(treeCol);
            }

            zkTree.setPageSize(-1);
            try
            {
                zkTree.setTreeitemRenderer(treeModel);
                zkTree.setModel(treeModel);
            }
            catch (Exception)
            {
                logger.Log(Compiere.Util.LogLevel.Severe, "Failed to setup tree");
            }
        }

        return treeModel;
    }

    /// <summary>Java <c>createFrom(MTreeNode root)</c>: builds the tree model from the MTree root and its children.</summary>
    public static SimpleTreeModel createFrom(MTreeNode root)
    {
        var stRoot = new SimpleTreeNode(root, root.ToString());
        foreach (var childNode in root.GetChildren())
        {
            var stNode = new SimpleTreeNode(childNode, childNode.ToString());
            stRoot.Children.Add(stNode);
            if (childNode.GetChildCount() > 0)
            {
                populate(stNode, childNode);
            }
        }

        return new SimpleTreeModel(stRoot);
    }

    private static void populate(SimpleTreeNode stNode, MTreeNode root)
    {
        foreach (var childNode in root.GetChildren())
        {
            var stNodeChild = new SimpleTreeNode(childNode, childNode.ToString());
            stNode.Children.Add(stNodeChild);
            if (childNode.GetChildCount() > 0)
            {
                populate(stNodeChild, childNode);
            }
        }
    }

    /// <summary>Java <c>render(Treeitem ti, Object node)</c>: renders a tree row (creates or reuses the Treerow, sets
    /// the draggable "true" attribute when items are draggable, the droppable "true" attribute and onDrop listener when
    /// drop listeners exist, adds the Treecell with the node text and stores the node as the item value).</summary>
    public virtual void render(object? ti, object? node)
    {
        if (ti is not Treeitem item)
        {
            return;
        }

        var tc = new Treecell(node?.ToString());
        Treerow tr;
        if (item.getTreerow() == null)
        {
            tr = new Treerow();
            tr.setParent(item);
            if (isItemDraggable())
            {
                tr.setDraggable("true");
            }

            if (onDropListeners.Count > 0)
            {
                tr.setDroppable("true");
                tr.addEventListener("onDrop", this);
            }
        }
        else
        {
            tr = item.getTreerow()!;
            tr.getChildren().Clear();
        }

        tc.setParent(tr);
        item.setValue(node);
    }

    /// <summary>Java <c>addOnDropEventListener(EventListener listener)</c>.</summary>
    public virtual void addOnDropEventListener(object? listener)
    {
        if (listener is not null)
        {
            onDropListeners.Add(listener);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: fires the drop listeners on the onDrop event.</summary>
    public virtual void onEvent(object? eventArg)
    {
        var isDrop = eventArg is string name && name == "onDrop"
            || eventArg is org.adempiere.webui.@event.ZkEvent zk && zk.getName() == "onDrop";
        if (isDrop)
        {
            foreach (var listener in onDropListeners)
            {
                if (listener is Action action)
                {
                    action();
                }
                else if (listener is ADTreeOnDropListener dropListener)
                {
                    dropListener.onEvent(eventArg);
                }
            }
        }
    }

    /// <summary>Java <c>nodeUpdated(SimpleTreeNode node)</c>: notifies the tree data listeners that the node contents
    /// changed (the ZK TreeDataEvent is not ported; the ported tree rebuilds its items when its model is set).</summary>
    public void nodeUpdated(SimpleTreeNode node)
    {
        var parent = getParent(node);
        if (parent is not null)
        {
            var index = parent.Children.IndexOf(node);
            if (index >= 0)
            {
                fireEvent(parent, index, index, org.zkoss.zul.@event.TreeDataEvent.CONTENTS_CHANGED);
            }
        }
    }
}
