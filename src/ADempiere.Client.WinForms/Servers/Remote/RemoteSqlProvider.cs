using System.Collections;
using System.Data;
using System.Data.Common;
using System.Globalization;
using Adempiere.Server.Grpc;
using Compiere.Util;
using Google.Protobuf.Collections;
using Grpc.Net.Client;
using GrpcClient = Adempiere.Server.Grpc.AdempiereSql.AdempiereSqlClient;

namespace Compiere.Servers.Remote;

/// <summary>
/// Shared gRPC channel for the remote SQL transport (one channel per server address and process).
/// </summary>
internal static class RemoteSqlChannel
{
    private static readonly Dictionary<string, GrpcChannel> Channels = new(StringComparer.Ordinal);
    private static readonly object Lock = new();

    /// <summary>Returns the shared channel for the address.</summary>
    /// <param name="url">the server address.</param>
    /// <returns>the channel.</returns>
    public static GrpcChannel Get(string url)
    {
        lock (Lock)
        {
            if (!Channels.TryGetValue(url, out var channel))
            {
                //	Cleartext HTTP/2 (h2c) for the loopback server.
                AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
                channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions
                {
                    HttpHandler = new System.Net.Http.SocketsHttpHandler { EnableMultipleHttp2Connections = true },
                });
                Channels[url] = channel;
            }

            return channel;
        }
    }
}

/// <summary>
/// <see cref="IConnectionProvider"/> that executes the SQL through the application server's gRPC SQL relay instead of a local database
/// driver — the port's substitute for Java's remote JDBC proxies.
/// </summary>
public sealed class RemoteConnectionProvider : IConnectionProvider
{
    private readonly string m_url;

    /// <summary>Creates the provider for the server address.</summary>
    /// <param name="url">the server address, e.g. <c>http://127.0.0.1:47100</c>.</param>
    public RemoteConnectionProvider(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        m_url = url;
    }

    /// <summary>The server address.</summary>
    public string Url => m_url;

    /// <inheritdoc />
    public TransactionConnection CreateConnection(bool autoCommit, IsolationLevel isolationLevel)
        => new(new RemoteDbConnection(m_url, isolationLevel), autoCommit, isolationLevel);

    /// <inheritdoc />
    public bool IsOracle => false;

    /// <inheritdoc />
    public bool IsPostgreSQL => true;

    /// <inheritdoc />
    public string GetDatabaseInfo() => "PostgreSQL via gRPC " + m_url;
}

/// <summary>Server-side SQL error surfaced as a <see cref="DbException"/>.</summary>
public sealed class RemoteSqlException : DbException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">the server's error message.</param>
    public RemoteSqlException(string message)
        : base(message)
    {
    }

    /// <inheritdoc />
    public override int ErrorCode => -1;
}

/// <summary>A <see cref="DbConnection"/> whose statements run on the application server.</summary>
public sealed class RemoteDbConnection : DbConnection
{
    private readonly string m_url;
    private readonly GrpcClient m_client;
    private ConnectionState m_state = ConnectionState.Closed;

    /// <summary>Creates the connection.</summary>
    /// <param name="url">the server address.</param>
    /// <param name="isolationLevel">the requested isolation level (used for the remote transaction).</param>
    public RemoteDbConnection(string url, IsolationLevel isolationLevel = IsolationLevel.Unspecified)
    {
        m_url = url;
        IsolationLevel = isolationLevel;
        m_client = new GrpcClient(RemoteSqlChannel.Get(url));
    }

    /// <summary>The remote client used by the commands.</summary>
    internal GrpcClient Client => m_client;

    /// <summary>The requested isolation level.</summary>
    internal IsolationLevel IsolationLevel { get; }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string ConnectionString { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string Database => "adempiere";

    /// <inheritdoc />
    public override string DataSource => m_url;

    /// <inheritdoc />
    public override string ServerVersion => "gRPC";

    /// <inheritdoc />
    public override ConnectionState State => m_state;

    /// <inheritdoc />
    public override void ChangeDatabase(string databaseName) => throw new NotSupportedException("ChangeDatabase is not supported over gRPC");

    /// <inheritdoc />
    public override void Close() => m_state = ConnectionState.Closed;

    /// <inheritdoc />
    public override void Open() => m_state = ConnectionState.Open;

    /// <inheritdoc />
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        var reply = m_client.SqlBegin(new SqlSessionRequest());
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }

