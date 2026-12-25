namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Textbox</c> (159 J, partial): value, enabled, obscure type, old value.</summary>
public class Textbox
{
    /// <summary>The value.</summary>
    public string? Value { get; set; }

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The obscure type (Java setObscureType).</summary>
    public string? obscureType { get; set; }

    /// <summary>The focus flag.</summary>
    public bool infocus { get; set; }

    private object? m_oldValue;

    /// <summary>Java <c>Textbox()</c>.</summary>
    public Textbox()
    {
    }

    /// <summary>Java <c>Textbox(String value)</c>.</summary>
    public Textbox(string value) => Value = value;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setObscureType</c>.</summary>
    public void setObscureType(string? obscureType) => obscureType = string.IsNullOrEmpty(obscureType) ? null : obscureType;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void set_oldValue() => m_oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool hasChanged() => !Equals(m_oldValue, Value);

    /// <summary>The style (Java setStyle).</summary>
    public string? Style { get; private set; }

    /// <summary>Java <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>setFocus(boolean)</c>: focus flag.</summary>
    public void setFocus(bool focus) => infocus = focus;

    /// <summary>Java ZK <c>setValue(String)</c>.</summary>
    public void setValue(string? value) => Value = value;

    /// <summary>Java ZK <c>getText()</c>.</summary>
    public string? getText() => Value;

    /// <summary>Java ZK <c>setText(String)</c>.</summary>
    public void setText(string? text) => Value = text;
}
