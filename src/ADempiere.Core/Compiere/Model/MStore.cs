using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Db.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Web store.
/// Port of <c>org.compiere.model.MStore</c> (666 Java lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Type substitutions (house rules): <c>Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>Collection</c>/<c>Iterator</c> → the ported
/// <see cref="CCache{K,V}"/>.Values(); <c>java.io.File</c> does not occur here.</para>
/// <para>Substituted classes: the absent <c>MMailMsg(MStore,...)</c> full constructor is inlined in
/// <see cref="CreateMessages"/> through the generated <see cref="X_W_MailMsg"/> column API (the ported
/// <see cref="MMailMsg"/> only has the two persistent-object constructors). <c>MMailMsg.MAILMSGTYPE_*</c> are declared
/// by Java's generated <c>X_W_MailMsg</c>, which the C# generator does not emit; the values used here are declared on
/// this class with the Java values.</para>
/// <para>This model is the <c>MStore</c> that <see cref="WebUtil"/>, <see cref="WebLogin"/> and
/// <see cref="WebSessionCtx"/> document as unported (their notes name <c>WebUtil.sendEMail</c>/<c>MStore.createEMail</c>
/// and reproduce <c>MStore.get(ctx, W_Store_ID)</c>/<c>get(ctx, contextPath)</c> locally). With this port the store and
/// its e-mail factory exist; <c>WebUtil.sendEMail</c> can now delegate here once its <c>MUserMail</c> half is ported, and
/// the login e-mail path that <c>Login</c>/<c>WebLogin</c> leave as a gap has a real <c>createEMail</c> to call.</para>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><c>Env.getRemoteCallCtx(ctx)</c> is not ported; the AppsServer e-mail call passes <see cref="PO.GetCtx"/>,
/// which is the same context minus the client-identifying entries the remote wrapper strips (the ported server is a
/// local stub, so the difference has no effect).</item>
/// <item>The second <c>try/finally</c> blocks that only closed the statement are covered by <see langword="using"/>.
/// </item>
/// <item><c>sendEMail</c>/<c>testEMail</c> keep the Java quirk of calling <c>email.send()</c> twice (once for the
/// status text, once for the result); it is reproduced verbatim rather than "fixed".</item>
/// </list>
/// </remarks>
public class MStore : X_W_Store
{
    /// <summary>Mail message type: order acknowledgement ("OA").</summary>
    private const string MAILMSGTYPE_OrderAcknowledgement = "OA";

    /// <summary>Mail message type: payment acknowledgement ("PA").</summary>
    private const string MAILMSGTYPE_PaymentAcknowledgement = "PA";

    /// <summary>Mail message type: payment error ("PE").</summary>
    private const string MAILMSGTYPE_PaymentError = "PE";

    /// <summary>Mail message type: user verification ("UV").</summary>
    private const string MAILMSGTYPE_UserVerification = "UV";

    /// <summary>Mail message type: user password ("UP").</summary>
    private const string MAILMSGTYPE_UserPassword = "UP";

    /// <summary>Mail message type: subscribe ("LS").</summary>
    private const string MAILMSGTYPE_Subscribe = "LS";

    /// <summary>Mail message type: unsubscribe ("LU").</summary>
    private const string MAILMSGTYPE_UnSubscribe = "LU";

    /// <summary>Mail message type: user account ("UA").</summary>
    private const string MAILMSGTYPE_UserAccount = "UA";

    /// <summary>Mail message type: request ("WR").</summary>
    private const string MAILMSGTYPE_Request = "WR";

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MStore> s_cache = new("W_Store", 2);

    /// <summary>Logger (Java's <c>s_log</c> and the inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MStore));

    /// <summary>The messages (lazy).</summary>
    private MMailMsg[]? m_msgs;

