using System.Data.Common;

namespace Compiere.Db.Core;

/// <summary>
/// A <see cref="DbDataSource"/> that creates connections through a <see cref="DbProviderFactory"/>.
/// Port-only helper: Java's HikariCP pools every database the same way, while .NET lets a provider implement
/// <c>DbProviderFactory.CreateDataSource</c> — and most providers (the bundled Oracle provider included) still return
/// <see langword="null"/> from it. The database classes then wrap the same connection string in this data source, so the
/// shared pool path (<c>GetFromConnectionPool</c>) works unchanged for every provider.
/// </summary>
/// <remarks>
/// <para>
/// Java counterpart: none — HikariCP's <c>HikariDataSource</c> was configured with the driver URL and credentials in
/// <c>DB_*.getDataSource(CConnection)</c>. This class keeps that contract (<see cref="ConnectionString"/>, a connection per
/// <see cref="DbDataSource.CreateConnection"/> call) without a third-party pool, which is exactly the fallback the other
/// database classes use when the provider cannot create a native data source.
/// </para>
/// <para>
/// Connections are created and opened on demand; the provider's own pooling (Oracle's connection pool is part of the
/// provider) therefore still applies.
/// </para>
/// </remarks>
public sealed class DriverDbDataSource : DbDataSource
{
    private readonly DbProviderFactory m_factory;
    private readonly string m_connectionString;

    /// <summary>Creates the data source for a provider factory and a connection string.</summary>
    /// <param name="factory">the provider factory (for example <see cref="DB_Oracle.GetDriver"/>).</param>
    /// <param name="connectionString">the provider connection string (data source plus credentials).</param>
    public DriverDbDataSource(DbProviderFactory factory, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        m_factory = factory;
        m_connectionString = connectionString;
    }

    /// <inheritdoc />
    public override string ConnectionString => m_connectionString;

    /// <inheritdoc />
    protected override DbConnection CreateDbConnection()
    {
        var connection = m_factory.CreateConnection()
                         ?? throw new InvalidOperationException("Provider cannot create a connection");
        connection.ConnectionString = m_connectionString;
        return connection;
    }
}
