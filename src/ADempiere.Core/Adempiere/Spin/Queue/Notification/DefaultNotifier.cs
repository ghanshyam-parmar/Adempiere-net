using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Support;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Notification;

/// <summary>
/// Notification queue manager: builds a notification queue record from the fluent message definition
/// (<c>withText</c>, <c>addRecipient</c>, <c>addAttachment</c>, …) and stores notifications plus their recipients
/// and attachments for the system queue.
/// Port of <c>org.spin.queue.notification.DefaultNotifier</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>ArrayList</c> → <see cref="List{T}"/>; <c>Stream/Optional</c> pipelines → <c>foreach</c>/<c>if</c>.</item>
/// <item><b>Missing base class</b>: <c>org.spin.queue.util.QueueManager</c> is not ported, and neither is the
/// <c>QueueLoader</c> registry it is obtained from. Following the convention used for
/// <c>FunctionalDocsForWindow</c>, this class repeats the base contract as plain public members —
/// <see cref="GetDescription"/>, <see cref="GetContext"/>, <see cref="GetTransactionName"/>,
/// <see cref="WithDescription"/>, <see cref="GetTableId"/>, <see cref="GetRecordId"/>,
/// <see cref="WithTransactionName"/>, <see cref="WithContext"/>, <see cref="WithOrganizationId"/>,
/// <see cref="GetEntity"/>, <see cref="GetQueueTypeId"/>, <see cref="WithQueueTypeId"/>,
/// <see cref="WithEntity(PO?)"/>, <see cref="WithEntity(int,int)"/>, <see cref="Clear"/> and
/// <see cref="AddToQueue"/> — so callers can still compose and queue a message. Re-derive it from
/// <c>QueueManager</c> and delete the duplicated members once that class (and <c>QueueLoader</c>) are ported.</item>
/// <item><b>Queue transport gap (precise)</b>: Java's <c>QueueLoader.getInstance().getQueueManager(QUEUETYPE_…)</c>
/// (an ActiveMQ-backed registry, <c>org.spin.queue.util.QueueLoader</c> plus <c>IConnectionProvider</c>
/// implementations) is <b>not</b> ported, and no messaging framework is invented here. Consequently (a) the class
/// cannot be discovered by queue type — construct it directly or wait for <c>QueueLoader</c>; and (b)
/// <c>process(int queueId)</c>, the protected <c>getNotifier(MADNotificationQueue)</c> and the private
/// <c>getRegistration(MADNotificationQueue)</c> are omitted, because they need
/// <c>org.spin.queue.notification.support.INotification</c> (the per-transport sender contract) and the
/// <c>AppSupportHandler</c> narrowing to it. They are the only members of the Java class that talk to the
/// transport. The queue-population side — <c>add(int queueId)</c> and both <c>addToQueueBasedOn…</c> helpers — is
/// ported in full.</item>
/// <item><b>Absent models</b>: <c>MADQueue</c>, <c>MADNotificationQueue</c> and <c>MADNotificationRecipient</c> are not
/// ported. The generated <see cref="X_AD_Queue"/>, <see cref="X_AD_NotificationQueue"/> and
/// <see cref="X_AD_NotificationRecipient"/> rows are used instead, with the same columns and the same
/// construct/assign/save sequence: <c>new MADQueue(ctx, id, trxName)</c> → <see cref="X_AD_Queue"/>;
/// <c>new MADNotificationQueue(queue)</c> → a new <see cref="X_AD_NotificationQueue"/> with
/// <c>AD_Queue_ID</c>/<c>AD_Org_ID</c> copied from the queue; <c>new MADNotificationRecipient(notification)</c> →
/// a new <see cref="X_AD_NotificationRecipient"/> with <c>AD_NotificationQueue_ID</c>/<c>AD_Org_ID</c>/
/// <c>MessageType</c> copied from the notification. Java's <c>notification.createAttachment()</c> (PO helper that is
/// not ported) is replaced by the equivalent <c>new MAttachment(ctx, AD_Table_ID, recordId, trxName)</c>
/// constructor. For the same reason <see cref="AddToQueue"/> returns <see cref="X_AD_Queue"/> where Java returns
/// <c>MADQueue</c>.</item>
/// <item><b>Null application type</b>: Java's <c>add(queueId)</c> calls <c>getApplicationType().equals(…)</c> after
/// warning that the type is missing, i.e. it throws a <c>NullReferenceException</c> for an unset application type.
/// The port compares with <c>string.Equals(a, b, StringComparison.Ordinal)</c>, which keeps the warning but continues
/// to the default branch instead of throwing; this is the only intentional behavioural relaxation in the class (a
/// queue record with no application type cannot be dispatched anyway).</item>
/// <item><b>Missing generated constants</b>: the domain generator does not emit reference-list constants (see the
/// <c>MWindow</c> remarks), so the Java constants are declared here with their Java values —
/// <c>MADQueueType.QUEUETYPE_SystemNotification</c> → <see cref="QUEUETYPE_DefaultNotifier"/> (<c>"NTF"</c>),
/// <c>MADAppSupport.APPLICATIONTYPE_*</c> → the <c>DefaultNotificationType_*</c> constants (<c>"NTE"</c>,
/// <c>"EMA"</c>, <c>"STW"</c>, <c>"SFA"</c>, <c>"SYT"</c>, <c>"SIG"</c>, <c>"SSK"</c>, <c>"SIN"</c>,
/// <c>"SSN"</c>, <c>"STG"</c>, <c>"SWH"</c>, <c>"SDC"</c>) and
/// <c>MADNotificationQueue.MESSAGETYPE_Standard</c>/<c>MADNotificationRecipient.MESSAGETYPE_Standard</c> →
/// <see cref="MESSAGETYPE_Standard"/> (<c>"STD"</c>).</item>
/// <item><b>Absent supporting classes</b>: <c>org.spin.queue.notification.util.Recipient</c> and
/// <c>org.spin.queue.notification.AttachmentStub</c> are not ported separately; the compiled
/// <see cref="Compiere.Util.Recipient"/> and <see cref="Compiere.Util.AttachmentStub"/> already carry exactly the
/// same fields and getters, so they are reused. <c>org.spin.model.MADAppSupport</c> is reused as
/// <see cref="Compiere.Model.MADAppSupport"/> (<c>getAll</c>, <c>getValue</c>, <c>getAD_AppSupport_ID</c> are the
/// members used here); <c>org.spin.model.MADUserSocialMedia</c> is reused as
/// <see cref="Compiere.Model.MADUserSocialMedia"/> (<c>getSocialMedias</c>).</item>
/// <item><c>Util.isEmpty</c> → <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified to obey the port's
/// naming rule); <c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>log.warning</c> →
/// <see cref="CLogger.Warning"/>, <c>logger.fine</c>/<c>logger.config</c>/<c>logger.severe</c> →
/// <see cref="CLogger.Fine"/>/<see cref="CLogger.Config"/>/<see cref="CLogger.Severe"/>.</item>
/// <item><b>Null-context behaviour</b>: Java passes the (possibly <see langword="null"/>) <c>Properties</c> object
/// straight into the models, which then fail. The port's models declare a non-nullable context, so the same
/// situation is expressed with the null-forgiving operator at those call boundaries (<c>GetContext()!</c>): the
/// runtime behaviour (an exception) is unchanged.</item>
/// <item><b>Test harness</b>: Java's <c>main(String[])</c> (a <c>startup</c>-based manual test) is not ported, per the
/// port's documented rule that test-harness <c>main()</c> methods calling <c>Adempiere.startup</c> are left out. The
/// <c>FlushSystemQueue</c> process it invokes and the <c>ProcessBuilder</c> DSL are not ported either.</item>
/// </list>
/// </remarks>
public class DefaultNotifier
{
    // ------------------------------------------------------------------------------------------------------------
    // Inlined state of the absent base class org.spin.queue.util.QueueManager.
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>Queue Type.</summary>
    private int queueTypeId;

