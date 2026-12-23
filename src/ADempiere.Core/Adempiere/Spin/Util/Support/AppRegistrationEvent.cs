using Adempiere.Apps;

namespace Adempiere.Spin.Util.Support;

/// <summary>
/// Event fired by an application-support implementation.
/// Port of <c>org.spin.util.support.AppRegistrationEvent</c> (52 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: Java extends <c>java.util.EventObject</c>; the port extends
/// <see cref="EventArgs"/> and exposes the source through the <see cref="Source"/> property, exactly as the ported
/// <see cref="Compiere.Model.DataStatusEvent"/> documents for the same base class. <c>serialVersionUID</c> has no C#
/// counterpart and is omitted; the Java static <c>READ_DATA</c> constant becomes a <see langword="public"/>
/// <see langword="const"/>; <c>getEventType()</c> → <see cref="GetEventType"/>.</para>
/// <para>The constructor's <c>IAppSupport</c> source is the ported <see cref="IAppSupport"/> (Java package
/// <c>org.spin.util.support</c>, ported under <c>Adempiere.Apps</c>).</para>
/// </remarks>
public class AppRegistrationEvent : EventArgs
{
    /// <summary>Read Data event.</summary>
    public const int READ_DATA = 1;

    /// <summary>Event Type.</summary>
    private int eventType;

    /// <summary>Creates an application-registration event.</summary>
    /// <param name="source">Application support that fired the event.</param>
    /// <param name="eventType">Event type.</param>
    public AppRegistrationEvent(IAppSupport source, int eventType)
    {
        Source = source;
        this.eventType = eventType;
    }

    /// <summary>The event source (Java's <c>EventObject.getSource()</c>).</summary>
    public IAppSupport Source { get; }

    /// <summary>
    /// Get Event Type.
    /// </summary>
    /// <returns>int</returns>
    public int GetEventType() => eventType;
}
