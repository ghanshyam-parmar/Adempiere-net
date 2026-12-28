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
    public string? dateFormat { get; private set; }

    /// <summary>The date part (Java getDatebox).</summary>
    public Datebox? dateBox { get; set; }

    /// <summary>The time part (Java getTimebox).</summary>
    public object? timeBox { get; set; }

    /// <summary>Java <c>setValue(Date)</c>.</summary>
    public void setValue(object? date) => Value = date;

    /// <summary>Java <c>setText</c>.</summary>
    public void setText(string? text) => Text = text;

    /// <summary>Java <c>getText</c>.</summary>
    public string? getText() => Text;

    /// <summary>Java <c>getValue</c>.</summary>
    public object? getValue() => Value;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool readWrite) => Enabled = readWrite;

    /// <summary>Java <c>setDateFormat</c>.</summary>
    public void setDateFormat(string? dateFormat) => this.dateFormat = dateFormat;

    /// <summary>Java <c>getDatebox</c>.</summary>
    public Datebox? getDatebox() => dateBox;

    /// <summary>Java <c>getTimebox</c>.</summary>
    public object? getTimebox() => timeBox;

    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java <c>addEventListener(String evtnm, EventListener listener)</c>.</summary>
    public new bool addEventListener(string? evtnm, object? listener)
    {
        if (evtnm is null || listener is null)
        {
            return false;
        }

        eventListeners[evtnm] = listener;
        return true;
    }
}
