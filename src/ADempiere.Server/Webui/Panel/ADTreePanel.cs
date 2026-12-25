using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.ADTreePanel</c> (245 J, partial): the AD-tree panel.</summary>
public class ADTreePanel : Component.Panel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Editable.</summary>
    public bool Editable { get; }

    /// <summary>The tree id (Java getTreeId).</summary>
    public int TreeId { get; private set; }

    /// <summary>Java ctor.</summary>
    public ADTreePanel(int windowNo, bool editable)
    {
        WindowNo = windowNo;
        Editable = editable;
    }

    /// <summary>Java <c>initTree(int AD_Tree_ID, String whereClause)</c>.</summary>
    public void InitTree(int adTreeId, string? whereClause) => TreeId = adTreeId;

    /// <summary>Java <c>expandAll()</c>.</summary>
    public void ExpandAll()
    {
    }

    /// <summary>Java <c>collapseAll()</c>.</summary>
    public void CollapseAll()
    {
    }

    /// <summary>Java <c>getTree()</c>.</summary>
    public object? GetTree() => null;

    /// <summary>Java <c>getTreeId()</c>.</summary>
    public int GetTreeId() => TreeId;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