        return new RemoteDbTransaction(this, reply.SessionId, isolationLevel);
    }

    /// <inheritdoc />
    protected override DbCommand CreateDbCommand() => new RemoteDbCommand(this);
}

/// <summary>A remote transaction: the server session id travels with every command.</summary>
public sealed class RemoteDbTransaction : DbTransaction
{
    private readonly RemoteDbConnection m_connection;
    private readonly GrpcClient m_client;
    private bool m_finished;

    /// <summary>Creates the transaction for a server session.</summary>
    /// <param name="connection">the connection.</param>
    /// <param name="sessionId">the server session id.</param>
    /// <param name="isolationLevel">the isolation level.</param>
    internal RemoteDbTransaction(RemoteDbConnection connection, string sessionId, IsolationLevel isolationLevel)
    {
        m_connection = connection;
        SessionId = sessionId;
        IsolationLevel = isolationLevel == IsolationLevel.Unspecified ? IsolationLevel.ReadCommitted : isolationLevel;
        m_client = connection.Client;
    }

    /// <summary>The server session id.</summary>
    public string SessionId { get; }

    /// <inheritdoc />
    protected override DbConnection DbConnection => m_connection;

    /// <inheritdoc />
    public override IsolationLevel IsolationLevel { get; }

    /// <inheritdoc />
    public override void Commit()
    {
        if (m_finished)
        {
            return;
        }

        m_finished = true;
        var reply = m_client.SqlCommit(new SqlSessionRequest { SessionId = SessionId });
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }
    }

    /// <inheritdoc />
    public override void Rollback()
    {
        if (m_finished)
        {
            return;
        }

        m_finished = true;
        var reply = m_client.SqlRollback(new SqlSessionRequest { SessionId = SessionId });
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }
    }

    /// <inheritdoc />
    public override void Save(string savepointName)
    {
        var reply = m_client.SqlSavepoint(new SqlSavepointRequest { SessionId = SessionId, Name = savepointName });
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }
    }

    /// <inheritdoc />
    public override void Rollback(string savepointName)
    {
        var reply = m_client.SqlRollbackToSavepoint(new SqlSavepointRequest { SessionId = SessionId, Name = savepointName });
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && !m_finished)
        {
            //	A disposed, uncommitted transaction is rolled back on the server (ADO.NET semantics).
            m_finished = true;
            try
            {
                _ = m_client.SqlRollback(new SqlSessionRequest { SessionId = SessionId });
            }
            catch (Exception)
            {
                //	Best effort: the session is gone with the server or the connection.
            }
        }

        base.Dispose(disposing);
    }
}

/// <summary>A command executed by the application server over gRPC.</summary>
public sealed class RemoteDbCommand : DbCommand
{
    private readonly RemoteDbConnection m_connection;
    private readonly RemoteDbParameterCollection m_parameters = new();
    private RemoteDbTransaction? m_transaction;
    private string m_commandText = string.Empty;
    private int m_commandTimeout = 30;

    /// <summary>Creates the command.</summary>
    /// <param name="connection">the connection.</param>
    internal RemoteDbCommand(RemoteDbConnection connection)
    {
        m_connection = connection;
    }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string CommandText
    {
        get => m_commandText;
        set => m_commandText = value ?? string.Empty;
    }

    /// <inheritdoc />
    public override int CommandTimeout
    {
        get => m_commandTimeout;
        set => m_commandTimeout = value;
    }

    /// <inheritdoc />
    public override CommandType CommandType { get; set; } = CommandType.Text;

