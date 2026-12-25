namespace org.adempiere.webui.@event;

public class ActionEvent
{
    /// <summary>The event source.</summary>
    protected object? source;

    private readonly string? propertyName;
    private readonly string? eventName;

    /// <summary>Creates the event.</summary>
    public ActionEvent(object? source, string? propertyName, string? eventName)
    {
        this.source = source;
        this.propertyName = propertyName;
        this.eventName = eventName;
    }

    /// <summary>The property name.</summary>
    public string? getPropertyName() => propertyName;

    /// <summary>The source.</summary>
    public object? getSource() => source;

    /// <summary>The event name.</summary>
    public string? getEventName() => eventName;
}

/// <summary>Port of <c>ActionListener</c> (30 J).</summary>