    /// <summary>Description.</summary>
    private string? description;

    /// <summary>Table Id.</summary>
    private int tableId;

    /// <summary>Record Id.</summary>
    private int recordId;

    /// <summary>Organization.</summary>
    private int organizationId;

    /// <summary>Context.</summary>
    private IDictionary<string, object?>? context;

    /// <summary>Transaction Name.</summary>
    private string? transactionName;

    /// <summary>Persistence Object.</summary>
    private PO? entity;

    // ------------------------------------------------------------------------------------------------------------
    // DefaultNotifier state.
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>User reference.</summary>
    private int userId;

    /// <summary>Text.</summary>
    private string? text;

    /// <summary>Application Type.</summary>
    private string? applicationType;

    /// <summary>Application Support.</summary>
    private int applicationSupportId;

    /// <summary>Application Registration.</summary>
    private int applicationRegistrationId;

    /// <summary>Message Type.</summary>
    private string? messageType;

    /// <summary>Update Handler.</summary>
    private string? updateHandler;

    /// <summary>Recipients.</summary>
    private List<Recipient> recipients;

    /// <summary>Attachments.</summary>
    private List<AttachmentStub> attachments;

    /// <summary>Logger.</summary>
    protected CLogger log = CLogger.GetCLogger(typeof(DefaultNotifier));

