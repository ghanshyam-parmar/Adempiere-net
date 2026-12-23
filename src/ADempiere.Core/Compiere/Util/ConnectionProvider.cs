using System.Data;
using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// Connection provider backed by any installed ADO.NET provider factory.
/// </summary>
/// <remarks>
/// This is the .NET equivalent of the connection-factory part of Java's <c>CConnection</c>. It does not add a second
/// pool: standard ADO.NET providers already pool connections. Configure it with a provider invariant name (for
/// example <c>Npgsql</c>, <c>Microsoft.Data.Sqlite</c> or <c>Microsoft.Data.SqlClient</c>) and the connection string.
/// </remarks>
public sealed class ConnectionProvider : IConnectionProvider
{
    private readonly DbProviderFactory factory;
    private readonly string connectionString;

    /// <summary>Creates a provider using an already-resolved ADO.NET factory.</summary>
    public ConnectionProvider(DbProviderFactory factory, string connectionString, DbProviderKind kind)
    {
        this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        this.connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        Kind = kind;
    }

    /// <summary>Creates a provider by looking up <paramref name="providerInvariantName"/> with ADO.NET.</summary>
    public ConnectionProvider(string providerInvariantName, string connectionString, DbProviderKind kind)
        : this(ResolveFactory(providerInvariantName), connectionString, kind)
    {
    }

    /// <summary>SQL dialect for this provider.</summary>
    public DbProviderKind Kind { get; }

    /// <inheritdoc />
    public bool IsOracle => Kind == DbProviderKind.Oracle;

/// <inheritdoc />
    public bool IsPostgreSQL => Kind == DbProviderKind.PostgreSql;

    /// <inheritdoc />
    public string GetDatabaseInfo() => $"{Kind} via {factory.GetType().FullName}";

    /// <inheritdoc />
    public TransactionConnection CreateConnection(bool autoCommit, IsolationLevel isolationLevel)
    {
        var connection = factory.CreateConnection()
            ?? throw new InvalidOperationException("The ADO.NET provider did not create a connection.");
        connection.ConnectionString = connectionString;

        try
        {
            return new TransactionConnection(connection, autoCommit, isolationLevel);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static DbProviderFactory ResolveFactory(string providerInvariantName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerInvariantName);

        try
        {
            return DbProviderFactories.GetFactory(providerInvariantName);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                $"ADO.NET provider '{providerInvariantName}' is not registered. " +
                "Install/reference its provider package or pass its DbProviderFactory instance.", ex);
        }
    }
}
