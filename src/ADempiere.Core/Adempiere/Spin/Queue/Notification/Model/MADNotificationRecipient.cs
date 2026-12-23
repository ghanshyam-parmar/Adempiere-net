using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Adempiere.Spin.Queue.Notification.Model;

/// <summary>
/// Notification recipient model: one addressee of a notification queue record.
/// Port of <c>org.spin.queue.notification.model.MADNotificationRecipient</c> (62 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>serialVersionUID</c> has no C# counterpart and is omitted; generated base class
/// <c>X_AD_NotificationRecipient</c> → <see cref="X_AD_NotificationRecipient"/>.</item>
/// <item><b>Parent link</b>: Java's generated <c>setAD_NotificationQueue_ID</c> uses <c>set_ValueNoCheck</c>; the
/// generated C# class exposes <c>AD_NotificationQueue_ID</c> as read-only, so the same no-check assignment goes through
/// the public <see cref="Compiere.Model.PO.Set_ValueOfColumn"/> helper on this instance.</item>
/// <item><b>Y/N flag</b>: Java's <c>isProcessed()</c> (the generated boolean accessor over the Y/N <c>Processed</c>
/// column) is rendered as <c>"Y".Equals(Processed)</c>, the port's convention for boolean accessors over Y/N string
/// columns.</item>
/// </list>
/// </remarks>
public class MADNotificationRecipient : X_AD_NotificationRecipient
{
    /// <summary>Loads an existing recipient record by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="notificationRecipientId">Notification recipient id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADNotificationRecipient(IDictionary<string, object?> ctx, int notificationRecipientId, string? trxName)
        : base(ctx, notificationRecipientId, trxName)
    {
    }

    /// <summary>Creates a recipient record from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Reader positioned on the record.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADNotificationRecipient(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Creates a recipient record for a notification queue record.</summary>
    /// <param name="queue">Parent notification queue.</param>
    public MADNotificationRecipient(MADNotificationQueue queue)
        : base(queue.GetCtx(), 0, queue.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_NotificationQueue_ID, queue.AD_NotificationQueue_ID);
        AD_Org_ID = queue.GetAD_Org_ID();
        MessageType = queue.MessageType;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MADNotificationRecipient [getAccountName()=" + AccountName + ", getAD_NotificationQueue_ID()="
            + AD_NotificationQueue_ID + ", getAD_NotificationRecipient_ID()="
            + AD_NotificationRecipient_ID + ", getErrorMsg()=" + ErrorMsg + ", isProcessed()="
            + "Y".Equals(Processed) + "]";
    }
}
