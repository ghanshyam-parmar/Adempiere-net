using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// A prepared statement over an ADO.NET <see cref="DbCommand"/>.
/// Takes the role of <c>org.compiere.util.CPreparedStatement</c>; the Java type is an RMI proxy wrapper
/// (<c>CStatementVO</c>/<c>ProxyFactory</c>), which has no equivalent here because the port talks to the database
/// in-process.
/// </summary>
public sealed class SqlStatement : IDisposable
{
    private readonly TransactionConnection? ownedConnection;

    /// <summary>Creates a statement.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="ownedConnection">Connection created for this statement only, disposed with it.</param>
    public SqlStatement(DbCommand command, TransactionConnection? ownedConnection)
    {
        Command = command ?? throw new ArgumentNullException(nameof(command));
        this.ownedConnection = ownedConnection;
    }

    /// <summary>The underlying command.</summary>
    public DbCommand Command { get; }

    /// <summary>Executes a non-query and returns the number of affected rows.</summary>
    public int ExecuteUpdate() => Command.ExecuteNonQuery();

    /// <summary>Executes the statement and returns the first column of the first row.</summary>
    public object? ExecuteScalar() => Command.ExecuteScalar();

    /// <summary>Executes the statement and returns a reader.</summary>
    public DbDataReader ExecuteReader() => Command.ExecuteReader();

    /// <inheritdoc />
    public void Dispose()
    {
        Command.Dispose();
        ownedConnection?.Dispose();
    }
}
