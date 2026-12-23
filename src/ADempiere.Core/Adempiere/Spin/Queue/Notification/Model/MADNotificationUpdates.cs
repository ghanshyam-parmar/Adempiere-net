using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Queue.Notification.Util;

namespace Adempiere.Spin.Queue.Notification.Model;

/// <summary>
/// Notification update model: a response received for a notification, which triggers the configured update handler
/// after being saved.
/// Port of <c>org.spin.queue.notification.model.MADNotificationUpdates</c> (70 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>serialVersionUID</c> has no C# counterpart and is omitted; generated base class
/// <c>X_AD_NotificationUpdates</c> → <see cref="X_AD_NotificationUpdates"/>.</item>
/// <item>Java's <c>afterSave(boolean, boolean)</c> hook → the port's
/// <see cref="Compiere.Model.PO.AfterSave(bool, bool)"/>; the <c>UpdateHandlerUtil</c> call on a successful new record
/// is kept unchanged.</item>
/// <item><c>UpdateHandlerUtil.getInstance()</c> → <see cref="UpdateHandlerUtil.GetInstance"/>.</item>
/// </list>
/// </remarks>
public class MADNotificationUpdates : X_AD_NotificationUpdates
{
    /// <summary>Loads an existing notification update record by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="notificationUpdatesId">Notification update id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADNotificationUpdates(IDictionary<string, object?> ctx, int notificationUpdatesId, string? trxName)
        : base(ctx, notificationUpdatesId, trxName)
    {
    }

    /// <summary>Creates a notification update record from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Reader positioned on the record.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADNotificationUpdates(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Creates a notification update record for a notification queue record.</summary>
    /// <param name="queue">Parent notification queue.</param>
    public MADNotificationUpdates(MADNotificationQueue queue)
        : base(queue.GetCtx(), 0, queue.Get_TrxName())
    {
        AD_NotificationQueue_ID = queue.AD_NotificationQueue_ID;
        AD_Org_ID = queue.GetAD_Org_ID();
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            UpdateHandlerUtil.GetInstance().RunHandler(this);
        }

        return base.AfterSave(newRecord, success);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MADNotificationUpdates [getAccountName()=" + AccountName + ", getAD_NotificationQueue_ID()="
            + AD_NotificationQueue_ID + ", getAD_NotificationRecipient_ID()="
            + AD_NotificationRecipient_ID + ", getNotificationResponseCode()=" + NotificationResponseCode
            + "]";
    }
}
