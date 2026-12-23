using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Queue.Notification.Model;
using Adempiere.Spin.Queue.Notification.Support;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Support;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Notification.Support;

/// <summary>
/// Implementation of the e-mail sender for backward compatibility (notification queue → e-mail).
/// Port of <c>org.spin.queue.notification.support.EMailSender</c> (175 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Arrays.asList</c> → <c>foreach</c>;
/// <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>Env.NL</c> →
/// <see cref="global::Compiere.Util.Env.NL"/>; <c>Util.isEmpty</c> →
/// <c>global::Compiere.Util.Util.IsEmpty</c>; the Java lambda over the recipients becomes a <c>foreach</c> loop.</para>
/// <para><b>Documented gap</b>: Java's <c>notification.getAttachment()</c> (<c>PO.getAttachment()</c>) is not ported,
/// so the attachment is resolved through the ported <see cref="MAttachment.Get"/> for the notification's own table and
/// record — the same rows Java's helper returns.</para>
/// <para><b>Documented gap</b>: <c>EMail.addAttachment(entry.getFile())</c> relies on the temporary file extraction of
/// the ported <see cref="MAttachmentEntry.GetFile()"/>; when the entry has no extractable file the bytes are attached
/// through <c>EMail.AddAttachment(byte[], string?, string?)</c> instead.</para>
/// </remarks>
public class EMailSender : INotification
{
    /// <summary>Registration id (Java <c>registrationId</c>).</summary>
    private int registrationId;

    /// <summary>Logger (Java static <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(EMailSender));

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

    /// <summary>Sends the notification to every recipient by e-mail (Java <c>sendNotification</c>).</summary>
    /// <param name="notification">notification queue entry.</param>
    public void SendNotification(MADNotificationQueue notification)
    {
        var errorMessage = new System.Text.StringBuilder();
        foreach (var recipient in notification.GetRecipients())
        {
            var eMailConfigurationId = 0;
            string? eMailUser = null;
            string? eMailPassword = null;

            var notificationUser = new MUser(notification.GetCtx(), notification.CreatedBy, notification.Get_TrxName());
            var recipientErrorMessage = new System.Text.StringBuilder();
            var client = MClient.Get(notification.GetCtx(), notification.AD_Client_ID);
            eMailConfigurationId = notificationUser.AD_EMailConfig_ID;
            eMailUser = notificationUser.EMailUser;
            eMailPassword = notificationUser.EMailUserPW;

            if (eMailConfigurationId <= 0
                || global::Compiere.Util.Util.IsEmpty(eMailUser)
                || global::Compiere.Util.Util.IsEmpty(eMailPassword))
            {
                if (notification.AD_Org_ID > 0)
                {
                    var organization = MOrg.Get(notification.GetCtx(), notification.AD_Org_ID);
                    var organizationInformation = organization?.GetInfo();
                    if (organizationInformation is not null && organizationInformation.GetID() > 0)
                    {
                        eMailConfigurationId = organizationInformation.AD_EMailConfig_ID;
                        eMailUser = organizationInformation.EMail;
                        eMailPassword = organizationInformation.RequestUserPW;
                    }
                }
            }

            if (eMailConfigurationId <= 0
                || global::Compiere.Util.Util.IsEmpty(eMailUser)
                || global::Compiere.Util.Util.IsEmpty(eMailPassword))
            {
                eMailUser = client.RequestEMail;
                eMailPassword = client.RequestUserPW;
                eMailConfigurationId = client.AD_EMailConfig_ID;
            }

            if (eMailConfigurationId <= 0
                || global::Compiere.Util.Util.IsEmpty(eMailUser)
                || global::Compiere.Util.Util.IsEmpty(eMailPassword))
            {
                Log.Warning("@AD_EMailConfig_ID@ @NotFound@");
                if (errorMessage.Length > 0)
                {
                    errorMessage.Append(global::Compiere.Util.Env.NL);
                }

                errorMessage.Append("@AD_EMailConfig_ID@ @NotFound@");
            }
            else
            {
                //	Create instance
                var email = new EMail(client, eMailConfigurationId, eMailUser, recipient.AccountName,
                    notification.Description, notification.Text, false);
                if (!email.IsValid() && !email.IsValid(true))
                {
                    Log.Warning("NOT VALID - " + email.ToString());
                    if (recipientErrorMessage.Length > 0)
                    {
                        recipientErrorMessage.Append(global::Compiere.Util.Env.NL);
                    }

                    recipientErrorMessage.Append("NOT VALID - " + email.ToString());
                    recipient.IsActive = "N";
                }
                else
                {
                    var eMailConfig = MEMailConfig.Get(notification.GetCtx(), eMailConfigurationId);
                    if (eMailConfig is not null && eMailConfig.IsSmtpAuthorization == "Y")
                    {
                        email.CreateAuthenticator(eMailUser, eMailPassword);
                    }

                    //	Subject
                    email.SetSubject(notification.Description);
                    email.SetMessageHTML(notification.Text);
                    //	Attachment (Java PO.getAttachment() is not ported; see the type remarks)
                    var attachment = MAttachment.Get(notification.GetCtx(),
                        notification.Get_Table_ID(), notification.GetID());
                    if (attachment is not null && attachment.GetID() > 0)
                    {
                        foreach (var entry in attachment.GetEntries())
                        {
                            var file = entry.GetFile();
                            if (file is not null)
                            {
                                email.AddAttachment(file);
                            }
                            else
                            {
                                email.AddAttachment(entry.GetData(), entry.GetContentType(), entry.GetName());
                            }
                        }
                    }

                    var isSent = EMail.SENT_OK == email.Send();
                    if (isSent)
                    {
                        Log.Fine("EMail Sent: " + recipient.AccountName);
                        recipient.Processed = "Y";
                    }
                    else
                    {
                        recipient.IsActive = "N";
                        if (recipientErrorMessage.Length > 0)
                        {
                            recipientErrorMessage.Append(global::Compiere.Util.Env.NL);
                        }

                        recipientErrorMessage.Append("Error: Sending to: " + recipient.AccountName);
                    }

                    //	Backward compatibility
                    if (recipient.AD_User_ID > 0)
                    {
                        var userMail = new X_AD_UserMail(notification.GetCtx(), 0, notification.Get_TrxName());
                        userMail.Set_ValueOfColumn("AD_Org_ID", notification.AD_Org_ID);
                        userMail.Set_ValueOfColumn("AD_User_ID", recipient.AD_User_ID);
                        userMail.Subject = email.GetSubject();
                        userMail.MailText = email.GetMessageCRLF();
                        if (email.IsSentOK())
                        {
                            userMail.Set_ValueOfColumn("MessageID", email.GetMessageID());
                        }
                        else
                        {
                            userMail.Set_ValueOfColumn("MessageID", email.GetSentMsg());
                            userMail.Set_ValueOfColumn("IsDelivered", "N");
                        }

                        userMail.SaveEx();
                    }
                }

                if (recipientErrorMessage.Length > 0)
                {
                    errorMessage.Append(recipientErrorMessage);
                    recipient.ErrorMsg = recipientErrorMessage.ToString();
                }

                if (recipient.Is_Changed())
                {
                    recipient.SaveEx();
                }
            }
        }
    }
}
