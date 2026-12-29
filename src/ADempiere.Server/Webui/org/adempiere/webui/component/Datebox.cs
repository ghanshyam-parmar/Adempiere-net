namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Datebox</c> (91 J): value, readonly/enabled, old value + hasChanged.</summary>
/// <remarks>Java's ctor sets the format through <c>DisplayType.getDateFormat(AEnv.getLanguage(Env.getCtx())).toPattern()</c>;
/// AEnv lives in the WinForms client only, so the port leaves Format null (documented reduction).</remarks>
public class Datebox
{
    /// <summary>Java ZK <c>Component.getParent()</c>: the parent component (the list cell for a rendered editor).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The value (Java getValue).</summary>
    public object? Value { get; set; }

    /// <summary>readonly (Java isReadonly).</summary>
    public bool readOnly { get; set; }

    /// <summary>The display format (Java setFormat).</summary>
    public string? Format { get; set; }

    /// <summary>Java ZK <c>setFormat(String)</c>.</summary>
    public void setFormat(string? format) => Format = format;

    /// <summary>The text (Java getText/setText).</summary>
    public string? Text { get; set; }

    private object? m_oldValue;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => Value;

    /// <summary>Java <c>setValue(Object value)</c>: sets the value and its text.</summary>
    public void setValue(object? value)
    {
        Value = value;
        Text = value?.ToString();
    }

    /// <summary>Java <c>getText()</c>.</summary>
    public string? getText() => Text;

    /// <summary>Java <c>setText(String)</c>: sets the text and parses a date value.</summary>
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

    /// <summary>Java <c>setEnabled</c>: setReadonly(!enabled).</summary>
    public void setEnabled(bool enabled) => readOnly = !enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => ! readOnly;

    /// <summary>Java ZK <c>setReadonly(boolean)</c>.</summary>
    public void setReadonly(bool readOnly) => this.readOnly = readOnly;

    /// <summary>Java ZK <c>isReadonly()</c>.</summary>
    public bool isReadonly() => readOnly;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void set_oldValue() => m_oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool hasChanged()
    {
        if (Value is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(Value);
        }

        return m_oldValue is not null;
    }

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>; used by the payment-select PayDate editor).</summary>
    public string? Width { get; private set; }

    /// <summary>The tooltip (Java ZK <c>getTooltiptext()</c>/<c>setTooltiptext(String)</c> inherited from
    /// HtmlBasedComponent; the stand-in keeps it as a property).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Java ZK <c>setTooltiptext(String)</c>: records the tooltip (the ZK client render is not ported).</summary>
    public void setTooltiptext(string? tooltiptext) => Tooltiptext = tooltiptext;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>The registered ZK event listeners by event name (Java ZK <c>addEventListener</c>).</summary>
    private readonly Dictionary<string, List<object?>> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: records the listener under the event name (the ZK
    /// client dispatch is not ported).</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is null || listener is null)
        {
            return;
        }

        if (!eventListeners.TryGetValue(evt, out var list))
        {
            list = [];
            eventListeners[evt] = list;
        }

        list.Add(listener);
    }
}
