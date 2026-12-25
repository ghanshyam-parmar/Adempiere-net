namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.DatetimeBox</c> (149 J, partial): date+time value box.</summary>
public class DatetimeBox : Panel
{
    /// <summary>The value (Java getValue/setValue).</summary>
    public object? Value { get; set; }

    /// <summary>The text (Java getText/setText).</summary>
    public string? Text { get; set; }

    /// <summary>Enabled (Java isEnabled/setEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>The date format (Java setDateFormat).</summary>
    public string? DateFormat { get; private set; }

    /// <summary>The date part (Java getDatebox).</summary>
    public Datebox? DateBox { get; set; }

    /// <summary>The time part (Java getTimebox).</summary>
    public object? TimeBox { get; set; }

    /// <summary>Java <c>setValue(Date)</c>.</summary>
    public void SetValue(object? date) => Value = date;

    /// <summary>Java <c>setText</c>.</summary>
    public void SetText(string? text) => Text = text;

    /// <summary>Java <c>getText</c>.</summary>
    public string? GetText() => Text;

    /// <summary>Java <c>getValue</c>.</summary>
    public object? GetValue() => Value;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool readWrite) => Enabled = readWrite;

    /// <summary>Java <c>setDateFormat</c>.</summary>
    public void setDateFormat(string? dateFormat) => DateFormat = dateFormat;

    /// <summary>Java <c>getDatebox</c>.</summary>
    public Datebox? getDatebox() => DateBox;

    /// <summary>Java <c>getTimebox</c>.</summary>
    public object? getTimebox() => TimeBox;
}