    /// <summary>Logger of the (inlined) queue-manager base class.</summary>
    protected static readonly CLogger logger = CLogger.GetCLogger(typeof(DefaultNotifier));

    /// <summary>Default Notifier = NTF (<c>MADQueueType.QUEUETYPE_SystemNotification</c>).</summary>
    public const string QUEUETYPE_DefaultNotifier = "NTF";

    /// <summary>Email Service (<c>MADAppSupport.APPLICATIONTYPE_Notes</c>, value <c>"NTE"</c>).</summary>
    public const string DefaultNotificationType_Notes = "NTE";

    /// <summary>Internal Notes (<c>MADAppSupport.APPLICATIONTYPE_EMail</c>, value <c>"EMA"</c>).</summary>
    public const string DefaultNotificationType_EMail = "EMA";

    /// <summary>Twitter (<c>MADAppSupport.APPLICATIONTYPE_Twitter</c>, value <c>"STW"</c>).</summary>
    public const string DefaultNotificationType_Twitter = "STW";

    /// <summary>Facebook (<c>MADAppSupport.APPLICATIONTYPE_Facebook</c>, value <c>"SFA"</c>).</summary>
    public const string DefaultNotificationType_Facebook = "SFA";

    /// <summary>YouTube (<c>MADAppSupport.APPLICATIONTYPE_YouTube</c>, value <c>"SYT"</c>).</summary>
    public const string DefaultNotificationType_YouTube = "SYT";

    /// <summary>Instagram (<c>MADAppSupport.APPLICATIONTYPE_Instagram</c>, value <c>"SIG"</c>).</summary>
    public const string DefaultNotificationType_Instagram = "SIG";

    /// <summary>Skype (<c>MADAppSupport.APPLICATIONTYPE_Skype</c>, value <c>"SSK"</c>).</summary>
    public const string DefaultNotificationType_Skype = "SSK";

    /// <summary>LinkedIn (<c>MADAppSupport.APPLICATIONTYPE_LinkedIn</c>, value <c>"SIN"</c>).</summary>
    public const string DefaultNotificationType_LinkedIn = "SIN";

    /// <summary>SnapChat (<c>MADAppSupport.APPLICATIONTYPE_SnapChat</c>, value <c>"SSN"</c>).</summary>
    public const string DefaultNotificationType_SnapChat = "SSN";

    /// <summary>Telegram (<c>MADAppSupport.APPLICATIONTYPE_Telegram</c>, value <c>"STG"</c>).</summary>
    public const string DefaultNotificationType_Telegram = "STG";

    /// <summary>WhatsApp (<c>MADAppSupport.APPLICATIONTYPE_WhatsApp</c>, value <c>"SWH"</c>).</summary>
    public const string DefaultNotificationType_WhatsApp = "SWH";

    /// <summary>Discord (<c>MADAppSupport.APPLICATIONTYPE_Discord</c>, value <c>"SDC"</c>).</summary>
    public const string DefaultNotificationType_Discord = "SDC";

    /// <summary>User Defined.</summary>
    public const string DefaultNotificationType_UserDefined = "UDP";

    /// <summary>
    /// Message Type Standard (<c>MADNotificationQueue.MESSAGETYPE_Standard</c> and
    /// <c>MADNotificationRecipient.MESSAGETYPE_Standard</c>, both <c>"STD"</c>).
    /// </summary>
    private const string MESSAGETYPE_Standard = "STD";

