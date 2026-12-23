using System.Data;

namespace Compiere.Util;

/// <summary>
/// Supplies database connections to <see cref="DB"/>.
/// Takes the role that <c>org.compiere.db.CConnection</c> plays for the Java port: it owns the connection string,
/// the provider and the database brand, so <see cref="DB"/> itself stays provider-agnostic (Npgsql, SqlClient,
/// Sqlite, …).
/// </summary>
/// <remarks>
/// The Java <c>CConnection</c> additionally manages a connection pool, the Ini settings and (for the application
/// server) the remote connection. Those parts are not ported yet; a provider implementation can delegate to any
/// pooling mechanism it likes, since every returned <see cref="TransactionConnection"/> is owned and closed by the
/// caller exactly as in Java.
/// <para>
/// MySQL/MariaDB were dropped at the user's request (Java supports them), so the interface no longer declares
/// <c>IsMySQL</c>/<c>IsMariaDB</c>.
/// </para>
/// </remarks>
public interface IConnectionProvider
{
    /// <summary>Creates and opens a connection.</summary>
    /// <param name="autoCommit">Whether statements commit immediately.</param>
    /// <param name="isolationLevel">Requested isolation level; providers may fall back to their default.</param>
    TransactionConnection CreateConnection(bool autoCommit, IsolationLevel isolationLevel);

    /// <summary>Whether the database is Oracle.</summary>
    bool IsOracle { get; }

    /// <summary>Whether the database is PostgreSQL.</summary>
    bool IsPostgreSQL { get; }

    /// <summary>Returns a human-readable description of the connection (Java's <c>getDBInfo()</c>).</summary>
    string GetDatabaseInfo();
}
