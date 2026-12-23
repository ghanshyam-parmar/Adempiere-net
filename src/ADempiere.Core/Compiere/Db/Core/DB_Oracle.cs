using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.DbPort;
using ConvertDb = Compiere.DbPort.Convert;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Db.Core;

/// <summary>
/// Oracle dialect and connection pool.
/// Port of <c>org.compiere.db.DB_Oracle</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>oracle.jdbc.OracleDriver</c> + <c>DriverManager</c> → a <see cref="DbProviderFactory"/> resolved by invariant
/// name at runtime from the bundled <c>Oracle.ManagedDataAccess.Core</c> provider (registered by
/// <see cref="GetDriver"/>), with Oracle connection strings replacing JDBC URLs.</item>
/// <item>The Oracle driver tuning properties (<c>oracle.jdbc.V8Compatible</c>, <c>TcpNoDelay</c>, <c>defaultNChar</c>) have
/// no .NET counterpart and are not set.</item>
/// <item>HikariCP <c>DataSource</c> → the provider's data source; JNDI lookups are unavailable in .NET so the standalone
/// pool is always used, logging the same messages.</item>
/// <item><c>Connection.getTransactionIsolation()/setTransactionIsolation()</c> have no ADO.NET equivalent; the requested
/// isolation level is applied through a <see cref="DbTransaction"/> only when the caller begins one, so the pool methods
/// keep Java's signature and ignore those two arguments.</item>
/// </list>
/// </remarks>
public class DB_Oracle : AdempiereDatabase
{
    /// <summary>The former JDBC driver class name.</summary>
    public static readonly string DRIVER = "oracle.jdbc.OracleDriver";

    /// <summary>The default port.</summary>
    public const int DEFAULT_PORT = 1521;

    /// <summary>The default Oracle Connection Manager port.</summary>
    public const int DEFAULT_CM_PORT = 1630;

