using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// Interface to wrap and extend Statement.
/// Port of <c>org.compiere.util.CStatement</c> (63 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java declares <c>public interface CStatement extends java.sql.Statement</c> and adds <c>getSql()</c>,
/// <c>getRowSet()</c>, <c>isClosed()</c>, <c>commit()</c> and <c>finalize()</c>. This port has no JDBC statement API:
/// the statement layer is the sealed <see cref="SqlStatement"/> returned by
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> over an ADO.NET
/// <see cref="DbCommand"/>, and query results are forward-only <see cref="DbDataReader"/>s read through
/// <see cref="JdbcRead"/>. This interface is the contract over that layer.
/// </para>
/// <para>Mappings and JDBC-only members, precisely:</para>
/// <list type="bullet">
/// <item><c>String getSql()</c> → <see cref="GetSql"/> (the SQL text of the port's
/// <see cref="SqlStatement.Command"/>).</item>
/// <item><c>javax.sql.RowSet getRowSet()</c> — JDBC-only: the port has no disconnected <c>RowSet</c> type. The query
/// result is the forward-only <see cref="DbDataReader"/> returned by <see cref="SqlStatement.ExecuteReader"/> (the same
/// substitution <c>MTree</c> documents for Java's <c>RowSet</c>).</item>
/// <item><c>boolean isClosed()</c> — JDBC-only: an ADO.NET <see cref="DbCommand"/> has no closed state. The port's
/// statement lifetime is <see cref="IDisposable"/>, the counterpart of Java <c>close()</c>/<c>finalize()</c>.</item>
/// <item><c>void commit()</c> — JDBC-only at the statement level: <see cref="DB.PrepareStatement(string, string?)"/>
/// binds the command either to a named <see cref="Trx"/> or to an auto-commit connection, so committing belongs to
/// <see cref="Trx.Commit()"/> (or to the auto-commit connection) and not to the statement wrapper.</item>
/// <item><c>void finalize() throws Throwable</c> — the Java finalizer becomes <see cref="IDisposable.Dispose"/> on
/// <see cref="SqlStatement"/> (C# does not allow overriding <see cref="object.Finalize"/>).</item>
/// <item>The inherited <c>java.sql.Statement</c> members (<c>executeQuery</c>, <c>executeUpdate</c>, <c>close</c>,
/// <c>getConnection</c>, …) are provided by <see cref="SqlStatement"/> (<c>ExecuteReader</c>/<c>ExecuteUpdate</c>/
/// <c>Dispose</c>) and the underlying <see cref="DbCommand"/>; they are not re-declared here.</item>
/// </list>
/// <para>
/// Note: <see cref="SqlStatement"/> is sealed and already compiled, so it is not edited to implement this interface.
/// The interface keeps Java's contract available to the integration slice that attaches it to the statement layer.
/// </para>
/// </remarks>
public interface CStatement : IDisposable
{
    /// <summary>
    /// Get Sql (Java <c>getSql()</c>).
    /// </summary>
    /// <returns>SQL.</returns>
    string? GetSql();
}	//	CStatement
