using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// Reader accessors with <c>java.sql.ResultSet</c> semantics.
/// </summary>
/// <remarks>
/// JDBC coerces NULL: <c>getInt</c> returns 0, <c>getString</c> returns <c>null</c>, <c>getBigDecimal</c> returns
/// <c>null</c>. ADO.NET throws <see cref="InvalidCastException"/> instead, which breaks ported code that relies on the
/// JDBC behaviour — ADempiere has nullable numeric and date columns (<c>AD_Reference_Value_ID</c>, <c>ValueMin</c>,
/// …) that the Java code reads with <c>getInt</c>.
/// </remarks>
public static class JdbcRead
{
    /// <summary>Returns the integer at <paramref name="ordinal"/>, or 0 for NULL (JDBC <c>getInt</c>).</summary>
    public static int GetInt(DbDataReader reader, int ordinal)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
    }

    /// <summary>Returns the integer at <paramref name="column"/>, or 0 for NULL.</summary>
    public static int GetInt(DbDataReader reader, string column)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
    }

    /// <summary>
    /// Returns the string at <paramref name="ordinal"/>, or <see langword="null"/> for NULL.
    /// </summary>
    /// <remarks>
    /// JDBC <c>ResultSet.getString(int)</c> converts <b>any</b> column type to text (numeric, date, boolean), and the
    /// ported code depends on that: for example <c>Login.loadDefault</c> reads a default value whose column may be
    /// numeric. <see cref="System.Data.Common.DbDataReader.GetString(int)"/> only accepts text columns (Npgsql throws
    /// <see cref="InvalidCastException"/> on numeric), so the value is read through <c>GetValue</c> and converted, which is
    /// exactly the JDBC contract.
    /// </remarks>
    public static string? GetString(DbDataReader reader, int ordinal)
    {
        ArgumentNullException.ThrowIfNull(reader);
        if (reader.IsDBNull(ordinal))
        {
            return null;
        }

        return reader.GetValue(ordinal) switch
        {
            string text => text,
            DateTime timestamp => timestamp.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            bool flag => flag ? "true" : "false",
            var value => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
        };
    }

    /// <summary>Returns the string at <paramref name="column"/>, or <see langword="null"/> for NULL.</summary>
    /// <remarks>Same JDBC conversion contract as <see cref="GetString(DbDataReader,int)"/>.</remarks>
    public static string? GetString(DbDataReader reader, string column)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return GetString(reader, reader.GetOrdinal(column));
    }

    /// <summary>Returns the decimal at <paramref name="ordinal"/>, or <see langword="null"/> for NULL.</summary>
    public static decimal? GetDecimal(DbDataReader reader, int ordinal)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
    }

    /// <summary>Returns the timestamp at <paramref name="ordinal"/>, or <see langword="null"/> for NULL.</summary>
    public static DateTime? GetTimestamp(DbDataReader reader, int ordinal)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
    }

    /// <summary>Returns whether the flag at <paramref name="ordinal"/> equals <c>"Y"</c>.</summary>
    public static bool GetYesNo(DbDataReader reader, int ordinal)
        => string.Equals(GetString(reader, ordinal), "Y", StringComparison.Ordinal);
}
