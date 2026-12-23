using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Support;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Send Mail to Interest Area Subscribers.
/// Port of <c>org.compiere.process.SendMailText</c> (294 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>ArrayList&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/>; <c>Boolean</c> →
/// <see cref="bool"/>?; <c>Timestamp</c> → <see cref="DateTime"/>; <c>System.currentTimeMillis()</c> →
/// <see cref="DateTime.Now"/> (house convention), with the elapsed time taken as the <see cref="DateTime"/>
/// difference in milliseconds.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> closing and the Java "close again in finally" block become
/// <c>using</c> declarations.</item>
/// <item><b>Reader/connection rule</b>: Java iterates the <c>AD_User</c> <c>ResultSet</c> while
/// <c>sendIndividualMail</c> queues (saves) notifications. ADO.NET allows a single active reader per connection, so the
/// recipient rows are materialized first and then processed in the same order (the substitution documented by
/// <c>ImportBPartner</c>).</item>
/// <item><b>Absent member — <c>MClient.getSMTPHost()</c></b>: the port's <c>MClient</c> slice exposes neither
/// <c>getSMTPHost()</c> nor <c>getAcctSchema()</c>. <see cref="GetSMTPHost"/> reproduces the Java method exactly over
/// <see cref="MEMailConfig"/> (the client's <c>AD_EMailConfig_ID</c>, falling back to <c>"localhost"</c>);
/// <c>MClient.getAD_Client_ID()</c> is the generated <c>AD_Client_ID</c> property.</item>
/// <item><b>Absent transport — <c>QueueLoader</c></b>: <c>QueueLoader.getInstance().getQueueManager(…)</c> is not
/// ported (see the <see cref="DefaultNotifier"/> remarks). The manager is constructed directly and given the same queue
/// type value through <see cref="DefaultNotifier.WithQueueTypeId"/> resolved with <see cref="MADQueueType.GetByQueueType"/>,
/// after which the Java fluent chain is kept unchanged.</item>
/// <item>The generated import/flag accessors are string flags: <c>isSelfService()</c> →
/// <c>IsSelfService == "Y"</c>, <c>isDefault()</c> → <c>IsDefault == "Y"</c>.</item>
/// <item>The <c>Name</c> argument of <c>sendIndividualMail</c> is unused in Java as well; it is kept so the ported
/// signature stays identical. <c>m_from</c> is dereferenced where Java dereferences the still-null field, i.e. the port
/// throws the same <see cref="NullReferenceException"/> when no <c>AD_User_ID</c> parameter was supplied.</item>
/// </list>
/// </remarks>
public class SendMailText : SvrProcess
{
    /// <summary>What to send.</summary>
    private int m_R_MailText_ID = -1;

    /// <summary>Mail Text.</summary>
    private MMailText m_MailText = null!;

    /// <summary>From (sender).</summary>
    private int m_AD_User_ID = -1;

    /// <summary>Client Info.</summary>
    private MClient m_client = null!;

    /// <summary>From.</summary>
    private MUser? m_from;

    /// <summary>Recipient List to prevent duplicate mails.</summary>
    private readonly List<int> m_list = [];

    /// <summary>Counter.</summary>
    private int m_counter;

    /// <summary>Errors.</summary>
    private int m_errors;

    /// <summary>To Subscribers.</summary>
    private int m_R_InterestArea_ID = -1;

    /// <summary>Interest Area.</summary>
    private MInterestArea? m_ia;

    /// <summary>To Customer Type.</summary>
    private int m_C_BP_Group_ID = -1;

