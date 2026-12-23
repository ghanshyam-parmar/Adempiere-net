using System.Data;
using System.Data.Common;
using Adempiere.Exceptions;
using Compiere.Db.Core;
using Compiere.Util;

namespace Compiere.Db;

/// <summary>
/// Wrapper for prepared statements: prepares the dialect-converted SQL and executes it through the ported statement
/// layer. Port of <c>org.compiere.db.PreparedStatementProxy</c> (106 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java is a dynamic-proxy handler for <c>CPreparedStatement</c> (it extends <c>StatementProxy</c> and overrides
/// <c>init</c>/<c>getRowSet</c>). The port is the wrapper itself and implements <see cref="CPreparedStatement"/>;
/// see <see cref="StatementProxy"/> for the substitution of <c>java.lang.reflect</c>, of the JDBC statement model and for
/// the JDBC-only members.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>conn.prepareStatement(sql, type, concurrency)</c> → <see cref="StatementProxy.CreateStatement"/>: an ADO.NET
/// <see cref="DbCommand"/> is created with the prepared SQL on the resolved connection (the JDBC result-set hints have no
/// ADO.NET counterpart and are carried in the value object only).</item>
/// <item><c>throw new IllegalArgumentException("sql required")</c> → <see cref="ArgumentException"/> (the CLR
/// counterpart of the unchecked argument failure; Java's message is kept).</item>
/// <item><c>DB.getDatabase().convertStatement(sql0)</c> → <see cref="CConnection.ConvertStatement(string)"/> (the same
/// object graph, see <see cref="StatementProxy"/>).</item>
/// <item><c>DB.close(rs, pstmt)</c> → <see cref="DB.Close(DbDataReader?, DbCommand?)"/>; Java passes the local
/// <c>pstmt</c>, which is the same object the field <c>p_stmt</c> holds, so it closes the prepared statement too - the
/// port keeps that outcome (the field still references the closed statement, so a second execution fails exactly as it
/// would in Java).</item>
/// <item><c>SQLException</c> → <see cref="DbException"/>; <c>RuntimeException</c> → <see cref="SystemException"/> (see
/// <see cref="StatementProxy"/>).</item>
/// <item><b>No parameter setters.</b> Java prepares the statement and the caller binds through the JDBC setters, which
/// <see cref="StatementProxy.Invoke(string, object?[])"/> dispatches to the wrapped <c>PreparedStatement</c>; the port has
/// no setter dispatch (parameters are bound positionally by
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> through <c>SqlParameterBinder</c>), so
/// this wrapper prepares SQL without parameters. A caller that needs a parameterized statement must use
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> directly.</item>
/// </list>
/// <para>
/// The class-level JDBC-only member list and the exception/dialect substitutions are documented once on
/// <see cref="StatementProxy"/>; Java's separate <c>init</c> body is kept because it differs in two documented ways: it
/// catches every <see cref="Exception"/> (so the "No Connection" <see cref="DBException"/> is wrapped as well, unlike
/// <see cref="StatementProxy.Init"/>) and it logs the SQL as the message.
/// </para>
/// </remarks>
public class PreparedStatementProxy : StatementProxy, CPreparedStatement
{
    /// <summary>
    /// Creates and prepares the statement (Java <c>PreparedStatementProxy(int, int, String, String)</c>).
    /// </summary>
    /// <param name="resultSetType">JDBC result-set type (carried, not applied).</param>
    /// <param name="resultSetConcurrency">JDBC concurrency; <see cref="StatementProxy.ConcurUpdatable"/> selects the
    /// read-write connection.</param>
    /// <param name="sql0">SQL to prepare (dialect-converted here).</param>
    /// <param name="trxName">Transaction name, or <see langword="null"/> for a connection of its own.</param>
    /// <exception cref="ArgumentException">When <paramref name="sql0"/> is <see langword="null"/> or empty (Java's
    /// <c>IllegalArgumentException("sql required")</c>).</exception>
    public PreparedStatementProxy(int resultSetType, int resultSetConcurrency, string? sql0, string? trxName)
    {
        if (string.IsNullOrEmpty(sql0))
        {
            throw new ArgumentException("sql required", nameof(sql0));
        }

        p_vo = new CStatementVO(resultSetType, resultSetConcurrency, CConnection.Get().ConvertStatement(sql0));
        p_vo.SetTrxName(trxName);
        Init();
    }   //	PreparedStatementProxy

    /// <summary>
    /// Creates a prepared statement wrapper for an existing value object (Java <c>PreparedStatementProxy(CStatementVO)</c>).
    /// </summary>
    /// <param name="vo">Value object.</param>
    public PreparedStatementProxy(CStatementVO vo)
        : base(vo)
    {
    }   //	PreparedStatementProxy

    /// <summary>
    /// Initialise the prepared statement wrapper object (Java <c>init</c>).
    /// </summary>
    /// <remarks>
    /// Java prepares the statement eagerly; the port creates the <see cref="SqlStatement"/> with the prepared SQL on the
    /// resolved connection (see <see cref="StatementProxy.CreateStatement"/>). Unlike
    /// <see cref="StatementProxy.Init"/> this body catches every exception, as Java does here.
    /// </remarks>
    protected override void Init()
    {
        try
        {
            var conn = ResolveConnection();
            if (conn is null)
            {
                throw new DBException("No Connection");
            }

            p_conn = conn;
            //	Java: conn.prepareStatement(p_vo.getSql(), type, concurrency).
            p_stmt = CreateStatement(conn);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, p_vo!.GetSql() ?? "", e);
            throw new DBException(e);
        }
    }

    /// <summary>
    /// Executes the already prepared SQL without an argument and returns the cached row set
    /// (Java <c>getRowSet</c>: <c>((PreparedStatement)p_stmt).executeQuery()</c>).
    /// </summary>
    /// <returns>The cached row set (the port's <see cref="DataTable"/> snapshot).</returns>
    /// <exception cref="SystemException">When the query fails (Java wraps it in a <c>RuntimeException</c>).</exception>
    protected override DataTable GetRowSet()
    {
        log.Finest("local_getRowSet");
        DbDataReader? reader = null;
        try
        {
            reader = EnsureStatement().ExecuteReader();
            return CCachedRowSet.GetRowSet(reader);
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, p_vo!.ToString(), ex);
            throw new SystemException(ex.Message, ex);
        }
        finally
        {
            //	Java: DB.close(rs, pstmt) - closes the prepared statement as well, because its local pstmt is the field
            //	object; the field therefore keeps a closed statement (the Java behaviour reproduced here).
            DB.Close(reader, p_stmt?.Command);
        }
    }   //	local_getRowSet
}
