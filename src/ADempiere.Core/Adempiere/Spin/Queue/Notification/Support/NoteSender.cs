using Adempiere.Exceptions;
using Adempiere.Spin.Queue.Model;
using Adempiere.Spin.Queue.Notification.Model;
using Adempiere.Spin.Queue.Notification.Support;
using Compiere.Model;
using Compiere.Model.Support;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Notification.Support;

/// <summary>
/// Implementation of the notes sender for backward compatibility (notification queue → AD_Note).
/// Port of <c>org.spin.queue.notification.support.NoteSender</c> (113 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>Env.NL</c> → <see cref="global::Compiere.Util.Env.NL"/>; <c>Util.isEmpty</c> →
/// <c>global::Compiere.Util.Util.IsEmpty</c>; the Java lambda over the recipients becomes a <c>foreach</c> loop;
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</para>
/// <para><b>Documented gaps</b>: Java's <c>PO.getAttachment()</c> / <c>PO.createAttachment()</c> are not ported, so the
/// source attachment is resolved with <see cref="MAttachment.Get"/> for the notification's own table/record, and the
/// target is the ported <see cref="MAttachment"/> created for the saved note. <c>MNote.setTextMsg</c> and
/// <c>MNote.setDescription</c> are not exposed as methods by the ported <see cref="MNote"/>, so the same columns are
/// written through the public value-layer helper.</para>
/// </remarks>
public class NoteSender : INotification
{
    /// <summary>Registration id (Java <c>registrationId</c>).</summary>
    private int registrationId;

    /// <summary>Logger (Java static <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(NoteSender));

    /// <summary>Gets the application registration id (Java <c>getAppRegistrationId</c>).</summary>
    /// <returns>registration id.</returns>
    public int GetAppRegistrationId() => registrationId;

    /// <summary>Sets the application registration id (Java <c>setAppRegistrationId</c>).</summary>
    /// <param name="registrationId">registration id.</param>
    public void SetAppRegistrationId(int registrationId)
    {
        this.registrationId = registrationId;
        Log.Fine("set Registration: " + registrationId);
    }

    /// <summary>Tests the connection (Java <c>testConnection</c>).</summary>
    /// <returns>"Ok".</returns>
    public string? TestConnection()
    {
        Log.Fine("Test connection");
        return "Ok";
    }

    /// <summary>Sends the notification to every recipient as an AD_Note (Java <c>sendNotification</c>).</summary>
    /// <param name="notification">notification queue entry.</param>
    public void SendNotification(MADNotificationQueue notification)
    {
        var errorMessage = new System.Text.StringBuilder();
        foreach (var recipient in notification.GetRecipients())
        {
            try
            {
                var note = new MNote(notification.GetCtx(), 0, notification.Get_TrxName());
                if (recipient.AD_User_ID > 0)
                {
                    note.Set_ValueOfColumn("AD_User_ID", recipient.AD_User_ID);
                }

                var queue = new MADQueue(notification.GetCtx(), notification.AD_Queue_ID, notification.Get_TrxName());
                if (queue.AD_Table_ID > 0)
                {
                    note.SetRecord(queue.AD_Table_ID, queue.Record_ID);
                }

                //	Description
                if (!global::Compiere.Util.Util.IsEmpty(notification.Description))
                {
                    note.Set_ValueOfColumn("Description", notification.Description);
                }

                //	Text
                if (!global::Compiere.Util.Util.IsEmpty(notification.Text))
                {
                    note.Set_ValueOfColumn("TextMsg", notification.Text);
                }

                /* TODO - Hardcoded message=notes */
                note.SetAD_Message_ID(52244);
                //
                note.SaveEx();
                //	Attachment (Java PO.getAttachment()/createAttachment() are not ported; see the type remarks)
                var attachment = MAttachment.Get(notification.GetCtx(),
                    notification.Get_Table_ID(), notification.GetID());
                if (attachment is not null && attachment.GetID() > 0)
                {
                    var noteAttachment = new MAttachment(note.GetCtx(), note.Get_Table_ID(), note.GetID(),
                        note.Get_TrxName());
                    foreach (var entry in attachment.GetEntries())
                    {
                        noteAttachment.AddEntry(entry);
                    }

                    var textMessage = attachment.GetTextMsg();
                    if (textMessage is not null)
                    {
                        noteAttachment.AddTextMsg(textMessage);
                    }

                    noteAttachment.SaveEx(note.Get_TrxName());
                }

                recipient.Processed = "Y";
                recipient.SaveEx();
                Log.Fine("Note sent: " + note.ToString());
            }
            catch (Exception e)
            {
                Log.Severe(e.Message);
                recipient.ErrorMsg = e.Message;
                recipient.SaveEx();
                if (errorMessage.Length > 0)
                {
                    errorMessage.Append(global::Compiere.Util.Env.NL);
                }

                errorMessage.Append("Error: Sending to: " + recipient.AccountName + ": " + e.Message);
            }
        }

        if (errorMessage.Length > 0)
        {
            throw new AdempiereException(errorMessage.ToString());
        }
    }
}