    /// <summary>To Purchaser of Product.</summary>
    //	comes here

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("R_InterestArea_ID".Equals(name))
            {
                m_R_InterestArea_ID = para[i].GetParameterAsInt();
            }
            else if ("R_MailText_ID".Equals(name))
            {
                m_R_MailText_ID = para[i].GetParameterAsInt();
            }
            else if ("C_BP_Group_ID".Equals(name))
            {
                m_C_BP_Group_ID = para[i].GetParameterAsInt();
            }
            else if ("AD_User_ID".Equals(name))
            {
                m_AD_User_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("R_MailText_ID=" + m_R_MailText_ID);
        //	Mail Test
        m_MailText = new MMailText(GetCtx(), m_R_MailText_ID, Get_TrxName());
        if (m_MailText.R_MailText_ID == 0)
        {
            throw new Exception("Not found @R_MailText_ID@=" + m_R_MailText_ID);
        }

        //	Client Info
        m_client = MClient.Get(GetCtx());
        if (m_client.AD_Client_ID == 0)
        {
            throw new Exception("Not found @AD_Client_ID@");
        }

        var smtpHost = GetSMTPHost(m_client);
        if (smtpHost is null || smtpHost.Length == 0)
        {
            throw new Exception("No SMTP Host found");
        }

        //
        if (m_AD_User_ID > 0)
        {
            m_from = new MUser(GetCtx(), m_AD_User_ID, Get_TrxName());
            if (m_from.AD_User_ID == 0)
            {
                throw new Exception("No found @AD_User_ID@=" + m_AD_User_ID);
            }
        }

        log.Fine("From " + m_from);
        var start = DateTime.Now;

        if (m_R_InterestArea_ID > 0)
        {
            SendInterestArea();
        }

        if (m_C_BP_Group_ID > 0)
        {
            SendBPGroup();
        }

        return "@Created@=" + m_counter + ", @Errors@=" + m_errors + " - "
               + (long)(DateTime.Now - start).TotalMilliseconds + "ms";
    }	//	doIt

    /// <summary>
    /// Substitute for <c>MClient.getSMTPHost()</c> (not exposed by the port's <c>MClient</c> slice): reads the client's
    /// e-mail configuration and defaults to <c>"localhost"</c>, exactly as the Java method does.
    /// </summary>
    /// <param name="client">Client.</param>
    /// <returns>SMTP host.</returns>
    private string? GetSMTPHost(MClient client)
    {
        //	Java: MEMailConfig eMailConfig = MEMailConfig.get(getCtx(), getAD_EMailConfig_ID());
        //	      if (eMailConfig != null) s = eMailConfig.getSMTPHost();
        //	The port's MEMailConfig.Get always returns an instance, so only the column itself can be null.
        var host = MEMailConfig.Get(GetCtx(), client.AD_EMailConfig_ID).SMTPHost;
        //	Valid null
        if (host is null)
        {
            host = "localhost";
        }

        return host;
    }	//	getSMTPHost