    /// <summary>The maximum number of statements (Oracle driver hint).</summary>
    public static readonly string MAX_STATEMENTS = "200";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DB_Oracle));

    private static DbProviderFactory? s_driver;
    private static readonly object s_driverLock = new();

    /// <summary>The ADO.NET invariant name of the bundled Oracle provider.</summary>
    public const string ProviderInvariantName = "Oracle.ManagedDataAccess.Client";
    private DbDataSource? datasourceLongRunning;
    private DbDataSource? datasourceShortRunning;
    private string? m_connectionURL;
    private string? m_userName;
    private readonly ConvertDb m_convert = new Convert_Oracle();

    /// <summary>Creates the Oracle dialect.</summary>
    public DB_Oracle()
    {
        try
        {
            GetDriver();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, e.Message);
        }
    }

    /// <summary>The SQL converter.</summary>
    public ConvertDb GetConvert() => m_convert;

    /// <summary>The database name.</summary>
    public string GetName() => Database.DB_ORACLE;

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

        return s_driver is not null ? s_driver.GetType().FullName ?? "Oracle" : "No Driver";
    }

    /// <summary>The default port.</summary>
    public int GetStandardPort() => DEFAULT_PORT;

    /// <summary>The provider factory (Java's <c>Driver</c>).</summary>
    /// <remarks>
    /// The Oracle ADO.NET provider (<c>Oracle.ManagedDataAccess.Core</c>) is referenced by this assembly, but .NET keeps
    /// provider factories in a registry that is empty at start-up: <see cref="DbProviderFactories.GetFactory(string)"/>
    /// throws until the factory is registered. Java's <c>DriverManager</c> found the driver through the service loader, so
    /// the port registers <c>OracleClientFactory</c> here once (thread-safe, idempotent) and then resolves it by invariant
    /// name just as the other databases do.
    /// </remarks>
    public DbProviderFactory GetDriver()
    {
        if (s_driver is null)
        {
            lock (s_driverLock)
            {
                if (s_driver is null)
                {
                    try
                    {
                        DbProviderFactories.RegisterFactory(ProviderInvariantName,
                            Oracle.ManagedDataAccess.Client.OracleClientFactory.Instance);
                    }
                    catch (ArgumentException)
                    {
                        //	Already registered (by this class or by the host application) - nothing to do.
                    }

                    s_driver = DbProviderFactories.GetFactory(ProviderInvariantName);
                }
            }
        }

        return s_driver;
    }

    /// <summary>The connection string for a connection definition.</summary>
    public string GetConnectionURL(CConnection connection)
    {
        var sb = new System.Text.StringBuilder();
        // Server connections (bequeath)
        if (connection.IsBequeath())
        {
            sb.Append("Data Source=").Append(connection.GetDbName());
        }
        else // thin driver
        {
            if (connection.IsViaFirewall())
            {
                // (DESCRIPTION=(ADDRESS_LIST=(SOURCE_ROUTE=YES)(ADDRESS=...(HOST=cm)(PORT=1630))
                //  (ADDRESS=...(HOST=db)(PORT=1521)))(CONNECT_DATA=(SERVICE_NAME=...)))
                sb.Append("(DESCRIPTION=(ADDRESS_LIST=")
                    .Append("(SOURCE_ROUTE=YES)")
                    .Append("(ADDRESS=(PROTOCOL=TCP)(HOST=").Append(connection.GetFwHost())
                    .Append(")(PORT=").Append(connection.GetFwPort()).Append("))")
                    .Append("(ADDRESS=(PROTOCOL=TCP)(HOST=").Append(connection.GetDbHost())
                    .Append(")(PORT=").Append(connection.GetDbPort()).Append(")))")
                    .Append("(CONNECT_DATA=(SERVICE_NAME=").Append(connection.GetDbName()).Append(")))");
            }
            else
            {
                sb.Append(connection.GetDbHost())
                    .Append(':').Append(connection.GetDbPort())
                    .Append('/').Append(connection.GetDbName());
            }
        }

        m_connectionURL = sb.ToString();
        m_userName = connection.GetDbUid();
        return m_connectionURL;
    }

    /// <summary>The connection string from its parts.</summary>
    public string GetConnectionURL(string dbHost, int dbPort, string dbName, string userName)
    {
        m_userName = userName;
        m_connectionURL = dbHost + ":" + dbPort + "/" + dbName;
        return m_connectionURL;
    }

    /// <summary>The connection string for an existing URL and a user.</summary>
    public string GetConnectionURL(string connectionURL, string userName)
    {
        m_userName = userName;
        m_connectionURL = connectionURL;
        return m_connectionURL;
    }

    /// <summary>The catalog (none, as in Java).</summary>
    public string? GetCatalog() => null;

    /// <summary>The schema (the upper-cased database user).</summary>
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

        return m_userName.ToUpperInvariant();
    }

    /// <summary>Whether BLOBs are supported (yes).</summary>
    public bool SupportsBLOB() => true;

    /// <inheritdoc />
    public override string ToString() => "DB_Oracle[" + m_connectionURL + "]";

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

    /// <summary>Oracle is the source dialect: the statement is only logged.</summary>
    public string ConvertStatement(string oraStatement)
    {
        ConvertDb.LogMigrationScript(oraStatement, null);
        return oraStatement;
    }

    /// <summary>All SQL is supported (as in Java).</summary>
    public bool IsSupported(string sql) => true;

    /// <summary>The constraint type of an index name (case-sensitive, as in Java).</summary>
    public string? GetConstraintType(DbConnection conn, string tableName, string ixName)
    {
        if (string.IsNullOrEmpty(ixName))
        {
            return "0";
        }

        return ixName.EndsWith("_KEY", StringComparison.Ordinal) ? "1" + ixName : "0";
    }

    /// <summary>The system user.</summary>
    public string GetSystemUser() => "system";

    /// <summary>The system database is the database itself.</summary>
    public string GetSystemDatabase(string databaseName) => databaseName;

    /// <summary>Quotes a timestamp as an Oracle date literal.</summary>
    public string TO_DATE(DateTime? time, bool dayOnly)
    {
        if (time is null)
        {
            return dayOnly ? "TRUNC(SysDate)" : "SysDate";
        }

        var myDate = time.Value.ToString("yyyy-MM-dd HH:mm:ss");
        if (dayOnly)
        {
            return "TO_DATE('" + myDate[..10] + "','YYYY-MM-DD')";
        }

        return "TO_DATE('" + myDate + "','YYYY-MM-DD HH24:MI:SS')";
    }

    /// <summary>Builds the Oracle TO_CHAR expression.</summary>
    public string TO_CHAR(string columnName, int displayType, string? adLanguage)
    {
        var retValue = new System.Text.StringBuilder("TRIM(TO_CHAR(");
        retValue.Append(columnName);

        // Numbers.
        if (DisplayType.IsNumeric(displayType))
        {
            retValue.Append(displayType == DisplayType.Amount
                ? ",'999G999G999G990D00'"
                : ",'TM9'");
            if (!Language.IsDecimalPoint(adLanguage)) // reversed
            {
                retValue.Append(",'NLS_NUMERIC_CHARACTERS='',.'''");
            }
        }
        else if (DisplayType.IsDate(displayType))
        {
            retValue.Append(",'")
                .Append(Language.GetLanguage(adLanguage).GetDBdatePattern())
                .Append('\'');
        }

        retValue.Append("))");
        return retValue.ToString();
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
        if (scale > (decimal.GetBits(result)[3] >> 16 & 0xFF))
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

    /// <summary>The OS commands for a create/drop operation (none in Java).</summary>
    public string[]? GetCommands(int cmdType) => null;

    /// <summary>The long-running data source.</summary>
    public DbDataSource GetDataSource(CConnection connection)
    {
        if (datasourceLongRunning is not null)
        {
            return datasourceLongRunning;
        }

        try
        {
            Log.Warning("Config Hikari Connection Pool Datasource");
            var builder = CreateDataSourceBuilder(connection);
            datasourceLongRunning = builder;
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

    /// <summary>The short-running data source.</summary>
    public DbDataSource GetDataSourceShortRunning(CConnection connection)
    {
        if (datasourceShortRunning is not null)
        {
            return datasourceShortRunning;
        }

        try
        {
            Log.Warning("Config Hikari Connection Pool Short Running Datasource");
            datasourceShortRunning = CreateDataSourceBuilder(connection);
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

    private DbDataSource CreateDataSourceBuilder(CConnection connection)
    {
        //	The provider needs the full connection string (Java's HikariDataSource carried URL + credentials).
        var builder = new DbConnectionStringBuilder
        {
            ["Data Source"] = GetConnectionURL(connection),
            ["User Id"] = connection.GetDbUid(),
            ["Password"] = connection.GetDbPwd()
        };

        //	DbProviderFactory.CreateDataSource is optional; the bundled Oracle provider returns null, so the port-only
        //	DriverDbDataSource keeps the shared pool path working with the same connection string.
        return GetDriver().CreateDataSource(builder.ConnectionString)
               ?? new DriverDbDataSource(GetDriver(), builder.ConnectionString);
    }

    /// <summary>A pooled connection.</summary>
    public DbConnection GetFromConnectionPool(CConnection connection, bool autoCommit, int transactionIsolation)
    {
        Exception? exception = null;
        DbConnection? conn = null;
        try
        {
            datasourceLongRunning ??= GetDataSource(connection);
            try
            {
                conn = (DbConnection?)datasourceLongRunning.CreateConnection();
                if (conn is not null)
                {
                    conn.Open();
                }
            }
            catch (Exception e)
            {
                exception = e;
                conn = null;
                if (DBException.IsInvalidUserPassError(e))
                {
                    Console.Error.WriteLine("Cannot connect to database: "
                                            + GetConnectionURL(connection) + " - UserID=" + connection.GetDbUid());
                }
            }

            if (conn is null && exception is not null)
            {
                Console.Error.WriteLine(exception.ToString());
            }
        }
        catch (Exception e)
        {
            exception = e;
        }

        if (exception is not null)
        {
            throw exception;
        }

        _ = autoCommit;
        _ = transactionIsolation;
        return conn!;
    }

    /// <summary>A pooled connection for short-running work.</summary>
    public DbConnection GetFromConnectionPoolShortRunning(CConnection connection, bool autoCommit,
        int transactionIsolation)
    {
        Exception? exception = null;
        DbConnection? localConnection = null;
        try
        {
            datasourceShortRunning ??= GetDataSource(connection);
            try
            {
                localConnection = (DbConnection?)datasourceShortRunning.CreateConnection();
                if (localConnection is not null)
                {
                    localConnection.Open();
                }
            }
            catch (Exception e)
            {
                exception = e;
                localConnection = null;
                if (DBException.IsInvalidUserPassError(e))
                {
                    Console.Error.WriteLine("Cannot connect to database: "
                                            + GetConnectionURL(connection) + " - UserID=" + connection.GetDbUid());
                }
            }

            if (localConnection is null && exception is not null)
            {
                Console.Error.WriteLine(exception.ToString());
            }
        }
        catch (Exception e)
        {
            exception = e;
        }

        if (exception is not null)
        {
            throw exception;
        }

        _ = autoCommit;
        _ = transactionIsolation;
        return localConnection!;
    }

    /// <summary>A direct driver connection.</summary>
    public DbConnection GetDriverConnection(CConnection connection)
    {
        var conn = GetDriver().CreateConnection()
                   ?? throw new InvalidOperationException("Provider cannot create a connection");
        var builder = new DbConnectionStringBuilder
        {
            ["Data Source"] = GetConnectionURL(connection),
            ["User Id"] = connection.GetDbUid(),
            ["Password"] = connection.GetDbPwd()
        };
        conn.ConnectionString = builder.ConnectionString;
        conn.Open();
        return conn;
    }

    /// <summary>A direct driver connection for URL/credentials.</summary>
    public DbConnection GetDriverConnection(string dbUrl, string dbUid, string dbPwd)
    {
        var conn = GetDriver().CreateConnection()
                   ?? throw new InvalidOperationException("Provider cannot create a connection");
        var builder = new DbConnectionStringBuilder
        {
            ["Data Source"] = dbUrl,
            ["User Id"] = dbUid,
            ["Password"] = dbPwd
        };
        conn.ConnectionString = builder.ConnectionString;
        conn.Open();
        return conn;
    }

    /// <summary>Closes the long-running pool.</summary>
    public void Close()
    {
        Log.Config(ToString());
        if (datasourceLongRunning is not null)
        {
            try
            {
                datasourceLongRunning.Dispose();
            }
            catch
            {
                Log.Log(LogLevel.Severe, "Could not close Data Source");
            }
        }

        datasourceLongRunning = null;
    }

    /// <summary>Nothing to clean up (Java's method is empty).</summary>
    public void Cleanup()
    {
    }

    /// <summary>The Oracle data type of a display type.</summary>
    public string? GetDataType(string? columnName, int displayType, int precision, bool defaultValue)
    {
        var retValue = (string?)null;
        // Handle special case, bug [ 1618423 ]
        if (columnName is not null
            && displayType == DisplayType.Button
            && columnName.EndsWith("_ID", StringComparison.Ordinal))
        {
            retValue = "NUMBER(10)";
        }

        if (retValue is null)
        {
            switch (displayType)
            {
                // IDs
                case DisplayType.Account:
                case DisplayType.Assignment:
                case DisplayType.Color:
                case DisplayType.ID:
                case DisplayType.Location:
                case DisplayType.Locator:
                case DisplayType.PAttribute:
                case DisplayType.Search:
                case DisplayType.Table:
                case DisplayType.TableDir:
                case DisplayType.Image:
                    retValue = "NUMBER(10)";
                    break;

                // Dynamic precision
                case DisplayType.Amount:
                    retValue = "NUMBER";
                    if (defaultValue)
                    {
                        retValue += " DEFAULT 0";
                    }

                    break;

                case DisplayType.Binary:
                    retValue = "BLOB";
                    break;

                case DisplayType.Button:
                    retValue = "CHAR(1)";
                    break;

                // Number dynamic precision
                case DisplayType.CostPrice:
                    retValue = "NUMBER";
                    if (defaultValue)
                    {
                        retValue += " DEFAULT 0";
                    }

                    break;

                // Date
                case DisplayType.Date:
                case DisplayType.DateTime:
                case DisplayType.Time:
                    retValue = "DATE";
                    if (defaultValue)
                    {
                        retValue += " DEFAULT SYSDATE";
                    }

                    break;

                // Number(10)
                case DisplayType.Integer:
                    retValue = "NUMBER(10)";
                    break;

                case DisplayType.List:
                    retValue = "CHAR(" + precision + ")";
                    break;

                // NVARCHAR
                case DisplayType.Memo:
                case DisplayType.StringType:
                case DisplayType.Text:
                    retValue = "NVARCHAR(" + precision + ")";
                    break;

                case DisplayType.TextLong:
                    retValue = "CLOB";
                    break;

                // Dyn prec
                case DisplayType.Quantity:
                    retValue = "NUMBER";
                    break;

                case DisplayType.YesNo:
                    retValue = "CHAR(1)";
                    break;

                default:
                    Log.Severe("Unknown: " + displayType);
                    break;
            }
        }

        return retValue;
    }

    /// <summary>No alternative SQL (as in Java).</summary>
    public string? GetAlternativeSQL(int reExNo, string? msg, string sql) => null;

    /// <summary>Runs the probe from the command line (Java's <c>main</c>).</summary>
    public static void Run(string[] args)
    {
        var cc = CConnection.Get();
        var db = (DB_Oracle?)cc.GetDatabase();
        db?.Cleanup();

        try
        {
            var ds = db?.GetDataSource(cc);
            Console.WriteLine("DS=" + ds);
            var conn = db?.GetFromConnectionPool(cc, true, 0);
            Console.WriteLine("Cached=" + conn);
            Console.WriteLine(db);
            conn?.Close();
        }
        catch (Exception e1)
        {
            Console.Error.WriteLine(e1);
        }

        db?.Cleanup();
        db?.Close();
        _ = args;
    }

    /// <summary>The next id of a sequence.</summary>
    public int GetNextID(string name)
        => DB.GetSQLValue(null, "SELECT " + name.ToUpperInvariant() + ".nextval FROM DUAL");

    /// <summary>Drops and re-creates the sequence.</summary>
    public bool CreateSequence(string name, int increment, int minValue, int maxValue, int start, string? trxName)
    {
        var no = DB.ExecuteUpdate("DROP SEQUENCE " + name.ToUpperInvariant(), parameters: null, trxName);
        no = DB.ExecuteUpdateEx("CREATE SEQUENCE " + name.ToUpperInvariant()
                                + " MINVALUE " + minValue
                                + " MAXVALUE " + maxValue
                                + " START WITH " + start
                                + " INCREMENT BY " + increment + " CACHE 20", parameters: null, trxName);
        _ = no;
        return no != -1;
    }

    /// <summary>Whether query timeouts are supported (yes).</summary>
    public bool IsQueryTimeoutSupported() => true;

    /// <summary>Paging is not implemented (returns the SQL unchanged, as in Java).</summary>
    public string? AddPagingSQL(string sql, int start, int end) => sql;

    /// <summary>Whether paging is supported (no).</summary>
    public bool IsPagingSupported() => false;

    /// <summary>Locks a record with <c>FOR UPDATE WAIT n</c>.</summary>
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

        sqlBuffer.Append(" FOR UPDATE WAIT ").Append(timeout > 0 ? timeout : AdempiereDatabase.LOCK_TIME_OUT);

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
            using var rs = stmt.ExecuteReader();
            return rs.Read();
        }
        catch (Exception e)
        {
            throw new DBException("Could not lock record for " + po + " caused by " + e.Message);
        }
    }

    /// <summary>Extracts the Oracle constraint name (<c>schema.CONSTRAINT)</c>).</summary>
    public string? GetNameOfUniqueConstraintError(Exception e)
    {
        var info = e.Message;
        var fromIndex = info.IndexOf('.');
        if (fromIndex == -1)
        {
            return info;
        }

        var toIndex = info.IndexOf(')', fromIndex + 1);
        return toIndex == -1 ? info : info[(fromIndex + 1)..toIndex];
    }
}
