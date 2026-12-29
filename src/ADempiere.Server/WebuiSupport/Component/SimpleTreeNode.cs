namespace org.adempiere.webui.component;

/// <summary>Substitute for <c>org.zkoss.zul.SimpleTreeNode</c>: data, name, record id + children.</summary>
public class SimpleTreeNode : org.adempiere.webui.util.ISimpleTreeNode
{
    /// <summary>The node data (Java getData).</summary>
    public object? Data { get; set; }

    /// <summary>The node name.</summary>
    public string? Name { get; set; }

    /// <summary>The record id (Java MTreeNode ... record id).</summary>
    public int recordId { get; set; }

    /// <summary>The children.</summary>
    public List<SimpleTreeNode> Children { get; } = [];

    /// <summary>Creates a node.</summary>
    public SimpleTreeNode(object? data, string? name, int recordId = 0)
    {
        Data = data;
        Name = name;
        this.recordId = recordId;
    }
}
