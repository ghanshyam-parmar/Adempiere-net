namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Radio</c> (110 J): enabled/text/oldValue helpers of the ZK radio.</summary>
public class Radio
{
    /// <summary>Enabled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The label text.</summary>
    public string? Text { get; set; }

    /// <summary>The value.</summary>
    public string? Value { get; set; }

    private object? oldValue;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setText(String label)</c>.</summary>
    public void SetText(string? label) => Text = label;

    /// <summary>Java <c>getValue()</c>.</summary>
    public string? GetValue() => Value;

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public void Set_oldValue() => oldValue = Value;

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public object? Get_oldValue() => oldValue;

    /// <summary>Java <c>hasChanged()</c>.</summary>
    public bool HasChanged() => !Equals(oldValue, Value);
}
