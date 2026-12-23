using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Resolves the queue type the ported background processors queue their notifications through.
/// </summary>
/// <remarks>
/// <para><b>Port-only helper.</b> Java obtains a notifier through
/// <c>QueueLoader.getInstance().getQueueManager(DefaultNotifier.QUEUETYPE_DefaultNotifier)</c>, which already knows its queue type. The ported
/// <see cref="DefaultNotifier"/> is constructed directly and refuses to queue without one (<c>@AD_QueueType_ID@</c> mandatory), so each
/// processor that queues a notification asks this helper for the <c>NTF</c> <c>AD_QueueType</c> row (dictionary row 50003,
/// <c>org.spin.queue.notification.DefaultNotifier</c>) and passes it with <c>WithQueueTypeId</c>.</para>
/// </remarks>
public static class NotificationQueue
{
    /// <summary>Queue type value of the default notifier (Java <c>DefaultNotifier.QUEUETYPE_DefaultNotifier</c>).</summary>
    public const string QUEUETYPE_DefaultNotifier = "NTF";

    /// <summary>The <c>AD_QueueType_ID</c> of the default notifier, or 0 when the dictionary has no such row.</summary>
    /// <param name="ctx">the context.</param>
    /// <returns>the queue type id.</returns>
    public static int GetDefaultQueueTypeId(IDictionary<string, object?> ctx)
    {
        var queueType = MADQueueType.GetByQueueType(ctx, QUEUETYPE_DefaultNotifier, null);
        if (queueType is null)
        {
            CLogger.GetCLogger(typeof(NotificationQueue))
                .Warning("AD_QueueType '" + QUEUETYPE_DefaultNotifier + "' not found - the notification is queued without a type");
            return 0;
        }

        return queueType.AD_QueueType_ID;
    }

    /// <summary>
    /// Creates a notifier bound to the context and the default queue type, ready for the processors' chains.
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <returns>the notifier.</returns>
    public static DefaultNotifier Create(IDictionary<string, object?> ctx)
    {
        var notifier = new DefaultNotifier().WithContext(ctx);
        var queueTypeId = GetDefaultQueueTypeId(ctx);
        return queueTypeId > 0 ? notifier.WithQueueTypeId(queueTypeId) : notifier;
    }
}
