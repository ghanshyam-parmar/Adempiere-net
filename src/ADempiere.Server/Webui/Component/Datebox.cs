namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Datebox</c> (91 J): value, readonly/enabled, old value + hasChanged.</summary>
/// <remarks>Java's ctor sets the format through <c>DisplayType.getDateFormat(AEnv.getLanguage(Env.getCtx())).toPattern()</c>;
/// AEnv lives in the WinForms client only, so the port leaves Format null (documented reduction).</remarks>
public class Datebox
{
    /// <summary>The value (Java getValue).</summary>
    public object? Value { get; set; }

    /// <summary>Readonly (Java isReadonly).</summary>
    public bool Readonly { get; set; }

    /// <summary>The display format (Java setFormat).</summary>
    public string? Format { get; set; }

    private object? m_oldValue;

    /// <summary>Java <c>setEnabled</c>: setReadonly(!enabled).</summary>
    public void SetEnabled(bool enabled) => Readonly = !enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => !Readonly;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void Set_oldValue() => m_oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool HasChanged()
    {
        if (Value is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(Value);
        }

        return m_oldValue is not null;
    }
}
