namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.NumberBox</c> (500 J, partial): the numeric editor state (integral, format, value/text,
/// enabled/readonly, calculator, old value). The ZK Decimalbox/Popup children and the event plumbing are not ported yet.</summary>
public class NumberBox
{
    private object? oldValue;

    /// <summary>integral (Java isIntegral/setIntegral).</summary>
    public bool integral { get; private set; }

    /// <summary>The format (Java setFormat).</summary>
    public string? Format { get; private set; }

    /// <summary>The value (Java getValue/setValue).</summary>
    public object? Value { get; private set; }

    /// <summary>The text (Java getText).</summary>
    public string? Text { get; private set; }

    /// <summary>Enabled (Java isEnabled/setEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>readonly (Java isReadonly).</summary>
    public bool readOnly { get; private set; }

    /// <summary>Calculator enabled (Java isCalculatorEnabled/setCalculatorEnabled).</summary>
    public bool calculatorEnabled { get; private set; }

    /// <summary>Java <c>NumberBox(boolean integral)</c>.</summary>
    public NumberBox(bool integral) => this.integral = integral;

    /// <summary>Java <c>setFormat(NumberFormat)</c>.</summary>
    public void SetFormat(string? format) => Format = format;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? value)
    {
        Value = value;
        Text = value?.ToString();
    }

    /// <summary>Java <c>setValue(String)</c>.</summary>
    public void setValue(string value)
    {
        Text = value;
        Value = value;
    }

    /// <summary>Java <c>getValue</c> (BigDecimal -> decimal?).</summary>
    public decimal? getValue() => Value switch
    {
        null => null,
        decimal d => d,
        int i => i,
        long l => l,
        _ => decimal.TryParse(Value.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null,
    };

    /// <summary>Java <c>getText</c>.</summary>
    public string? getText() => Text;

    /// <summary>Java <c>isIntegral</c>.</summary>
    public bool isIntegral() => integral;

    /// <summary>Java <c>setIntegral</c>.</summary>
    public void setIntegral(bool integral) => this.integral = integral;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>isReadonly</c>.</summary>
    public bool isReadonly() => readOnly;

    /// <summary>Java <c>setCalculatorEnabled</c>.</summary>
    public void setCalculatorEnabled(bool enabled) => calculatorEnabled = enabled;

    /// <summary>Java <c>isCalculatorEnabled</c>.</summary>
    public bool isCalculatorEnabled() => calculatorEnabled;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void set_oldValue() => oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? get_oldValue() => oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool hasChanged() => !Equals(oldValue, Value);
}
