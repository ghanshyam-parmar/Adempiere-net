namespace Adempiere.Spin.Util.Support;

/// <summary>
/// Contract for a listener of application-support registration events.
/// Port of <c>org.spin.util.support.AppRegistrationEventListener</c> (32 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: Java interface method <c>registerEvent</c> →
/// <see cref="RegisterEvent"/>; the event argument is the ported <see cref="AppRegistrationEvent"/>.</para>
/// </remarks>
public interface AppRegistrationEventListener
{
    /// <summary>
    /// Fire event.
    /// </summary>
    /// <param name="ev">Application registration event.</param>
    void RegisterEvent(AppRegistrationEvent ev);
}
