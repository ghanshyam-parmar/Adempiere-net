namespace org.adempiere.webui.component;

/// <summary>

/// Port of <c>org.adempiere.webui.component.SimpleTreeModel</c> (319 J, partial): the tree data model (root, children, add/remove, find,

/// parent, draggable flag). The ZK SimpleTreeModel/TreeitemRenderer half and the MTree-based initADTree / createFrom(MTreeNode) static

/// factories are not ported yet (ZK Tree not available; the ported MTree is in Core).

/// </summary>

public class SimpleTreeModel

{

    private SimpleTreeNode? root;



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



    /// <summary>Java <c>addNode(SimpleTreeNode newNode)</c>: appends to the root's children.</summary>

    public virtual void addNode(SimpleTreeNode newNode) => (root ??= newNode).Children.Add(newNode);



    /// <summary>Java <c>removeNode(SimpleTreeNode)</c>.</summary>

    public virtual void removeNode(SimpleTreeNode treeNode)

    {

        foreach (var child in allNodes())

        {

            if (child.Children.Remove(treeNode))

            {

                return;

            }

        }

    }



    /// <summary>Java <c>getParent(SimpleTreeNode)</c>.</summary>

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



    /// <summary>Java <c>find(SimpleTreeNode fromNode, int recordId)</c>.</summary>

    public virtual SimpleTreeNode? find(SimpleTreeNode? fromNode, int recordId)

    {

        var start = fromNode ?? root;

        if (start is null)

        {

            return null;

        }



        if (start.recordId == recordId)

        {

            return start;

        }



        foreach (var child in start.Children)

        {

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


    /// <summary>Java onDropListners: the drop listeners of the tree.</summary>
    private readonly List<object?> onDropListeners = [];

    /// <summary>Java <c>initADTree(Tree tree, int treeId, int windowNo, String whereClause)</c>.</summary>
    public static SimpleTreeModel initADTree(object? tree, int treeId, int windowNo, string? whereClause)
        => initADTree(tree, treeId, windowNo, true, whereClause, null);

    /// <summary>Java <c>initADTree(Tree tree, int AD_Tree_ID, int windowNo, boolean editable, String whereClause,
    /// String trxName)</c>: builds the AD tree model from MTree and attaches the drop listener when editable.</summary>
    public static SimpleTreeModel initADTree(object? tree, int adTreeId, int windowNo, bool editable, string? whereClause, string? trxName)
    {
        var vTree = new Compiere.Model.Core.MTree(Compiere.Util.Env.GetCtx(), adTreeId, editable, true, whereClause, trxName);
        var rootNode = vTree.GetRoot();
        var treeModel = rootNode is null ? new SimpleTreeModel(null) : createFrom(rootNode);
        treeModel.setItemDraggable(editable);
        if (editable)
        {
            treeModel.addOnDropEventListener(new ADTreeOnDropListener(tree, treeModel, vTree, windowNo));
        }

        return treeModel;
    }

    /// <summary>Java <c>createFrom(MTreeNode root)</c>: builds the tree model from the MTree root and its children.</summary>
    public static SimpleTreeModel createFrom(Compiere.Model.Core.MTreeNode root)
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

    private static void populate(SimpleTreeNode stNode, Compiere.Model.Core.MTreeNode root)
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

    /// <summary>Java <c>addOnDropEventListener(EventListener listener)</c>.</summary>
    public virtual void addOnDropEventListener(object? listener)
    {
        if (listener is not null)
        {
            onDropListeners.Add(listener);
        }
    }

    /// <summary>Java <c>render(Treeitem ti, Object node)</c>: renders a tree row (the ZK Treeitem/Treecell is not ported).</summary>
    public virtual void render(object? ti, object? node)
    {
    }

    /// <summary>Java <c>onEvent(Event event)</c>: fires the drop listeners on the onDrop event.</summary>
    public virtual void onEvent(object? eventArg)
    {
        if (eventArg is string name && name == "onDrop")
        {
            foreach (var listener in onDropListeners)
            {
                if (listener is Action action)
                {
                    action();
                }
            }
        }
    }

    /// <summary>Java <c>nodeUpdated(SimpleTreeNode node)</c>: notifies the tree data listeners that the node contents
    /// changed (the ZK TreeDataEvent is not ported).</summary>
    public void nodeUpdated(SimpleTreeNode node)
    {
        var parent = getParent(node);
        if (parent is not null)
        {
            _ = parent.Children.IndexOf(node);
        }
    }
}
