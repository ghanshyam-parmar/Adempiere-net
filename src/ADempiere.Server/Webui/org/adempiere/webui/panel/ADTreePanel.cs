using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.ADTreePanel</c> (245 J, partial): the AD-tree panel.</summary>
public class ADTreePanel : Component.Panel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Editable.</summary>
    public bool Editable { get; }

    /// <summary>The tree id (Java getTreeId).</summary>
    public int treeId { get; private set; }

    /// <summary>Java ctor.</summary>
    public ADTreePanel(int windowNo, bool editable)
    {
        this.windowNo = windowNo;
        Editable = editable;
    }

    /// <summary>Java <c>initTree(int AD_Tree_ID, String whereClause)</c>.</summary>
    public void initTree(int adTreeId, string? whereClause) => treeId = adTreeId;

    /// <summary>Java <c>expandAll()</c>.</summary>
    public void expandAll()
    {
    }

    /// <summary>Java <c>collapseAll()</c>.</summary>
    public void collapseAll()
    {
    }

    /// <summary>Java <c>getTree()</c>.</summary>
    public object? getTree() => null;

    /// <summary>Java <c>getTreeId()</c>.</summary>
    public int getTreeId() => treeId;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>nodeChanged(Event event)</c>: reloads the tree after a node change.</summary>
    public void nodeChanged(object? eventArg)
    {
    }
}
