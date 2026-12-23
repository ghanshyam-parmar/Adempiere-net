using System.Data;
using System.Data.Common;
using Adempiere.Exceptions;
using Compiere.Db.Core;
using Compiere.Util;

namespace Compiere.Db;

/// <summary>
/// Wrapper for the <see cref="CStatement"/> contract: SQL dialect conversion plus the local statement lifecycle
/// (connection, close, commit, row set).
/// Port of <c>org.compiere.db.StatementProxy</c> (221 Java lines).
/// </summary>
/// <remarks>
/// <para><b>The Java shape.</b> Java is a <c>java.lang.reflect.InvocationHandler</c>: <c>ProxyFactory</c> creates a JDK
/// dynamic proxy that implements <c>CStatement</c> (and <c>CPreparedStatement</c>/<c>CCallableStatement</c>) and forwards
/// every interface call to <see cref="Invoke(string, object?[])"/>. C# has no runtime interface proxy for arbitrary
/// interfaces without a source generator, so this class is itself the wrapper (it implements <see cref="CStatement"/>)
/// and <see cref="Invoke(string, object?[])"/> transcribes the Java handler body; <c>ProxyFactory</c> then returns these
/// wrappers directly instead of <c>Proxy.newProxyInstance</c>.</para>
/// <para><b>Substitutions for the JDBC model</b> (see the compiled <see cref="CStatement"/> and
/// <see cref="SqlStatement"/> documents):</para>
/// <list type="bullet">
/// <item><c>java.sql.Statement</c> → <see cref="SqlStatement"/> over a <see cref="DbCommand"/>. A JDBC statement is
/// created empty and receives its SQL per <c>execute*(String)</c>; an ADO.NET command owns its SQL text, so the wrapped
/// statement is created when its SQL is known: immediately for <c>PreparedStatementProxy</c>, on the first execute call
/// for this plain statement (Java's <c>init</c> creates it eagerly; the port keeps <see cref="p_conn"/> so the
/// statement can be created later, and re-applies the converted SQL before each execution).</item>
/// <item><c>java.sql.Connection</c> → <see cref="TransactionConnection"/>;
/// <c>DB.getConnectionRW()</c>/<c>getConnectionRO()</c> → <see cref="DB.GetConnectionRW(bool)"/>/
/// <see cref="DB.GetConnectionRO()"/> (both auto-commit, exactly what Java obtains for a statement outside a
/// transaction); <c>DB.close(rs)</c> → the <c>using</c> scope of the reader.</item>
/// <item><c>Trx.get(name, false)</c> + <c>trx.getConnection()</c> → <see cref="Trx.Get(string, bool)"/> +
/// <see cref="Trx.GetConnection()"/>; a closed/removed transaction raises the port's exception instead of handing out a
/// dead connection.</item>
/// <item><c>DB.getDatabase().convertStatement(sql)</c> → <see cref="CConnection.ConvertStatement(string)"/> on the
/// current connection definition: Java's <c>DB.getDatabase()</c> is <c>s_cc.getDatabase()</c>, the same object graph
/// (the ported <c>TableCreateColumns</c>/<c>SequenceCheck</c> use <c>CConnection.Get().GetDatabase()</c> for the same
/// method).</item>
/// <item><c>javax.sql.RowSet</c>/<c>java.sql.ResultSet</c> → <see cref="DataTable"/> through
/// <see cref="CCachedRowSet.GetRowSet(DbDataReader)"/>, the row-set substitution documented there and in
/// <c>ReplicationLocal</c>.</item>
/// <item><c>ResultSet.CONCUR_UPDATABLE</c> (1008) → <see cref="ConcurUpdatable"/>: the JDBC constant value is kept
/// because <see cref="CStatementVO"/> carries it, but ADO.NET has no result-set type/concurrency hint, so it only
/// selects the read-write or read-only connection, exactly as in Java.</item>
/// <item><c>SQLException</c> → <see cref="DbException"/> (the provider exception ADO.NET surfaces; the same substitution
/// as the ported <c>DB_PostgreSQL</c>/<c>CreateAdempiere</c>).</item>
/// <item><c>RuntimeException</c> in <see cref="GetRowSet"/> → <see cref="SystemException"/> (the substitution used by the
/// ported <c>ReplicationLocal.getRowSet</c>, the closest precedent).</item>
/// <item><c>DB.getSQLException(e)</c> in the reflective branch is omitted: it walked the cause chain for a
/// <c>SQLException</c> and returned it (or <c>e</c> itself) only because reflection wrapped the failure in
/// <c>InvocationTargetException</c>. A direct call in C# throws the provider exception itself, so there is nothing to
/// unwrap.</item>
/// </list>
/// <para><b>JDBC-only members of the wrapped statement</b> (documented, not invented; <see cref="Invoke(string, object?[])"/>
/// rejects them):</para>
/// <list type="bullet">
/// <item><c>execute(String)</c> — the JDBC return distinguishes a result set from an update count and is followed by
/// <c>getResultSet()</c>/<c>getUpdateCount()</c>; ADO.NET splits the call into <c>ExecuteReader</c>/<c>ExecuteNonQuery</c>
/// and has no result-set switcher.</item>
/// <item><c>addBatch(String)</c>/<c>executeBatch()</c> — the port has no statement batch (the ported <see cref="DB"/>
/// executes one statement per call; see also <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/>).
/// </item>
/// <item>The <c>PreparedStatement</c> parameter setters (<c>setInt</c>, <c>setString</c>, …), <c>getMetaData</c>,
/// <c>getConnection</c>, <c>getWarnings</c>, <c>setFetchSize</c>, <c>getGeneratedKeys</c>, <c>getResultSet</c>, …: the
/// port binds parameters positionally through
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> and reads column metadata from the
/// <see cref="DbDataReader"/>, so they have no counterpart.</item>
/// </list>
/// <para><b>Omitted members/fields:</b> <c>finalize()</c> is reachable only through <see cref="Invoke(string, object?[])"/>
/// (that case is kept) because C# forbids overriding <see cref="object.Finalize"/>; the <c>transient</c> modifiers have no
/// counterpart; <c>close()</c>/<c>commit()</c>/<c>getRowSet()</c> stay private/protected as in Java and are reachable
/// through <see cref="Invoke(string, object?[])"/> and <see cref="Dispose"/>.</para>
/// </remarks>
public class StatementProxy : CStatement
{
    /// <summary>The JDBC value of <c>java.sql.ResultSet.CONCUR_UPDATABLE</c> (carried by <see cref="CStatementVO"/>).</summary>
    protected const int ConcurUpdatable = 1008;

