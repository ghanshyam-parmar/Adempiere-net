namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Column</c> (38 J): ZK Column with the String ctor -> Label.</summary>
public class Column
{
    /// <summary>The column label (Java setLabel).</summary>
    public string? Label { get; set; }

    /// <summary>Java <c>Column()</c>.</summary>
    public Column() : this(null)
    {
    }

    /// <summary>Java <c>Column(String str)</c>.</summary>
    public Column(string? str) => Label = str;
}
