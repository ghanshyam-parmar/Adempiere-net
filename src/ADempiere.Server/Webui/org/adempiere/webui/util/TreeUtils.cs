namespace org.adempiere.webui.util;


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
