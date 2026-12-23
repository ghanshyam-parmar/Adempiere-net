namespace Compiere.Servers.Remote;

/// <summary>
/// Resolves the application-server address the client talks to over gRPC.
/// </summary>
/// <remarks>
/// <para><b>Java parity.</b> Java builds the JNDI provider URL from the connection profile:
/// <c>CConnection.getInitialContextEnvironment(AppsHost, AppsPort, ...)</c> → <c>jnp://AppsHost:AppsPort</c> (default port from the
/// application-server implementation). The port substitutes gRPC for JNDI, so the address is
/// <c>http://AppsHost:AppsPort</c> with the profile's <c>AppsPort</c>; when the profile leaves the port at its default (the Java
/// <c>ASFactory</c> returns 0 in this code base) the port's server default <see cref="DefaultPort"/> (47100) is used.</para>
/// <para><b>Port-only override:</b> <c>ADEMPIERE_GRPC_URL</c> (e.g. <c>http://10.10.10.250:47100</c>) wins over the profile - the same
/// convenience as passing <c>-Djava.naming.provider.url</c> to a Java client.</para>
/// <para>The placeholder host <c>MyAppsServer</c> (Java's default) means "no application server configured"; the client then connects to the
/// database directly, exactly like Java.</para>
/// </remarks>
public static class GrpcServerEndpoint
{
    /// <summary>The port's application-server default port (the Java naming-service default is implementation-defined).</summary>
    public const int DefaultPort = 47100;

    /// <summary>The environment variable that overrides the profile (port-only).</summary>
    public const string UrlVariable = "ADEMPIERE_GRPC_URL";

    /// <summary>
    /// The address to use, or <see langword="null"/> when the profile names no application server and no override is set.
    /// </summary>
    /// <returns>e.g. <c>http://127.0.0.1:47100</c>, or <see langword="null"/>.</returns>
    public static string? Resolve()
    {
        var overrideUrl = Environment.GetEnvironmentVariable(UrlVariable);
        if (!string.IsNullOrWhiteSpace(overrideUrl))
        {
            return overrideUrl!.Trim();
        }

        var connection = Compiere.Db.Core.CConnection.Get();
        var appsHost = connection.GetAppsHost();
        if (string.IsNullOrWhiteSpace(appsHost)
            || appsHost.Equals("MyAppsServer", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var appsPort = connection.GetAppsPort();
        if (appsPort <= 0)
        {
            appsPort = DefaultPort;
        }

        return "http://" + appsHost + ":" + appsPort;
    }
}