    /// <inheritdoc />
    public override bool DesignTimeVisible { get; set; }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.AllowNull]
    protected override DbConnection DbConnection
    {
        get => m_connection;
        set => throw new NotSupportedException("The connection of a remote command is fixed");
    }

    /// <inheritdoc />
    protected override DbParameterCollection DbParameterCollection => m_parameters;

    /// <inheritdoc />
    protected override DbTransaction? DbTransaction
    {
        get => m_transaction;
        set => m_transaction = value as RemoteDbTransaction;
    }

    /// <inheritdoc />
    public override UpdateRowSource UpdatedRowSource { get; set; } = UpdateRowSource.None;

    /// <inheritdoc />
    public override void Cancel()
    {
        //	Cancellation is not exposed over the proto yet; the statement runs to completion (or its CommandTimeout).
    }

    /// <inheritdoc />
    public override void Prepare()
    {
        //	Nothing to prepare: the server prepares each statement when it executes it.
    }

    /// <inheritdoc />
    protected override DbParameter CreateDbParameter() => new RemoteDbParameter();

    /// <inheritdoc />
    public override int ExecuteNonQuery()
    {
        var reply = m_connection.Client.SqlExecuteUpdate(BuildRequest());
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }

        return reply.Count;
    }

    /// <inheritdoc />
    public override object? ExecuteScalar()
    {
        var reply = m_connection.Client.SqlExecuteQuery(BuildRequest(maxRows: 1));
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }

        return reply.Rows.Count == 0 || reply.Rows[0].Values.Count == 0 ? null : RemoteSqlValues.Decode(reply.Rows[0].Values[0]);
    }

    /// <inheritdoc />
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        var reply = m_connection.Client.SqlExecuteQuery(BuildRequest());
        if (!reply.Ok)
        {
            throw new RemoteSqlException(reply.Error);
        }

        return new RemoteDbDataReader(reply);
    }

    /// <summary>Builds the wire request from the command text, the session and the parameters.</summary>
    private SqlRequest BuildRequest(int maxRows = 0)
    {
        var request = new SqlRequest
        {
            SessionId = m_transaction?.SessionId ?? string.Empty,
            Sql = m_commandText,
            TimeoutSeconds = m_commandTimeout,
            MaxRows = maxRows,
        };
        foreach (var parameter in m_parameters.Items)
        {
            request.Parameters.Add(RemoteSqlValues.Encode(parameter.Value));
            request.ParameterNames.Add(parameter.ParameterName ?? string.Empty);
        }

        return request;
    }
}

/// <summary>A parameter of a remote command.</summary>
public sealed class RemoteDbParameter : DbParameter
{
    /// <inheritdoc />
    public override DbType DbType { get; set; } = DbType.Object;

    /// <inheritdoc />
    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

    /// <inheritdoc />
    public override bool IsNullable { get; set; }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string ParameterName { get; set; } = string.Empty;

    /// <inheritdoc />
    public override int Size { get; set; }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string SourceColumn { get; set; } = string.Empty;

    /// <inheritdoc />
    public override bool SourceColumnNullMapping { get; set; }

    /// <inheritdoc />
    public override object? Value { get; set; }

    /// <inheritdoc />
    public override void ResetDbType() => DbType = DbType.Object;
}

/// <summary>The parameter list of a remote command.</summary>
public sealed class RemoteDbParameterCollection : DbParameterCollection
{
    /// <summary>The parameters.</summary>
    internal List<RemoteDbParameter> Items { get; } = [];

    /// <inheritdoc />
    public override int Count => Items.Count;

    /// <inheritdoc />
    public override object SyncRoot => Items;

    /// <inheritdoc />
    public override int Add(object value)
    {
        Items.Add((RemoteDbParameter)value);
        return Items.Count - 1;
    }

    /// <inheritdoc />
    public override void AddRange(Array values)
    {
        foreach (var value in values)
        {
            _ = Add(value!);
        }
    }

    /// <inheritdoc />
    public override void Clear() => Items.Clear();

    /// <inheritdoc />
    public override bool Contains(object value) => Items.Contains((RemoteDbParameter)value);

