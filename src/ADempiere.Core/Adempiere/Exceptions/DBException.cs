using System.Data.Common;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>
/// Carries a database exception together with the SQL and parameter values that caused it.
/// Port of <c>org.adempiere.exceptions.DBException</c>.
/// </summary>
public class DBException : AdempiereException
{
    private readonly object?[]? sqlParams;

    /// <summary>Creates an exception wrapping a provider error.</summary>
    public DBException(Exception cause)
        : base(cause?.Message ?? "Database operation failed.", cause)
    {
    }

    /// <summary>Creates an exception wrapping a provider error and SQL.</summary>
    public DBException(Exception cause, string sql, IEnumerable<object?>? parameters = null)
        : base(cause?.Message ?? "Database operation failed.", cause)
    {
        SQL = sql;
        sqlParams = parameters?.ToArray();
    }

    /// <summary>Creates an exception with a message.</summary>
    public DBException(string message)
        : base(message)
    {
    }

    /// <summary>SQL that failed, when available.</summary>
    public string? SQL { get; }

    /// <summary>Parameters that failed, when available.</summary>
    public IReadOnlyList<object?>? SQLParams => sqlParams;

    /// <summary>Underlying ADO.NET exception, if present.</summary>
    public DbException? DbError => FindDbException(this);

    /// <summary>Provider error code, or -1 when unavailable.</summary>
    public int ErrorCode => DbError is { } error ? GetErrorCode(error) : -1;

    /// <summary>SQL state, or <see langword="null"/> when unavailable.</summary>
    public string? SQLState => DbError is { } error ? GetSqlState(error) : null;

    /// <summary>Returns this exception plus the failing SQL and parameter values.</summary>
    public override string Message
    {
        get
        {
            var message = base.Message;
            if (Compiere.Util.Util.IsEmpty(SQL))
            {
                return message;
            }

            return sqlParams is null
                ? $"{message}, SQL={SQL}"
                : $"{message}, SQL={SQL} -- [{string.Join(", ", sqlParams.Select(FormatParameter))}]";
        }
    }

    /// <summary>Detects unique constraint violations (PostgreSQL 23505, Oracle 1).</summary>
    public static bool IsUniqueContraintError(Exception exception)
        => HasSqlState(exception, "23505") || (!DB.IsPostgreSQL() && HasErrorCode(exception, 1));

    /// <summary>Detects foreign-key child-record violations (PostgreSQL 23503, Oracle 2292).</summary>
    public static bool IsChildRecordFoundError(Exception exception)
        => HasSqlState(exception, "23503") || (!DB.IsPostgreSQL() && HasErrorCode(exception, 2292));

    /// <summary>Detects Oracle invalid identifier (ORA-00904).</summary>
    public static bool IsInvalidIdentifierError(Exception exception) => HasErrorCode(exception, 904);

    /// <summary>Detects Oracle invalid username/password (ORA-01017).</summary>
    public static bool IsInvalidUserPassError(Exception exception) => HasErrorCode(exception, 1017);

    /// <summary>Detects query timeout/cancellation (PostgreSQL 57014, Oracle 1013).</summary>
    public static bool IsTimeout(Exception exception)
        => HasSqlState(exception, "57014") || (!DB.IsPostgreSQL() && HasErrorCode(exception, 1013));

    private static DbException? FindDbException(Exception? exception)
    {
        while (exception is not null)
        {
            if (exception is DbException dbException)
            {
                return dbException;
            }

            exception = exception.InnerException;
        }

        return null;
    }

    private static string? GetSqlState(DbException exception)
    {
        var property = exception.GetType().GetProperty("SqlState")
                       ?? exception.GetType().GetProperty("SQLState");
        return property?.GetValue(exception) as string;
    }

    private static int GetErrorCode(DbException exception)
    {
        var property = exception.GetType().GetProperty("ErrorCode");
        return property?.GetValue(exception) is int code ? code : exception.ErrorCode;
    }

    private static bool HasSqlState(Exception exception, string state)
        => string.Equals(FindDbException(exception) is { } error ? GetSqlState(error) : null,
            state, StringComparison.Ordinal);

    private static bool HasErrorCode(Exception exception, int code)
        => FindDbException(exception) is { } error && GetErrorCode(error) == code;

    /// <summary>
    /// Formats one bound parameter for the message.
    /// </summary>
    /// <remarks>
    /// The CLR type is included: a provider error such as "Unable to cast object of type 'System.Object' to type
    /// 'System.Boolean'" is caused by a value whose type does not match the column, and the value alone does not show it.
    /// </remarks>
    /// <param name="value">the parameter value.</param>
    /// <returns>the formatted parameter.</returns>
    private static string FormatParameter(object? value)
        => value is null ? "null" : $"{value.ToString() ?? "null"} ({value.GetType().Name})";
}
