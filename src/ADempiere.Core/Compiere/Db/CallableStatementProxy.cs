using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Db;

/// <summary>
/// Wrapper for callable statements: extends the prepared-statement wrapper with the <c>prepareCall</c> initialisation.
/// Port of <c>org.compiere.db.CallableStatementProxy</c> (74 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java is a dynamic-proxy handler for <c>CCallableStatement</c> (it extends <c>PreparedStatementProxy</c> and overrides
/// only <c>init</c>). The port is the wrapper itself and implements <see cref="CCallableStatement"/>; see
/// <see cref="StatementProxy"/> for the substitution of <c>java.lang.reflect</c>, of the JDBC statement model and for the
/// JDBC-only members.
/// </para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>conn.prepareCall(sql, type, concurrency)</c> — ADO.NET has no callable-statement object and the ported
/// <see cref="DB"/> prepares ordinary commands only (the compiled <see cref="CCallableStatement"/> document already
/// describes the missing OUT-parameter support and the stored-procedure substitute
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>). The override therefore creates the
/// same <see cref="SqlStatement"/> as <see cref="StatementProxy.CreateStatement"/>; the callable shape exists in the type
/// hierarchy only.</item>
/// <item><c>catch (Exception e)</c> around the initialisation and the <c>DBException(e)</c> rethrow are kept verbatim.</item>
/// <item><b>The Java finally block is reproduced.</b> Java closes the statement it just created and then clears the field
/// (<c>finally { DB.close(p_stmt); p_stmt = null; }</c>), so the proxy never keeps a statement and any execution fails at
/// the null statement. The port keeps that outcome: it disposes the created <see cref="SqlStatement"/> and clears both the
/// statement and the connection field the lazy creation of <see cref="StatementProxy"/> would otherwise use, so the first
/// execution fails at the null connection instead of silently preparing a plain command. This is a faithful translation
/// of the Java behaviour, not a bug fix; <c>DB.prepareCall</c> in Java routes through this proxy too.</item>
/// </list>
/// </remarks>
public class CallableStatementProxy : PreparedStatementProxy, CCallableStatement
{
    /// <summary>
    /// Creates a callable statement wrapper for an existing value object (Java <c>CallableStatementProxy(CStatementVO)</c>).
    /// </summary>
    /// <param name="vo">Value object.</param>
    public CallableStatementProxy(CStatementVO vo)
        : base(vo)
    {
    }

    /// <summary>
    /// Creates and prepares the callable statement (Java <c>CallableStatementProxy(int, int, String, String)</c>).
    /// </summary>
    /// <param name="resultSetType">JDBC result-set type (carried, not applied).</param>
    /// <param name="resultSetConcurrency">JDBC concurrency; <see cref="StatementProxy.ConcurUpdatable"/> selects the
    /// read-write connection.</param>
    /// <param name="sql0">SQL to prepare (dialect-converted by the base constructor).</param>
    /// <param name="trxName">Transaction name, or <see langword="null"/> for a connection of its own.</param>
    public CallableStatementProxy(int resultSetType, int resultSetConcurrency, string? sql0, string? trxName)
        : base(resultSetType, resultSetConcurrency, sql0, trxName)
    {
    }

    /// <summary>
    /// Initialise the callable statement wrapper object (Java <c>init</c>).
    /// </summary>
    /// <remarks>
    /// Java resolves the connection, creates the callable statement and, in its finally block, immediately closes it and
    /// clears the field - carried over here (see the class remarks). The statement creation itself is the base
    /// <see cref="StatementProxy.CreateStatement"/> (no ADO.NET callable statement exists).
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
            //	Java: conn.prepareCall(p_vo.getSql(), type, concurrency).
            p_stmt = CreateStatement(conn);
            return;
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, p_vo!.GetSql() ?? "", e);
            throw new DBException(e);
        }
        finally
        {
            //	Java: DB.close(p_stmt); p_stmt = null; - it disposes the statement it just created and leaves the proxy
            //	without one. p_conn is cleared as well because it is the only handle the port's lazy creation would use.
            DB.Close(p_stmt?.Command);
            p_stmt = null;
            p_conn = null;
        }
    }
}
