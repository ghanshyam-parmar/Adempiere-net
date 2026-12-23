using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using Adempiere.Server.Grpc;
using Compiere.Util;
using Grpc.Core;
using Task = System.Threading.Tasks.Task;
using Google.Protobuf.Collections;

namespace Adempiere.Server.Services;

/// <summary>
/// Remote SQL transport on the server: executes the statements the client sends through the ported <see cref="DB"/> layer and returns
/// materialised rows.
/// </summary>
/// <remarks>
/// <para><b>Port-only component</b>, the substitute for Java's remote JDBC proxies (<c>PreparedStatementProxy</c>/<c>ResultSetProxy</c>/
/// <c>CStatementVO</c>, which RMI marshals between client and server).</para>
/// <para>Transactions are server-side sessions: <see cref="SqlBegin"/> opens a <c>autoCommit=false</c> connection and returns its id;
/// every request carrying that id executes on the same connection until <see cref="SqlCommit"/> or <see cref="SqlRollback"/>. Requests without a
/// session run auto-committed on a fresh connection (or the read-only/write connection from <see cref="DB"/>).</para>
/// <para>Values are typed (<see cref="SqlValue"/>): int/double/decimal/bool/string/bytes/timestamp/guid/null.</para>
/// </remarks>
public sealed class SqlRelayService : Grpc.AdempiereSql.AdempiereSqlBase
{
    private sealed class SqlSession : IDisposable
    {
        public required TransactionConnection Connection { get; init; }

        public void Dispose() => Connection.Dispose();
    }

    //	gRPC service instances are transient: the transaction registry must be process-wide.
    private static readonly ConcurrentDictionary<string, SqlSession> m_sessions = new(StringComparer.Ordinal);
    private static long m_sessionCounter;

    /// <inheritdoc />
    public override Task<SqlBeginReply> SqlBegin(SqlSessionRequest request, ServerCallContext context)
    {
        _ = request;
        _ = context;
        try
        {
            var connection = DB.CreateConnection(autoCommit: false, IsolationLevel.ReadCommitted);
            var sessionId = "sql-" + Interlocked.Increment(ref m_sessionCounter) + "-" + Guid.NewGuid().ToString("N")[..8];
            m_sessions[sessionId] = new SqlSession { Connection = connection };
            return Task.FromResult(new SqlBeginReply { Ok = true, SessionId = sessionId });
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("sql-relay begin: " + exception);
            return Task.FromResult(new SqlBeginReply { Ok = false, Error = exception.Message });
        }
    }

    /// <inheritdoc />
    public override Task<SqlResultReply> SqlCommit(SqlSessionRequest request, ServerCallContext context)
    {
        _ = context;
        return Task.FromResult(Finish(request.SessionId, commit: true));
    }

    /// <inheritdoc />
    public override Task<SqlResultReply> SqlRollback(SqlSessionRequest request, ServerCallContext context)
    {
        _ = context;
        return Task.FromResult(Finish(request.SessionId, commit: false));
    }

    /// <inheritdoc />
    public override Task<SqlResultReply> SqlSavepoint(SqlSavepointRequest request, ServerCallContext context)
    {
        _ = context;
        if (!m_sessions.TryGetValue(request.SessionId, out var session))
        {
            return Task.FromResult(new SqlResultReply { Ok = false, Error = "sql session not found: " + request.SessionId });
        }

        try
        {
            _ = session.Connection.SetSavepoint(request.Name);
            return Task.FromResult(new SqlResultReply { Ok = true });
        }
        catch (Exception exception)
        {
            return Task.FromResult(new SqlResultReply { Ok = false, Error = exception.Message });
        }
    }

    /// <inheritdoc />
    public override Task<SqlResultReply> SqlRollbackToSavepoint(SqlSavepointRequest request, ServerCallContext context)
    {
        _ = context;
        if (!m_sessions.TryGetValue(request.SessionId, out var session))
        {
            return Task.FromResult(new SqlResultReply { Ok = false, Error = "sql session not found: " + request.SessionId });
        }

        try
        {
            session.Connection.RollbackToSavepoint(request.Name);
            return Task.FromResult(new SqlResultReply { Ok = true });
        }
        catch (Exception exception)
        {
            return Task.FromResult(new SqlResultReply { Ok = false, Error = exception.Message });
        }
    }

    /// <inheritdoc />
    public override Task<SqlUpdateReply> SqlExecuteUpdate(SqlRequest request, ServerCallContext context)
    {
        _ = context;
        try
        {
            return Task.FromResult(RunUpdate(request));
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("sql-relay update: " + exception);
            return Task.FromResult(new SqlUpdateReply { Ok = false, Error = exception.Message });
        }
    }

    /// <inheritdoc />
    public override Task<SqlQueryReply> SqlExecuteQuery(SqlRequest request, ServerCallContext context)
    {
        _ = context;
        try
        {
            return Task.FromResult(RunQuery(request));
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("sql-relay query: " + exception);
            return Task.FromResult(new SqlQueryReply { Ok = false, Error = exception.Message });
        }
    }

    /// <summary>Executes a non-query statement on the session (or on a fresh auto-commit connection).</summary>
    private SqlUpdateReply RunUpdate(SqlRequest request)
    {
        if (request.SessionId.Length > 0)
        {
            if (!m_sessions.TryGetValue(request.SessionId, out var session))
            {
                return new SqlUpdateReply { Ok = false, Error = "sql session not found: " + request.SessionId };
            }

            using var command = session.Connection.CreateCommand(request.Sql);
            ApplyParameters(command, request);
            return new SqlUpdateReply { Ok = true, Count = command.ExecuteNonQuery() };
        }

        using var connection = DB.GetConnectionRW();
        using var autoCommand = connection.CreateCommand(request.Sql);
        ApplyParameters(autoCommand, request);
        return new SqlUpdateReply { Ok = true, Count = autoCommand.ExecuteNonQuery() };
    }

