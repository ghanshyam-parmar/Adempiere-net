using Adempiere.Util;
using Compiere.Interfaces;
using Compiere.Acct;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Session;

/// <summary>
/// Adempiere application-server bean: posting, processes, workflows, e-mail, tasks and cache resets executed inside the server.
/// Port of <c>org.compiere.session.ServerBean</c> (the EJB that <c>CConnection.getServer()</c> reaches through
/// <c>Server.JNDI_NAME</c> in Java, and through <see cref="EmbeddedServerProxy"/> when the server runs embedded).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java's EJB annotations (<c>@Stateless</c>, <c>@Local</c>, <c>@Remote</c>, <c>@RolesAllowed</c>, <c>@PostConstruct</c>) have no
/// counterpart; the port keeps the interface contract (<see cref="Server"/>) plus the <c>ejbCreate</c> body in the constructor.</item>
/// <item><c>java.util.Properties ctx</c> â†’ <see cref="IDictionary{TKey,TValue}"/> of <c>string, object?</c>, as everywhere in the port.</item>
/// <item><c>CacheMgt.get().reset(tableName, recordId)</c>: the ported <see cref="CacheMgt"/> only resets the whole cache layer
/// (<see cref="CacheMgt.Reset()"/>), so a targeted reset resets everything and reports that count (documented gap in
/// <c>CacheMgt</c> itself).</item>
/// <item><c>Env.getRemoteCallCtx()</c> is not ported: the port has no remote transport, so callers pass their context directly.</item>
/// </list>
/// </remarks>
public class ServerBean : Server
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ServerBean));

    /// <summary>Instance counter (Java <c>s_no</c>).</summary>
    private static int s_no;

    /// <summary>This instance's number (Java <c>m_no</c>).</summary>
    private readonly int m_no;

    //	Java increments these from other bean entry points (window open, payment processing, the remote statement proxies);
    //	the port has no remote transport yet, so they are reported as zero (kept for the Java status string).
