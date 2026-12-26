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

    /// <summary>Checked state (Java ZK Radio isChecked/setChecked).</summary>
    public bool Checked { get; set; }

    private object? oldValue;

    /// <summary>Java ZK <c>isChecked()</c>.</summary>
    public bool isChecked() => Checked;

    /// <summary>Java ZK <c>setChecked(boolean)</c>.</summary>
    public void setChecked(bool value) => Checked = value;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setText(String label)</c>.</summary>
    public void setText(string? label) => Text = label;

    /// <summary>Java <c>getValue()</c>.</summary>
    public string? getValue() => Value;

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public void set_oldValue() => oldValue = Value;

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public object? get_oldValue() => oldValue;

    /// <summary>Java <c>hasChanged()</c>.</summary>
    public bool hasChanged() => !Equals(oldValue, Value);

    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java <c>addActionListener(EventListener listener)</c>: registers the listener for onClick.</summary>
    public void addActionListener(object? listener)
    {
        if (listener is not null)
        {
            eventListeners["onClick"] = listener;
        }
    }
}
