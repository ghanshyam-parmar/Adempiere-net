namespace org.adempiere.webui.util;

/// <summary>Port of <c>org.adempiere.webui.util.TreeNodeAction</c>: an action applied to a (ZK) simple tree node.</summary>
public interface TreeNodeAction
{
    /// <summary>Java <c>run(SimpleTreeNode treeNode)</c>.</summary>
    void run(org.adempiere.webui.component.SimpleTreeNode treeNode);
}