    /// <summary>Get the web store from cache.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="wStoreId">Web store id.</param>
    /// <returns>The web store (a new, empty one when the id does not exist).</returns>
    public static MStore Get(IDictionary<string, object?> ctx, int wStoreId)
    {
        var retValue = s_cache.Get(wStoreId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MStore(ctx, wStoreId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(wStoreId, retValue);
        }

        return retValue;
    } //	get

    /// <summary>Get the web store of a web server context path.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="contextPath">Web server context path.</param>
    /// <returns>The web store, or <see langword="null"/>.</returns>
    public static MStore? Get(IDictionary<string, object?> ctx, string? contextPath)
    {
        MStore? wstore = null;
        foreach (var cached in new List<MStore>(s_cache.Values()))
        {
            wstore = cached;
            if (wstore.WebContext == contextPath)
            {
                return wstore;
            }
        }

        //	Search by context
        var sql = "SELECT * FROM W_Store WHERE WebContext=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { contextPath }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                wstore = new MStore(ctx, reader, null);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        //	Try client
        if (wstore is null)
        {
            sql = "SELECT * FROM W_Store WHERE AD_Client_ID=? AND IsActive='Y' ORDER BY W_Store_ID";
            try
            {
                using var statement = DB.PrepareStatement(sql, new object?[] { Env.GetAD_Client_ID(ctx) }, null);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    wstore = new MStore(ctx, reader, null);
                    Log.Warning("Context " + contextPath
                                + " Not found - Found via AD_Client_ID=" + Env.GetAD_Client_ID(ctx));
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, sql, ex);
            }
        }

        //	Nothing
        if (wstore is null)
        {
            return null;
        }

        //	Save
        s_cache.Put(wstore.W_Store_ID, wstore);
        return wstore;
    } //	get

    /// <summary>Get the active web stores of a client.</summary>
    /// <param name="client">Client.</param>
    /// <returns>Array of web stores.</returns>
    public static MStore[] GetOfClient(MClient client)
    {
        var list = new List<MStore>();
        var sql = "SELECT * FROM W_Store WHERE AD_Client_ID=? AND IsActive='Y'";
        try
        {
            using var statement = DB.PrepareStatement(sql,
                new object?[] { client.GetAD_Client_ID() }, client.Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MStore(client.GetCtx(), reader, client.Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    } //	getOfClient

    /// <summary>Get the active web stores.</summary>
    /// <returns>Cached web stores.</returns>
    public static MStore[] GetActive()
    {
        Log.Info("");
        try
        {
            var list = new List<MStore>(s_cache.Values());
            for (var i = 0; i < list.Count; i++)
            {
                Log.Info(i + ": " + list[i]);
            }

            return [.. list];
        }
        catch (Exception ex)
        {
            Log.Severe(ex.ToString());
        }

        return [];
    } //	getActive

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="wStoreId">Web store id or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MStore(IDictionary<string, object?> ctx, int wStoreId, string? trxName = null)
        : base(ctx, wStoreId, trxName)
    {
        if (wStoreId == 0)
        {
            IsDefault = "N";
            IsMenuAssets = "Y"; //	Y
            IsMenuContact = "Y"; //	Y
            IsMenuInterests = "Y"; //	Y
            IsMenuInvoices = "Y"; //	Y
            IsMenuOrders = "Y"; //	Y
            IsMenuPayments = "Y"; //	Y
            IsMenuRegistrations = "Y"; //	Y
            IsMenuRequests = "Y"; //	Y
            IsMenuRfQs = "Y"; //	Y
            IsMenuShipments = "Y"; //	Y

            //	setC_PaymentTerm_ID (0);
            //	setM_PriceList_ID (0);
            //	setM_Warehouse_ID (0);
            //	setName (null);
            //	setSalesRep_ID (0);
            //	setURL (null);
            //	setWebContext (null);
        }
    } //	MWStore

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MStore(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MWStore

    /// <summary>Sets the organization (Java generated setter; the property is getter-only).</summary>
    /// <param name="adOrgId">Organization id.</param>
    public void SetAD_Org_ID(int adOrgId) => Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, adOrgId);

    /// <summary>Get the web context.</summary>
    /// <param name="full">When <see langword="true"/>, fully qualified.</param>
    /// <returns>Web context.</returns>
    public string? GetWebContext(bool full)
    {
        if (!full)
        {
            return URL;
        }

        var url = URL;
        if (url is null || url.Length == 0)
        {
            url = "http://localhost";
        }

        if (url.EndsWith('/'))
        {
            //	Java quirk kept verbatim: it appends the URL without its last character.
            url += url[..(url.Length - 1)];
        }

        return url + WebContext; //	starts with /
    } //	getWebContext

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("WStore[");
        sb.Append(GetWebContext(true))
            .Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>Before save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns><see langword="true"/> if the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Context to start with /
        var webContext = WebContext;
        if (webContext is null || !webContext.StartsWith('/'))
        {
            WebContext = "/" + webContext;
        }

        //	Org to Warehouse
        if (newRecord || Is_ValueChanged("M_Warehouse_ID") || GetAD_Org_ID() == 0)
        {
            var warehouse = new MWarehouse(GetCtx(), M_Warehouse_ID, Get_TrxName());
            SetAD_Org_ID(warehouse.AD_Org_ID);
        }

        var url = URL;
        if (url is null)
        {
            url = "";
        }

        var urlOk = url.StartsWith("http://") || url.StartsWith("https://");
        if (!urlOk) // || url.indexOf("localhost") != -1)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "URL")
                                           + " - e.g. http://www.adempiere.org");
            return false;
        }

        return true;
    } //	beforeSave

