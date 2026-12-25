namespace org.adempiere.webui.util;

/// <summary>
/// Minimal substitutes for the ZK tree types <c>org.adempiere.webui.util.TreeUtils</c> traverses
/// (<c>org.zkoss.zul.Tree</c>, <c>Treechildren</c>, <c>Treeitem</c>, <c>TreeModel</c>, <c>SimpleTreeNode</c>).
/// A Blazor implementation supplies these over its own component tree.
/// </summary>
public interface ITree
{
    /// <summary>Java <c>Tree.getTreechildren()</c>.</summary>
    ITreechildren? GetTreechildren();
}

/// <summary>Substitute for <c>org.zkoss.zul.Treechildren</c>.</summary>
public interface ITreechildren
{
    /// <summary>Java <c>Treechildren.getChildren()</c> - items can be ITreechildren or ITreeitem.</summary>
    IList<object?> GetChildren();
}

/// <summary>Substitute for <c>org.zkoss.zul.Treeitem</c>.</summary>
public interface ITreeitem
{
    /// <summary>Java <c>Treeitem.setOpen(boolean)</c>.</summary>
    void SetOpen(bool open);

    /// <summary>Java <c>Treeitem.getChildren()</c> - can contain ITreechildren.</summary>
    IList<object?> GetChildren();
}

/// <summary>Substitute for <c>org.zkoss.zul.TreeModel</c>.</summary>
public interface ITreeModel
{
    /// <summary>Java <c>TreeModel.getChildCount(Object)</c>.</summary>
    int GetChildCount(object? parent);

    /// <summary>Java <c>TreeModel.getChild(Object, int)</c>.</summary>
    object? GetChild(object? parent, int index);

    /// <summary>Java <c>TreeModel.getRoot()</c>.</summary>
    object? GetRoot();
}

/// <summary>Substitute for <c>org.zkoss.zul.SimpleTreeNode</c> (marker - the port passes tree nodes as object).</summary>
public interface ISimpleTreeNode
{
}

/// <summary>
/// Port of <c>org.adempiere.webui.util.TreeUtils</c> (129 J): collapseAll / expandAll / traverse over the ZK tree and TreeModel.
/// </summary>
public static class TreeUtils
{
    /// <summary>Collapses all tree items (Java <c>collapseAll(Tree)</c>).</summary>
    public static void collapseAll(ITree tree) => traverse(tree, new CollapseAction(false));

    /// <summary>Expands all tree items (Java <c>expandAll(Tree)</c>).</summary>
    public static void expandAll(ITree tree) => traverse(tree, new CollapseAction(true));

    /// <summary>Traverses a tree (Java <c>traverse(Tree, TreeItemAction)</c>).</summary>
    public static void traverse(ITree tree, TreeItemAction action)
    {
        var treechildren = tree.GetTreechildren();
        if (treechildren is not null)
        {
            traverse(treechildren, action);
        }
    }

    /// <summary>Traverses tree children (Java <c>traverse(Treechildren, TreeItemAction)</c>).</summary>
    public static void traverse(ITreechildren treechildren, TreeItemAction action)
    {
        var list = treechildren.GetChildren();
        for (var index = 0; index < list.Count; index++)
        {
            var o = list[index];
            if (o is ITreechildren treechild)
            {
                traverse(treechild, action);
            }
            else if (o is ITreeitem treeitem)
            {
                action.run(treeitem);
                var treeitemChildren = treeitem.GetChildren();
                for (var childIndex = 0; childIndex < treeitemChildren.Count; childIndex++)
                {
                    var child = treeitemChildren[childIndex];
                    if (child is ITreechildren childTreechildren)
                    {
                        traverse(childTreechildren, action);
                    }
                }
            }
        }
    }

    /// <summary>Traverses a TreeModel (Java <c>traverse(TreeModel, TreeNodeAction)</c>).</summary>
    public static void traverse(ITreeModel model, TreeNodeAction action)
    {
        traverse(model, model.GetRoot(), action);
    }

    /// <summary>Traverses a TreeModel from a parent (Java <c>traverse(TreeModel, Object, TreeNodeAction)</c>).</summary>
    public static void traverse(ITreeModel model, object? parent, TreeNodeAction action)
    {
        var count = model.GetChildCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = model.GetChild(parent, i);
            if (child is ISimpleTreeNode simpleTreeNode)
            {
                action.run(simpleTreeNode as org.adempiere.webui.component.SimpleTreeNode
                        ?? new org.adempiere.webui.component.SimpleTreeNode(simpleTreeNode, null));
            }

            traverse(model, child, action);
        }
    }

    private sealed class CollapseAction : TreeItemAction
    {
        private readonly bool open;

        public CollapseAction(bool open) => this.open = open;

        public void run(object? treeItem)
        {
            if (treeItem is ITreeitem item)
            {
                item.SetOpen(open);
            }
        }
    }
}
