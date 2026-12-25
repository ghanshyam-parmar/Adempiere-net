namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.StringBox</c> (292 J, partial): text/readonly/enabled/name surface.</summary>
public class StringBox
{
    /// <summary>The text box (Java getTextBox).</summary>
    public Textbox? textBox { get; set; }

    /// <summary>The value (Java getValue/setValue).</summary>
    public string? Value { get; set; }

    /// <summary>readonly (Java isReadonly/setReadonly).</summary>
    public bool readOnly { get; set; }

    /// <summary>disabled (Java isDisabled/setDisabled).</summary>
    public bool disabled { get; set; }

    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The error message (Java getErrorMessage).</summary>
    public string? errorMessage { get; set; }

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? value) => Value = value?.ToString();

    /// <summary>Java <c>getValue</c>.</summary>
    public string? getValue() => Value;

    /// <summary>Java <c>isReadonly</c>.</summary>
    public bool isReadonly() => readOnly;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => !disabled;

    /// <summary>Java <c>setDisabled</c>.</summary>
    public void setDisabled(bool disabled) => this.disabled = disabled;

    /// <summary>Java <c>setReadonly</c>.</summary>
    public void setReadonly(bool @readonly) => readOnly = @readOnly;

    /// <summary>Java <c>getName</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>setName</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>Java <c>getErrorMessage</c>.</summary>
    public string? getErrorMessage() => errorMessage;
}