#pragma warning disable CS0649
    /// <summary>Counters reported by <see cref="GetStatus"/>.</summary>
    private int m_windowCount;   //	Reserved for the remote call counters (no remote transport in this port yet).
    private int m_postCount;
    private int m_processCount;
    private int m_workflowCount;
    private int m_paymentCount;   //	Reserved for the remote call counters (no remote transport in this port yet).
    private int m_nextSeqCount;   //	Reserved for the remote call counters (no remote transport in this port yet).
    private int m_stmtRowSetCount;   //	Reserved for the remote call counters (no remote transport in this port yet).
    private int m_stmtUpdateCount;   //	Reserved for the remote call counters (no remote transport in this port yet).
    private int m_cacheResetCount;
    private int m_updateLobCount;   //	Reserved for the remote call counters (no remote transport in this port yet).
    /// <summary>
    /// Creates the server bean (Java <c>@PostConstruct ejbCreate()</c>): runs <c>Adempiere.startup(false)</c> â€” the server role â€” and
    /// logs the status. The port's startup is idempotent, so an embedded bean inside an already started client is a no-op there.
    /// </summary>
    public ServerBean()
    {
        m_no = ++s_no;
        try
        {
            if (!Compiere.Adempiere.Startup(false))
            {
                Log.Severe("ServerBean: Adempiere could not start");
            }
        }
        catch (Exception exception)
        {
            //	Java logs and continues (the EJB container would otherwise fail to create the bean).
            Log.Severe("ejbCreate: " + exception);
        }

        Log.Info("#" + GetStatus());
    }

    /// <summary>This instance's number (port-only accessor for diagnostics).</summary>
    public int GetNumber() => m_no;

    /// <inheritdoc />
    public string? PostImmediate(IDictionary<string, object?> ctx, int adClientId, int adTableId, int recordId,
        bool force, string? trxName)
    {
        Log.Info("[" + m_no + "] Table=" + adTableId + ", Record=" + recordId);
        m_postCount++;
        var ass = MAcctSchema.GetClientAcctSchema(ctx, adClientId);
        //	Java ignores the passed trxName and posts with its own transaction.
        return Doc.PostImmediate(ass, adTableId, recordId, force, null);
    }

    /// <inheritdoc />
    public ProcessInfo Process(IDictionary<string, object?> ctx, ProcessInfo pi)
    {
        m_processCount++;
        ProcessUtil.StartJavaProcess(ctx, pi, null);
        return pi;
    }

    /// <inheritdoc />
    public ProcessInfo Workflow(IDictionary<string, object?> ctx, ProcessInfo pi, int adWorkflowId)
    {
        Log.Info("[" + m_no + "] " + adWorkflowId);
        m_workflowCount++;
        _ = ProcessUtil.StartWorkFlow(ctx, pi, adWorkflowId);
        return pi;
    }

    /// <inheritdoc />
    public EMail CreateEMail(IDictionary<string, object?> ctx, int adClientId, string? to, string? subject,
        string? message)
    {
        var client = MClient.Get(ctx, adClientId);
        var (html, text) = SplitHtmlMarker(message);
        var email = new EMail(client, client.AD_EMailConfig_ID, client.RequestEMail, to, subject, text, html);
        if (client.IsSmtpAuthorization())
        {
            email.CreateAuthenticator(client.RequestUser, client.RequestUserPW);
        }

        return email;
    }

    /// <inheritdoc />
    public EMail CreateEMail(IDictionary<string, object?> ctx, int adClientId, int adUserId, string? to,
        string? subject, string? message)
    {
        var client = MClient.Get(ctx, adClientId);
        var from = new MUser(ctx, adUserId, null);
        var (html, text) = SplitHtmlMarker(message);
        var email = new EMail(client, from.AD_EMailConfig_ID, from.EMail, to, subject, text, html);

        //	FR [ 402 ] custom user mail: an own mail config drives the authorization, otherwise the client's.
        if (from.AD_EMailConfig_ID != 0)
        {
            var eMailConfig = MEMailConfig.Get(ctx, from.AD_EMailConfig_ID);
            if (eMailConfig.IsSmtpAuthorization == "Y"
                || string.Equals(eMailConfig.AuthMechanism, MEMailConfig.AUTHMECHANISM_OAuth, StringComparison.Ordinal))
            {
                email.CreateAuthenticator(from.EMailUser, from.EMailUserPW);
            }
        }
        else if (client.IsSmtpAuthorization())
        {
            email.CreateAuthenticator(from.EMailUser, from.EMailUserPW);
        }

        return email;
    }

    /// <inheritdoc />
    public string? ExecuteTask(int adTaskId)
    {
        //	Java uses Env.getCtx() (the server context), not a caller context.
        var task = new MTask(Env.GetCtx(), adTaskId, null);
        return task.Execute();
    }

    /// <inheritdoc />
    public int CacheReset(string? tableName, int recordId)
    {
        Log.Config(tableName + " - " + recordId);
        m_cacheResetCount++;
        //	Documented gap: the ported CacheMgt resets the whole cache layer (see the type remarks).
        return CacheMgt.Get().Reset();
    }

    /// <inheritdoc />
    public string GetStatus()
    {
        var text = new System.Text.StringBuilder("ServerBean[");
        _ = text.Append(m_no)
            .Append("-Window=").Append(m_windowCount)
            .Append(",Post=").Append(m_postCount)
            .Append(",Process=").Append(m_processCount)
            .Append(",NextSeq=").Append(m_nextSeqCount)
            .Append(",Workflow=").Append(m_workflowCount)
            .Append(",Payment=").Append(m_paymentCount)
            .Append(",RowSet=").Append(m_stmtRowSetCount)
            .Append(",Update=").Append(m_stmtUpdateCount)
            .Append(",CacheReset=").Append(m_cacheResetCount)
            .Append(",UpdateLob=").Append(m_updateLobCount)
            .Append(']');
        return text.ToString();
    }

    /// <inheritdoc />
    public ProcessInfo DbProcess(ProcessInfo processInfo, string? procedureName)
    {
        ProcessUtil.StartDatabaseProcedure(processInfo, procedureName ?? string.Empty, null);
        return processInfo;
    }

    /// <inheritdoc />
    public override string ToString() => GetStatus();

    /// <summary>
    /// Splits the HTML marker from a message (Java: <c>message.startsWith(EMail.HTML_MAIL_MARKER)</c>).
    /// </summary>
    /// <param name="message">the message that may start with the marker.</param>
    /// <returns>whether it is HTML, and the message without the marker.</returns>
    private static (bool Html, string? Message) SplitHtmlMarker(string? message)
        => message is not null && message.StartsWith(EMail.HTML_MAIL_MARKER, StringComparison.Ordinal)
            ? (true, message[EMail.HTML_MAIL_MARKER.Length..])
            : (false, message);
}