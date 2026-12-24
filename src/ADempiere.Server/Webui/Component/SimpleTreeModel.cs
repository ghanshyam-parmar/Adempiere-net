namespace Adempiere.Server.Webui.Component;

/// <summary>Substitute for <c>org.zkoss.zul.SimpleTreeNode</c>: data, name, record id + children.</summary>
public class SimpleTreeNode
{
    /// <summary>The node data (Java getData).</summary>
    public object? Data { get; set; }

    /// <summary>The node name.</summary>
    public string? Name { get; set; }

    /// <summary>The record id (Java MTreeNode ... record id).</summary>
    public int RecordId { get; set; }

    /// <summary>The children.</summary>
    public List<SimpleTreeNode> Children { get; } = [];

    /// <summary>Creates a node.</summary>
    public SimpleTreeNode(object? data, string? name, int recordId = 0)
    {
        Data = data;
        Name = name;
        RecordId = recordId;
    }
}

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
    public virtual SimpleTreeNode? GetRoot() => root;

    /// <summary>The child at index (Java getChild).</summary>
    public virtual SimpleTreeNode? GetChild(object? parent, int index)
    {
        var node = parent as SimpleTreeNode ?? root;
        return node is not null && index >= 0 && index < node.Children.Count ? node.Children[index] : null;
    }

    /// <summary>Java <c>addNode(SimpleTreeNode newNode)</c>: appends to the root's children.</summary>
    public virtual void AddNode(SimpleTreeNode newNode) => (root ??= newNode).Children.Add(newNode);

    /// <summary>Java <c>removeNode(SimpleTreeNode)</c>.</summary>
    public virtual void RemoveNode(SimpleTreeNode treeNode)
    {
        foreach (var child in AllNodes())
        {
            if (child.Children.Remove(treeNode))
            {
                return;
            }
        }
    }

    /// <summary>Java <c>getParent(SimpleTreeNode)</c>.</summary>
    public virtual SimpleTreeNode? GetParent(SimpleTreeNode treeNode)
    {
        foreach (var child in AllNodes())
        {
            if (child.Children.Contains(treeNode))
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Java <c>find(SimpleTreeNode fromNode, int recordId)</c>.</summary>
    public virtual SimpleTreeNode? Find(SimpleTreeNode? fromNode, int recordId)
    {
        var start = fromNode ?? root;
        if (start is null)
        {
            return null;
        }

        if (start.RecordId == recordId)
        {
            return start;
        }

        foreach (var child in start.Children)
        {
            var found = Find(child, recordId);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Java <c>setItemDraggable(boolean)</c>.</summary>
    public virtual void SetItemDraggable(bool b) => ItemDraggable = b;

    /// <summary>Java <c>isItemDraggable()</c>.</summary>
    public virtual bool IsItemDraggable() => ItemDraggable;

    /// <summary>The draggable flag.</summary>
    public bool ItemDraggable { get; private set; }

    private IEnumerable<SimpleTreeNode> AllNodes()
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
}
