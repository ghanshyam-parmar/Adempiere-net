namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Textbox</c> (159 J, partial): value, enabled, obscure type, old value.</summary>
public class Textbox
{
    /// <summary>The value.</summary>
    public string? Value { get; set; }

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The obscure type (Java setObscureType).</summary>
    public string? ObscureType { get; set; }

    /// <summary>The focus flag.</summary>
    public bool Infocus { get; set; }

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
    public void setObscureType(string? obscureType) => ObscureType = string.IsNullOrEmpty(obscureType) ? null : obscureType;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void set_oldValue() => m_oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool HasChanged() => !Equals(m_oldValue, Value);
}