    /// <summary>Runs a query and materialises the rows.</summary>
    private SqlQueryReply RunQuery(SqlRequest request)
    {
        var reply = new SqlQueryReply { Ok = true };
        TransactionConnection? temporary = null;
        try
        {
            TransactionConnection connection;
            if (request.SessionId.Length > 0)
            {
                if (!m_sessions.TryGetValue(request.SessionId, out var session))
                {
                    return new SqlQueryReply { Ok = false, Error = "sql session not found: " + request.SessionId };
                }

                connection = session.Connection;
            }
            else
            {
                temporary = DB.GetConnectionRW();
                connection = temporary;
            }

            using var command = connection.CreateCommand(request.Sql);
            ApplyParameters(command, request);
            if (request.TimeoutSeconds > 0)
            {
                command.CommandTimeout = request.TimeoutSeconds;
            }

            using var reader = command.ExecuteReader();
            for (var i = 0; i < reader.FieldCount; i++)
            {
                reply.Columns.Add(reader.GetName(i) ?? string.Empty);
            }

            while (reader.Read())
            {
                if (request.MaxRows > 0 && reply.Rows.Count >= request.MaxRows)
                {
                    break;
                }

                var row = new SqlRow();
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    row.Values.Add(Encode(reader.IsDBNull(i) ? null : reader.GetValue(i)));
                }

                reply.Rows.Add(row);
            }

            return reply;
        }
        finally
        {
            temporary?.Dispose();
        }
    }

    /// <summary>Commits or rolls back a session and forgets it.</summary>
    private SqlResultReply Finish(string sessionId, bool commit)
    {
        if (!m_sessions.TryRemove(sessionId, out var session))
        {
            return new SqlResultReply { Ok = false, Error = "sql session not found: " + sessionId };
        }

        try
        {
            if (commit)
            {
                session.Connection.Commit();
            }
            else
            {
                session.Connection.Rollback();
            }

            return new SqlResultReply { Ok = true };
        }
        catch (Exception exception)
        {
            return new SqlResultReply { Ok = false, Error = exception.Message };
        }
        finally
        {
            session.Dispose();
        }
    }

    /// <summary>Applies the request parameters to the command.</summary>
    private static void ApplyParameters(System.Data.Common.DbCommand command, SqlRequest request)
    {
        for (var i = 0; i < request.Parameters.Count; i++)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = i < request.ParameterNames.Count && request.ParameterNames[i].Length > 0
                ? request.ParameterNames[i]
                : "@p" + i.ToString(CultureInfo.InvariantCulture);
            parameter.Value = Decode(request.Parameters[i]) ?? DBNull.Value;
            _ = command.Parameters.Add(parameter);
        }
    }

    /// <summary>Encodes a CLR value into the wire type.</summary>
    private static SqlValue Encode(object? value)
    {
        switch (value)
        {
            case null:
            case DBNull:
                return new SqlValue { NullValue = true };
            case bool boolean:
                return new SqlValue { BoolValue = boolean };
            case byte[] bytes:
                return new SqlValue { BytesValue = Google.Protobuf.ByteString.CopyFrom(bytes) };
            case short shortValue:
                return new SqlValue { IntValue = shortValue };
            case int intValue:
                return new SqlValue { IntValue = intValue };
            case long longValue:
                return new SqlValue { IntValue = longValue };
            case decimal decimalValue:
                return new SqlValue { DecimalValue = decimalValue.ToString(CultureInfo.InvariantCulture) };
            case float floatValue:
                return new SqlValue { DoubleValue = floatValue };
            case double doubleValue:
                return new SqlValue { DoubleValue = doubleValue };
            case DateTime dateTime:
                return new SqlValue { TimestampMs = new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified)).ToUnixTimeMilliseconds() };
            case DateTimeOffset dateTimeOffset:
                return new SqlValue { TimestampMs = dateTimeOffset.ToUnixTimeMilliseconds() };
            case Guid guid:
                return new SqlValue { GuidValue = guid.ToString() };
            default:
                return new SqlValue { StringValue = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty };
        }
    }

    /// <summary>Decodes a wire value into a CLR value.</summary>
    private static object? Decode(SqlValue value)
    {
        return value.ValueCase switch
        {
            SqlValue.ValueOneofCase.NullValue => null,
            SqlValue.ValueOneofCase.IntValue => value.IntValue,
            SqlValue.ValueOneofCase.DoubleValue => value.DoubleValue,
            SqlValue.ValueOneofCase.DecimalValue => decimal.Parse(value.DecimalValue, CultureInfo.InvariantCulture),
            SqlValue.ValueOneofCase.BoolValue => value.BoolValue,
            SqlValue.ValueOneofCase.StringValue => value.StringValue,
            SqlValue.ValueOneofCase.BytesValue => value.BytesValue.ToByteArray(),
            SqlValue.ValueOneofCase.TimestampMs => DateTimeOffset.FromUnixTimeMilliseconds(value.TimestampMs).UtcDateTime,
            SqlValue.ValueOneofCase.GuidValue => Guid.Parse(value.GuidValue),
            _ => null,
        };
    }
}