    /// <summary>Creates a notifier with the same initial state as the Java constructor (which calls <c>clear()</c>).</summary>
    public DefaultNotifier()
    {
        recipients = [];
        attachments = [];
        Clear();
    }

    // ------------------------------------------------------------------------------------------------------------
    // Inlined base-class members (org.spin.queue.util.QueueManager).
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>The description.</summary>
    public string? GetDescription() => description;

    /// <summary>The context.</summary>
    public IDictionary<string, object?>? GetContext() => context;

    /// <summary>The transaction name.</summary>
    public string? GetTransactionName() => transactionName;

    /// <summary>Sets the description.</summary>
    /// <param name="description">Description to set.</param>
    public DefaultNotifier WithDescription(string? description)
    {
        this.description = description;
        return this;
    }

    /// <summary>The table id.</summary>
    public int GetTableId() => tableId;

    /// <summary>Sets the table id.</summary>
    /// <param name="tableId">Table id to set.</param>
    private DefaultNotifier WithTableId(int tableId)
    {
        this.tableId = tableId;
        return this;
    }

    /// <summary>The record id.</summary>
    public int GetRecordId() => recordId;

    /// <summary>Sets the record id.</summary>
    /// <param name="recordId">Record id to set.</param>
    private DefaultNotifier WithRecordId(int recordId)
    {
        this.recordId = recordId;
        return this;
    }

    /// <summary>Sets the transaction name.</summary>
    /// <param name="transactionName">Transaction name to set.</param>
    public DefaultNotifier WithTransactionName(string? transactionName)
    {
        this.transactionName = transactionName;
        return this;
    }

    /// <summary>Sets the context.</summary>
    /// <param name="context">Context to set.</param>
    public DefaultNotifier WithContext(IDictionary<string, object?>? context)
    {
        this.context = context;
        return this;
    }

    /// <summary>Sets the organization (only while no record id is set).</summary>
    /// <param name="organizationId">Organization id to set.</param>
    public DefaultNotifier WithOrganizationId(int organizationId)
    {
        if (GetRecordId() <= 0)
        {
            this.organizationId = organizationId;
        }

        return this;
    }

    /// <summary>The entity.</summary>
    public PO? GetEntity() => entity;

    /// <summary>The queue type id.</summary>
    public int GetQueueTypeId() => queueTypeId;

    /// <summary>Sets the queue type id.</summary>
    /// <param name="queueTypeId">Queue type id to set.</param>
    public DefaultNotifier WithQueueTypeId(int queueTypeId)
    {
        this.queueTypeId = queueTypeId;
        return this;
    }

    /// <summary>Sets the entity the queue record refers to.</summary>
    /// <param name="entity">Entity to set, or <see langword="null"/>.</param>
    public DefaultNotifier WithEntity(PO? entity)
    {
        this.entity = entity;
        if (entity is not null)
        {
            WithContext(entity.GetCtx())
                .WithTransactionName(entity.Get_TrxName())
                .WithOrganizationId(entity.GetAD_Org_ID())
                .WithTableId(entity.Get_Table_ID())
                .WithRecordId(entity.GetID());
        }
        else
        {
            logger.Config("Entity is null");
        }

        return this;
    }

    /// <summary>Sets the entity from a table id and record id.</summary>
    /// <param name="tableId">Table id.</param>
    /// <param name="recordId">Record id.</param>
    public DefaultNotifier WithEntity(int tableId, int recordId)
    {
        if (GetContext() is null || GetTransactionName() is null)
        {
            throw new AdempiereException("@NotFound@");
        }

        var tableEntity = MTable.Get(GetContext()!, tableId);
        return WithEntity(tableEntity?.GetPO(recordId, GetTransactionName()));
    }

    /// <summary>Clear Object.</summary>
    public DefaultNotifier Clear()
    {
        // super.clear(): the whole QueueManager state.
        queueTypeId = 0;
        description = null;
        tableId = 0;
        recordId = 0;
        organizationId = 0;
        context = null;
        transactionName = null;
        entity = null;
        // Local clear.
        ClearMessage();
        return this;
    }

