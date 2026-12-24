using Compiere.Model;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Adempiere server manager: owns the running background servers of the instance.
/// Port of <c>org.compiere.server.AdempiereServerMgr</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented gap:</b> Java starts one server per active row of <c>AD_AcctProcessor</c>, <c>AD_RequestProcessor</c>,
/// <c>AD_WorkflowProcessor</c>, <c>AD_AlertProcessor</c>, <c>AD_Scheduler</c>, <c>AD_LdapProcessor</c>, <c>AD_IMPProcessor</c> and
/// <c>AD_ProjectProcessor</c>. Only the <c>AD_Scheduler</c> and <c>C_AcctProcessor</c> servers are started here, because only
/// the ported server classes are started; the other processor types are counted and logged as not ported
/// (the dictionary models themselves are ported, so enabling them later is a matter of adding their server classes to
/// <see cref="AdempiereServerFactory"/>).</para>
/// <para>Java's manager is a singleton created with <c>get()</c>; the port keeps the same entry point.</para>
/// </remarks>
public class AdempiereServerMgr
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AdempiereServerMgr));

    /// <summary>Singleton (Java <c>serverManager</c>).</summary>
    private static AdempiereServerMgr? s_serverManager;

    /// <summary>The running servers.</summary>
    private readonly List<AdempiereServer> m_servers = [];

    /// <summary>Start time (Java <c>startTime</c>).</summary>
    private readonly DateTime m_startTime = DateTime.Now;

    /// <summary>Returns the manager, creating and starting the servers on first use (Java <c>get()</c>).</summary>
    /// <returns>the manager.</returns>
    public static AdempiereServerMgr Get()
    {
        lock (typeof(AdempiereServerMgr))
        {
            if (s_serverManager is null)
            {
                s_serverManager = new AdempiereServerMgr();
                _ = s_serverManager.StartServers();
                Log.Info(s_serverManager.ToString());
            }

            return s_serverManager;
        }
    }

    /// <summary>Creates the manager (Java's private constructor: <c>startEnvironment</c> only).</summary>
    private AdempiereServerMgr()
    {
        StartEnvironment();
    }

    /// <summary>The running servers (port-only accessor).</summary>
    public IReadOnlyList<AdempiereServer> GetServers() => m_servers;

    /// <summary>The start time (Java <c>getStartTime</c>).</summary>
    public DateTime GetStartTime() => m_startTime;

    /// <summary>
    /// Starts the environment (Java <c>startEnvironment</c>): the ported startup in server role, the current date context and the
    /// server session row.
    /// </summary>
    private void StartEnvironment()
    {
        _ = Compiere.Adempiere.Startup(false);
        Env.SetContext(Env.GetCtx(), "#Date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture));
        Log.Info("");

        //	Set Session (Java: MSession.get(ctx, true), web store off, WebSession "Server").
        //	The generated X_AD_Session.WebSession column is read-only and MSession exposes only SetWebStoreSession, so the port records the
        //	server session without the "Server" marker (documented substitution).
        try
        {
            var session = MSession.Get(Env.GetCtx(), true);
            session?.SetWebStoreSession(false);
            session?.SaveEx();
        }
        catch (Exception exception)
        {
            Log.Warning("startEnvironment - session: " + exception.Message);
        }
    }

    /// <summary>
    /// Starts one server per active scheduler row (Java <c>startServers</c>, partial - see the type remarks).
    /// </summary>
    /// <returns>whether every started server is alive.</returns>
    private bool StartServers()
    {
        Log.Info("");
        var schedulerModels = MScheduler.GetActive(Env.GetCtx());
        foreach (var schedulerModel in schedulerModels)
        {
            var server = AdempiereServerFactory.Create(schedulerModel);
            if (server is null)
            {
                continue;
            }

            server.Start();
            m_servers.Add(server);
        }

        var acctModels = MAcctProcessor.GetActive(Env.GetCtx());
        foreach (var acctModel in acctModels)
        {
            var acctServer = AdempiereServerFactory.Create(acctModel);
            if (acctServer is null)
            {
                continue;
            }

            acctServer.Start();
            m_servers.Add(acctServer);
        }

        var workflowModels = MWorkflowProcessor.GetActive(Env.GetCtx());
        foreach (var workflowModel in workflowModels)
        {
            var workflowServer = AdempiereServerFactory.Create(workflowModel);
            if (workflowServer is null)
            {
                continue;
            }

            workflowServer.Start();
            m_servers.Add(workflowServer);
        }

        var alertModels = MAlertProcessor.GetActive(Env.GetCtx());
        foreach (var alertModel in alertModels)
        {
            var alertServer = AdempiereServerFactory.Create(alertModel);
            if (alertServer is null)
            {
                continue;
            }

            alertServer.Start();
            m_servers.Add(alertServer);
        }

        var requestModels = MRequestProcessor.GetActive(Env.GetCtx());
        foreach (var requestModel in requestModels)
        {
            var requestServer = AdempiereServerFactory.Create(requestModel);
            if (requestServer is null)
            {
                continue;
            }

            requestServer.Start();
            m_servers.Add(requestServer);
        }

        var projectModels = global::Adempiere.Eevolution.Model.MProjectProcessor.GetActive(Env.GetCtx());
        foreach (var projectModel in projectModels)
        {
            var projectServer = AdempiereServerFactory.Create(projectModel);
            if (projectServer is null)
            {
                continue;
            }

            projectServer.Start();
            m_servers.Add(projectServer);
        }

        var impModels = MIMPProcessor.GetActive(Env.GetCtx());
        foreach (var impModel in impModels)
        {
            var impServer = AdempiereServerFactory.Create(impModel);
            if (impServer is null)
            {
                continue;
            }

            impServer.Start();
            m_servers.Add(impServer);
        }

        var ldapModels = MLdapProcessor.GetActive(Env.GetCtx());
        foreach (var ldapModel in ldapModels)
        {
            var ldapServer = AdempiereServerFactory.Create(ldapModel);
            if (ldapServer is null)
            {
                continue;
            }

            ldapServer.Start();
            m_servers.Add(ldapServer);
        }

        Log.Info("#" + m_servers.Count + " scheduler/accounting/workflow/alert/request/project/replication/ldap server(s) started");
        return StartAll();
    }

    /// <summary>Restarts every server (Java <c>restartServices</c>).</summary>
    public void RestartServices()
    {
        Log.Info("#" + m_servers.Count);
        Destroy();
        _ = StartServers();
    }

    /// <summary>Starts every server that is not running (Java <c>startAll</c>).</summary>
    /// <returns>whether nothing is stopped.</returns>
    public bool StartAll()
    {
        Log.Info("");
        foreach (var server in m_servers)
        {
            try
            {
                if (!server.IsAlive())
                {
                    server.Start();
                }
            }
            catch (Exception exception)
            {
                Log.Severe("startAll - " + server + ": " + exception.Message);
            }
        }

        var running = 0;
        var stopped = 0;
        foreach (var server in m_servers)
        {
            if (server.IsAlive())
            {
                Log.Info("Alive: " + server);
                running++;
            }
            else
            {
                Log.Warning("Dead: " + server);
                stopped++;
            }
        }

        Log.Fine("Running=" + running + ", Stopped=" + stopped);
        return stopped == 0;
    }

    /// <summary>Stops and clears every server (Java <c>destroy</c>).</summary>
    public void Destroy()
    {
        foreach (var server in m_servers)
        {
            try
            {
                server.Interrupt();
            }
            catch (Exception exception)
            {
                Log.Warning("destroy - " + server + ": " + exception.Message);
            }
        }

        m_servers.Clear();
    }

    /// <summary>Stops a specific server (Java <c>stop</c>).</summary>
    /// <param name="serverName">the server's processor name.</param>
    /// <returns>whether a server matched.</returns>
    public bool Stop(string? serverName)
    {
        for (var i = 0; i < m_servers.Count; i++)
        {
            var server = m_servers[i];
            if (!string.Equals(server.GetProcessorName(), serverName, StringComparison.Ordinal))
            {
                continue;
            }

            server.Interrupt();
            m_servers.RemoveAt(i);
            return true;
        }

        return false;
    }

    /// <summary>The manager's status string (Java <c>toString</c>).</summary>
    /// <returns>the status.</returns>
    public override string ToString()
    {
        var text = new System.Text.StringBuilder("AdempiereServerMgr[");
        _ = text.Append(m_servers.Count).Append(" servers, started ").Append(m_startTime.ToString("s"));
        foreach (var server in m_servers)
        {
            _ = text.Append(Environment.NewLine).Append("  ").Append(server);
        }

        return text.Append(']').ToString();
    }
}