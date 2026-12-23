using Compiere.Util;

namespace Compiere.Db;

/// <summary>
/// Factory for the statement wrappers that stand in for the JDK dynamic proxies of <see cref="CStatement"/>,
/// <see cref="CPreparedStatement"/> and <see cref="CCallableStatement"/>.
/// Port of <c>org.compiere.db.ProxyFactory</c> (106 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java calls <c>java.lang.reflect.Proxy.newProxyInstance(loader, new Class[]{iface}, handler)</c> for every factory
/// method: the returned object is a generated interface implementation that forwards each call to the handler's
/// <c>invoke</c>. C# has no runtime interface proxy for arbitrary interfaces (only <c>DispatchProxy</c>, which needs a
/// compile-time interface and cannot wrap the ported statement layer), so the handler itself is the wrapper: every
/// factory method returns the <see cref="StatementProxy"/>-derived instance directly and that instance implements the
/// requested interface. The factory methods therefore keep Java's signatures and call sites, but no proxy object is
/// created.
/// </para>
/// <para>
/// Java's class has only static members and an implicit public constructor that nothing ever calls; the port makes the
/// class <see langword="static"/> so it cannot be instantiated.
/// </para>
/// </remarks>
public static class ProxyFactory
{
    /// <summary>
    /// Creates a plain statement wrapper (Java <c>newCStatement(int, int, String)</c>).
    /// </summary>
    /// <param name="resultSetType">JDBC result-set type (carried, not applied).</param>
    /// <param name="resultSetConcurrency">JDBC concurrency; the read-write constant selects the read-write connection.
    /// </param>
    /// <param name="trxName">Transaction name, or <see langword="null"/>.</param>
    /// <returns>The statement wrapper, typed as <see cref="CStatement"/>.</returns>
    public static CStatement NewCStatement(int resultSetType, int resultSetConcurrency, string? trxName)
        => new StatementProxy(resultSetType, resultSetConcurrency, trxName);

    /// <summary>
    /// Creates a prepared statement wrapper (Java <c>newCPreparedStatement(int, int, String, String)</c>).
    /// </summary>
    /// <param name="resultSetType">JDBC result-set type (carried, not applied).</param>
    /// <param name="resultSetConcurrency">JDBC concurrency; the read-write constant selects the read-write connection.
    /// </param>
    /// <param name="sql">SQL to prepare (dialect-converted by the wrapper).</param>
    /// <param name="trxName">Transaction name, or <see langword="null"/>.</param>
    /// <returns>The prepared statement wrapper, typed as <see cref="CPreparedStatement"/>.</returns>
    public static CPreparedStatement NewCPreparedStatement(int resultSetType, int resultSetConcurrency, string? sql,
        string? trxName)
        => new PreparedStatementProxy(resultSetType, resultSetConcurrency, sql, trxName);

    /// <summary>
    /// Creates a callable statement wrapper (Java <c>newCCallableStatement(int, int, String, String)</c>).
    /// </summary>
    /// <param name="resultSetType">JDBC result-set type (carried, not applied).</param>
    /// <param name="resultSetConcurrency">JDBC concurrency; the read-write constant selects the read-write connection.
    /// </param>
    /// <param name="sql">SQL to prepare (dialect-converted by the wrapper).</param>
    /// <param name="trxName">Transaction name, or <see langword="null"/>.</param>
    /// <returns>The callable statement wrapper, typed as <see cref="CCallableStatement"/> (see
    /// <see cref="CallableStatementProxy"/> for the <c>prepareCall</c> gap and the Java behaviour reproduced).</returns>
    public static CCallableStatement NewCCallableStatement(int resultSetType, int resultSetConcurrency, string? sql,
        string? trxName)
        => new CallableStatementProxy(resultSetType, resultSetConcurrency, sql, trxName);

    /// <summary>
    /// Creates a plain statement wrapper for a value object (Java <c>newCStatement(CStatementVO)</c>).
    /// </summary>
    /// <param name="info">Value object.</param>
    /// <returns>The statement wrapper, typed as <see cref="CStatement"/>.</returns>
    public static CStatement NewCStatement(CStatementVO info) => new StatementProxy(info);

    /// <summary>
    /// Creates a prepared statement wrapper for a value object (Java <c>newCPreparedStatement(CStatementVO)</c>).
    /// </summary>
    /// <param name="info">Value object.</param>
    /// <returns>The prepared statement wrapper, typed as <see cref="CPreparedStatement"/>.</returns>
    public static CPreparedStatement NewCPreparedStatement(CStatementVO info) => new PreparedStatementProxy(info);

    /// <summary>
    /// Creates a callable statement wrapper for a value object (Java <c>newCCallableStatement(CStatementVO)</c>).
    /// </summary>
    /// <param name="info">Value object.</param>
    /// <returns>The callable statement wrapper, typed as <see cref="CCallableStatement"/>.</returns>
    public static CCallableStatement NewCCallableStatement(CStatementVO info) => new CallableStatementProxy(info);
}
