using Adempiere.Spin.Queue.Notification.Model;

namespace Adempiere.Spin.Queue.Notification.Support;

/// <summary>
/// Contract for a notification response handler; it is called from the updates of a notification.
/// Port of <c>org.spin.queue.notification.support.IUpdateHandler</c> (32 Java lines).
/// </summary>
public interface IUpdateHandler
{
    /// <summary>Runs the handler after a notification update was received.</summary>
    /// <param name="update">Notification update.</param>
    void Run(MADNotificationUpdates update);
}
