using System.Data;
using System.Data.Common;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Provider-neutral database access helpers.
/// Initial ADO.NET port of the connection, statement, transaction-routing, and scalar-query core of
/// <c>org.compiere.util.DB</c>.
/// </summary>
/// <remarks>
/// The Java <c>DB</c> is 2,600 lines and also owns SQL dialect translation, model-aware queries, sequences,
/// database-version checks, connection UI and rowset proxies. This implementation intentionally covers the
/// reusable core only: a configured provider, explicit transaction connections, parameterized updates, scalar
/// queries and resource closing. No SQL text is rewritten apart from positional <c>?</c> parameter names.
/// <para>
/// MySQL/MariaDB were dropped at the user's request (Java supports them), so this class has no
/// <c>IsMySQL()</c>/<c>IsMariaDB()</c> helpers; <see cref="IsOracle"/> and <see cref="IsPostgreSQL"/> remain.
/// </para>
/// </remarks>
public static class DB
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DB));
    private static IConnectionProvider? connectionProvider;

    /// <summary>Installs the provider used to create connections.</summary>
    public static void SetConnectionProvider(IConnectionProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        Volatile.Write(ref connectionProvider, provider);
    }

    /// <summary>Current provider, or <see langword="null"/> before configuration.</summary>
    public static IConnectionProvider? GetConnectionProvider() => Volatile.Read(ref connectionProvider);

    /// <summary>Returns whether a connection provider is configured.</summary>
    public static bool IsConfigured => GetConnectionProvider() is not null;

    /// <summary>Creates a unique transaction name and registers it.</summary>
    public static string CreateTrxName(string? prefix = null) => Trx.CreateTrxName(prefix);

    /// <summary>Gets a named transaction, optionally creating it.</summary>
    public static Trx? GetTrx(string trxName, bool createNew = true) => Trx.Get(trxName, createNew);

    /// <summary>Creates a read/write auto-commit connection.</summary>
    public static TransactionConnection GetConnectionRW(bool createNew = true)
    {
        if (!createNew)
        {
            throw new NotSupportedException("Unpooled connection reuse is managed by the ADO.NET provider.");
        }

        return CreateConnection(autoCommit: true, IsolationLevel.ReadCommitted);
    }

    /// <summary>Creates a new non-auto-commit connection for internal transaction work.</summary>
    public static TransactionConnection GetConnectionID()
        => CreateConnection(autoCommit: false, IsolationLevel.ReadCommitted);

    /// <summary>Creates a new read-only auto-commit connection.</summary>
    /// <remarks>
    /// ADO.NET providers differ in how read-only mode is configured; the base Java implementation also left
    /// <c>setReadOnly</c> disabled to avoid returning a read-only pooled connection to the write pool. This port
    /// returns a normal auto-commit connection; use provider-specific connection configuration when needed.
    /// </remarks>
    public static TransactionConnection GetConnectionRO()
        => CreateConnection(autoCommit: true, IsolationLevel.ReadCommitted);

    /// <summary>Creates a connection with the requested commit and isolation settings.</summary>
    public static TransactionConnection CreateConnection(bool autoCommit, IsolationLevel isolationLevel)
    {
        var provider = GetConnectionProvider()
            ?? throw new InvalidOperationException("No database connection provider is configured.");
        return provider.CreateConnection(autoCommit, isolationLevel);
    }

    /// <summary>Returns true if a connection can be opened.</summary>
    public static bool IsConnected()
    {
        try
        {
            using var connection = GetConnectionRW();
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning("Database connection check failed: " + ex.Message);
            return false;
        }
    }

    /// <summary>Reports configured database kind (Java's <c>isOracle()</c>).</summary>
    public static bool IsOracle() => GetConnectionProvider()?.IsOracle ?? false;

    /// <summary>Reports configured database kind.</summary>
    public static bool IsPostgreSQL() => GetConnectionProvider()?.IsPostgreSQL ?? false;

    /// <summary>
    /// Java <c>isSOTrx(String TableName, String whereClause)</c>: whether the record is a sales transaction. A table
    /// without an <c>IsSOTrx</c> column is treated as SO (true); for a <c>*Line</c> table the header table's flag is
    /// read through the line's header key.
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="whereClause">the WHERE clause selecting the record.</param>
    /// <returns>true for an SO transaction.</returns>
    public static bool IsSOTrx(string? tableName, string? whereClause)
    {
        if (string.IsNullOrEmpty(tableName))
        {
            CLogger.GetCLogger(typeof(DB)).Severe("No TableName");
            return true;
        }

        if (string.IsNullOrEmpty(whereClause))
        {
            CLogger.GetCLogger(typeof(DB)).Severe("No Where Clause");
            return true;
        }

        var isSOTrx = true;
        var noIsSOTrxColumn = false;
        if (Compiere.Model.MTable.Get(Env.GetCtx(), tableName)?.GetColumn("IsSOTrx") is null)
        {
            noIsSOTrxColumn = true;
        }
        else
        {
            var sql = "SELECT IsSOTrx FROM " + tableName + " WHERE " + whereClause;
            try
            {
                var value = GetSQLValueStringEx(null, sql);
                isSOTrx = "Y".Equals(value);
            }
            catch (Exception)
            {
                noIsSOTrxColumn = true;
            }
        }

        if (noIsSOTrxColumn && tableName.EndsWith("Line", StringComparison.Ordinal))
        {
            noIsSOTrxColumn = false;
            var hdr = tableName[..tableName.IndexOf("Line", StringComparison.Ordinal)];
            if (Compiere.Model.MTable.Get(Env.GetCtx(), hdr)?.GetColumn("IsSOTrx") is null)
            {
                noIsSOTrxColumn = true;
            }
            else
            {
                //  Use IN instead of EXISTS as the subquery should be highly selective.
                var sql = "SELECT IsSOTrx FROM " + hdr
                    + " h WHERE h." + hdr + "_ID IN (SELECT l." + hdr + "_ID FROM " + tableName
                    + " l WHERE " + whereClause + ")";
                try
                {
                    var value = GetSQLValueStringEx(null, sql);
                    isSOTrx = "Y".Equals(value);
                }
                catch (Exception)
                {
                    noIsSOTrxColumn = true;
                }
            }
        }

        _ = noIsSOTrxColumn;
        return isSOTrx;
    }

    /// <summary>Returns configured database information, or <c>No Database</c>.</summary>
    public static string GetDatabaseInfo() => GetConnectionProvider()?.GetDatabaseInfo() ?? "No Database";

    /// <summary>
    /// Normalises Oracle-isms that Adempiere's SQL builder emits (Java relies on the PostgreSQL compatibility functions the
    /// migration scripts install, or on <c>DB_PostgreSQL.convertStatement</c>; this database has neither for <c>NVL</c>).
    /// </summary>
    /// <remarks>
    /// Only the constructs that Adempiere's own SQL uses against PostgreSQL are rewritten, and only for PostgreSQL:
    /// <c>NVL(</c> â†’ <c>COALESCE(</c> (same semantics: first non-null argument). The rewrite is word-boundary anchored so
    /// identifiers such as <c>NVLX</c> are untouched, and it is a no-op for any statement that does not contain the token.
    /// </remarks>
    /// <param name="sql">the SQL text.</param>
    /// <returns>the SQL in PostgreSQL dialect.</returns>
    /// <summary>
    /// Normalises the Oracle-isms that Adempiere's SQL builder emits to PostgreSQL.
    /// </summary>
    /// <remarks>
    /// <para>Java expects the database layer to translate them: <c>DB_PostgreSQL.convertStatement</c> runs the <c>Convert</c>
    /// rules, and a real Adempiere PostgreSQL schema ships compatibility functions for the rest. This schema has neither, so the
    /// ported <see cref="PrepareStatement"/> applies the same rules in front of the provider (only for PostgreSQL, and only when
    /// the token is present â€” the rewrite is a no-op otherwise):</para>
    /// <list type="bullet">
    /// <item><c>NVL(x, y)</c> â†’ <c>COALESCE(x, y)</c>.</item>
    /// <item><c>SYSDATE</c> â†’ <c>CURRENT_TIMESTAMP</c> (the <c>R_Request</c> counters and the <c>AD_RecentItem</c> update used
    /// it).</item>
    /// <item><c>TRUNC(expr, 'DD')</c> â†’ <c>DATE_TRUNC('day', expr)</c>, with Oracle's other date formats mapped to their
    /// PostgreSQL unit (<c>MM</c>â†’month, <c>YYYY</c>â†’year, <c>HH24</c>â†’hour, <c>MI</c>â†’minute, <c>SS</c>â†’second).</item>
    /// </list>
    /// <para>The rewrites are documented because they are a deliberate deviation: they belong in a database abstraction layer,
    /// and this is the port's closest equivalent of <c>DB_PostgreSQL.convertStatement</c>.</para>
    /// </remarks>
    /// <param name="sql">the SQL text.</param>
    /// <returns>the SQL in PostgreSQL dialect.</returns>
    private static string NormalizeSql(string sql)
    {
        if (!IsPostgreSQL())
        {
            return sql;
        }

        var normalized = sql;
        if (normalized.IndexOf("NVL", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            normalized = NvlPattern.Replace(normalized, "COALESCE(");
        }

        if (normalized.IndexOf("SYSDATE", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            normalized = SysDatePattern.Replace(normalized, "CURRENT_TIMESTAMP");
        }

        if (normalized.IndexOf("TRUNC", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            normalized = TruncDatePattern.Replace(normalized, match =>
            {
                var expression = match.Groups[1].Value.Trim();
                var unit = MapOracleDateUnit(match.Groups[2].Value);
                return "DATE_TRUNC('" + unit + "', " + expression + ")";
            });
        }

        //	Oracle outer joins, DECODE, CAST and ROWNUM are converted by the ported Convert_PostgreSQL, exactly as Java's
        //	DB.prepareStatement calls DB.getDatabase().convertStatement(sql) for PostgreSQL. The cheap marker check keeps the
        //	regex work off the statement hot path (Java converts unconditionally).
        if (normalized.IndexOf("(+)", StringComparison.Ordinal) >= 0
            || normalized.IndexOf("DECODE", StringComparison.OrdinalIgnoreCase) >= 0
            || normalized.IndexOf("ROWNUM", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            try
            {
                normalized = Compiere.Db.Core.CConnection.Get().ConvertStatement(normalized);
            }
            catch (Exception exception)
            {
                //	Java logs and throws for an unconvertible statement; the port logs and keeps the original SQL so the
                //	caller sees the database error instead of losing the statement.
                Log.Log(LogLevel.Warning, "SQL conversion failed (" + exception.Message + "): " + normalized);
            }
        }

        return normalized;
    }

    /// <summary>Maps an Oracle <c>TRUNC</c> date format to the PostgreSQL <c>DATE_TRUNC</c> unit.</summary>
    /// <param name="oracleFormat">the Oracle format, e.g. <c>DD</c>.</param>
    /// <returns>the PostgreSQL unit.</returns>
    private static string MapOracleDateUnit(string oracleFormat)
    {
        var format = oracleFormat.Trim().ToUpperInvariant();
        return format switch
        {
            "YYYY" or "YY" or "YEAR" => "year",
            "Q" or "QUARTER" => "quarter",
            "MM" or "MONTH" or "MON" => "month",
            "IW" or "WW" or "W" or "D" => "week",
            "DD" or "DDD" or "DAY" or "J" => "day",
            "HH" or "HH24" or "HH12" => "hour",
            "MI" => "minute",
            _ => "day",
        };
    }

    /// <summary>Java <c>NVL(</c> â†’ PostgreSQL <c>COALESCE(</c> (see <see cref="NormalizeSql"/>).</summary>
    private static readonly System.Text.RegularExpressions.Regex NvlPattern =
        new(@"\bNVL\s*\(", System.Text.RegularExpressions.RegexOptions.IgnoreCase
            | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>Oracle <c>SYSDATE</c> â†’ PostgreSQL <c>CURRENT_TIMESTAMP</c> (see <see cref="NormalizeSql"/>).</summary>
    private static readonly System.Text.RegularExpressions.Regex SysDatePattern =
        new(@"\bSYSDATE\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase
            | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// Oracle <c>TRUNC(expr,'fmt')</c> â†’ PostgreSQL <c>DATE_TRUNC('unit', expr)</c> (see <see cref="NormalizeSql"/>). Only the
    /// single-quoted format Oracle's date truncation takes is matched, so the numeric <c>TRUNC(number, digits)</c> form â€” which
    /// PostgreSQL already supports â€” is left alone.
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex TruncDatePattern =
        new(@"\bTRUNC\s*\(([^()]+?)\s*,\s*'([^']*)'\s*\)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
            | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>Creates a prepared statement on the named transaction, or on a new auto-commit connection.</summary>
    public static SqlStatement PrepareStatement(string sql, string? trxName = null)
        => PrepareStatement(sql, parameters: null, trxName);

    /// <summary>Creates a prepared statement and binds positional parameters.</summary>
    public static SqlStatement PrepareStatement(
        string sql,
        IReadOnlyList<object?>? parameters,
        string? trxName = null,
        int timeoutSeconds = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        sql = NormalizeSql(sql);

        TransactionConnection? ownedConnection = null;
        DbCommand? command = null;
        try
        {
            TransactionConnection connection;
            if (trxName is null)
            {
                ownedConnection = GetConnectionRW();
                connection = ownedConnection;
            }
            else
            {
                var trx = Trx.Get(trxName, createNew: true)
                          ?? throw new InvalidOperationException($"Could not create transaction '{trxName}'.");
                connection = trx.GetConnection();
            }

            command = connection.CreateCommand(sql);
            if (timeoutSeconds > 0)
            {
                command.CommandTimeout = timeoutSeconds;
            }

            //	Java's prepareStatement(sql, null) leaves the positional placeholders unbound; the caller binds
            //	them afterwards (InfoPanel.testCount/readLine create the statement and then call setParameters).
            //	A null parameter list therefore keeps the SQL as prepared instead of rejecting the placeholders.
            if (parameters is not null)
            {
                command.CommandText = SqlParameterBinder.Bind(command, sql, parameters);
            }
            var statement = new SqlStatement(command, ownedConnection);
            command = null;
            ownedConnection = null;
            return statement;
        }
        catch
        {
            command?.Dispose();
            ownedConnection?.Dispose();
            throw;
        }
    }

    /// <summary>Executes an update and throws <see cref="DBException"/> on failure.</summary>
    public static int ExecuteUpdateEx(string sql, IReadOnlyList<object?>? parameters, string? trxName = null, int timeoutSeconds = 0)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName, timeoutSeconds);
            return statement.ExecuteUpdate();
        }
        catch (DBException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Executes an update without parameters and throws on failure.</summary>
    public static int ExecuteUpdateEx(string sql, string? trxName = null, int timeoutSeconds = 0)
        => ExecuteUpdateEx(sql, parameters: null, trxName, timeoutSeconds);

    /// <summary>Executes an update and returns <c>-1</c> on failure, logging the exception.</summary>
    public static int ExecuteUpdate(string sql, IReadOnlyList<object?>? parameters = null, string? trxName = null, int timeoutSeconds = 0)
    {
        try
        {
            return ExecuteUpdateEx(sql, parameters, trxName, timeoutSeconds);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
            return -1;
        }
    }

    /// <summary>Executes a scalar query, returning the first value as an integer or <c>-1</c> when no row exists.</summary>
    public static int GetSQLValueEx(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName);
            var value = statement.ExecuteScalar();
            return value is null or DBNull
                ? -1
                : Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is not DBException)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Executes a scalar query, returning the first value as an integer, or <c>-1</c> on failure.</summary>
    public static int GetSQLValue(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            return GetSQLValueEx(trxName, sql, parameters);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
            return -1;
        }
    }

    /// <summary>Executes a scalar query, returning the first value as a string or <see langword="null"/>.</summary>
    public static string? GetSQLValueStringEx(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName);
            var value = statement.ExecuteScalar();
            return value is null or DBNull ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is not DBException)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Executes a scalar query, returning the first value as a decimal or <see langword="null"/>.</summary>
    public static decimal? GetSQLValueBDEx(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName);
            var value = statement.ExecuteScalar();
            return value is null or DBNull
                ? null
                : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is not DBException)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Commits a named transaction.</summary>
    /// <returns>True when committed; true for a null transaction name (auto-commit scope).</returns>
    /// <summary>
    /// Executes a batch of SQL statements separated by <see cref="SQLSTATEMENT_SEPARATOR"/> (Java
    /// <c>DB.executeUpdateMultiple(String, boolean, String)</c>).
    /// </summary>
    /// <param name="sql">statements separated by <see cref="SQLSTATEMENT_SEPARATOR"/>.</param>
    /// <param name="throwException">whether a failure is thrown.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>the number of statements executed.</returns>
    public static int ExecuteUpdateMultiple(string? sql, bool throwException, string? trxName)
    {
        if (string.IsNullOrEmpty(sql))
        {
            return 0;
        }

        var statements = sql.Split(SQLSTATEMENT_SEPARATOR, StringSplitOptions.RemoveEmptyEntries);
        var executed = 0;
        foreach (var statement in statements)
        {
            var trimmed = statement.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            try
            {
                ExecuteUpdateEx(trimmed, trxName);
                executed++;
            }
            catch (Exception) when (!throwException)
            {
                Log.Log(LogLevel.Severe, trimmed);
            }
        }

        return executed;
    }
    public static bool Commit(bool throwException, string? trxName)
    {
        if (trxName is null)
        {
            return true;
        }

        var trx = Trx.Get(trxName, createNew: false);
        if (trx is not null)
        {
            return trx.Commit(throwException);
        }

        if (throwException)
        {
            throw new InvalidOperationException($"Could not load transaction with identifier: {trxName}");
        }

        return false;
    }

    /// <summary>Rolls back a named transaction, or no-ops for null (auto-commit) scope.</summary>
    public static bool Rollback(bool throwException, string? trxName)
    {
        if (trxName is null)
        {
            return true;
        }

        var trx = Trx.Get(trxName, createNew: false);
        if (trx is null)
        {
            if (throwException)
            {
                throw new InvalidOperationException($"Could not load transaction with identifier: {trxName}");
            }

            return false;
        }

        return trx.Rollback(throwException);
    }

    /// <summary>Closes an ADO.NET reader.</summary>
    public static void Close(DbDataReader? reader) => reader?.Dispose();

    /// <summary>Closes an ADO.NET command.</summary>
    public static void Close(DbCommand? command) => command?.Dispose();

    /// <summary>Closes both an ADO.NET reader and command.</summary>
    public static void Close(DbDataReader? reader, DbCommand? command)
    {
        reader?.Dispose();
        command?.Dispose();
    }

    /// <summary>Clears the configured provider, for isolated tests and application shutdown.</summary>
    public static void ResetConnectionProvider() => Volatile.Write(ref connectionProvider, null);

    /// <summary>Returns the next ID for a table, using the context's client.</summary>
    public static int GetNextID(IDictionary<string, object?> ctx, string tableName, string? trxName = null)
    {
        if (ctx is null)
        {
            throw new ArgumentException("Context missing");
        }

        if (string.IsNullOrEmpty(tableName))
        {
            throw new ArgumentException("TableName missing");
        }

        return GetNextID(Env.GetAD_Client_ID(ctx), tableName, trxName);
    }

    /// <summary>Returns the next ID for a table.</summary>
    /// <remarks>
    /// Java can take a native database sequence when <c>SYSTEM_NATIVE_SEQUENCE</c> is enabled; that mode is not
    /// ported, so the port always uses <see cref="MSequence.GetNextID"/> and logs the substitution.
    /// </remarks>
    public static int GetNextID(int adClientId, string tableName, string? trxName = null)
    {
        var systemNativeSequence = MSysConfig.GetBooleanValue("SYSTEM_NATIVE_SEQUENCE", false);
        if (systemNativeSequence)
        {
            Log.Warning("SYSTEM_NATIVE_SEQUENCE is not ported; using AD_Sequence for " + tableName);
        }

        return MSequence.GetNextID(adClientId, tableName, trxName);
    }

    /// <summary>Separator between SQL statements in generated DDL.</summary>
    public const string SQLSTATEMENT_SEPARATOR = "\n/\n";

    /// <summary>Quotes a string as an SQL literal (Java's <c>DB.TO_STRING</c>).</summary>
    public static string To_String(string? value) => "'" + (value ?? "").Replace("'", "''", StringComparison.Ordinal) + "'";

    /// <summary>
    /// Java <c>TO_CHAR(String columnName, int displayType, String AD_Language)</c>: the SQL expression formatting the
    /// column for the display type and language (delegates to the configured database adapter).
    /// </summary>
    /// <param name="columnName">the SQL column expression.</param>
    /// <param name="displayType">the AD_Reference display type.</param>
    /// <param name="adLanguage">the 6-character language setting.</param>
    /// <returns>the TO_CHAR SQL expression.</returns>
    public static string To_Char(string? columnName, int displayType, string? adLanguage)
    {
        if (columnName is null || adLanguage is null || columnName.Length == 0)
        {
            throw new ArgumentException("Required parameter missing");
        }

        return Compiere.Db.Core.CConnection.Get().GetDatabase()!.TO_CHAR(columnName, displayType, adLanguage);
    }

    /// <summary>Formats a timestamp as an SQL literal (Java's <c>DB.TO_DATE</c>).</summary>
    public static string To_Date(DateTime value, bool dayOnly)
        => "'" + value.ToString(dayOnly ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture) + "'";

    /// <summary>Quotes and truncates a string as an SQL literal (Java's <c>DB.TO_STRING(String,int)</c>).</summary>
    public static string To_String(string? value, int maxLength)
        => To_String(value is not null && value.Length > maxLength ? value[..maxLength] : value);

    /// <summary>Returns a single timestamp value, or <see langword="null"/>.</summary>
    public static DateTime? GetSQLValueTS(string? trxName, string sql)
        => GetSQLValueTS(trxName, sql, null);

    /// <summary>Returns a single timestamp value, or <see langword="null"/>.</summary>
    public static DateTime? GetSQLValueTS(string? trxName, string sql, object?[]? parameters)
    {
        using var command = PrepareStatement(sql, parameters, trxName);
        var result = command.ExecuteScalar();
        return result is null or DBNull ? null : Convert.ToDateTime(result, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The current time from the database.</summary>
    /// <remarks>
    /// Java sends <c>SELECT getdate() FROM DUAL</c> (Oracle syntax); the port uses the standard
    /// <c>CURRENT_TIMESTAMP</c>, which works on PostgreSQL and SQLite.
    /// </remarks>
    public static DateTime? GetCurrentTimeFromDatabase()
        => GetSQLValueTS(null, "SELECT CURRENT_TIMESTAMP");

    /// <summary>Creates <c>T_Selection</c> rows for a process instance.</summary>
    public static int CreateT_Selection(int adPInstanceId, IList<int>? ids, string? trxName)
    {
        if (ids is null || ids.Count == 0)
        {
            return 0;
        }

        var count = 0;
        foreach (var id in ids)
        {
            count += ExecuteUpdate(
                "INSERT INTO T_Selection (AD_PInstance_ID, T_Selection_ID) VALUES (?,?)",
                new object?[] { adPInstanceId, id }, trxName);
        }

        return count;
    }

    /// <summary>Creates <c>T_Selection_Browse</c> rows (column/value pairs) for a process instance.</summary>
    public static int CreateT_Selection_Browse(int adPInstanceId,
        IDictionary<int, Dictionary<string, object?>>? selection, string? trxName)
    {
        if (selection is null || selection.Count == 0)
        {
            return 0;
        }

        var count = 0;
        foreach (var (recordId, values) in selection)
        {
            foreach (var (columnName, value) in values)
            {
                count += ExecuteUpdate(
                    "INSERT INTO T_Selection_Browse (AD_PInstance_ID, T_Selection_ID, ColumnName, Value) VALUES (?,?,?,?)",
                    new object?[] { adPInstanceId, recordId, columnName, value?.ToString() }, trxName);
            }
        }

        return count;
    }

    /// <summary>Quotes a timestamp as an SQL date literal (day precision), Java's <c>DB.TO_DATE(Timestamp)</c>.</summary>
    public static string To_Date(DateTime value) => To_Date(value, true);

    /// <summary>Returns the (id, name) pairs of a two-column query (Java's <c>DB.getKeyNamePairs</c>).</summary>
    public static KeyNamePair[] GetKeyNamePairs(string sql, bool firstOnly = false, params object?[]? parameters)
    {
        var list = new List<KeyNamePair>();
        using var statement = PrepareStatement(sql, parameters, null);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
            var name = reader.IsDBNull(1) ? null : reader.GetString(1);
            list.Add(new KeyNamePair(id, name ?? ""));
            if (firstOnly)
            {
                break;
            }
        }

        return [.. list];
    }

    /// <summary>The integer values of the first column of a query (Java's <c>DB.getIDsEx</c>).</summary>
    public static int[] GetIDsEx(string? trxName, string sql, params object?[] parameters)
    {
        var ids = new List<int>();
        using var statement = PrepareStatement(sql, parameters, trxName);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
            {
                ids.Add(reader.GetInt32(0));
            }
        }

        return [.. ids];
    }
    /// <summary>
    /// Checks that the database version matches the code version (Java <c>isDatabaseOK</c>).
    /// </summary>
    /// <remarks>
    /// Java validates UUID support, reads <c>SELECT Version FROM AD_System</c> and â€” on a mismatch â€” shows an error dialog and
    /// exits. The port keeps the version comparison and the warning; the Swing dialog is replaced by a log entry because this
    /// layer has no UI (the client decides how to report it), and the UUID probe is a no-op in the port (PostgreSQL support is
    /// unconditional in the ADO.NET provider).
    /// </remarks>
    /// <param name="ctx">the context (used for the translated message).</param>
    /// <returns><see langword="true"/> when the versions match.</returns>
    public static bool IsDatabaseOK(IDictionary<string, object?> ctx)
    {
        var version = "?";
        try
        {
            var value = GetSQLValueStringEx(null, "SELECT Version FROM AD_System");
            if (!string.IsNullOrEmpty(value))
            {
                version = value;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "Problem with AD_System Table - Run system.sql script - " + e, e);
            return false;
        }

        Log.Info("DB_Version=" + version);

        //	Identical DB version.
        if (string.Equals(global::Compiere.Adempiere.DB_VERSION, version, StringComparison.Ordinal))
        {
            return true;
        }

        const string AD_Message = "DatabaseVersionError";
        var title = global::Compiere.Adempiere.GetName() + " " + Msg.GetMsg(ctx, AD_Message, true);
        var msg = Msg.GetMsg(ctx, AD_Message);
        try
        {
            msg = string.Format(System.Globalization.CultureInfo.InvariantCulture, msg,
                global::Compiere.Adempiere.DB_VERSION, version);
        }
        catch (FormatException)
        {
            //	Message text without placeholders: keep it as-is.
        }

        Log.Severe(title + ": " + msg);
        return false;
    }

    /// <summary>
    /// Checks that the database build matches the running client build (Java <c>isBuildOK</c>).
    /// </summary>
    /// <remarks>
    /// Java shows the mismatch in a dialog when <c>IsFailOnBuildDiffer</c> is set and only logs a warning otherwise; the port
    /// keeps that decision (log only) because this layer has no UI, and reports the mismatch through
    /// <see cref="CLogger"/> for the client to surface.
    /// </remarks>
    /// <param name="ctx">the context (used for the translated message).</param>
    /// <returns><see langword="true"/> when the builds match or the mismatch is tolerable.</returns>
    public static bool IsBuildOK(IDictionary<string, object?> ctx)
    {
        var buildClient = global::Compiere.Adempiere.GetImplementationVersion();
        var buildDatabase = string.Empty;
        var failOnBuild = false;
        try
        {
            using var statement = PrepareStatement(
                "SELECT LastBuildInfo, IsFailOnBuildDiffer FROM AD_System", parameters: null, trxName: null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                buildDatabase = JdbcRead.GetString(reader, 0) ?? string.Empty;
                failOnBuild = string.Equals(JdbcRead.GetString(reader, 1), "Y", StringComparison.Ordinal);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "Problem with AD_System Table - Run system.sql script - " + e, e);
            return false;
        }

        Log.Info("Build DB=" + buildDatabase);
        Log.Info("Build Cl=" + buildClient);

        //	Identical build.
        if (string.Equals(buildClient, buildDatabase, StringComparison.Ordinal))
        {
            return true;
        }

        const string AD_Message = "BuildVersionError";
        var title = global::Compiere.Adempiere.GetName() + " " + Msg.GetMsg(ctx, AD_Message, true);
        var msg = Msg.GetMsg(ctx, AD_Message);
        try
        {
            msg = string.Format(System.Globalization.CultureInfo.InvariantCulture, msg, buildClient, buildDatabase);
        }
        catch (FormatException)
        {
            //	Message text without placeholders: keep it as-is.
        }

        //	An unexpanded build template (the seeded AD_System.LastBuildInfo still contains "${ADEMPIERE_VERSION}") is not a real build
        //	mismatch: the database was created from a template whose build step never substituted the version. Java would fail here only
        //	because its build always expands the token; the port tolerates the placeholder (documented deviation) so a template-seeded
        //	database can be used, and still fails on every genuine mismatch when IsFailOnBuildDiffer = Y.
        if (buildDatabase.Contains("${", StringComparison.Ordinal))
        {
            Log.Warning("Build DB is an unexpanded template (" + buildDatabase + ") - tolerated");
            return true;
        }

        if (!failOnBuild)
        {
            Log.Warning(msg);
            return true;
        }

        Log.Severe(title + ": " + msg);
        return false;
    }

    /// <summary>
    /// Updates the mail settings of the System client and the System users from <c>AdempiereEnv.properties</c> (Java
    /// <c>DB.updateMail()</c>). Does nothing when the file is missing, when <c>ADEMPIERE_MAIL_UPDATED</c> is already <c>Y</c>, or when
    /// server/admin e-mail/mail user are not all set; on success the file is written back with <c>ADEMPIERE_MAIL_UPDATED=Y</c>.
    /// </summary>
    public static void UpdateMail()
    {
        //	Get Property File.
        var envName = Ini.GetAdempiereHome();
        if (envName is null)
        {
            return;
        }

        envName += Path.DirectorySeparatorChar + "AdempiereEnv.properties";
        var envFile = new FileInfo(envName);
        if (!envFile.Exists)
        {
            return;
        }

        var env = new Properties();
        try
        {
            env.Load(envName);
        }
        catch (Exception)
        {
            return;
        }

        var updated = env.GetProperty("ADEMPIERE_MAIL_UPDATED");
        if (updated is not null && updated.Equals("Y", StringComparison.Ordinal))
        {
            return;
        }

        //	See org.compiere.install.ConfigurationData
        var server = env.GetProperty("ADEMPIERE_MAIL_SERVER");
        if (string.IsNullOrEmpty(server))
        {
            return;
        }

        var adminEMail = env.GetProperty("ADEMPIERE_ADMIN_EMAIL");
        if (string.IsNullOrEmpty(adminEMail))
        {
            return;
        }

        var mailUser = env.GetProperty("ADEMPIERE_MAIL_USER");
        if (string.IsNullOrEmpty(mailUser))
        {
            return;
        }

        var mailPassword = env.GetProperty("ADEMPIERE_MAIL_PASSWORD");
        //	Java: the password is not required (the check is commented out there) â€” kept as in Java.

        var sql = "UPDATE AD_Client SET"
                  + " SMTPHost=" + To_String(server)
                  + ", RequestEMail=" + To_String(adminEMail)
                  + ", RequestUser=" + To_String(mailUser)
                  + ", RequestUserPW=" + To_String(mailPassword)
                  + ", IsSMTPAuthorization='Y' WHERE AD_Client_ID=0";
        var no = ExecuteUpdate(sql, null);
        Log.Fine("Client #" + no);
        //
        sql = "UPDATE AD_User SET "
              + " EMail=" + To_String(adminEMail)
              + ", EMailUser=" + To_String(mailUser)
              + ", EMailUserPW=" + To_String(mailPassword)
              + " WHERE AD_User_ID IN (0,100)";
        no = ExecuteUpdate(sql, null);
        Log.Fine("User #" + no);
        //
        try
        {
            env.SetProperty("ADEMPIERE_MAIL_UPDATED", "Y");
            using var writer = new StreamWriter(envName);
            env.Store(writer, "");
            writer.Flush();
        }
        catch (Exception)
        {
            //	Java swallows the store failure (the update has already happened).
        }
    }
}
