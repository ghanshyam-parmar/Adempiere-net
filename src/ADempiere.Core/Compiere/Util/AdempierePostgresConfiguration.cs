using System.Data;
using Npgsql;

namespace Compiere.Util;

/// <summary>
/// PostgreSQL connection settings corresponding to the ADempiere <c>CConnection</c> record.
/// </summary>
/// <remarks>
/// Network/firewall/app-server fields in that record are intentionally omitted: they are ADempiere Java server
/// tunneling settings, not PostgreSQL connection parameters. This class consumes <c>DBhost</c>, <c>DBport</c>,
/// <c>DBname</c>, <c>UID</c> and a secret supplied at runtime.
/// </remarks>
public sealed class AdempierePostgresConfiguration
{
    /// <summary>Database host. The supplied setup uses <c>server</c>.</summary>
    public string Host { get; init; } = "server";

    /// <summary>Database port. PostgreSQL's default is 5432.</summary>
    public int Port { get; init; } = 5432;

    /// <summary>Database name. The supplied setup uses <c>xe</c>.</summary>
    public string Database { get; init; } = "xe";

    /// <summary>Database login. The supplied setup uses <c>adempiere</c>.</summary>
    public string Username { get; init; } = "adempiere";

    /// <summary>
    /// PostgreSQL password. Set this at runtime (for example from <c>ADEMPIERE_DB_PASSWORD</c>); do not commit it.
    /// </summary>
    public string Password { get; init; } = "";

    /// <summary>Whether to require TLS. Defaults to PostgreSQL's provider default.</summary>
    public SslMode SslMode { get; init; } = SslMode.Prefer;

    /// <summary>Connection timeout in seconds.</summary>
    public int TimeoutSeconds { get; init; } = 15;

    /// <summary>Application name included in PostgreSQL connection metadata.</summary>
    public string ApplicationName { get; init; } = "ADempiere.NET";

    /// <summary>
    /// Creates and installs a PostgreSQL connection provider with the given credentials.
    /// </summary>
    public IConnectionProvider Configure()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Host);
        ArgumentException.ThrowIfNullOrWhiteSpace(Database);
        ArgumentException.ThrowIfNullOrWhiteSpace(Username);
        if (Port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(Port), Port, "Port must be in the range 1–65535.");
        }

        if (TimeoutSeconds < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(TimeoutSeconds), "Connection timeout must be positive.");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = Host,
            Port = Port,
            Database = Database,
            Username = Username,
            Password = Password,
            SslMode = SslMode,
            Timeout = TimeoutSeconds,
            ApplicationName = ApplicationName,
            Pooling = true
        };

        var provider = new ConnectionProvider(
            NpgsqlFactory.Instance,
            builder.ConnectionString,
            DbProviderKind.PostgreSql);
        DB.SetConnectionProvider(provider);
        return provider;
    }

    /// <summary>
    /// Builds configuration from the ADempiere-compatible environment variables, with defaults matching the
    /// supplied connection record. Password is read only from <c>ADEMPIERE_DB_PASSWORD</c>.
    /// </summary>
    public static AdempierePostgresConfiguration FromEnvironment()
    {
        var portText = Environment.GetEnvironmentVariable("ADEMPIERE_DB_PORT");
        var port = string.IsNullOrWhiteSpace(portText)
            ? 5432
            : int.TryParse(portText, out var parsedPort)
                ? parsedPort
                : throw new FormatException("ADEMPIERE_DB_PORT must be an integer.");

        var timeoutText = Environment.GetEnvironmentVariable("ADEMPIERE_DB_TIMEOUT");
        var timeout = string.IsNullOrWhiteSpace(timeoutText)
            ? 15
            : int.TryParse(timeoutText, out var parsedTimeout)
                ? parsedTimeout
                : throw new FormatException("ADEMPIERE_DB_TIMEOUT must be an integer.");

        return new AdempierePostgresConfiguration
        {
            Host = Environment.GetEnvironmentVariable("ADEMPIERE_DB_HOST") ?? "server",
            Port = port,
            Database = Environment.GetEnvironmentVariable("ADEMPIERE_DB_NAME") ?? "xe",
            Username = Environment.GetEnvironmentVariable("ADEMPIERE_DB_USER") ?? "adempiere",
            Password = Environment.GetEnvironmentVariable("ADEMPIERE_DB_PASSWORD") ?? "",
            TimeoutSeconds = timeout,
            SslMode = ParseSslMode(Environment.GetEnvironmentVariable("ADEMPIERE_DB_SSLMODE"))
        };
    }

    private static SslMode ParseSslMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return SslMode.Prefer;
        }

        return Enum.TryParse<SslMode>(value, ignoreCase: true, out var result)
            ? result
            : throw new FormatException("ADEMPIERE_DB_SSLMODE must be a valid Npgsql SslMode (for example Prefer or Require).");
    }
}