    /// <summary>Add value to queue.</summary>
    /// <returns>The created queue record (Java <c>MADQueue</c>).</returns>
    public X_AD_Queue AddToQueue()
    {
        if (context is null)
        {
            throw new AdempiereException("Context is mandatory");
        }

        if (queueTypeId <= 0)
        {
            throw new AdempiereException("Queue Type is mandatory");
        }

        var queue = new X_AD_Queue(context, 0, transactionName);
        queue.AD_Org_ID = organizationId;
        queue.AD_QueueType_ID = queueTypeId;
        if (!Compiere.Util.Util.IsEmpty(GetDescription()))
        {
            queue.Description = GetDescription();
        }

        if (GetTableId() > 0)
        {
            queue.AD_Table_ID = GetTableId();
        }

        if (GetRecordId() > 0)
        {
            queue.Record_ID = GetRecordId();
        }

        // Save
        queue.SaveEx();
        // Call implementation for add to queue
        Add(queue.AD_Queue_ID);
        return queue;
    }

    // ------------------------------------------------------------------------------------------------------------
    // DefaultNotifier members.
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>Clear message.</summary>
    /// <returns>This instance.</returns>
    public DefaultNotifier ClearMessage()
    {
        userId = 0;
        text = null;
        applicationType = null;
        applicationSupportId = 0;
        applicationRegistrationId = 0;
        recipients = [];
        attachments = [];
        return this;
    }

    /// <summary>The user id.</summary>
    public int GetUserId() => userId;

    /// <summary>Sets the user id.</summary>
    /// <param name="userId">The user id to set.</param>
    public DefaultNotifier WithUserId(int userId)
    {
        this.userId = userId;
        return this;
    }

    /// <summary>The text.</summary>
    public string? GetText() => text;

    /// <summary>Sets the text.</summary>
    /// <param name="text">The text to set.</param>
    public DefaultNotifier WithText(string? text)
    {
        this.text = text;
        return this;
    }

    /// <summary>The application type.</summary>
    public string? GetApplicationType() => applicationType;

    /// <summary>Sets the application type.</summary>
    /// <param name="applicationType">The application type to set.</param>
    public DefaultNotifier WithApplicationType(string? applicationType)
    {
        this.applicationType = applicationType;
        return this;
    }

    /// <summary>Sets the message type.</summary>
    /// <param name="messageType">The message type to set.</param>
    public DefaultNotifier WithMessageType(string? messageType)
    {
        this.messageType = messageType;
        return this;
    }

    /// <summary>Message type used.</summary>
    public string? GetMessageType() => messageType;

    /// <summary>Sets the update handler.</summary>
    /// <param name="updateHandler">The update handler to set.</param>
    public DefaultNotifier WithUpdateHandler(string? updateHandler)
    {
        this.updateHandler = updateHandler;
        return this;
    }

    /// <summary>Update Handler used.</summary>
    public string? GetUpdateHandler() => updateHandler;

    /// <summary>The application support id.</summary>
    public int GetApplicationSupportId() => applicationSupportId;

    /// <summary>Sets the application support id.</summary>
    /// <param name="applicationSupportId">The application support id to set.</param>
    public DefaultNotifier WithApplicationSupportId(int applicationSupportId)
    {
        this.applicationSupportId = applicationSupportId;
        return this;
    }

    /// <summary>Sets the application support id from the support code.</summary>
    /// <param name="applicationSupportCode">The application support code to set.</param>
    public DefaultNotifier WithApplicationSupportCode(string? applicationSupportCode)
    {
        if (Compiere.Util.Util.IsEmpty(applicationSupportCode))
        {
            applicationRegistrationId = 0;
            return this;
        }

        // Default
        applicationSupportId = GetApplicationSupportFromValue(applicationSupportCode);
        return this;
    }

    /// <summary>Get Application Supported id from Value.</summary>
    /// <param name="applicationTypeCode">Application type code.</param>
    private int GetApplicationSupportFromValue(string? applicationTypeCode)
    {
        var supportedApplications = MADAppSupport.GetAll(
            GetContext()!,
            false,
            GetTransactionName()
        );
        if (supportedApplications is { Count: > 0 })
        {
            foreach (var application in supportedApplications)
            {
                if (string.Equals(application.Value, applicationTypeCode, StringComparison.Ordinal))
                {
                    return application.Get_ValueAsInt(application.GetColumnIndex("AD_AppSupport_ID"));
                }
            }
        }

        return 0;
    }

