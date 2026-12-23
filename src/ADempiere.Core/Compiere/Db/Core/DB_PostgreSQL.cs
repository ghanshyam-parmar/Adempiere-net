using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.DbPort;
using ConvertDb = Compiere.DbPort.Convert;
using Compiere.Model;
using Compiere.Util;
using Npgsql;

namespace Compiere.Db.Core;

/// <summary>
/// PostgreSQL dialect and connection pool.
/// Port of <c>org.compiere.db.DB_PostgreSQL</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>org.postgresql.Driver</c> + <c>DriverManager</c> → <see cref="NpgsqlFactory"/> and
/// <see cref="NpgsqlConnection"/>; <c>getConnectionURL</c> returns an Npgsql connection string rather than a JDBC URL.</item>
/// <item>HikariCP <c>DataSource</c> → <see cref="NpgsqlDataSource"/> built with pool settings mapped from the Hikari
/// configuration (maximum pool size, connection test query via <c>ConnectionLifetime</c>/keepalive).</item>
/// <item>JNDI lookups (<c>java:/AdempiereDS</c>, <c>java:comp/env/java/AdempiereDS</c>) are not available in .NET; the port
/// always builds the standalone data source and logs the same messages.</item>
/// <item><c>RowSet</c>/<c>ConnectionPoolDataSource</c> have no ADO.NET counterpart and keep Java's
/// <see cref="NotSupportedException"/> behaviour.</item>
/// </list>
/// </remarks>
public class DB_PostgreSQL : AdempiereDatabase
{
    /// <summary>The former JDBC driver class name.</summary>
    public static readonly string DRIVER = "org.postgresql.Driver";

    /// <summary>The default port.</summary>
    public const int DEFAULT_PORT = 5432;

