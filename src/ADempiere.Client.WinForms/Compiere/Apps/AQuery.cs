using Dapper;
using Npgsql;

namespace Compiere.Apps;

/// <summary>
/// Client-side data access, used for the queries the client itself issues (Java ran those through
/// <c>DB.getSQLValue</c>).
/// </summary>
/// <remarks>
/// <para>The ported model layer (<c>Compiere.Model</c>, <c>Compiere.Util.DB</c>) keeps using the provider-neutral
/// <c>DbCommand</c> path, because that is how the Java code talks to JDBC. For the few reads the <b>client</b> owns — the
/// menu tree id, the window name of a tab, the record count of a tab — this helper uses Dapper over Npgsql, which keeps
/// those queries short and mapping-free.</para>
/// <para>The connection string comes from the same <see cref="Compiere.Db.Core.CConnection"/> the ported layer uses, so
/// there is one configuration source.</para>
/// </remarks>
internal static class AQuery
{
    /// <summary>Builds an open Npgsql connection for the configured target.</summary>
    /// <returns>the connection.</returns>
    public static NpgsqlConnection OpenConnection()
    {
        var cc = Compiere.Db.Core.CConnection.Get();
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = cc.GetDbHost(),
            Port = cc.GetDbPort(),
            Database = cc.GetDbName(),
            Username = cc.GetDbUid(),
            Password = cc.GetDbPwd(),
        };
        var connection = new NpgsqlConnection(builder.ConnectionString);
        connection.Open();
        return connection;
    }

    /// <summary>Runs a scalar query (Java <c>DB.getSQLValue</c>).</summary>
    /// <typeparam name="T">result type.</typeparam>
    /// <param name="sql">the SQL.</param>
    /// <param name="parameters">the parameters.</param>
    /// <returns>the value.</returns>
    public static T QueryScalar<T>(string sql, object? parameters = null)
    {
        using var connection = OpenConnection();
        var value = connection.ExecuteScalar<T>(sql, parameters);
        return value is null ? default! : value;
    }

    /// <summary>Runs a query returning the first row (Java <c>DB.getSQLValueString</c> et al.).</summary>
    /// <typeparam name="T">row type.</typeparam>
    /// <param name="sql">the SQL.</param>
    /// <param name="parameters">the parameters.</param>
    /// <returns>the row, or <see langword="default"/>.</returns>
    public static T? QueryFirstOrDefault<T>(string sql, object? parameters = null)
    {
        using var connection = OpenConnection();
        return connection.QueryFirstOrDefault<T>(sql, parameters);
    }

    /// <summary>Verifies that the configured target answers a trivial query (Java's <c>DB.connect()</c> test).</summary>
    /// <returns><see langword="true"/> when the database responds.</returns>
    public static bool TestConnection()
    {
        try
        {
            using var connection = OpenConnection();
            return connection.ExecuteScalar<int>("SELECT 1") == 1;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