    /// <summary>The application registration id.</summary>
    public int GetApplicationRegistrationId() => applicationRegistrationId;

    /// <summary>Sets the application registration id.</summary>
    /// <param name="applicationRegistrationId">The application registration id to set.</param>
    public DefaultNotifier WithApplicationRegistrationId(int applicationRegistrationId)
    {
        this.applicationRegistrationId = applicationRegistrationId;
        return this;
    }

    /// <summary>The recipients.</summary>
    public List<Recipient> GetRecipients() => recipients;

    /// <summary>Adds a recipient by account name.</summary>
    /// <param name="recipient">The recipient to set.</param>
    public DefaultNotifier AddRecipient(string? recipient)
    {
        AddRecipient(0, recipient, MESSAGETYPE_Standard);
        return this;
    }

    /// <summary>Add recipient only user id.</summary>
    /// <param name="userId">User id.</param>
    public DefaultNotifier AddRecipient(int userId) => AddRecipient(userId, null, MESSAGETYPE_Standard);

    /// <summary>Add recipient with user.</summary>
    /// <param name="userId">User id.</param>
    /// <param name="recipient">The recipient to set.</param>
    public DefaultNotifier AddRecipient(int userId, string? recipient)
    {
        AddRecipient(userId, recipient, MESSAGETYPE_Standard);
        return this;
    }

    /// <summary>Add recipient and message type.</summary>
    /// <param name="recipient">The recipient to set.</param>
    /// <param name="messageType">Message type.</param>
    public DefaultNotifier AddRecipient(string? recipient, string? messageType)
    {
        AddRecipient(0, recipient, messageType);
        return this;
    }

    /// <summary>Adds a recipient.</summary>
    /// <param name="userId">User id.</param>
    /// <param name="recipient">The recipient to set.</param>
    /// <param name="messageType">Message type.</param>
    public DefaultNotifier AddRecipient(int userId, string? recipient, string? messageType)
    {
        if (!Compiere.Util.Util.IsEmpty(recipient) || userId > 0)
        {
            recipients.Add(new Recipient(userId, recipient, messageType));
        }

        return this;
    }

    /// <summary>The attachments.</summary>
    public List<AttachmentStub> GetAttachments() => attachments;

    /// <summary>Adds an attachment and the comments embedded in it.</summary>
    /// <param name="attachment">The attachment to set.</param>
    /// <param name="comment">The comments embedded of attachment.</param>
    public DefaultNotifier AddAttachment(FileInfo? attachment, string? comment)
    {
        if (attachment is not null)
        {
            attachments.Add(new AttachmentStub(attachment, comment));
        }

        return this;
    }

    /// <summary>Add attachment without comments.</summary>
    /// <param name="attachment">The attachment to set.</param>
    public DefaultNotifier AddAttachment(FileInfo? attachment) => AddAttachment(attachment, null);

