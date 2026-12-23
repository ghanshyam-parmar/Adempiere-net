using System.Collections.Concurrent;
using System.Data;
using Adempiere.Exceptions;

namespace Compiere.Util;

/// <summary>
/// Named transaction manager.
/// ADO.NET port of <c>org.compiere.util.Trx</c> using <see cref="TransactionConnection"/> rather than JDBC's
/// connection-scoped auto-commit API.
/// </summary>
/// <remarks>
/// The transaction itself is started lazily when the first command is created. <see cref="Start"/> marks the
/// transaction active (as in Java) but does not open a DB connection. Calls to the static run helper commit only
/// transactions they created; when passed an existing transaction name they use a savepoint and roll back only to
/// that savepoint on failure.
/// </remarks>
public sealed class Trx : IDisposable
{
    /// <summary>Java's null transaction-name marker.</summary>
    public const string? TRXNAME_None = null;

    private static readonly ConcurrentDictionary<string, Trx> Cache = new(StringComparer.Ordinal);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Trx));

    private readonly object sync = new();
    private TransactionConnection? connection;
    private bool active;
    private long startTimestamp;
    private bool closed;

    private Trx(string trxName) => TrxName = trxName;

    /// <summary>The unique transaction name.</summary>
    public string TrxName { get; }

    /// <summary>Returns whether a transaction scope is currently active.</summary>
    public bool IsActive
    {
        get
        {
            lock (sync)
            {
                return active;
            }
        }
    }

    /// <summary>Transaction start time, or <see langword="null"/> before it has been started.</summary>
    public DateTimeOffset? StartTime
    {
        get
        {
            lock (sync)
            {
                return startTimestamp == 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(startTimestamp);
            }
        }
    }

    /// <summary>Gets a named transaction and optionally creates it.</summary>
    public static Trx? Get(string trxName, bool createNew = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trxName);
        if (Cache.TryGetValue(trxName, out var trx))
        {
            return trx;
        }

        if (!createNew)
        {
            return null;
        }

        return Cache.GetOrAdd(trxName, static name => new Trx(name));
    }

    /// <summary>Creates a unique transaction name and registers it.</summary>
    public static string CreateTrxName(string? prefix = null)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            prefix = "Trx";
        }

        var name = prefix + "_" + Guid.NewGuid().ToString("D");
        _ = Get(name, createNew: true);
        return name;
    }

    /// <summary>Returns a snapshot of registered transactions that are active.</summary>
    public static IReadOnlyList<Trx> GetActiveTransactions()
        => Cache.Values.Where(static trx => trx.IsActive).ToArray();

    /// <summary>Returns the transaction connection, creating a non-auto-commit connection if needed.</summary>
    public TransactionConnection GetConnection()
    {
        lock (sync)
        {
            ThrowIfClosed();
            connection ??= DB.GetConnectionID();
            if (!active)
            {
                StartCore();
            }

            return connection;
        }
    }

    /// <summary>Returns the existing connection, optionally creating it.</summary>
    public TransactionConnection? GetConnection(bool createNew)
    {
        lock (sync)
        {
            ThrowIfClosed();
            if (connection is null && createNew)
            {
                connection = DB.GetConnectionID();
            }

            if (connection is not null && !active)
            {
                StartCore();
            }

            return connection;
        }
    }

    /// <summary>Starts the transaction scope, returning false if already active.</summary>
    public bool Start()
    {
        lock (sync)
        {
            ThrowIfClosed();
            if (active)
            {
                Log.Warning("Transaction in progress " + TrxName);
                return false;
            }

            StartCore();
            return true;
        }
    }

    /// <summary>Commits the current transaction.</summary>
    /// <returns>True if a transaction was committed, false when no connection existed or a suppressed failure occurred.</returns>
    public bool Commit(bool throwException)
    {
        lock (sync)
        {
            ThrowIfClosed();
            if (connection is null)
            {
                active = false;
                return false;
            }

            try
            {
                connection.Commit();
                active = false;
                return true;
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, TrxName, ex);
                active = false;
                if (throwException)
                {
                    throw;
                }

                return false;
            }
        }
    }

    /// <summary>Convenience commit that suppresses provider exceptions.</summary>
    public bool Commit() => Commit(throwException: false);

    /// <summary>Rolls back the current transaction.</summary>
    public bool Rollback(bool throwException)
    {
        lock (sync)
        {
            ThrowIfClosed();
            if (connection is null)
            {
                active = false;
                return false;
            }

            try
            {
                connection.Rollback();
                active = false;
                return true;
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, TrxName, ex);
                active = false;
                if (throwException)
                {
                    throw;
                }

                return false;
            }
        }
    }

    /// <summary>Rolls back without propagating provider exceptions.</summary>
    public bool Rollback() => Rollback(throwException: false);

    /// <summary>Creates a named or generated savepoint.</summary>
    public string? SetSavepoint(string? name = null)
    {
        var trxConnection = GetConnection(createNew: true);
        return trxConnection?.SetSavepoint(name);
    }

    /// <summary>Rolls back to the provided savepoint.</summary>
    public bool Rollback(string savepoint, bool throwException = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(savepoint);

        lock (sync)
        {
            ThrowIfClosed();
            if (connection is null)
            {
                return false;
            }

            try
            {
                connection.RollbackToSavepoint(savepoint);
                return true;
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, TrxName, ex);
                if (throwException)
                {
                    throw;
                }

                return false;
            }
        }
    }

    /// <summary>Releases a savepoint when supported by the provider.</summary>
    public void ReleaseSavepoint(string savepoint)
    {
        lock (sync)
        {
            ThrowIfClosed();
            connection?.ReleaseSavepoint(savepoint);
        }
    }

    /// <summary>
    /// Closes and unregisters this transaction. For compatibility with Java, an active transaction is committed
    /// before close; prefer explicit commit/rollback in new code.
    /// </summary>
    public bool Close()
    {
        lock (sync)
        {
            if (closed)
            {
                return true;
            }

            if (active)
            {
                _ = Commit(throwException: false);
            }

            Cache.TryRemove(new KeyValuePair<string, Trx>(TrxName, this));
            connection?.Close();
            connection = null;
            active = false;
            closed = true;
            return true;
        }
    }

    /// <summary>Runs a callback in a new transaction; failure rolls it back and rethrows.</summary>
    public static void Run(TrxRunnable runnable)
    {
        ArgumentNullException.ThrowIfNull(runnable);
        Run(trxName: null, runnable: runnable);
    }

    /// <summary>Runs a delegate callback in a new transaction.</summary>
    public static void Run(Action<string> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Run(trxName: null, runnable: new DelegateTrxRunnable(action));
    }

    /// <summary>Runs a callback in an existing transaction or creates a new one when name is null.</summary>
    public static void Run(string? trxName, TrxRunnable runnable)
    {
        ArgumentNullException.ThrowIfNull(runnable);

        var localTrx = trxName is null;
        trxName ??= CreateTrxName("TrxRun");
        var trx = Get(trxName, createNew: true)!;
        string? savepoint = null;

        try
        {
            if (!localTrx)
            {
                savepoint = trx.SetSavepoint();
            }

            runnable.Run(trxName);

            if (localTrx && !trx.Commit(throwException: true))
            {
                throw new InvalidOperationException($"Could not commit transaction '{trxName}'.");
            }
        }
        catch (Exception ex)
        {
            if (localTrx)
            {
                _ = trx.Rollback();
            }
            else if (savepoint is not null)
            {
                _ = trx.Rollback(savepoint, throwException: false);
            }

            if (ex is AdempiereException or InvalidOperationException or ArgumentException)
            {
                throw;
            }

            throw new AdempiereException(ex);
        }
        finally
        {
            if (localTrx)
            {
                trx.Close();
            }
        }
    }

    /// <summary>Runs a callback in a named transaction using a delegate.</summary>
    public static void Run(string? trxName, Action<string> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Run(trxName, runnable: new DelegateTrxRunnable(action));
    }

    /// <summary>Releases connection and registry state. Equivalent to <see cref="Close"/>.</summary>
    public void Dispose() => Close();

    /// <inheritdoc />
    public override string ToString() => $"Trx[{TrxName},Active={IsActive}]";

    private void StartCore()
    {
        active = true;
        startTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    private void ThrowIfClosed()
    {
        if (closed)
        {
            throw new ObjectDisposedException(nameof(Trx), $"Transaction '{TrxName}' is closed.");
        }
    }

    private sealed class DelegateTrxRunnable(Action<string> action) : TrxRunnable
    {
        public void Run(string trxName) => action(trxName);
    }
}