    /// <summary>Create an e-mail from the request user.</summary>
    /// <param name="to">Recipient.</param>
    /// <param name="subject">Subject.</param>
    /// <param name="message">Message.</param>
    /// <returns>E-mail, or <see langword="null"/> when there is no recipient.</returns>
    public EMail? CreateEMail(string? to,
        string? subject, string? message)
    {
        if (to is null || to.Length == 0)
        {
            Log.Warning("No To");
            return null;
        }

        //
        EMail? email = null;
        var client = MClient.Get(GetCtx(), GetAD_Client_ID());
        if (client.IsServerEMail == "Y" && Ini.IsClient())
        {
            try
            {
                var server = CConnection.Get().GetServer();
                if (server is not null)
                {
                    //	See ServerBean; Env.getRemoteCallCtx is not ported (see the type remarks).
                    email = server.CreateEMail(GetCtx(), GetAD_Client_ID(),
                        to, subject, message);
                }
                else
                {
                    Log.Log(LogLevel.Warning, "No AppsServer");
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, Name + " - AppsServer error", ex);
            }
        }

        var from = WStoreEMail;
        if (from is null || from.Length == 0)
        {
            from = client.RequestEMail;
        }

        if (email is null)
        {
            email = new EMail(client,
                from, to,
                subject, message);
        }

        //	Authorizetion
        if (client.IsSmtpAuthorization())
        {
            if (WStoreEMail is not null && WStoreUser is not null && WStoreUserPW is not null)
            {
                email.CreateAuthenticator(WStoreUser, WStoreUserPW);
            }
            else
            {
                email.CreateAuthenticator(client.RequestUser, client.RequestUserPW);
            }
        }

        //	Bcc
        email.AddBcc(from);
        //
        return email;
    } //	createEMail

