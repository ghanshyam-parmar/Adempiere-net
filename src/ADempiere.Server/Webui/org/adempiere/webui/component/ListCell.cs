namespace org.adempiere.webui.component;

/// <summary>Port of <c>ListCell</c> (34 J, ZK Listcell subclass with the String/empty constructors).</summary>
public class ListCell
{
    /// <summary>The cell text (Java super(str)).</summary>
    public string? Value { get; }

    /// <summary>Java <c>ListCell(String str)</c>.</summary>
    public ListCell(string? value)
    {
        Value = value;
    }

    /// <summary>Java <c>ListCell()</c>.</summary>
    public ListCell()
    {
    }
}
