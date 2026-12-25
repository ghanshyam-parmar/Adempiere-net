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

