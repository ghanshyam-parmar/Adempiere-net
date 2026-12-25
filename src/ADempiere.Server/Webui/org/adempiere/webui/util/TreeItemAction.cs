namespace org.adempiere.webui.util;

/// <summary>Port of <c>org.adempiere.webui.util.TreeItemAction</c>: an action applied to a (ZK) tree item.</summary>
public interface TreeItemAction
{
    /// <summary>Java <c>run(Treeitem treeItem)</c> (the ZK Treeitem is substituted by <c>object?</c>).</summary>
    void run(object? treeItem);
}
