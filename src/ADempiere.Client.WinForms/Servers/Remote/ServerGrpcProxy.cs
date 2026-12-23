using Adempiere.Server.Grpc;
using GrpcClient = Adempiere.Server.Grpc.AdempiereServer.AdempiereServerClient;
using Compiere.Interfaces;
using Compiere.Process;
using Compiere.Util;
using Grpc.Net.Client;

namespace Compiere.Servers.Remote;

/// <summary>
/// Client-side <see cref="Server"/> implementation that calls the application server over gRPC.
/// </summary>
/// <remarks>
/// <para>This is the client half of the client/server pair: it plays the role of Java's RMI stub for <c>Server</c> (the object
/// <c>CConnection.getServer()</c> returns when the connection profile points at an application server). The server side is
/// <c>src/ADempiere.Server</c>.</para>
/// <para><b>Substitutions:</b> RMI/EJB + JNDI → gRPC over HTTP/2 (see <c>Protos/adempiere.proto</c>); the EJB exception mapping becomes
/// <see cref="Adempiere.Exceptions.AdempiereException"/> wrapping <see cref="Grpc.Core.RpcException"/>; <c>EMail</c> objects cannot cross the
/// wire, so the server ships its configured settings and the proxy rebuilds the manual <see cref="EMail"/> from them (the same values
/// <c>ServerBean.createEMail</c> returns in Java). All nine <see cref="Server"/> members are covered by the proto.</para>
/// <para>The endpoint is taken from the <c>ADEMPIERE_GRPC_URL</c> environment variable (port-only; Java's equivalent is the JNDI provider
/// URL in the connection profile).</para>
/// </remarks>
public sealed class ServerGrpcProxy : Server, IDisposable
{
    /// <summary>Environment variable holding the server address, e.g. <c>http://127.0.0.1:47100</c>.</summary>
    public const string UrlVariable = "ADEMPIERE_GRPC_URL";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ServerGrpcProxy));

    private readonly GrpcChannel m_channel;
    private readonly GrpcClient m_client;

    /// <summary>Creates the proxy for the given address.</summary>
    /// <param name="url">the server address (<c>http://host:port</c>).</param>
    public ServerGrpcProxy(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        //	Cleartext HTTP/2 (h2c) for the loopback server, like the server host uses.
        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
        m_channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions
        {
            HttpHandler = new System.Net.Http.SocketsHttpHandler { EnableMultipleHttp2Connections = true },
        });
        m_client = new GrpcClient(m_channel);
        Url = url;
    }

    /// <summary>The address this proxy talks to.</summary>
    public string Url { get; }

    /// <summary>Creates a proxy from the environment variable, or <see langword="null"/> when it is not set.</summary>
    /// <returns>the proxy, or <see langword="null"/>.</returns>
    public static ServerGrpcProxy? FromEnvironment()
    {
        var url = Environment.GetEnvironmentVariable(UrlVariable);
        return string.IsNullOrWhiteSpace(url) ? null : new ServerGrpcProxy(url);
    }

    /// <summary>Creates a proxy for the endpoint the connection profile (or the ADEMPIERE_GRPC_URL override) resolves to.</summary>
    /// <returns>the proxy, or <see langword="null"/> when no application server is configured.</returns>
    public static ServerGrpcProxy? FromConfiguredEndpoint()
    {
        var url = GrpcServerEndpoint.Resolve();
        return url is null ? null : new ServerGrpcProxy(url);
    }

    /// <summary>Round-trips the server status (also acts as the liveness test, Java <c>Status</c>/<c>Server.getStatus()</c>).</summary>
    /// <returns>the server status string.</returns>
    public string? GetStatus() => Call(() => m_client.GetStatus(new StatusRequest()).Status);

    /// <summary>The number of background servers the host runs (port-only member of the reply).</summary>
    /// <returns>the count.</returns>
    public int GetServerCount() => Call(() => m_client.GetStatus(new StatusRequest()).Servers);

    /// <inheritdoc />
    public string? PostImmediate(IDictionary<string, object?> ctx, int adClientId, int adTableId, int recordId,
        bool force, string? trxName)
    {
        _ = ctx;
        _ = trxName;
        var reply = Call(() => m_client.PostImmediate(new PostImmediateRequest
        {
            ClientId = adClientId,
            TableId = adTableId,
            RecordId = recordId,
            Force = force,
        }));
        return string.IsNullOrEmpty(reply.Result) ? null : reply.Result;
    }

    /// <inheritdoc />
    public ProcessInfo Process(IDictionary<string, object?> ctx, ProcessInfo pi)
    {
        _ = ctx;
        var reply = Call(() => m_client.RunProcess(new RunProcessRequest
        {
            ProcessId = pi.GetAD_Process_ID(),
            TableId = pi.GetTable_ID(),
            RecordId = pi.GetRecord_ID(),
        }));
        pi.SetError(reply.Error);
        pi.SetSummary(reply.Summary);
        if (reply.InstanceId != 0)
        {
            pi.SetAD_PInstance_ID(reply.InstanceId);
        }

        return pi;
    }

    /// <inheritdoc />
    public ProcessInfo Workflow(IDictionary<string, object?> ctx, ProcessInfo pi, int adWorkflowId)
    {
        _ = ctx;
        var reply = Call(() => m_client.RunWorkflow(new RunWorkflowRequest
        {
            ProcessId = pi.GetAD_Process_ID(),
            TableId = pi.GetTable_ID(),
            RecordId = pi.GetRecord_ID(),
            WorkflowId = adWorkflowId,
        }));
        pi.SetError(reply.Error);
        pi.SetSummary(reply.Summary);
        if (reply.InstanceId != 0)
        {
            pi.SetAD_PInstance_ID(reply.InstanceId);
        }

        return pi;
    }

    /// <inheritdoc />
    public EMail CreateEMail(IDictionary<string, object?> ctx, int adClientId, string? to, string? subject, string? message)
    {
        _ = ctx;
        return BuildMail(Call(() => m_client.CreateEMail(new CreateEMailRequest
        {
            ClientId = adClientId,
            To = to ?? string.Empty,
            Subject = subject ?? string.Empty,
            Message = message ?? string.Empty,
        })));
    }

    /// <inheritdoc />
    public EMail CreateEMail(IDictionary<string, object?> ctx, int adClientId, int adUserId, string? to,
        string? subject, string? message)
    {
        _ = ctx;
        return BuildMail(Call(() => m_client.CreateEMail(new CreateEMailRequest
        {
            ClientId = adClientId,
            UserId = adUserId,
            To = to ?? string.Empty,
            Subject = subject ?? string.Empty,
            Message = message ?? string.Empty,
        })));
    }

    /// <summary>Rebuilds the configured mail from the server's reply (the proto carries the settings, not the object graph).</summary>
    /// <param name="reply">the reply.</param>
    /// <returns>the mail.</returns>
    private static EMail BuildMail(EMailReply reply)
    {
        //	The 10-argument constructor is the ported "manual e-mail" skeleton (deprecated in Java as well, exactly what a reconstructed
        //	remote mail is).
#pragma warning disable CS0618
        return new EMail(reply.SmtpHost, reply.SmtpPort, reply.Protocol, reply.EncryptionType, reply.AuthMechanism,
            reply.From, reply.To, reply.Subject, reply.Message, reply.Html);
#pragma warning restore CS0618
    }

    /// <inheritdoc />
    public string? ExecuteTask(int adTaskId)
    {
        var reply = Call(() => m_client.ExecuteTask(new ExecuteTaskRequest { TaskId = adTaskId }));
        return string.IsNullOrEmpty(reply.Text) ? null : reply.Text;
    }

    /// <inheritdoc />
    public int CacheReset(string? tableName, int recordId)
        => Call(() => m_client.CacheReset(new CacheResetRequest { Table = tableName ?? string.Empty, RecordId = recordId }).Count);

    /// <inheritdoc />
    public ProcessInfo DbProcess(ProcessInfo processInfo, string? procedureName)
    {
        var reply = Call(() => m_client.DbProcess(new DbProcessRequest
        {
            ProcessId = processInfo.GetAD_Process_ID(),
            TableId = processInfo.GetTable_ID(),
            RecordId = processInfo.GetRecord_ID(),
            ProcedureName = procedureName ?? string.Empty,
        }));
        processInfo.SetError(reply.Error);
        processInfo.SetSummary(reply.Summary);
        if (reply.InstanceId != 0)
        {
            processInfo.SetAD_PInstance_ID(reply.InstanceId);
        }

        return processInfo;
    }

    /// <summary>Runs one RPC and wraps transport failures (Java wraps the remote exception in an <c>AdempiereException</c> as well).</summary>
    private T Call<T>(Func<T> rpc)
    {
        try
        {
            return rpc();
        }
        catch (Grpc.Core.RpcException exception)
        {
            throw new global::Adempiere.Exceptions.AdempiereException(
                "Application server " + Url + " - " + exception.StatusCode + ": " + exception.Status.Detail, exception);
        }
    }

    /// <summary>Closes the channel.</summary>
    public void Dispose() => m_channel.Dispose();

    /// <inheritdoc />
    public override string ToString() => "ServerGrpcProxy[" + Url + "]";
}
