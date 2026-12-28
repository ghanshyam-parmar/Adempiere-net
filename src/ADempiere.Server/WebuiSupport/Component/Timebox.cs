namespace org.adempiere.webui.component;

/// <summary>
/// Substitute for the ZK <c>org.zkoss.zul.Timebox</c> used by <c>org.adempiere.webui.editor.WTimeEditor</c> (ZK widget, not a
/// zkwebui class): value, text and readonly state, mirroring the members the ported editor calls.
/// </summary>
public class Timebox
{
    /// <summary>The value (Java ZK Timebox.getValue/setValue).</summary>
    public object? Value { get; set; }

    /// <summary>The text (Java ZK Timebox.getText/setText).</summary>
    public string? Text { get; set; }

    /// <summary>The readonly state (Java ZK Timebox.isReadonly/setReadonly).</summary>
    public bool readOnly { get; set; }

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => Value;

    /// <summary>Java <c>setValue(Date)</c>.</summary>
    public void setValue(object? value)
    {
        Value = value;
        Text = value?.ToString();
    }

    /// <summary>Java <c>getText()</c>.</summary>
    public string? getText() => Text;

    /// <summary>Java <c>setText(String)</c>: sets the text and parses an invariant-culture time.</summary>
    public void setText(string? text)
    {
        Text = text;
        if (DateTime.TryParse(text, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var parsed))
        {
            Value = parsed;
        }
        else if (string.IsNullOrWhiteSpace(text))
        {
            Value = null;
        }
    }

    /// <summary>Java <c>isReadonly()</c>.</summary>
    public bool isReadonly() => readOnly;

    /// <summary>Java <c>setReadonly(boolean)</c>.</summary>
    public void setReadonly(bool readOnly) => this.readOnly = readOnly;

    /// <summary>Style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;
}
