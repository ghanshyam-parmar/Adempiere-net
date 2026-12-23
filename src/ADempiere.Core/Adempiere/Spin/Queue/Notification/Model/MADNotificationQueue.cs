using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Queue.Model;
using Compiere.Model;

namespace Adempiere.Spin.Queue.Notification.Model;

/// <summary>
/// Notification queue model: the notification record of a queue entry together with its recipients and response updates.
/// Port of <c>org.spin.queue.notification.model.MADNotificationQueue</c> (106 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>java.util.List</c> → <see cref="List{T}"/>; <c>serialVersionUID</c> has no C# counterpart and is omitted.</item>
/// <item>Generated base class <c>X_AD_NotificationQueue</c> → <see cref="X_AD_NotificationQueue"/>;
/// <c>org.spin.queue.model.MADQueue</c> → the already ported <see cref="MADQueue"/>.</item>
/// <item><c>Query.list()</c> has no target-type inference in C#, so the element type is stated
/// (<c>List&lt;T&gt;()</c>); the query itself is built exactly as in Java.</item>
/// <item><c>getAD_NotificationQueue_ID()</c> → the generated read-only property
/// <see cref="X_AD_NotificationQueue.AD_NotificationQueue_ID"/>.</item>
/// </list>
/// </remarks>
public class MADNotificationQueue : X_AD_NotificationQueue
{
    /// <summary>Loads an existing notification queue record by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="notificationQueueId">Notification queue id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADNotificationQueue(IDictionary<string, object?> ctx, int notificationQueueId, string? trxName)
        : base(ctx, notificationQueueId, trxName)
    {
    }

    /// <summary>Creates a notification queue record from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Reader positioned on the record.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADNotificationQueue(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Creates a notification queue record based on a queue record.</summary>
    /// <param name="queue">Parent queue record.</param>
    public MADNotificationQueue(MADQueue queue)
        : base(queue.GetCtx(), 0, queue.Get_TrxName())
    {
        AD_Queue_ID = queue.AD_Queue_ID;
        AD_Org_ID = queue.GetAD_Org_ID();
    }

    /// <summary>Gets the recipients of the notification.</summary>
    /// <returns>The active recipients of this notification.</returns>
    public List<MADNotificationRecipient> GetRecipients()
    {
        return new Query(GetCtx(), I_AD_NotificationRecipient.Table_Name,
                I_AD_NotificationRecipient.COLUMNNAME_AD_NotificationQueue_ID + " = ?", Get_TrxName())
            .SetParameters(AD_NotificationQueue_ID)
            .SetOnlyActiveRecords(true)
            .List<MADNotificationRecipient>();
    }

    /// <summary>Gets the updates of the notification.</summary>
    /// <returns>The active response updates of this notification.</returns>
    public List<MADNotificationUpdates> GetUpdates()
    {
        return new Query(GetCtx(), I_AD_NotificationUpdates.Table_Name,
                I_AD_NotificationUpdates.COLUMNNAME_AD_NotificationQueue_ID + " = ?", Get_TrxName())
            .SetParameters(AD_NotificationQueue_ID)
            .SetOnlyActiveRecords(true)
            .List<MADNotificationUpdates>();
    }

    /// <summary>Gets the notifications of a queue record.</summary>
    /// <param name="context">Context.</param>
    /// <param name="queueId">Queue id.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>The notification records of the queue.</returns>
    public static List<MADNotificationQueue> GetNotificationsFromQueue(
        IDictionary<string, object?> context,
        int queueId,
        string? transactionName)
    {
        return new Query(context, Table_Name, COLUMNNAME_AD_Queue_ID + " = ?", transactionName)
            .SetParameters(queueId)
            .List<MADNotificationQueue>();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MADNotificationQueue [getAD_AppRegistration_ID()=" + AD_AppRegistration_ID
            + ", getAD_AppSupport_ID()=" + AD_AppSupport_ID + ", getAD_NotificationQueue_ID()="
            + AD_NotificationQueue_ID + ", getAD_Queue_ID()=" + AD_Queue_ID + ", getApplicationType()="
            + ApplicationType + ", getDescription()=" + Description + "]";
    }
}
