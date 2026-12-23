using Adempiere.Apps;
using Adempiere.Spin.Queue.Notification.Model;

namespace Adempiere.Spin.Queue.Notification.Support;

/// <summary>
/// Contract for a notification sender (one per transport).
/// Port of <c>org.spin.queue.notification.support.INotification</c> (33 Java lines).
/// </summary>
/// <remarks>
/// Java extends <c>org.spin.util.support.IAppSupport</c>, which is already ported as
/// <see cref="Adempiere.Apps.IAppSupport"/>; the inherited members (<c>testConnection</c>,
/// <c>getAppRegistrationId</c>, <c>setAppRegistrationId</c>) stay on that interface.
/// </remarks>
public interface INotification : IAppSupport
{
    /// <summary>Sends the notification from a queue record.</summary>
    /// <param name="queue">Notification queue to send.</param>
    void SendNotification(MADNotificationQueue queue);
}
