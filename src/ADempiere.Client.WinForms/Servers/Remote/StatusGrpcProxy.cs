using Adempiere.Server.Grpc;
using Compiere.Interfaces;
using Grpc.Net.Client;
using GrpcClient = Adempiere.Server.Grpc.AdempiereServer.AdempiereServerClient;

namespace Compiere.Servers.Remote;

/// <summary>
/// Client-side <see cref="Status"/> implementation that reads the application server's status over gRPC.
/// </summary>
/// <remarks>
/// <para>Java resolves <c>adempiere/Status</c> through JNDI (EJB remote interface). The port has no JNDI provider, so the status is the
/// <c>AdempiereServer.GetStatus</c> RPC reply: the build version, the bean counter line and the database description.</para>
/// <para>The database fields (<c>GetDbType</c>/<c>GetDbHost</c>/<c>GetDbPort</c>/<c>GetDbName</c>/<c>GetDbUid</c>/<c>GetDbPwd</c>/
/// <c>GetFwHost</c>/<c>GetFwPort</c>/<c>GetConnectionURL</c>) come from the server's own <c>CConnection</c>, exactly like Java's
/// <c>StatusBean</c>; <c>CConnection.QueryAppsServerInfo</c> copies them with <c>UpdateInfoFromServer</c> (Java parity).</para>
/// </remarks>
public sealed class StatusGrpcProxy : Status, IDisposable
{
    private readonly GrpcChannel m_channel;
    private readonly GrpcClient m_client;
    private StatusReply? m_reply;

    /// <summary>Creates the status proxy for the given address.</summary>
    /// <param name="url">the server address.</param>
    public StatusGrpcProxy(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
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

    /// <summary>Creates a proxy from <c>ADEMPIERE_GRPC_URL</c>, or <see langword="null"/> when it is not set.</summary>
    /// <returns>the proxy, or <see langword="null"/>.</returns>
    public static StatusGrpcProxy? FromEnvironment()
    {
        var url = Environment.GetEnvironmentVariable(ServerGrpcProxy.UrlVariable);
        return string.IsNullOrWhiteSpace(url) ? null : new StatusGrpcProxy(url);
    }

    /// <summary>Creates a status proxy for the endpoint the connection profile (or the ADEMPIERE_GRPC_URL override) resolves to.</summary>
    /// <returns>the proxy, or <see langword="null"/> when no application server is configured.</returns>
    public static StatusGrpcProxy? FromConfiguredEndpoint()
    {
        var url = GrpcServerEndpoint.Resolve();
        return url is null ? null : new StatusGrpcProxy(url);
    }

    /// <summary>The status reply (cached after the first call).</summary>
    private StatusReply Reply => m_reply ??= m_client.GetStatus(new StatusRequest());

    /// <inheritdoc />
    public string? GetDateVersion() => Reply.Version;

    /// <inheritdoc />
    public string? GetMainVersion() => Reply.MainVersion;

    /// <inheritdoc />
    public string? GetDbType() => Reply.DbType;

    /// <inheritdoc />
    public string? GetDbHost() => Reply.DbHost;

    /// <inheritdoc />
    public int GetDbPort() => Reply.DbPort;

    /// <inheritdoc />
    public string? GetDbName() => Reply.DbName;

    /// <inheritdoc />
    public string? GetConnectionURL() => Reply.ConnectionUrl;

    /// <inheritdoc />
    public string? GetDbUid() => Reply.DbUid;

    /// <inheritdoc />
    public string? GetDbPwd() => Reply.DbPwd;

    /// <inheritdoc />
    public string? GetFwHost() => Reply.FwHost;

    /// <inheritdoc />
    public int GetFwPort() => Reply.FwPort;

    /// <inheritdoc />
    public int GetVersionCount() => 1;

    /// <inheritdoc />
    public int GetDatabaseCount() => 1;

    /// <inheritdoc />
    public string? GetStatus() => Reply.Status;

    /// <summary>The database description the server reports (port-only accessor).</summary>
    /// <returns>the description, e.g. <c>PostgreSql via Npgsql.NpgsqlFactory</c>.</returns>
    public string? GetDatabaseInfo() => Reply.Database;

    /// <summary>Closes the channel.</summary>
    public void Dispose() => m_channel.Dispose();
}
