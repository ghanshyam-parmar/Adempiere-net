using System.Data;
using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// Adempiere Cached Row Set Implementation.
/// Port of <c>org.compiere.util.CCachedRowSet</c> (284 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Substitution of the absent row-set API (the <c>ReplicationLocal</c> precedent): <c>javax.sql.RowSet</c>,
/// <c>javax.sql.rowset.CachedRowSet</c> and the Oracle <c>oracle.jdbc.rowset.OracleCachedRowSet</c> class this Java class
/// extends become a <see cref="DataTable"/> snapshot. The Java class is an instantiable cached row set; the port carries
/// its factory role only, because a <see cref="DataTable"/> is a fully materialized snapshot with no command, parameter,
/// cursor or <c>execute(Connection)</c> member to offer.
/// </para>
/// <para>
/// Omitted members (nothing faithful to call once the row set is a <see cref="DataTable"/>):
/// <list type="bullet">
/// <item><c>get()</c> and the private constructor: they only instantiated the Java row set, and the temporary
/// <c>Locale.setDefault(Locale.US)</c> around construction is the workaround for JDK bug 393865 in the JDK row-set
/// implementation. The port creates no row set, so there is neither an instance nor a locale defect to work around.</item>
/// <item><c>getRowSet(String sql)</c>: it only sets the command and deliberately does not execute it ("Need to set
/// parameters and call execute(Connection)"). A snapshot has no deferred command or parameter list, so an unexecuted row
/// set cannot be represented — use <see cref="GetRowSet(string, string?)"/> when the SQL has no parameters, or bind the
/// parameters through <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> and pass the reader to
/// <see cref="GetRowSet(DbDataReader)"/>.</item>
/// <item><c>getRowSet(String sql, Connection conn, AdempiereDatabase db)</c> → <see cref="GetRowSet(string, string?)"/>:
/// the connection is what selects the transaction, which the port names with a <c>trxName</c>; the Oracle/non-Oracle
/// branch disappears because both branches produced the same cached row set, and the Oracle one only existed to keep the
/// Oracle row set's NUMBER scale (-127) handling, for which a <see cref="DataTable"/> column has no counterpart. Java's
/// failure path is kept: the exception message is logged at SEVERE and <see langword="null"/> is returned.</item>
/// <item><c>getRowSet(ResultSet)</c> and <c>getRowSet(ResultSet, AdempiereDatabase)</c> →
/// <see cref="GetRowSet(DbDataReader)"/>: the JDBC result set's ADO.NET counterpart is the reader.</item>
/// <item><c>toCollection()</c>, <c>toCollection(int)</c>, <c>toCollection(String)</c>: the Java bodies only delegate to
/// the inherited <c>CachedRowSet</c> implementation. A <see cref="DataTable"/> exposes the same data directly through
/// <see cref="DataTable.Rows"/> (each row as an <see cref="DataRow"/>) and through the column indexer of a
/// <see cref="DataRow"/>, so a separate collection view would be an invented API.</item>
/// <item><c>getInt(int)</c> and <c>getInt(String)</c>: the Java overrides work around a <c>CachedRowSetImpl</c>
/// NullPointerException when a decimal value is read as an int. <see cref="DataRow"/> cannot raise that defect, and the
/// port's JDBC-compatible column readers (<see cref="JdbcRead"/>, which returns 0 for NULL as JDBC's <c>getInt</c> does)
/// already cover the NULL half of that workaround.</item>
/// <item><c>setTypeMap(Map)</c>: a <see cref="DataTable"/> has no JDBC type map; its column types come from the
/// provider schema of the reader.</item>
/// <item><c>getObject(String, Class)</c> and <c>getObject(int, Class)</c>: the Java bodies are stubs that return
/// <see langword="null"/> purely to satisfy the newer <c>CachedRowSet</c> interface methods; that interface does not
/// exist here, so there is no contract left to satisfy.</item>
/// <item><c>main</c>: it exercised <c>get()</c> and the Locale workaround, both omitted above.</item>
/// <item><c>serialVersionUID</c>: no Java serialization.</item>
/// </list>
/// </para>
/// </remarks>
public static class CCachedRowSet
{
    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(CCachedRowSet));

    /// <summary>
    /// Get and Execute Row Set. No parameters, Read-Only, Scroll Insensitive.
    /// </summary>
    /// <param name="sql">SQL.</param>
    /// <param name="trxName">Transaction (Java: the <c>Connection</c> argument; the port names the transaction instead).
    /// </param>
    /// <returns>The cached row set, or <see langword="null"/> when the query raised an error (Java logs the SEVERE
    /// message and returns the null row set).</returns>
    public static DataTable? GetRowSet(string sql, string? trxName = null)
    {
        try
        {
            using var statement = DB.PrepareStatement(sql, trxName);
            using var reader = statement.ExecuteReader();
            return GetRowSet(reader);
        }
        catch (Exception exception)
        {
            log.Severe(exception.Message);
            return null;
        }
    }	//	get

    /// <summary>
    /// Get Cached Row Set (populate from a result set).
    /// <para>Also required due to Java Sun bug 393865 and Oracle NUMBER returning scale -127; a
    /// <see cref="DataTable"/> column carries the provider's own type, so neither defect applies.</para>
    /// </summary>
    /// <param name="reader">Result set (Java: <c>ResultSet</c>).</param>
    /// <returns>The cached row set.</returns>
    public static DataTable GetRowSet(DbDataReader reader)
    {
        var rowSet = new DataTable();
        rowSet.Load(reader);
        return rowSet;
    }	//	getRowSet
}	//	CCachedRowSet
