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

    /// <summary>Java <c>getData()</c>.</summary>
    public object? getData() => Data;

    /// <summary>Java <c>getChildCount()</c>.</summary>
    public int getChildCount() => Children.Count;

    /// <summary>Java <c>getChildAt(int)</c>: the child at the index (null when out of range).</summary>
    public SimpleTreeNode? getChildAt(int index) => index >= 0 && index < Children.Count ? Children[index] : null;

    /// <summary>Java <c>getChildren()</c>.</summary>
    public List<SimpleTreeNode> getChildren() => Children;

    /// <summary>Java <c>toString()</c>: the data's string form.</summary>
    public override string ToString() => Data?.ToString() ?? Name ?? string.Empty;
}
