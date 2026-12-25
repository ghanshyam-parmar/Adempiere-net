namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.StringBox</c> (292 J, partial): text/readonly/enabled/name surface.</summary>
public class StringBox
{
    /// <summary>The text box (Java getTextBox).</summary>
    public Textbox? TextBox { get; set; }

    /// <summary>The value (Java getValue/setValue).</summary>
    public string? Value { get; set; }

    /// <summary>Readonly (Java isReadonly/setReadonly).</summary>
    public bool Readonly { get; set; }

    /// <summary>Disabled (Java isDisabled/setDisabled).</summary>
    public bool Disabled { get; set; }

    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The error message (Java getErrorMessage).</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? value) => Value = value?.ToString();

    /// <summary>Java <c>getValue</c>.</summary>
    public string? getValue() => Value;

    /// <summary>Java <c>isReadonly</c>.</summary>
    public bool isReadonly() => Readonly;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => !Disabled;

    /// <summary>Java <c>setDisabled</c>.</summary>
    public void setDisabled(bool disabled) => Disabled = disabled;

    /// <summary>Java <c>setReadonly</c>.</summary>
    public void setReadonly(bool @readonly) => Readonly = @readonly;

    /// <summary>Java <c>getName</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>setName</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>Java <c>getErrorMessage</c>.</summary>
    public string? getErrorMessage() => ErrorMessage;
}
