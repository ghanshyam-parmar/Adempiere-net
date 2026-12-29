namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Column</c> (38 J): ZK Column with the String ctor -> Label.</summary>
public class Column
{
    /// <summary>The column label (Java setLabel).</summary>
    public string? Label { get; set; }

    /// <summary>The column width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java <c>Column()</c>.</summary>
    public Column() : this(null)
    {
    }

    /// <summary>Java <c>Column(String str)</c>.</summary>
    public Column(string? str) => Label = str;

    /// <summary>Java ZK <c>Column(String label, String width, String align)</c> (the ZK constructor: label, width,
    /// align, all optional strings).</summary>
    public Column(string? label, string? width, string? align)
    {
        Label = label;
        Width = width;
        Align = align;
    }

    /// <summary>The sort direction (Java ZK <c>getSort()</c>/<c>setSort(String)</c>): "auto" enables sorting.</summary>
    public string? Sort { get; private set; }

    /// <summary>Java ZK <c>setSort(String)</c>.</summary>
    public void setSort(string? sort) => Sort = sort;

    /// <summary>Java ZK <c>getSort()</c>.</summary>
    public string? getSort() => Sort;

    /// <summary>Alignment (Java ZK <c>getAlign()</c>/<c>setAlign(String)</c>).</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;

    /// <summary>Java ZK <c>getAlign()</c>.</summary>
    public string? getAlign() => Align;
}
