using System.Globalization;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.zkoss.zul.Decimalbox</c> stand-in as used by the ported zkwebui classes: the numeric input of a
/// <see cref="NumberBox"/> (width, format, style, scale/value, readonly/enabled, listeners, focus, id). The ZK widget
/// rendering is not ported; the state is kept for the forms and the calculator popup.
/// </summary>
public class Decimalbox
{
    /// <summary>Java <c>Decimalbox.AUTO</c> scale: the scale follows the number of fraction digits.</summary>
    public const int AUTO = -1;

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Format pattern (Java ZK <c>getFormat()</c>/<c>setFormat(String)</c>).</summary>
    public string? Format { get; private set; }

    /// <summary>Java ZK <c>setFormat(String)</c>.</summary>
    public void setFormat(string? format) => Format = format;

    /// <summary>Java ZK <c>getFormat()</c>.</summary>
    public string? getFormat() => Format;

    /// <summary>Style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>The scale (Java ZK <c>getScale()</c>/<c>setScale(int)</c>): 0 for integral, <see cref="AUTO"/> otherwise.
    /// </summary>
    public int Scale { get; private set; } = AUTO;

    /// <summary>Java ZK <c>setScale(int)</c>.</summary>
    public void setScale(int scale) => Scale = scale;

    /// <summary>Java ZK <c>getScale()</c>.</summary>
    public int getScale() => Scale;

    /// <summary>The value (Java ZK <c>getValue()</c>/<c>setValue(Object)</c>): null or a decimal.</summary>
    public decimal? Value { get; private set; }

    /// <summary>
    /// Java ZK <c>setValue(Object)</c>: null clears the value; a numeric value is stored as a decimal (a string is
    /// parsed with the invariant culture).
    /// </summary>
    public void setValue(object? value)
    {
        if (value is null)
        {
            Value = null;
        }
        else if (value is decimal d)
        {
            Value = d;
        }
        else if (value is double db)
        {
            Value = (decimal)db;
        }
        else if (value is float f)
        {
            Value = (decimal)f;
        }
        else if (value is int i)
        {
            Value = i;
        }
        else if (value is long l)
        {
            Value = l;
        }
        else
        {
            Value = decimal.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }
    }

    /// <summary>Java ZK <c>getValue()</c>: the value as a decimal, or null.</summary>
    public decimal? getValue() => Value;

    /// <summary>Read-only (Java ZK <c>isReadonly()</c>/<c>setReadonly(boolean)</c>).</summary>
    public bool ReadOnly { get; private set; }

    /// <summary>Java ZK <c>setReadonly(boolean)</c>.</summary>
    public void setReadonly(bool readOnly) => ReadOnly = readOnly;

    /// <summary>Java ZK <c>isReadonly()</c>.</summary>
    public bool isReadonly() => ReadOnly;

    /// <summary>Focus flag (Java ZK <c>focus()</c>).</summary>
    public bool InFocus { get; private set; }

    /// <summary>Java ZK <c>focus()</c>: marks the decimal box focused.</summary>
    public void focus() => InFocus = true;

    /// <summary>Java ZK <c>setFocus(boolean)</c>.</summary>
    public void setFocus(bool focus) => InFocus = focus;

    /// <summary>The component id (Java ZK <c>setId</c>/<c>getId</c>).</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id ??= "decimal_" + Guid.NewGuid().ToString("N");

    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: records the listener under the event name (the
    /// ZK client dispatch is not ported).</summary>
    public bool addEventListener(string? evtnm, object? listener)
    {
        if (evtnm is null || listener is null)
        {
            return false;
        }

        eventListeners[evtnm] = listener;
        return true;
    }

    /// <summary>The registered event listeners by event name (port-only accessor).</summary>
    public Dictionary<string, object?> EventListeners => eventListeners;
}