    /// <summary>Send an e-mail from the web store user.</summary>
    /// <param name="to">Recipient e-mail address.</param>
    /// <param name="subject">Subject.</param>
    /// <param name="message">Message - header and footer are added.</param>
    /// <returns><see langword="true"/> if sent.</returns>
    public bool SendEMail(string? to,
        string? subject, string? message)
    {
        if (message is null || message.Length == 0)
        {
            Log.Warning("No Message");
            return false;
        }

        var msgText = new StringBuilder();
        if (EMailHeader is not null)
        {
            msgText.Append(EMailHeader);
        }

        msgText.Append(message);
        if (EMailFooter is not null)
        {
            msgText.Append(EMailFooter);
        }

        //
        var email = CreateEMail(to, subject, msgText.ToString());
        if (email is null)
        {
            return false;
        }

        try
        {
            //	Java quirk kept verbatim: send() is invoked twice (status text, then result).
            var msg = email.Send();
            if (EMail.SENT_OK == email.Send())
            {
                Log.Info("Sent EMail " + subject + " to " + to);
                return true;
            }
            else
            {
                Log.Warning("Could NOT Send Email: " + subject
                                                     + " to " + to + ": " + msg
                                                     + " (" + Name + ")");
                return false;
            }
        }
        catch (Exception ex)
        {
            Log.Severe(Name + " - " + ex.Message);
            return false;
        }
    } //	sendEMail

    /// <summary>Test the web store e-mail.</summary>
    /// <returns>OK or error.</returns>
    public string TestEMail()
    {
        if (WStoreEMail is null || WStoreEMail.Length == 0)
        {
            return "No Web Store EMail for " + Name;
        }

        //
        var email = CreateEMail(WStoreEMail,
            "Adempiere WebStore EMail Test",
            "Adempiere WebStore EMail Test: " + ToString());
        if (email is null)
        {
            return "Could not create Web Store EMail: " + Name;
        }

        try
        {
            //	Java quirk kept verbatim: send() is invoked twice (status text, then result).
            var msg = email.Send();
            if (EMail.SENT_OK == email.Send())
            {
                Log.Info("Sent Test EMail to " + WStoreEMail);
                return "OK";
            }
            else
            {
                Log.Warning("Could NOT send Test Email to "
                            + WStoreEMail + ": " + msg);
                return msg;
            }
        }
        catch (Exception ex)
        {
            Log.Severe(Name + " - " + ex.Message);
            return ex.Message;
        }
    } //	testEMail

