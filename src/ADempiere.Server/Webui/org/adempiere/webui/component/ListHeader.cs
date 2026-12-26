namespace org.adempiere.webui.component;

/// <summary>Port of <c>ListHeader</c> (35 J, ZK Listheader subclass).</summary>
public class ListHeader
{
    /// <summary>Java ZK <c>setAlign(String)</c>: "right" for decimal columns.</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setSort(String)</c>: "none" to disable sorting.</summary>
    public string? Sort { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;

    /// <summary>Java ZK <c>getAlign()</c>.</summary>
    public string? getAlign() => Align;

    /// <summary>Java ZK <c>setSort(String)</c>.</summary>
    public void setSort(string? sort) => Sort = sort;

    /// <summary>Java ZK <c>getSort()</c>.</summary>
    public string? getSort() => Sort;
}
