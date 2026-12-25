namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ListItem</c> usage: a list item (label + value).</summary>
public class ListItem
{
    /// <summary>The label.</summary>
    public string? Label { get; }

    /// <summary>The value.</summary>
    public object? Value { get; }

    /// <summary>Creates the item.</summary>
    public ListItem(string? label, object? value)
    {
        Label = label;
        Value = value;
    }
}
