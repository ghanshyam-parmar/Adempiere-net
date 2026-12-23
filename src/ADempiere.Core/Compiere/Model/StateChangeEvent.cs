namespace Compiere.Model;

/// <summary>
/// State change event carrying the event type of a persistent object state change.
/// Port of <c>org.compiere.model.StateChangeEvent</c> (48 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java extends <c>java.util.EventObject</c>; the port derives from <see cref="EventArgs"/> (the same substitution the
/// ported grid classes use) and keeps the source object on <see cref="Source"/>.
/// </para>
/// <para><c>serialVersionUID</c> is omitted (no Java serialization). The six event-type constants keep the Java values.</para>
/// </remarks>
public class StateChangeEvent : EventArgs
{
    /// <summary>Event type: refresh all data.</summary>
    public const int DATA_REFRESH_ALL = 0;

    /// <summary>Event type: refresh data.</summary>
    public const int DATA_REFRESH = 1;

    /// <summary>Event type: new record.</summary>
    public const int DATA_NEW = 2;

    /// <summary>Event type: record deleted.</summary>
    public const int DATA_DELETE = 3;

    /// <summary>Event type: record saved.</summary>
    public const int DATA_SAVE = 4;

    /// <summary>Event type: ignore.</summary>
    public const int DATA_IGNORE = 5;

    /// <summary>Creates the event.</summary>
    /// <param name="source">Source object (Java <c>EventObject.getSource()</c>).</param>
    /// <param name="eventType">One of the <c>DATA_*</c> constants.</param>
    public StateChangeEvent(object? source, int eventType)
    {
        Source = source;
        EventType = eventType;
    }

    /// <summary>Source object (Java <c>getSource()</c>).</summary>
    public object? Source { get; }

    /// <summary>Event type (Java <c>eventType</c>; no getter in the Java class).</summary>
    public int EventType { get; }
}
