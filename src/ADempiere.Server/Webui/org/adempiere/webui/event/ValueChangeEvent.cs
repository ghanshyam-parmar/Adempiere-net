namespace org.adempiere.webui.@event;

public class ValueChangeEvent
{
    /// <summary>The event source.</summary>
    protected object? source;

    private readonly string? propertyName;
    private readonly object? newValue;
    private readonly object? oldValue;

    /// <summary>Creates the event.</summary>
    public ValueChangeEvent(object? source, string? propertyName, object? newValue, object? oldValue)
    {
        this.source = source;
        this.propertyName = propertyName;
        this.newValue = newValue;
        this.oldValue = oldValue;
    }

    /// <summary>The new value.</summary>
    public object? getNewValue() => newValue;

    /// <summary>The old value.</summary>
    public object? getOldValue() => oldValue;

    /// <summary>The property name.</summary>
    public string? getPropertyName() => propertyName;

    /// <summary>The source.</summary>
    public object? getSource() => source;
}

/// <summary>Port of <c>ValueChangeListener</c> (30 J).</summary>
