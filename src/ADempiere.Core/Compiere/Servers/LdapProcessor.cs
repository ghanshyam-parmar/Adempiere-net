using System.Net;
using System.Net.Sockets;
using Compiere.Model;
using Compiere.Servers.Ldap;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// LDAP server background worker: opens the LDAP port of the <c>AD_LdapProcessor</c> row and hands every accepted socket to a
/// <see cref="LdapConnectionHandler"/>; writes the <c>AD_LdapProcessorLog</c> row each run.
/// </summary>
/// <remarks>
/// Port of <c>org.compiere.ldap.LdapProcessor</c> (serverRoot, 146 Java lines). Java's <c>java.net.ServerSocket</c> →
/// <see cref="TcpListener"/>; <c>AdempiereServer</c>'s sleep/run loop is the ported base class. The log row uses the model constructor
/// (added to <c>MLdapProcessorLog</c>) and the same reference <c>#runCount - elapsed</c> as Java.
/// </remarks>
public class LdapProcessor : AdempiereServer
{
    /// <summary>The <c>AD_LdapProcessor</c> row (Java <c>m_model</c>).</summary>
    private readonly MLdapProcessor m_model;

    /// <summary>Last summary (Java <c>m_summary</c>).</summary>
    private string m_summary = string.Empty;

    /// <summary>The listening socket (Java <c>m_serverSocket</c>).</summary>
    private TcpListener? m_serverSocket;

    /// <summary>Accepted connections in the current run (Java <c>m_counter</c>).</summary>
    private int m_counter;

    /// <summary>Creates the LDAP processor for its dictionary row (Java <c>LdapProcessor(MLdapProcessor)</c>: super(model, 300)).</summary>
    /// <param name="model">the <c>AD_LdapProcessor</c> row.</param>
    public LdapProcessor(MLdapProcessor model)
        : base(model.Name)
    {
        m_model = model;
        SetProcessor(model);
        //	Java: super(model, 300) - 300 second initial nap.
        SetSleepSeconds(300);
    }

    /// <summary>The dictionary row (port-only accessor).</summary>
    public MLdapProcessor GetModel() => m_model;

    /// <inheritdoc />
    public override string? GetProcessorName() => m_model.Name;

    /// <inheritdoc />
    public override bool CanDoWork()
    {
        //	Java AdempiereServer.run: nextWork comes from getDateNextRun(true).
        var dateNextRun = m_model.GetDateNextRun(true);
        return dateNextRun is null || DateTime.Now >= dateNextRun.Value;
    }

    /// <inheritdoc />
    public override bool DoWork()
    {
        //	Close socket.
        if (m_serverSocket is not null)
        {
            try
            {
                m_serverSocket.Stop();
            }
            catch (Exception exception)
            {
                Log.Log(LogLevel.Warning, "close socket - " + exception.Message, exception);
            }
        }

        m_counter = 0;
        m_summary = m_model.ToString() + " - ";

        try
        {
            m_serverSocket = new TcpListener(IPAddress.Any, m_model.LdapPort);
            m_serverSocket.Start();
            Log.Info("Opened Port=" + m_model.LdapPort);
            while (!m_interrupted)
            {
                var socket = m_serverSocket.AcceptSocket(); //	waits for connection
                Log.Fine("Connection on Port=" + m_model.LdapPort);
                var handler = new LdapConnectionHandler(socket, m_model);
                handler.Start();
                m_counter++;
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Warning, "Port=" + m_model.LdapPort, exception);
            m_summary += exception.ToString();
        }

        m_summary += "; " + m_model.GetInfo();

        var deleted = m_model.DeleteLog();
        m_summary += "; Logs deleted=" + deleted;
        if (m_model.Get_TrxName() is null)
        {
            Trx.Run(trxName => AddLdapProcessorLog(trxName));
        }
        else
        {
            AddLdapProcessorLog(m_model.Get_TrxName());
        }

        return true;
    }

    private void AddLdapProcessorLog(string? trxName)
    {
        var ldapProcessorLog = new MLdapProcessorLog(m_model, m_summary, trxName);
        ldapProcessorLog.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
        ldapProcessorLog.SaveEx();
    }

    /// <summary>The server info line (Java <c>getServerInfo</c>).</summary>
    public string GetServerInfo()
        => "#" + GetWorkCount() + " - Last=" + m_summary + "; Counter=" + m_counter + "; " + m_model.GetInfo();

    /// <inheritdoc />
    public override string ToString() => "LdapProcessor[" + m_model.Name + ", " + GetStatistics() + "]";
}
