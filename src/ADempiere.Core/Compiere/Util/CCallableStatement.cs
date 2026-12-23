namespace Compiere.Util;

/// <summary>
/// Interface to wrap CallableStatement.
/// Port of <c>org.compiere.util.CCallableStatement</c> (28 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java: <c>public interface CCallableStatement extends CPreparedStatement, java.sql.CallableStatement</c> and it
/// declares no members of its own. All the calls this interface exists for are JDBC-only in this port:
/// </para>
/// <list type="bullet">
/// <item>ADO.NET has no callable-statement object; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>
/// prepares ordinary SQL commands only, and it provides no callable variant.</item>
/// <item><c>registerOutParameter(int, int)</c> and the indexed <c>getXXX(int)</c> OUT-parameter getters have no
/// counterpart in the port's parameter binder (<see cref="SqlParameterBinder"/> binds input values only). Stored-procedure
/// calls therefore run through <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>; see
/// <c>ServerProcessCtl.StartDBProcess</c>.</item>
/// <item>CallableStatement's named-parameter and <c>wasNull()</c> members are JDBC-only for the same reason.</item>
/// </list>
/// <para>
/// The interface stays the empty marker Java declares; it keeps the Java type hierarchy recognisable for the
/// integration slice (the port's <see cref="SqlStatement"/> is sealed and already compiled, so it is not edited to
/// implement it).
/// </para>
/// </remarks>
public interface CCallableStatement : CPreparedStatement
{
}	//	CCallableStatement
