using System.Text;
using Adempiere.Exceptions;
using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Support;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Restores a user's password: generates a URL token, renders the client's restore-password mail text and enqueues it
/// through the notification queue.
/// Port of <c>org.spin.util.GeneratePassword</c> (120 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><b>Client info</b>: Java is <c>MClient.get(ctx, id).getInfo()</c>. The ported <c>MClient</c> does not port
/// <c>getInfo</c>, so the same <c>AD_ClientInfo</c> row is read with
/// <see cref="MClientInfo.Get(IDictionary{string,object?},int,string?)"/>.</item>
/// <item><b>Queue loader gap (precise)</b>: Java obtains the notifier with
/// <c>QueueLoader.getInstance().getQueueManager(DefaultNotifier.QUEUETYPE_DefaultNotifier)</c>. <c>QueueLoader</c>
/// (the queue-type registry) is not ported; the ported <see cref="DefaultNotifier"/> documents that it cannot be
/// discovered by queue type and must be constructed directly, which is what the fluent chain below does — the same
/// convention used by the ported <c>PaySelectionSendRemittance</c>.</item>
/// <item><c>MUser.getUsers(ctx, name)</c> → <see cref="MUser.GetUsers(IDictionary{string,object?},string?)"/>; Java's
/// <c>filter(...).forEach(...)</c> becomes a <c>foreach</c> with a <c>continue</c>, and
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</item>
/// <item><c>X_AD_TokenDefinition.TOKENTYPE_URLTokenUsedAsURL</c> is not emitted by the ported generated model, so the
/// constant is declared here with the same value (<c>"URL"</c>).</item>
/// <item><c>throws Exception</c> is not part of a C# signature; the same user errors are thrown instead.</item>
/// </list>
/// </remarks>
public class GeneratePassword
{
    /// <summary>Message buffer (Java's <c>StringBuffer</c>).</summary>
    private readonly StringBuilder msg = new();

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> context;

    /// <summary>URL token type (Java: <c>X_AD_TokenDefinition.TOKENTYPE_URLTokenUsedAsURL</c>, value <c>"URL"</c>).</summary>
    private const string TOKENTYPE_URLTokenUsedAsURL = "URL";

    /// <summary>
    /// Restore the password of every active login user matching <paramref name="userName"/>.
    /// </summary>
    /// <param name="userName">User name filter (Java passes it straight to <c>MUser.getUsers</c>).</param>
    /// <returns>The accumulated result messages.</returns>
    public string DoIt(string? userName)
    {
        var users = MUser.GetUsers(context, userName);
        foreach (var user in users)
        {
            if (user.IsActive != "Y" || user.IsLoginUser != "Y")
            {
                continue;
            }

            try
            {
                msg.Append(GenerateToken(user));
            }
            catch (Exception e)
            {
                msg.Append(e.Message);
            }
        }

        return msg.ToString();
    }

    /// <summary>
    /// Default Constructor, note that exist a context as parameter.
    /// </summary>
    /// <param name="context">Context (mandatory).</param>
    public GeneratePassword(IDictionary<string, object?>? context)
    {
        if (context is null)
        {
            throw new AdempiereException("Context is Mandatory");
        }

        this.context = context;
    }

    /// <summary>
    /// Generate token.
    /// </summary>
    /// <param name="user">User (Java accepts <see langword="null"/>).</param>
    /// <returns>Result message (<c>"@Ok@"</c> on success).</returns>
    public string GenerateToken(MUser? user)
    {
        if (user is null)
        {
            throw new AdempiereUserError("@AD_User_ID@ @NotFound@");
        }

        //	Validate EMail
        if (global::Compiere.Util.Util.IsEmpty(user.EMail))
        {
            throw new AdempiereUserError("@AD_User_ID@ - @Email@ @NotFound@");
        }

        var clientInfo = MClientInfo.Get(user.GetCtx(), user.AD_Client_ID);
        //	
        TokenGeneratorHandler.GetInstance().GenerateToken(TOKENTYPE_URLTokenUsedAsURL, user.AD_User_ID);
        //	Get
        var mailTextId = clientInfo.RestorePassword_MailText_ID;
        if (mailTextId <= 0)
        {
            throw new AdempiereUserError("@RestorePassword_MailText_ID@ @NotFound@");
        }

        //	Set from mail template
        var text = new MMailText(context, mailTextId, null);
        text.SetPO(TokenGeneratorHandler.GetInstance().GetToken(TOKENTYPE_URLTokenUsedAsURL));
        text.SetUser(user);
        //	
        var message = text.GetMailText(true);
        //	
        Trx.Run(transactionName =>
        {
            //	Get instance for notifier (see the queue loader gap in the type remarks).
            var notifier = new DefaultNotifier()
                .WithContext(context)
                .WithTransactionName(transactionName);
            //	Send notification to queue
            notifier
                .ClearMessage()
                .WithApplicationType(DefaultNotifier.DefaultNotificationType_EMail)
                .AddRecipient(user.AD_User_ID, user.EMail)
                .WithText(message)
                .WithDescription(text.GetMailHeader());
            //	Add to queue
            notifier.AddToQueue();
        });
        return user.Name + ": @Ok@";
    }
}
