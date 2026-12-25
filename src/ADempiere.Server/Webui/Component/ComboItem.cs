namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ComboItem</c> (43 J): label + value item.</summary>
public class ComboItem
{
    /// <summary>The label (Java super(label)).</summary>
    public string? Label { get; set; }

    /// <summary>The value (Java setValue).</summary>
    public object? Value { get; set; }

    /// <summary>Java <c>ComboItem(String label)</c>.</summary>
    public ComboItem(string label) => Label = label;

    /// <summary>Java <c>ComboItem(String label, Object value)</c>.</summary>
    public ComboItem(string label, object? value)
    {
        Label = label;
        Value = value;
    }
}