    /// <summary>
    /// The connection created and owned by this wrapper (Java <c>m_conn</c>); <see langword="null"/> when the statement
    /// runs in a named transaction (Java only assigns it in the no-transaction branch).
    /// </summary>
    protected TransactionConnection? m_conn = null;

    /// <summary>Whether the statement is closed (Java <c>close</c>).</summary>
    private bool close = false;

    /// <summary>
    /// Logger (Java's <c>log</c>, initialised with <c>getClass()</c>; the constructors apply the derived type, which is
    /// what <c>getClass()</c> yields for a subclass in Java).
    /// </summary>
    protected CLogger log;

    /// <summary>
    /// The wrapped statement (Java <c>p_stmt</c>); <see langword="null"/> before the SQL is known and after
    /// <see cref="Close"/>, as in Java after <c>close</c>.
    /// </summary>
    protected SqlStatement? p_stmt = null;

    /// <summary>Value object (Java <c>p_vo</c>); the protected constructor leaves it <see langword="null"/> as in Java.</summary>
    protected CStatementVO? p_vo = null;

    /// <summary>
    /// Connection of the wrapped statement (Java's local <c>conn</c> in <c>init</c>), kept because the ADO.NET statement is
    /// created on demand. It is not closed by <see cref="Close"/> when it belongs to a transaction (Java closes only
    /// <see cref="m_conn"/>, the connection this wrapper created itself).
    /// </summary>
    protected TransactionConnection? p_conn = null;

