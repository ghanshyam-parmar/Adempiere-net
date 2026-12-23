using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// Interface to wrap PreparedStatement.
/// Port of <c>org.compiere.util.CPreparedStatement</c> (29 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java: <c>public interface CPreparedStatement extends CStatement, java.sql.PreparedStatement</c> and it declares no
/// members of its own. The port's prepared statement is <see cref="SqlStatement"/>:
/// </para>
/// <list type="bullet">
/// <item>Java's parameter setters (<c>setInt</c>/<c>setString</c>/<c>setTimestamp</c>/…) become the positional
/// parameter array of <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>, which rewrites
/// the JDBC <c>?</c> placeholders and binds the values through <see cref="SqlParameterBinder"/>; the port keeps the
/// callers' <c>?</c> SQL text and the 1-based positional order.</item>
/// <item><c>executeQuery()</c> → <see cref="SqlStatement.ExecuteReader"/>; <c>executeUpdate()</c> →
/// <see cref="SqlStatement.ExecuteUpdate"/>; <c>execute()</c>/<c>executeQuery(String)</c> are covered by the same
/// three execute methods of <see cref="SqlStatement"/>.</item>
/// <item><c>getMetaData()</c> → the <see cref="DbDataReader"/> column metadata of <see cref="SqlStatement.ExecuteReader"/>
/// (no separate <c>ResultSetMetaData</c> type is ported).</item>
/// </list>
/// <para>
/// The interface stays the empty marker Java declares (the inherited JDBC members are documented above instead of being
/// re-declared over ADO.NET types); see <see cref="CStatement"/> for the row-set/close/commit mappings.
/// </para>
/// </remarks>
public interface CPreparedStatement : CStatement
{
}	//	CPreparedStatement
