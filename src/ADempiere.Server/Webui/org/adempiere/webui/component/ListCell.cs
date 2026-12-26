namespace org.adempiere.webui.component;

/// <summary>Port of <c>ListCell</c> (34 J, ZK Listcell subclass with the String/empty constructors).</summary>
public class ListCell
{
    /// <summary>The cell text (Java super(str)).</summary>
    public string? Value { get; }

    /// <summary>The cell data value (Java ZK <c>Listcell.getValue()</c> from the ListModelTable).</summary>
    private object? cellValue;

    /// <summary>The owning list item (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>The column index in the row (Java ZK <c>Listcell.getColumnIndex()</c>).</summary>
    public int ColumnIndex { get; private set; } = -1;

    /// <summary>The cell style (Java ZK <c>setStyle</c>/<c>getStyle</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>The ZK context menu id (Java ZK <c>setContext(String)</c>).</summary>
    public string? Context { get; private set; }

    /// <summary>The ZK children (Java ZK <c>getChildren()</c>; holds the attached popup).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java <c>ListCell(String str)</c>.</summary>
    public ListCell(string? value)
    {
        Value = value;
    }

    /// <summary>Java <c>ListCell()</c>.</summary>
    public ListCell()
    {
    }

    /// <summary>Java ZK <c>getValue()</c>: the model value (text when constructed with a String).</summary>
    public object? getValue() => cellValue ?? Value;

    /// <summary>Sets the model value.</summary>
    public void setValue(object? value) => cellValue = value;

    /// <summary>Java ZK <c>getColumnIndex()</c>.</summary>
    public int getColumnIndex() => ColumnIndex;

    /// <summary>Sets the column index.</summary>
    public void setColumnIndex(int columnIndex) => ColumnIndex = columnIndex;

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getContext()</c>.</summary>
    public string? getContext() => Context;

    /// <summary>Java ZK <c>setContext(String)</c>.</summary>
    public void setContext(string? context) => Context = context;

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>appendChild(Component)</c> (the attached popup).</summary>
    public void appendChild(object? child) => Children.Add(child);
}
