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
/// <para>The database fields (<c>GetDbHost</c>/<c>GetDbPort</c>/<c>GetDbName</c>/<c>GetDbUid</c>/<c>GetDbPwd</c>) are empty on purpose: the port
/// keeps the client's own connection settings instead of taking them from the server (documented in <c>CConnection.QueryAppsServerInfo</c>),
/// so <c>UpdateInfoFromServer</c> is not fed from this object.</para>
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

    /// <summary>The status reply (cached after the first call).</summary>
    private StatusReply Reply => m_reply ??= m_client.GetStatus(new StatusRequest());

    /// <inheritdoc />
    public string? GetDateVersion() => Reply.Version;

    /// <inheritdoc />
    public string? GetMainVersion() => Reply.Version;

    /// <inheritdoc />
    public string? GetDbType() => string.Empty;

    /// <inheritdoc />
    public string? GetDbHost() => string.Empty;

    /// <inheritdoc />
    public int GetDbPort() => 0;

    /// <inheritdoc />
    public string? GetDbName() => string.Empty;

    /// <inheritdoc />
    public string? GetConnectionURL() => "gRPC " + Url;

    /// <inheritdoc />
    public string? GetDbUid() => string.Empty;

    /// <inheritdoc />
    public string? GetDbPwd() => string.Empty;

    /// <inheritdoc />
    public string? GetFwHost() => string.Empty;

    /// <inheritdoc />
    public int GetFwPort() => 0;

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
