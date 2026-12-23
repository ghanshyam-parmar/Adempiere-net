using System.Data;
using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// A database connection exposing the JDBC-style transaction API that ADempiere relies on
/// (<c>autoCommit</c>, <c>commit()</c>, <c>rollback()</c>, savepoints), implemented over
/// <see cref="DbConnection"/>/<see cref="DbTransaction"/>.
/// </summary>
/// <remarks>
/// This type is the .NET counterpart of <c>java.sql.Connection</c> as used by <see cref="Trx"/> and
/// <see cref="DB"/>. ADO.NET transactions are object-based rather than connection-flagged, so the wrapper starts the
/// <see cref="DbTransaction"/> lazily on the first command and keeps commit/rollback/savepoint semantics identical to
/// the Java code.
/// </remarks>
public sealed class TransactionConnection : IDisposable
{
    private static long savepointCounter;

    private readonly IsolationLevel isolationLevel;
    private DbTransaction? transaction;
    private bool disposed;

    /// <summary>Wraps and opens <paramref name="connection"/>.</summary>
    public TransactionConnection(
        DbConnection connection,
        bool autoCommit,
        IsolationLevel isolationLevel = IsolationLevel.Unspecified)
    {
        ArgumentNullException.ThrowIfNull(connection);

        Connection = connection;
        AutoCommit = autoCommit;
        this.isolationLevel = isolationLevel;

        if (Connection.State != ConnectionState.Open)
        {
            Connection.Open();
        }
    }

    /// <summary>The underlying connection.</summary>
    public DbConnection Connection { get; }

    /// <summary>Whether statements are committed immediately.</summary>
    public bool AutoCommit { get; }

    /// <summary>Whether an explicit transaction is in progress.</summary>
    public bool HasTransaction => transaction is not null;

    /// <summary>Creates a command bound to this connection (and to its transaction, if one is required).</summary>
    public DbCommand CreateCommand(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);

        if (!AutoCommit)
        {
            EnsureTransaction();
        }

        var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        return command;
    }

    /// <summary>Starts (once) and returns the explicit transaction.</summary>
    public DbTransaction EnsureTransaction()
    {
        if (AutoCommit)
        {
            throw new InvalidOperationException(
                "An auto-commit connection cannot start an explicit transaction.");
        }

        return transaction ??= BeginTransaction();
    }

    /// <summary>Commits the pending transaction; a no-op when none is in progress.</summary>
    public void Commit()
    {
        if (transaction is null)
        {
            return;
        }

        transaction.Commit();
        transaction.Dispose();
        transaction = null;
    }

    /// <summary>Rolls back the pending transaction; a no-op when none is in progress.</summary>
    public void Rollback()
    {
        if (transaction is null)
        {
            return;
        }

        transaction.Rollback();
        transaction.Dispose();
        transaction = null;
    }

    /// <summary>Creates a savepoint inside the current transaction.</summary>
    /// <param name="name">Savepoint name; a generated one is used when <see langword="null"/> or empty.</param>
    /// <returns>The savepoint name, to be passed back to <see cref="RollbackToSavepoint"/>.</returns>
    public string SetSavepoint(string? name)
    {
        var savepoint = string.IsNullOrEmpty(name)
            ? "sp_" + Interlocked.Increment(ref savepointCounter).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : name!;

        EnsureTransaction().Save(savepoint);
        return savepoint;
    }

    /// <summary>Rolls back to a savepoint created with <see cref="SetSavepoint"/>.</summary>
    public void RollbackToSavepoint(string savepoint)
    {
        ArgumentException.ThrowIfNullOrEmpty(savepoint);

        var current = transaction
            ?? throw new InvalidOperationException("No transaction is in progress.");
        current.Rollback(savepoint);
    }

    /// <summary>Releases a savepoint; a no-op because ADO.NET has no <c>releaseSavepoint</c>.</summary>
    public void ReleaseSavepoint(string savepoint)
    {
        // ADO.NET has no equivalent of java.sql.Connection.releaseSavepoint; the savepoint is discarded
        // when the transaction ends. Kept so that ported call sites remain source-compatible.
    }

    /// <summary>Closes the underlying connection, discarding any uncommitted work.</summary>
    public void Close() => Dispose();

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        transaction?.Dispose();
        transaction = null;
        Connection.Dispose();
    }

    private DbTransaction BeginTransaction()
    {
        if (isolationLevel == IsolationLevel.Unspecified)
        {
            return Connection.BeginTransaction();
        }

        try
        {
            return Connection.BeginTransaction(isolationLevel);
        }
        catch (ArgumentException)
        {
            // The provider does not support the requested level (e.g. SQLite only supports Serializable).
            return Connection.BeginTransaction();
        }
        catch (InvalidOperationException)
        {
            return Connection.BeginTransaction();
        }
    }
}