    /// <summary>
    /// Creates the wrapper without a value object (Java <c>protected StatementProxy()</c>, used by the subclasses that set
    /// the value object and call <see cref="Init"/> themselves).
    /// </summary>
    protected StatementProxy()
    {
        log = CLogger.GetCLogger(GetType());
    }

    /// <summary>
    /// Creates a plain statement wrapper for the given result-set hints and transaction
    /// (Java <c>StatementProxy(int, int, String)</c>).
    /// </summary>
    /// <param name="resultSetType">JDBC result-set type (carried, not applied).</param>
    /// <param name="resultSetConcurrency">JDBC concurrency; <see cref="ConcurUpdatable"/> selects the read-write
    /// connection.</param>
    /// <param name="trxName">Transaction name, or <see langword="null"/> for a connection of its own.</param>
    public StatementProxy(int resultSetType, int resultSetConcurrency, string? trxName)
        : this()
    {
        p_vo = new CStatementVO(resultSetType, resultSetConcurrency);
        p_vo.SetTrxName(trxName);
        Init();
    }

    /// <summary>
    /// Creates a statement wrapper for an existing value object (Java <c>StatementProxy(CStatementVO)</c>).
    /// </summary>
    /// <param name="vo">Value object.</param>
    public StatementProxy(CStatementVO vo)
        : this()
    {
        p_vo = vo;
        Init();
    }

    /// <summary>
    /// Invocation-handler body (Java <c>invoke(Object, Method, Object[])</c>): the special-cased members first, then the
    /// reflective dispatch to the wrapped statement.
    /// </summary>
    /// <param name="methodName">Name of the invoked member (Java <c>method.getName()</c>).</param>
    /// <param name="args">Arguments, or <see langword="null"/> (Java <c>args</c>); for the execute members the first
    /// argument is replaced by its converted SQL text, exactly as Java mutates its <c>args[0]</c>.</param>
    /// <returns>The member result (<see cref="DataTable"/> for <c>getRowSet</c>, <see cref="int"/> for
    /// <c>executeUpdate</c>, <see cref="DbDataReader"/> for <c>executeQuery</c>, <see cref="bool"/> for
    /// <c>isClosed</c>, the SQL for <c>getSql</c>), or <see langword="null"/> for the void members.</returns>
    /// <exception cref="NotSupportedException">For the JDBC-only members listed in the class remarks.</exception>
    public virtual object? Invoke(string methodName, object?[]? args)
    {
        //	handle special case: convert the SQL of the execute members to the current dialect.
        if ((methodName is "executeQuery" or "executeUpdate" or "execute" or "addBatch")
            && args is { Length: > 0 } && args[0] is string sql)
        {
            p_vo!.SetSql(CConnection.Get().ConvertStatement(sql));
            args[0] = p_vo.GetSql();
        }
        else if (methodName == "close" && NoArgs(args))
        {
            Close();
            return null;
        }
        else if (methodName == "getRowSet" && NoArgs(args))
        {
            return GetRowSet();
        }
        else if (methodName == "isClosed" && NoArgs(args))
        {
            return close;
        }
        else if (methodName == "finalize" && NoArgs(args))
        {
            if (p_stmt is not null && !close)
            {
                Close();
            }

            return null;
        }
        else if (methodName == "commit" && NoArgs(args))
        {
            Commit();
            return null;
        }
        else if (methodName == "getSql" && NoArgs(args))
        {
            return GetSql();
        }

        //	Java: Method m = p_stmt.getClass().getMethod(name, method.getParameterTypes()); m.invoke(p_stmt, args).
        return Dispatch(methodName);
    }