    /// <summary>The native-keyword marker used by paging SQL.</summary>
    public static readonly string NATIVE_MARKER = "NATIVE_" + Database.DB_POSTGRESQL + "_KEYWORD";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DB_PostgreSQL));

    private DbProviderFactory? s_driver;
    private DbDataSource? datasourceLongRunning;
    private DbDataSource? datasourceShortRunning;
    private readonly ConvertDb m_convert = new Convert_PostgreSQL();
    private string? m_connection;
    private string? m_dbName;
    private string? m_userName;
    private string? m_connectionURL;

    /// <summary>Creates the PostgreSQL dialect.</summary>
    public DB_PostgreSQL()
    {
    }

    /// <summary>The SQL converter.</summary>
    public ConvertDb GetConvert() => m_convert;

    /// <summary>The database name.</summary>
    public string GetName() => Database.DB_POSTGRESQL;

    /// <summary>The driver description.</summary>
    public string GetDescription()
    {
        try
        {
            s_driver ??= GetDriver();
        }
        catch
        {
            // Java swallows this.
        }

        return s_driver is not null ? s_driver.GetType().FullName ?? "Npgsql" : "No Driver";
    }

    /// <summary>The default port.</summary>
    public int GetStandardPort() => DEFAULT_PORT;

    /// <summary>The provider factory (Java's <c>Driver</c>).</summary>
    public DbProviderFactory GetDriver()
    {
        if (s_driver is null)
        {
            s_driver = NpgsqlFactory.Instance;
        }

        return s_driver;
    }

    /// <summary>The connection string for a connection definition.</summary>
    public string GetConnectionURL(CConnection connection)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = connection.GetDbHost(),
            Port = connection.GetDbPort(),
            Database = connection.GetDbName(),
            Username = connection.GetDbUid(),
            Password = connection.GetDbPwd(),
            // JDBC's ?encoding=UNICODE has no Npgsql equivalent; UTF-8 is the protocol default.
        };
        m_connection = builder.ConnectionString;
        m_dbName = connection.GetDbName();
        return m_connection;
    }

    /// <summary>The connection string from its parts.</summary>
    public string GetConnectionURL(string dbHost, int dbPort, string dbName, string userName)
        => new NpgsqlConnectionStringBuilder
        {
            Host = dbHost,
            Port = dbPort,
            Database = dbName,
            Username = userName
        }.ConnectionString;

    /// <summary>The connection string for an existing URL and a user.</summary>
    public string GetConnectionURL(string connectionURL, string userName)
    {
        m_userName = userName;
        m_connectionURL = connectionURL;
        return m_connectionURL;
    }

    /// <summary>The catalog.</summary>
    public string? GetCatalog() => m_dbName;

    /// <summary>The schema (the database user, as in Java).</summary>
    public string? GetSchema()
    {
        if (m_userName is null)
        {
            var cconn = CConnection.Get(null);
            m_userName = cconn.GetDbUid();
        }

        // Validate.
        if (m_userName is null)
        {
            Log.Severe("User Name not set (yet) - call getConnectionURL first");
            return null;
        }

        return m_userName;
    }

    /// <summary>Whether BLOBs are supported (yes).</summary>
    public bool SupportsBLOB() => true;

    /// <inheritdoc />
    public override string ToString()
        => "DB_PostgreSQL[" + m_connectionURL + "]";

    /// <summary>The pool status text.</summary>
    public string? GetStatus()
    {
        if (datasourceLongRunning is null)
        {
            return null;
        }

        var sb = new System.Text.StringBuilder();
        try
        {
            sb.Append("# Connections: ").Append(datasourceLongRunning.GetType().Name);
        }
        catch
        {
            // Java ignores this too.
        }

        return sb.ToString();
    }

    /// <summary>Converts an Oracle statement to PostgreSQL.</summary>
    public string ConvertStatement(string oraStatement)
    {
        var retValue = m_convert.ConvertSql(oraStatement);
        // begin vpj-cd 24/06/2005 e-evolution
        if (retValue is null)
        {
            Log.Log(LogLevel.Severe, "DB_PostgreSQL.convertStatement - Not Converted (" + oraStatement + ") - "
                                     + m_convert.GetConversionError());
            throw new ArgumentException("DB_PostgreSQL.convertStatement - Not Converted (" + oraStatement + ") - "
                                        + m_convert.GetConversionError());
        }

        // end vpj-cd 24/06/2005 e-evolution
        // begin vpj-cd e-evolution 03/14/2005
        if (retValue.Length == 0)
        {
            return oraStatement;
        }

        // end vpj-cd e-evolution 03/14/2005
        if (retValue.Length != 1)
        {
            Log.Log(LogLevel.Severe, "DB_PostgreSQL.convertStatement - ConvertDb Command Number=" + retValue.Length
                                     + " (" + oraStatement + ") - " + m_convert.GetConversionError());
            throw new ArgumentException("DB_PostgreSQL.convertStatement - ConvertDb Command Number=" + retValue.Length
                                        + " (" + oraStatement + ") - " + m_convert.GetConversionError());
        }

        // Diagnostics.
        if (!oraStatement.Equals(retValue[0], StringComparison.Ordinal)
            && !retValue[0].Contains("AD_Error", StringComparison.Ordinal))
        {
            Log.Log(LogLevel.Finest, "PostgreSQL =>" + retValue[0] + "<= <" + oraStatement + ">");
        }

        ConvertDb.LogMigrationScript(oraStatement, retValue[0]);
        return retValue[0];
    }

    /// <summary>The system user.</summary>
    public string GetSystemUser() => "postgres";

    /// <summary>The system database.</summary>
    public string GetSystemDatabase(string databaseName) => "template1";

    /// <summary>Quotes a timestamp as a PostgreSQL date literal.</summary>
    public string TO_DATE(DateTime? time, bool dayOnly)
    {
        if (time is null)
        {
            return "current_date";
        }

        var myDate = time.Value.ToString("yyyy-MM-dd HH:mm:ss");
        if (dayOnly)
        {
            return "TO_DATE('" + myDate[..10] + "','YYYY-MM-DD')";
        }

        return "TO_DATE('" + myDate + "','YYYY-MM-DD HH24:MI:SS')";
    }

    /// <summary>
    /// Builds a TO_CHAR expression (Java <c>DB_PostgreSQL.TO_CHAR</c>).
    /// </summary>
    /// <remarks>
    /// Java's numeric/date branches are <b>commented out</b> in this method (the whole <c>/* … */</c> block), so the Java method
    /// returns exactly <c>CAST (column AS Text)</c>. The port had uncommented them, which appended <c> AS TEXT</c> and a closing
    /// parenthesis after the cast — producing <c>CAST (COUNT(*) AS Text) AS TEXT)</c> and destroying every statement that embeds
    /// the expression (the <c>MSystem</c> statistics query, for example, became
    /// <c>SELECT 'C'||(SELECT CAST (COUNT(*) AS Text) AS TEXT) FROM AD_Client)||…</c> and failed with
    /// <c>syntax error at or near ")"</c>). The port keeps Java's effective behaviour.
    /// </remarks>
    /// <param name="columnName">the column or expression.</param>
    /// <param name="displayType">the display type (unused, as in Java).</param>
    /// <param name="adLanguage">the language (unused, as in Java).</param>
    /// <returns>the cast expression.</returns>
    public string TO_CHAR(string columnName, int displayType, string? adLanguage)
    {
        _ = displayType;
        _ = adLanguage;
        return new System.Text.StringBuilder("CAST (")
            .Append(columnName)
            .Append(" AS Text)")
            .ToString();
    }

    /// <summary>Quotes a number with the display type's precision.</summary>
    public string TO_NUMBER(decimal? number, int displayType)
    {
        if (number is null)
        {
            return "NULL";
        }

        var result = number.Value;
        var scale = DisplayType.GetDefaultPrecision(displayType);
        if (scale > Scale(result))
        {
            try
            {
                result = Math.Round(result, scale, MidpointRounding.AwayFromZero);
            }
            catch
            {
                // Java swallows this too.
            }
        }

        return result.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static int Scale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>The OS commands for a create/drop operation.</summary>
    public string[]? GetCommands(int cmdType)
    {
        if (AdempiereDatabase.CMD_CREATE_USER == cmdType)
        {
            return ["CREATE USER adempiere;"];
        }

        if (AdempiereDatabase.CMD_CREATE_DATABASE == cmdType)
        {
            return
            [
                "CREATE DATABASE adempiere OWNER adempiere;",
                "GRANT ALL PRIVILEGES ON adempiere TO adempiere;",
                "CREATE SCHEMA adempiere;",
                "SET search_path TO adempiere;"
            ];
        }

        if (AdempiereDatabase.CMD_DROP_DATABASE == cmdType)
        {
            return ["DROP DATABASE adempiere;"];
        }

        return null;
    }

    /// <summary>Row sets are not supported (as in Java).</summary>
    public object GetRowSet(DbDataReader rs) => throw new NotSupportedException("PostgreSQL does not support RowSets");

    /// <summary>A pooled connection.</summary>
    public DbConnection GetFromConnectionPool(CConnection connection, bool autoCommit, int transactionIsolation)
    {
        datasourceLongRunning ??= GetDataSource(connection);
        var localConnection = (DbConnection?)datasourceLongRunning?.CreateConnection();
        if (localConnection is not null)
        {
            localConnection.Open();
            // ADO.NET has no SetTransactionIsolation; it is part of the connection string.
            _ = autoCommit;
            _ = transactionIsolation;
        }

        return localConnection!;
    }

    /// <summary>A pooled connection for short-running work.</summary>
    public DbConnection GetFromConnectionPoolShortRunning(CConnection connection, bool autoCommit,
        int transactionIsolation)
    {
        datasourceShortRunning ??= GetDataSourceShortRunning(connection);
        var localConnection = (DbConnection?)datasourceShortRunning?.CreateConnection();
        if (localConnection is not null)
        {
            localConnection.Open();
            _ = autoCommit;
            _ = transactionIsolation;
        }

        return localConnection!;
    }

    /// <summary>The long-running data source (pool).</summary>
    public DbDataSource GetDataSource(CConnection connection)
    {
        if (datasourceLongRunning is not null)
        {
            return datasourceLongRunning;
        }

        try
        {
            Log.Warning("Config Hikari Connection Pool Datasource");

            var builder = new NpgsqlDataSourceBuilder(BuildPooledConnectionString(connection, 150, 15));
            datasourceLongRunning = builder.Build();
            Log.Warning("Starting Client Hikari Connection Pool");
        }
        catch (Exception exception)
        {
            datasourceLongRunning = null;
            Log.Log(LogLevel.Severe,
                "Application Server does not exist, no is possible to initialize the initialise Hikari Connection Pool",
                exception);
        }

        return datasourceLongRunning!;
    }

    /// <summary>The short-running data source (pool).</summary>
    public DbDataSource GetDataSourceShortRunning(CConnection connection)
    {
        if (datasourceShortRunning is not null)
        {
            return datasourceShortRunning;
        }

        try
        {
            Log.Warning("Config Hikari Connection Pool Short Running Datasource");
            var builder = new NpgsqlDataSourceBuilder(BuildPooledConnectionString(connection, 10, 0));
            datasourceShortRunning = builder.Build();
            Log.Warning("Starting Client Hikari Connection Pool");
        }
        catch (Exception exception)
        {
            datasourceShortRunning = null;
            Log.Log(LogLevel.Severe,
                "Application Server does not exist, no is possible to initialize the Short Running initialise Short Running Hikari Connection Pool",
                exception);
        }

        return datasourceShortRunning!;
    }

    /// <summary>Builds the pooled connection string (Hikari settings mapped onto Npgsql).</summary>
    /// <remarks>
    /// Hikari's <c>idleTimeout</c> has no exact Npgsql counterpart. The port first set <c>ConnectionIdleLifetime = 0</c> ("never
    /// expire"), which Npgsql rejects whenever a pruning interval is configured —
    /// <c>Connection can't have ConnectionIdleLifetime 00:00:00 under ConnectionPruningInterval 00:00:10</c> — so pool creation
    /// threw and every connection fell back to the unpooled path. The value is now the keepalive interval (30 s), which keeps the
    /// same intent (connections are reused, idle ones are pruned) and builds a real pool.
    /// </remarks>
    private static string BuildPooledConnectionString(CConnection connection, int maxPoolSize, int minPoolSize)
        => new NpgsqlConnectionStringBuilder
        {
            Host = connection.GetDbHost(),
            Port = connection.GetDbPort(),
            Database = connection.GetDbName(),
            Username = connection.GetDbUid(),
            Password = connection.GetDbPwd(),
            MaxPoolSize = maxPoolSize,
            MinPoolSize = minPoolSize,
            ConnectionIdleLifetime = 30,
            ConnectionPruningInterval = 10,
            KeepAlive = 30
        }.ConnectionString;

    /// <summary>Not supported, as in Java.</summary>
    public object CreatePoolDataSource(CConnection connection)
        => throw new NotSupportedException("Not supported/implemented");

    /// <summary>A direct driver connection.</summary>
    public DbConnection GetDriverConnection(CConnection connection)
    {
        GetDriver();
        var conn = new NpgsqlConnection(GetConnectionURL(connection));
        conn.Open();
        return conn;
    }

    /// <summary>A direct driver connection for URL/credentials.</summary>
    public DbConnection GetDriverConnection(string dbUrl, string dbUid, string dbPwd)
    {
        GetDriver();
        var builder = new NpgsqlConnectionStringBuilder(dbUrl)
        {
            Username = dbUid,
            Password = dbPwd
        };
        var conn = new NpgsqlConnection(builder.ConnectionString);
        conn.Open();
        return conn;
    }

    /// <summary>Closes the long-running pool.</summary>
    public void Close()
    {
        Log.Config(ToString());
        datasourceLongRunning?.Dispose();
        datasourceLongRunning = null;
    }

    /// <summary>No alternative SQL (as in Java).</summary>
    public string? GetAlternativeSQL(int reExNo, string? msg, string sql) => null;

    /// <summary>The constraint type of an index name.</summary>
    public string? GetConstraintType(DbConnection conn, string tableName, string ixName)
    {
        if (string.IsNullOrEmpty(ixName))
        {
            return "0";
        }

        return ixName.ToUpperInvariant().EndsWith("_KEY", StringComparison.Ordinal) ? "1" + ixName : "0";
    }

    /// <summary>All SQL is supported (as in Java).</summary>
    public bool IsSupported(string sql) => true;

    /// <summary>Dumps PostgreSQL locks to the console.</summary>
    public static void DumpLocks(DbConnection conn)
    {
        const string Sql = "select pg_class.relname,pg_locks.* from pg_class,pg_locks where pg_class.relfilenode=pg_locks.relation order by 1";
        try
        {
            using var stmt = conn.CreateCommand();
            stmt.CommandText = Sql;
            using var rs = stmt.ExecuteReader();
            var cnt = rs.FieldCount;
            Console.WriteLine();
            while (rs.Read())
            {
                for (var i = 0; i < cnt; i++)
                {
                    var value = rs.GetValue(i);
                    if (i > 0)
                    {
                        Console.Write(", ");
                    }

                    Console.Write(value?.ToString() ?? "");
                }

                Console.WriteLine();
            }

            Console.WriteLine();
        }
        catch
        {
            // Java swallows this too.
        }
    }

    /// <summary>Runs the probe from the command line (Java's <c>main</c>).</summary>
    public static void Run(string[] args)
    {
        var postgresql = new DB_PostgreSQL();
        const string DatabaseName = "adempiere";
        const string Uid = "adempiere";
        const string Pwd = "adempiere";
        var jdbcUrl = postgresql.GetConnectionURL("vpj", DEFAULT_PORT, DatabaseName, Uid);
        Console.WriteLine(jdbcUrl);
        try
        {
            postgresql.GetDriver();
            using var conn = postgresql.GetDriverConnection(jdbcUrl, Uid, Pwd);
            _ = args;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
        }
    }

    /// <summary>The next id of a sequence.</summary>
    public int GetNextID(string name)
        => DB.GetSQLValue(null, "SELECT nextval('" + name.ToLowerInvariant() + "')");

    /// <summary>Creates or alters a sequence.</summary>
    public bool CreateSequence(string name, int increment, int minValue, int maxValue, int start, string? trxName)
    {
        // Check whether the sequence exists.
        var cnt = DB.GetSQLValueEx(trxName,
            "SELECT COUNT(*) FROM pg_class WHERE UPPER(relname)=? AND relkind='S'", name.ToUpperInvariant());
        int no;
        if (cnt == 0)
        {
            no = DB.ExecuteUpdate("CREATE SEQUENCE " + name.ToUpperInvariant()
                                  + " INCREMENT " + increment
                                  + " MINVALUE " + minValue
                                  + " MAXVALUE " + maxValue
                                  + " START " + start, parameters: null, trxName);
        }
        else
        {
            no = DB.ExecuteUpdate("ALTER SEQUENCE " + name.ToUpperInvariant()
                                  + " INCREMENT " + increment
                                  + " MINVALUE " + minValue
                                  + " MAXVALUE " + maxValue
                                  + " RESTART " + start, parameters: null, trxName);
        }

        return no != -1;
    }

    /// <summary>Whether query timeouts are supported (no, as in Java).</summary>
    public bool IsQueryTimeoutSupported() => false;

    /// <summary>Adds LIMIT/OFFSET paging.</summary>
    public string AddPagingSQL(string sql, int start, int end)
        => sql + " " + NATIVE_MARKER + "LIMIT " + (end - start + 1) + "  " + NATIVE_MARKER + "OFFSET " + (start - 1);

    /// <summary>Whether paging is supported (yes).</summary>
    public bool IsPagingSupported() => true;

    /// <summary>Locks a record with <c>SELECT ... FOR UPDATE</c>.</summary>
    public bool ForUpdate(PO po, int timeout)
    {
        // Only possible inside a transaction.
        if (po.Get_TrxName() is null)
        {
            return false;
        }

        var keyColumns = po.Get_KeyColumns();
        if (keyColumns is null || keyColumns.Length == 0 || po.Is_New())
        {
            return false;
        }

        var sqlBuffer = new System.Text.StringBuilder(" SELECT ");
        sqlBuffer.Append(keyColumns[0]).Append(" FROM ").Append(po.Get_TableName()).Append(" WHERE ");
        for (var i = 0; i < keyColumns.Length; i++)
        {
            if (i > 0)
            {
                sqlBuffer.Append(" AND ");
            }

            sqlBuffer.Append(keyColumns[i]).Append("=?");
        }

        sqlBuffer.Append(" FOR UPDATE ");

        var parameters = new object?[keyColumns.Length];
        for (var i = 0; i < keyColumns.Length; i++)
        {
            var parameter = po.Get_Value(keyColumns[i]);
            if (parameter is bool flag)
            {
                parameter = flag ? "Y" : "N";
            }

            parameters[i] = parameter;
        }

        try
        {
            using var stmt = DB.PrepareStatement(sqlBuffer.ToString(), parameters, po.Get_TrxName());
            stmt.Command.CommandTimeout = timeout > 0 ? timeout : AdempiereDatabase.LOCK_TIME_OUT;
            using var rs = stmt.ExecuteReader();
            return rs.Read();
        }
        catch (Exception e)
        {
            throw new DBException("Could not lock record for " + po + " caused by " + e.Message);
        }
    }

    /// <summary>Extracts the constraint name from a PostgreSQL unique-violation message.</summary>
    public string? GetNameOfUniqueConstraintError(Exception e)
    {
        var info = e.Message;
        var fromIndex = info.IndexOf('"');
        if (fromIndex == -1)
        {
            fromIndex = info.IndexOf('\u00ab'); // Spanish PostgreSQL message quote
        }

        if (fromIndex == -1)
        {
            return info;
        }

        var toIndex = info.IndexOf('"', fromIndex + 1);
        if (toIndex == -1)
        {
            toIndex = info.IndexOf('\u00bb', fromIndex + 1);
        }

        return toIndex == -1 ? info : info[(fromIndex + 1)..toIndex];
    }
}