    /// <inheritdoc />
    public override bool Contains(string value) => IndexOf(value) >= 0;

    /// <inheritdoc />
    public override void CopyTo(Array array, int index) => ((ICollection)Items).CopyTo(array, index);

    /// <inheritdoc />
    public override IEnumerator GetEnumerator() => Items.GetEnumerator();

    /// <inheritdoc />
    public override int IndexOf(object value) => Items.IndexOf((RemoteDbParameter)value);

    /// <inheritdoc />
    public override int IndexOf(string parameterName)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (string.Equals(Items[i].ParameterName, parameterName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc />
    public override void Insert(int index, object value) => Items.Insert(index, (RemoteDbParameter)value);

    /// <inheritdoc />
    public override void Remove(object value) => Items.Remove((RemoteDbParameter)value);

    /// <inheritdoc />
    public override void RemoveAt(int index) => Items.RemoveAt(index);

    /// <inheritdoc />
    public override void RemoveAt(string parameterName)
    {
        var index = IndexOf(parameterName);
        if (index >= 0)
        {
            Items.RemoveAt(index);
        }
    }

    /// <inheritdoc />
    protected override DbParameter GetParameter(int index) => Items[index];

    /// <inheritdoc />
    protected override DbParameter GetParameter(string parameterName) => Items[IndexOf(parameterName)];

    /// <inheritdoc />
    protected override void SetParameter(int index, DbParameter value) => Items[index] = (RemoteDbParameter)value;

    /// <inheritdoc />
    protected override void SetParameter(string parameterName, DbParameter value) => Items[IndexOf(parameterName)] = (RemoteDbParameter)value;
}

/// <summary>A forward-only, read-only reader over the rows materialised by the server.</summary>
public sealed class RemoteDbDataReader : DbDataReader
{
    private readonly object?[][] m_rows;
    private readonly string[] m_columns;
    private int m_index = -1;
    private bool m_closed;

    /// <summary>Creates the reader from the query reply.</summary>
    /// <param name="reply">the server reply.</param>
    internal RemoteDbDataReader(SqlQueryReply reply)
    {
        m_columns = [.. reply.Columns];
        m_rows = new object?[reply.Rows.Count][];
        for (var r = 0; r < reply.Rows.Count; r++)
        {
            var values = reply.Rows[r].Values;
            var row = new object?[values.Count];
            for (var i = 0; i < values.Count; i++)
            {
                row[i] = RemoteSqlValues.Decode(values[i]);
            }

            m_rows[r] = row;
        }
    }

    /// <inheritdoc />
    public override int FieldCount => m_columns.Length;

    /// <inheritdoc />
    public override bool HasRows => m_rows.Length > 0;

    /// <inheritdoc />
    public override bool IsClosed => m_closed;

    /// <inheritdoc />
    public override int RecordsAffected => -1;

    /// <inheritdoc />
    public override int Depth => 0;

    /// <inheritdoc />
    public override object this[int ordinal] => GetValue(ordinal);

    /// <inheritdoc />
    public override object this[string name] => GetValue(GetOrdinal(name));

    /// <inheritdoc />
    public override bool Read()
    {
        if (m_index + 1 >= m_rows.Length)
        {
            m_index = m_rows.Length;
            return false;
        }

        m_index++;
        return true;
    }

    /// <inheritdoc />
    public override bool NextResult() => false;

    /// <inheritdoc />
    public override string GetName(int ordinal) => m_columns[ordinal];

    /// <inheritdoc />
    public override int GetOrdinal(string name)
    {
        for (var i = 0; i < m_columns.Length; i++)
        {
            if (string.Equals(m_columns[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        throw new IndexOutOfRangeException("column not found: " + name);
    }

    /// <inheritdoc />
    public override object GetValue(int ordinal) => m_rows[m_index][ordinal] ?? DBNull.Value;

    /// <inheritdoc />
    public override int GetValues(object[] values)
    {
        var count = Math.Min(values.Length, FieldCount);
        for (var i = 0; i < count; i++)
        {
            values[i] = GetValue(i);
        }

        return count;
    }

    /// <inheritdoc />
    public override bool IsDBNull(int ordinal) => GetValue(ordinal) is DBNull;

    /// <inheritdoc />
    public override Type GetFieldType(int ordinal) => m_rows[m_index][ordinal]?.GetType() ?? typeof(object);

    /// <inheritdoc />
    public override string GetDataTypeName(int ordinal) => GetFieldType(ordinal).Name;

    /// <inheritdoc />
    public override bool GetBoolean(int ordinal) => Convert.ToBoolean(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override byte GetByte(int ordinal) => Convert.ToByte(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length)
    {
        var bytes = (byte[])GetValue(ordinal);
        var count = Math.Min(length, bytes.Length - (int)dataOffset);
        if (buffer is not null)
        {
            Array.Copy(bytes, dataOffset, buffer, bufferOffset, count);
        }

        return count;
    }

    /// <inheritdoc />
    public override char GetChar(int ordinal) => Convert.ToChar(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length)
    {
        var chars = Convert.ToString(GetValue(ordinal), CultureInfo.InvariantCulture)?.ToCharArray() ?? [];
        var count = Math.Min(length, chars.Length - (int)dataOffset);
        if (buffer is not null)
        {
            Array.Copy(chars, dataOffset, buffer, bufferOffset, count);
        }

        return count;
    }

    /// <inheritdoc />
    public override DateTime GetDateTime(int ordinal) => Convert.ToDateTime(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override decimal GetDecimal(int ordinal) => Convert.ToDecimal(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override double GetDouble(int ordinal) => Convert.ToDouble(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override float GetFloat(int ordinal) => Convert.ToSingle(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override Guid GetGuid(int ordinal) => GetValue(ordinal) is Guid guid ? guid : Guid.Parse(Convert.ToString(GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty);

    /// <inheritdoc />
    public override short GetInt16(int ordinal) => Convert.ToInt16(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override int GetInt32(int ordinal) => Convert.ToInt32(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override long GetInt64(int ordinal) => Convert.ToInt64(GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override string GetString(int ordinal) => Convert.ToString(GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty;

    /// <inheritdoc />
    public override IEnumerator GetEnumerator() => new DbEnumerator(this, closeReader: false);

    /// <inheritdoc />
    public override void Close() => m_closed = true;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        m_closed = true;
        base.Dispose(disposing);
    }
}

/// <summary>Encodes/decodes the SQL wire values.</summary>
internal static class RemoteSqlValues
{
    /// <summary>Encodes a CLR value.</summary>
    /// <param name="value">the value.</param>
    /// <returns>the wire value.</returns>
    public static SqlValue Encode(object? value)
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

    /// <summary>Decodes a wire value.</summary>
    /// <param name="value">the wire value.</param>
    /// <returns>the CLR value.</returns>
    public static object? Decode(SqlValue value)
    {
        switch (value.ValueCase)
        {
            case SqlValue.ValueOneofCase.NullValue:
                return null;
            case SqlValue.ValueOneofCase.IntValue:
                return value.IntValue is >= int.MinValue and <= int.MaxValue ? (int)value.IntValue : value.IntValue;
            case SqlValue.ValueOneofCase.DoubleValue:
                return value.DoubleValue;
            case SqlValue.ValueOneofCase.DecimalValue:
                return decimal.Parse(value.DecimalValue, CultureInfo.InvariantCulture);
            case SqlValue.ValueOneofCase.BoolValue:
                return value.BoolValue;
            case SqlValue.ValueOneofCase.StringValue:
                return value.StringValue;
            case SqlValue.ValueOneofCase.BytesValue:
                return value.BytesValue.ToByteArray();
            case SqlValue.ValueOneofCase.TimestampMs:
                return DateTimeOffset.FromUnixTimeMilliseconds(value.TimestampMs).UtcDateTime;
            case SqlValue.ValueOneofCase.GuidValue:
                return Guid.Parse(value.GuidValue);
            default:
                return null;
        }
    }
}