    /// <summary>
    /// Send to InterestArea.
    /// </summary>
    private void SendInterestArea()
    {
        log.Info("R_InterestArea_ID=" + m_R_InterestArea_ID);
        m_ia = MInterestArea.Get(GetCtx(), m_R_InterestArea_ID);
        var ia = m_ia!;	//	Java reads the field; the local keeps the null-state analysis out of the port
        string? unsubscribe = null;
        if (ia.IsSelfService == "Y")
        {
            unsubscribe = "\n\n---------.----------.----------.----------.----------.----------\n"
                          + Msg.GetElement(GetCtx(), "R_InterestArea_ID")
                          + ": " + ia.Name
                          + "\n" + Msg.GetMsg(GetCtx(), "UnsubscribeInfo")
                          + "\n";
            var wstores = MStore.GetOfClient(m_client);
            var index = 0;
            for (var i = 0; i < wstores.Length; i++)
            {
                if (wstores[i].IsDefault == "Y")
                {
                    index = i;
                    break;
                }
            }

            if (wstores.Length > 0)
            {
                unsubscribe += wstores[index].GetWebContext(true);
            }
        }

        //
        var sql = "SELECT u.Name, u.EMail, u.AD_User_ID "
                  + "FROM R_ContactInterest ci"
                  + " INNER JOIN AD_User u ON (ci.AD_User_ID=u.AD_User_ID) "
                  + "WHERE ci.IsActive='Y' AND u.IsActive='Y'"
                  + " AND ci.OptOutDate IS NULL"
                  + " AND u.EMail IS NOT NULL"
                  + " AND ci.R_InterestArea_ID=?";
        var contacts = new List<(string? Name, int UserId)>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { m_R_InterestArea_ID }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                contacts.Add((rs.IsDBNull(0) ? null : rs.GetString(0), rs.GetInt32(2)));
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, sql, ex);
        }

        //	Java iterates the ResultSet while queueing; materialized first, see the type remarks.
        foreach (var contact in contacts)
        {
            var ok = SendIndividualMail(contact.Name, contact.UserId, unsubscribe);
            if (ok is null)
            {
                //  Nothing to do
            }
            else if (ok == true)
            {
                m_counter++;
            }
            else
            {
                m_errors++;
            }
        }

        //	Clean Up
        m_ia = null;
    }	//	sendInterestArea

    /// <summary>
    /// Send to BPGroup.
    /// </summary>
    private void SendBPGroup()
    {
        log.Info("C_BP_Group_ID=" + m_C_BP_Group_ID);
        var sql = "SELECT u.Name, u.EMail, u.AD_User_ID "
                  + "FROM AD_User u"
                  + " INNER JOIN C_BPartner bp ON (u.C_BPartner_ID=bp.C_BPartner_ID) "
                  + "WHERE u.IsActive='Y' AND bp.IsActive='Y'"
                  + " AND u.EMail IS NOT NULL"
                  + " AND bp.C_BP_Group_ID=?";
        var contacts = new List<(string? Name, int UserId)>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { m_C_BP_Group_ID }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                contacts.Add((rs.IsDBNull(0) ? null : rs.GetString(0), rs.GetInt32(2)));
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, sql, ex);
        }

        //	Java iterates the ResultSet while queueing; materialized first, see the type remarks.
        foreach (var contact in contacts)
        {
            var ok = SendIndividualMail(contact.Name, contact.UserId, null);
            if (ok is null)
            {
                //  Nothing to do
            }
            else if (ok == true)
            {
                m_counter++;
            }
            else
            {
                m_errors++;
            }
        }

        //	Clean Up
    }	//	sendBPGroup

    /// <summary>
    /// Send Individual Mail.
    /// </summary>
    /// <param name="Name">User name (unused in Java as well).</param>
    /// <param name="userId">User.</param>
    /// <param name="unsubscribe">Unsubscribe message.</param>
    /// <returns><see langword="true"/> if the mail has been queued, <see langword="null"/> if the user already got it.</returns>
    private bool? SendIndividualMail(string? Name, int userId, string? unsubscribe)
    {
        _ = Name;	//	Java passes the user name but never uses it; kept for signature fidelity
        //	Prevent two email
        if (m_list.Contains(userId))
        {
            return null;
        }

        m_list.Add(userId);
        //
        var to = new MUser(GetCtx(), userId, Get_TrxName());
        m_MailText.SetUser(userId);		//	parse context
        var message = m_MailText.GetMailText(true);
        //	Unsubscribe
        if (unsubscribe is not null)
        {
            message += unsubscribe;
        }

        //	Get instance for notifier
        var from = m_from!;	//	Java dereferences the still-null field when AD_User_ID was not supplied
        var notifier = new DefaultNotifier()
            .WithQueueTypeId(MADQueueType
                .GetByQueueType(GetCtx(), DefaultNotifier.QUEUETYPE_DefaultNotifier, Get_TrxName())
                ?.GetID() ?? 0)
            .WithContext(GetCtx())
            .WithTransactionName(Get_TrxName());
        //	Send notification to queue
        notifier
            .ClearMessage()
            .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
            .WithUserId(from.AD_User_ID)
            .AddRecipient(to.AD_User_ID)
            .WithText(message)
            .WithDescription(m_MailText.GetMailHeader());
        //	Add to queue
        notifier.AddToQueue();
        //	Notify
        AddLog(0, null, null, "@OK@" + " @From@ " + from.Name + " @To@ " + to.Name);
        return true;
    }	//	sendIndividualMail
}	//	SendMailText