    /// <summary>Get the messages.</summary>
    /// <param name="reload">Reload the data.</param>
    /// <returns>Array of messages.</returns>
    public MMailMsg[] GetMailMsgs(bool reload)
    {
        if (m_msgs is not null && !reload)
        {
            return m_msgs;
        }

        var list = new List<MMailMsg>();
        //
        var sql = "SELECT * FROM W_MailMsg WHERE W_Store_ID=? ORDER BY MailMsgType";
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { W_Store_ID }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MMailMsg(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        //
        m_msgs = [.. list];
        return m_msgs;
    } //	getMailMsgs

    /// <summary>Get a mail message and, if not found, create it.</summary>
    /// <param name="mailMsgType">Mail message type.</param>
    /// <returns>Message, or <see langword="null"/>.</returns>
    public MMailMsg? GetMailMsg(string? mailMsgType)
    {
        var msgs = m_msgs ?? GetMailMsgs(false);

        //	existing msg
        for (var i = 0; i < msgs.Length; i++)
        {
            if (msgs[i].MailMsgType == mailMsgType)
            {
                return msgs[i];
            }
        }

        //	create missing
        if (CreateMessages() == 0)
        {
            Log.Severe("Not created/found: " + mailMsgType);
            return null;
        }

        msgs = GetMailMsgs(true);
        //	try again
        for (var i = 0; i < msgs.Length; i++)
        {
            if (msgs[i].MailMsgType == mailMsgType)
            {
                return msgs[i];
            }
        }

        //	nothing found
        Log.Severe("Not found: " + mailMsgType);
        return null;
    } //	getMailMsg

    /// <summary>Create the (missing) messages.</summary>
    /// <returns>The number of messages created.</returns>
    public int CreateMessages()
    {
        var initMsgs = new string[][]
        {
            new[]
            {
                MAILMSGTYPE_UserVerification,
                "EMail Verification",
                "EMail Verification ",
                "Dear ",
                "\nYou requested the Verification Code: ",
                "\nPlease enter the verification code to get access."
            },
            new[]
            {
                MAILMSGTYPE_UserPassword,
                "Password Request",
                "Password Request ",
                "Dear ",
                "\nWe received a 'Send Password' request from: ",
                "\nYour password is: "
            },
            new[]
            {
                MAILMSGTYPE_Subscribe,
                "Subscription New",
                "New Subscription ",
                "Dear ",
                "\nYou requested to be added to the list: ",
                "\nThanks for your interest."
            },
            new[]
            {
                MAILMSGTYPE_UnSubscribe,
                "Subscription Removed",
                "Remove Subscription ",
                "Dear ",
                "\nYou requested to be removed from the list: ",
                "\nSorry to see you go.  This is effictive immediately."
            },
            new[]
            {
                MAILMSGTYPE_OrderAcknowledgement,
                "Order Acknowledgement",
                "Adempiere Web - Order ",
                "Dear ",
                "\nThank you for your purchase: ",
                "\nYou can view your Orders, Invoices, Payments in the Web Store."
                + "\nFrom there, you also download your Assets (Documentation, etc.)"
            },
            new[]
            {
                MAILMSGTYPE_PaymentAcknowledgement,
                "Payment Success",
                "Adempiere Web - Payment ",
                "Dear ",
                "\nThank you for your payment of ",
                "\nYou can view your Orders, Invoices, Payments in the Web Store."
                + "\nFrom there you also download your Assets (Documentation, etc.)"
            },
            new[]
            {
                MAILMSGTYPE_PaymentError,
                "Payment Error",
                "Adempiere Web - Declined Payment ",
                "Dear ",
                "\nUnfortunately your payment was declined: ",
                "\nPlease check and try again. You can pay later by going to 'My Orders' or 'My Invoices' - or by directly creating a payment in 'My Payments'"
            },
            new[]
            {
                MAILMSGTYPE_Request,
                "Request",
                "Request ",
                "Dear ",
                "\nThank you for your request: " + MRequest.SEPARATOR,
                MRequest.SEPARATOR + "\nPlease check back for updates."
            },
            new[]
            {
                MAILMSGTYPE_UserAccount,
                "Welcome Message",
                "Welcome",
                "Welcome to our Web Store",
                "This is the Validation Code to access information:",
                ""
            },
        };

        var msgs = m_msgs ?? GetMailMsgs(false);
        if (msgs.Length == initMsgs.Length) //	may create a problem if user defined own ones - unlikely
        {
            return 0; //	nothing to do
        }

        var counter = 0;
        for (var i = 0; i < initMsgs.Length; i++)
        {
            var found = false;
            for (var m = 0; m < msgs.Length; m++)
            {
                if (initMsgs[i][0] == msgs[m].MailMsgType)
                {
                    found = true;
                    break;
                }
            } //	for all existing msgs

            if (found)
            {
                continue;
            }

            //	Java: new MMailMsg(this, type, name, subject, message, message2, message3)
            var msg = new MMailMsg(GetCtx(), 0, Get_TrxName());
            msg.SetClientOrg(this);
            msg.W_Store_ID = W_Store_ID;
            msg.MailMsgType = initMsgs[i][0];
            msg.Name = initMsgs[i][1];
            msg.Subject = initMsgs[i][2];
            msg.Message = initMsgs[i][3];
            msg.Message2 = initMsgs[i][4];
            msg.Message3 = initMsgs[i][5];
            if (msg.Save())
            {
                counter++;
            }
            else
            {
                Log.Severe("Not created MailMsgType=" + initMsgs[i][0]);
            }
        } //	for all initMsgs

        Log.Info("#" + counter);
        m_msgs = null; //	reset
        return counter;
    } //	createMessages
} //	MWStore