    /// <summary>
    /// Initialise the statement wrapper object (Java <c>init</c>).
    /// </summary>
    /// <remarks>
    /// Java's body resolves the connection and immediately creates the JDBC statement
    /// (<c>conn.createStatement(type, concurrency)</c>). The ported statement needs its SQL text first, so this stores the
    /// connection and creates the statement only when the value object already carries SQL (the prepared/callable
    /// subclasses); the plain statement gets it on the first execute call. Java catches <c>SQLException</c> only, so the
    /// <c>DBException</c> of the "No Connection" check is not rewrapped there - the same filter is kept.
    /// </remarks>
    protected virtual void Init()
    {
        try
        {
            var conn = ResolveConnection();
            if (conn is null)
            {
                throw new DBException("No Connection");
            }

            p_conn = conn;
            p_stmt = CreateStatement(conn);
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, "CStatement", e);
            throw new DBException(e);
        }
    }

    /// <summary>
    /// Resolves the connection Java's <c>init</c> uses: the transaction connection when a transaction name is set,
    /// otherwise a connection created and owned by this wrapper (<see cref="m_conn"/>).
    /// </summary>
    /// <returns>The connection, or <see langword="null"/> when neither source yields one.</returns>
    protected TransactionConnection? ResolveConnection()
    {
        var trxName = p_vo!.GetTrxName();
        var trx = trxName is null ? null : Trx.Get(trxName, createNew: false);
        if (trx is not null)
        {
            return trx.GetConnection();
        }

        m_conn = p_vo.GetResultSetConcurrency() == ConcurUpdatable ? DB.GetConnectionRW() : DB.GetConnectionRO();
        return m_conn;
    }

    /// <summary>
    /// Creates the wrapped statement for the given connection (Java <c>conn.createStatement(type, concurrency)</c>,
    /// overridden by <c>PreparedStatementProxy</c> as <c>prepareStatement</c>/<c>prepareCall</c>).
    /// </summary>
    /// <param name="conn">Connection the statement belongs to.</param>
    /// <returns>The statement, or <see langword="null"/> while the value object has no SQL (the plain statement case).
    /// </returns>
    /// <remarks>
    /// The JDBC result-set type/concurrency passed to <c>createStatement</c> have no ADO.NET counterpart: a
    /// <see cref="DbCommand"/> executes with the provider's cursor and the reader shape is chosen per execution.
    /// <see cref="CStatementVO.GetResultSetType"/> is therefore carried but not applied; the concurrency already selected
    /// the connection in <see cref="ResolveConnection"/>.
    /// </remarks>
    protected virtual SqlStatement? CreateStatement(TransactionConnection conn)
    {
        var sql = p_vo!.GetSql();
        return string.IsNullOrEmpty(sql) ? null : new SqlStatement(conn.CreateCommand(sql), ownedConnection: null);
    }

    /// <summary>
    /// Returns the wrapped statement, creating it on demand for the plain-statement case (see
    /// <see cref="CreateStatement"/>).
    /// </summary>
    /// <returns>The wrapped statement.</returns>
    /// <remarks>
    /// Java's <c>p_stmt</c> exists from construction. After <see cref="Close"/> the port has cleared both the statement and
    /// the connection, so a later execution fails at the null connection, where Java's closed statement raises a
    /// <c>SQLException</c> - a runtime failure in both cases.
    /// </remarks>
    /// <exception cref="InvalidOperationException">When the value object still has no SQL to execute.</exception>
    protected SqlStatement EnsureStatement()
    {
        if (p_stmt is null)
        {
            p_stmt = CreateStatement(p_conn!) ?? throw new InvalidOperationException("No Sql");
        }

        return p_stmt;
    }

    /// <summary>
    /// Dispatches a member that is not special-cased (the counterpart of Java's reflective
    /// <c>p_stmt.getClass().getMethod(name, types).invoke(p_stmt, args)</c>).
    /// </summary>
    /// <param name="methodName">Member name.</param>
    /// <returns>The member result.</returns>
    /// <exception cref="NotSupportedException">For every JDBC-only member (see the class remarks).</exception>
    private object? Dispatch(string methodName)
    {
        var statement = EnsureStatement();
        //	Java hands the converted SQL (args[0]) to the execute call; the ADO.NET command owns its text, so the value
        //	object's SQL - the converted statement - is re-applied before executing.
        statement.Command.CommandText = p_vo!.GetSql() ?? statement.Command.CommandText;
        return methodName switch
        {
            "executeQuery" => statement.ExecuteReader(),
            "executeUpdate" => statement.ExecuteUpdate(),
            _ => throw new NotSupportedException(JdbcOnly(methodName)),
        };
    }

    /// <summary>
    /// Closes the statement (Java <c>close</c>): the wrapped statement and, when this wrapper owns it, the connection.
    /// </summary>
    private void Close()
    {
        if (close)
        {
            return;
        }

        try
        {
            if (p_stmt is not null)
            {
                //	Java: DB.close(p_stmt), which disposed the JDBC statement.
                p_stmt.Dispose();
                p_stmt = null;
            }
        }
        finally
        {
            if (m_conn is not null)
            {
                try
                {
                    m_conn.Close();
                }
                catch (Exception)
                {
                    //	Java ignores a failing connection close as well.
                }
            }

            m_conn = null;
            p_conn = null;
            close = true;
        }
    }   //	close

    /// <summary>
    /// Executes the value object's SQL and returns the cached row set (Java <c>getRowSet</c>).
    /// </summary>
    /// <returns>The cached row set (Java returns a <c>RowSet</c>; the port returns the <see cref="DataTable"/> snapshot).
    /// </returns>
    /// <exception cref="SystemException">When the query fails (Java wraps it in a <c>RuntimeException</c>).</exception>
    protected virtual DataTable GetRowSet()
    {
        log.Finest("getRowSet");
        try
        {
            //	Java: rs = p_stmt.executeQuery(p_vo.getSql()); DB.close(rs) in the finally.
            using var reader = EnsureStatement().ExecuteReader();
            return CCachedRowSet.GetRowSet(reader);
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, p_vo!.ToString(), ex);
            throw new SystemException(ex.Message, ex);
        }
    }   //	local_getRowSet

    /// <summary>
    /// Commits the connection when this wrapper owns it and it is not in auto-commit mode (Java <c>commit</c>).
    /// </summary>
    private void Commit()
    {
        if (m_conn is not null && !m_conn.AutoCommit)
        {
            m_conn.Commit();
        }
    }   //	commit

    /// <summary>
    /// Get Sql (Java <c>getSql</c>).
    /// </summary>
    /// <returns>The SQL of the value object, or <see langword="null"/> without one.</returns>
    public string? GetSql()
    {
        if (p_vo is not null)
        {
            return p_vo.GetSql();
        }

        return null;
    }   //	getSql

    /// <summary>
    /// Releases the wrapper: the <see cref="IDisposable"/> counterpart of Java's <c>close()</c>/<c>finalize()</c>
    /// (C# does not allow overriding <see cref="object.Finalize"/>).
    /// </summary>
    public void Dispose() => Close();

    /// <summary>
    /// Whether the invocation was made without arguments (Java <c>args == null || args.length == 0</c>).
    /// </summary>
    /// <param name="args">Arguments.</param>
    /// <returns><see langword="true"/> when there are no arguments.</returns>
    private static bool NoArgs(object?[]? args) => args is null || args.Length == 0;

    /// <summary>
    /// Builds the message of a JDBC-only dispatch (see the class remarks).
    /// </summary>
    /// <param name="methodName">Member name.</param>
    /// <returns>The explanation.</returns>
    private static string JdbcOnly(string methodName)
        => "StatementProxy." + methodName + " is JDBC-only: the ported statement layer (Compiere.Util.SqlStatement "
           + "over System.Data.Common.DbCommand) has no counterpart for it (see the Compiere.Db.StatementProxy remarks).";
}