    /// <summary>Add the notification to the queue record.</summary>
    /// <param name="queueId">Queue id.</param>
    public void Add(int queueId)
    {
        if (Compiere.Util.Util.IsEmpty(GetApplicationType()))
        {
            log.Warning("Application Type Not found");
        }

        if (GetRecipients().Count == 0)
        {
            log.Warning("Notification Recipient Not found");
        }

        if (Compiere.Util.Util.IsEmpty(text) && Compiere.Util.Util.IsEmpty(GetDescription()))
        {
            log.Warning("Text Not found");
        }

        if (string.Equals(GetApplicationType(), DefaultNotificationType_UserDefined, StringComparison.Ordinal))
        {
            var hasUser = false;
            foreach (var recipient in GetRecipients())
            {
                if (recipient.GetUserId() > 0)
                {
                    hasUser = true;
                    break;
                }
            }

            if (!hasUser)
            {
                log.Warning("User Id Not found");
            }
        }

        // For default
        if (!string.Equals(GetApplicationType(), DefaultNotificationType_UserDefined, StringComparison.Ordinal))
        {
            AddToQueueBasedOnApplicationType(queueId);
        }
        else
        {
            foreach (var recipient in GetRecipients())
            {
                if (recipient.GetUserId() <= 0)
                {
                    continue;
                }

                var userRecipient = MUser.Get(GetContext()!, recipient.GetUserId());
                // For EMail
                if (userRecipient.IsNotificationEMail())
                {
                    var supportId = GetApplicationSupportFromValue(DefaultNotificationType_EMail);
                    AddToQueueBasedOnUserDefinition(
                        DefaultNotificationType_EMail,
                        supportId,
                        queueId,
                        userRecipient.Get_ValueAsInt(userRecipient.GetColumnIndex("AD_User_ID")),
                        userRecipient.EMail,
                        recipient.GetMessageType()
                    );
                }

                // For Note
                if (userRecipient.IsNotificationNote())
                {
                    var supportId = GetApplicationSupportFromValue(DefaultNotificationType_Notes);
                    AddToQueueBasedOnUserDefinition(
                        DefaultNotificationType_Notes,
                        supportId,
                        queueId,
                        recipient.GetUserId(),
                        recipient.GetAccountName(),
                        recipient.GetMessageType());
                }

                // For Social Media
                if (userRecipient.IsNotificationSocialMedia())
                {
                    foreach (var socialMedia in MADUserSocialMedia.GetSocialMedias(
                                 GetContext()!, recipient.GetUserId(), GetTransactionName()))
                    {
                        if (!string.Equals(socialMedia.IsReceiveNotifications, "Y", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var supportId = socialMedia.AD_AppSupport_ID;
                        if (supportId <= 0)
                        {
                            supportId = GetApplicationSupportFromValue(socialMedia.ApplicationType);
                        }

                        AddToQueueBasedOnUserDefinition(
                            socialMedia.ApplicationType,
                            supportId,
                            queueId,
                            userRecipient.Get_ValueAsInt(userRecipient.GetColumnIndex("AD_User_ID")),
                            socialMedia.AccountName,
                            recipient.GetMessageType()
                        );
                    }
                }
            }
        }
    }

    /// <summary>Add to queue using the user definition.</summary>
    /// <param name="applicationType">Application type.</param>
    /// <param name="applicationSupportId">Application support id.</param>
    /// <param name="queueId">Queue id.</param>
    /// <param name="userId">User id.</param>
    /// <param name="accountName">Account name.</param>
    /// <param name="messageType">Message type.</param>
    private void AddToQueueBasedOnUserDefinition(
        string? applicationType,
        int applicationSupportId,
        int queueId,
        int userId,
        string? accountName,
        string? messageType)
    {
        var queue = new X_AD_Queue(GetContext()!, queueId, GetTransactionName());
        var notification = NewNotificationQueue(queue);
        notification.ApplicationType = applicationType;
        if (GetUserId() > 0)
        {
            notification.AD_User_ID = GetUserId();
        }

        if (GetApplicationSupportId() > 0)
        {
            notification.AD_AppSupport_ID = applicationSupportId;
        }

        if (!Compiere.Util.Util.IsEmpty(GetText()))
        {
            notification.Text = GetText();
        }

        if (!Compiere.Util.Util.IsEmpty(GetDescription()))
        {
            notification.Description = GetDescription();
        }

        if (Compiere.Util.Util.IsEmpty(messageType))
        {
            messageType = GetMessageType();
        }

        if (!Compiere.Util.Util.IsEmpty(messageType))
        {
            notification.MessageType = messageType;
        }
        else
        {
            notification.MessageType = MESSAGETYPE_Standard;
        }

        if (!Compiere.Util.Util.IsEmpty(GetUpdateHandler()))
        {
            notification.ResponseHandler = GetUpdateHandler();
        }

        notification.SaveEx();
        // Add recipient
        var notificationRecipient = NewNotificationRecipient(notification);
        notificationRecipient.AccountName = (accountName ?? "").Trim();
        if (userId > 0)
        {
            notificationRecipient.AD_User_ID = userId;
        }

        notificationRecipient.SaveEx();
        // Add Attachments
        SaveAttachments(notification);
        logger.Fine("Queue Added: " + notification);
    }

    /// <summary>Add to queue using the application supported defined.</summary>
    /// <param name="queueId">Queue id.</param>
    private void AddToQueueBasedOnApplicationType(int queueId)
    {
        var queue = new X_AD_Queue(GetContext()!, queueId, GetTransactionName());
        var notification = NewNotificationQueue(queue);
        notification.ApplicationType = GetApplicationType();
        if (GetUserId() > 0)
        {
            notification.AD_User_ID = GetUserId();
        }

        if (GetApplicationSupportId() > 0)
        {
            notification.AD_AppSupport_ID = GetApplicationSupportId();
        }

        if (GetApplicationRegistrationId() > 0)
        {
            notification.AD_AppRegistration_ID = GetApplicationRegistrationId();
        }

        if (!Compiere.Util.Util.IsEmpty(GetText()))
        {
            notification.Text = GetText();
        }

        if (!Compiere.Util.Util.IsEmpty(GetDescription()))
        {
            notification.Description = GetDescription();
        }

        if (!Compiere.Util.Util.IsEmpty(GetMessageType()))
        {
            notification.MessageType = GetMessageType();
        }
        else
        {
            notification.MessageType = MESSAGETYPE_Standard;
        }

        if (!Compiere.Util.Util.IsEmpty(GetUpdateHandler()))
        {
            notification.ResponseHandler = GetUpdateHandler();
        }

        notification.SaveEx();
        // Add recipients
        foreach (var recipient in GetRecipients())
        {
            var notificationRecipient = NewNotificationRecipient(notification);
            notificationRecipient.AccountName = (recipient.GetAccountName() ?? "").Trim();
            if (recipient.GetUserId() > 0)
            {
                notificationRecipient.AD_User_ID = recipient.GetUserId();
            }

            if (!Compiere.Util.Util.IsEmpty(recipient.GetMessageType()))
            {
                notificationRecipient.MessageType = recipient.GetMessageType();
            }
            else
            {
                notificationRecipient.MessageType = notification.MessageType;
            }

            notificationRecipient.SaveEx();
        }

        // Add Attachments
        SaveAttachments(notification);
        logger.Fine("Queue Added: " + notification);
    }

    /// <summary>
    /// Creates the notification-queue row for a queue record. Substitutes the absent
    /// <c>MADNotificationQueue(MADQueue)</c> constructor.
    /// </summary>
    /// <param name="queue">The queue record.</param>
    private static X_AD_NotificationQueue NewNotificationQueue(X_AD_Queue queue)
    {
        var notification = new X_AD_NotificationQueue(queue.GetCtx(), 0, queue.Get_TrxName());
        notification.AD_Queue_ID = queue.AD_Queue_ID;
        notification.AD_Org_ID = queue.GetAD_Org_ID();
        return notification;
    }

    /// <summary>
    /// Creates the recipient row for a notification. Substitutes the absent
    /// <c>MADNotificationRecipient(MADNotificationQueue)</c> constructor.
    /// </summary>
    /// <param name="notification">The parent notification.</param>
    private static X_AD_NotificationRecipient NewNotificationRecipient(X_AD_NotificationQueue notification)
    {
        var recipient = new X_AD_NotificationRecipient(notification.GetCtx(), 0, notification.Get_TrxName());
        recipient.Set_ValueOfColumn("AD_NotificationQueue_ID", notification.AD_NotificationQueue_ID);
        recipient.AD_Org_ID = notification.GetAD_Org_ID();
        recipient.MessageType = notification.MessageType;
        return recipient;
    }

    /// <summary>Adds every pending attachment to the notification (Java's inline attachment block).</summary>
    /// <param name="notification">The notification to attach to.</param>
    private void SaveAttachments(X_AD_NotificationQueue notification)
    {
        if (GetAttachments().Count == 0)
        {
            return;
        }

        foreach (var attachment in GetAttachments())
        {
            var attachmentReference = new MAttachment(notification.GetCtx(), X_AD_NotificationQueue.Table_ID,
                notification.AD_NotificationQueue_ID, notification.Get_TrxName());
            attachmentReference.AddEntry(attachment.GetAttachment());
            if (attachment.GetComment() is not null)
            {
                attachmentReference.AddTextMsg(attachment.GetComment());
            }

            attachmentReference.SaveEx(GetTransactionName());
        }
    }
}
