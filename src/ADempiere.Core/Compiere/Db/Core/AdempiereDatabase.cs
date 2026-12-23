using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.DbPort;
using ConvertDb = Compiere.DbPort.Convert;

namespace Compiere.Db.Core;

/// <summary>
/// Database-specific SQL dialect and connection behaviour.
/// Port of <c>org.compiere.db.AdempiereDatabase</c>.
/// </summary>
/// <remarks>
/// Substitutions for the JDBC API, which .NET does not provide:
/// <list type="bullet">
/// <item><c>java.sql.Driver</c> → <see cref="DbProviderFactory"/> (the ADO.NET equivalent).</item>
/// <item><c>java.sql.Connection</c> → <see cref="DbConnection"/>; <c>PreparedStatement</c> → <see cref="DbCommand"/>.</item>
/// <item><c>javax.sql.DataSource</c> → <see cref="DbDataSource"/> (available since .NET 7).</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>; <c>BigDecimal</c> → <see cref="decimal"/>.</item>
/// <item><c>boolean forUpdate(PO, int)</c> keeps ADempiere's application-level row lock.</item>
/// </list>
/// </remarks>
public interface AdempiereDatabase
{
    /// <summary>Lock timeout in seconds.</summary>
    public const int LOCK_TIME_OUT = 60;

    /// <summary>The default connection test SQL.</summary>
    public const string DEFAULT_CONN_TEST_SQL = "SELECT Version FROM AD_System";

    /// <summary>Command: create user.</summary>
    public const int CMD_CREATE_USER = 0;

    /// <summary>Command: create database.</summary>
    public const int CMD_CREATE_DATABASE = 1;

    /// <summary>Command: drop database.</summary>
    public const int CMD_DROP_DATABASE = 2;

    /// <summary>The database name.</summary>
    string GetName();

    /// <summary>The database description.</summary>
    string GetDescription();

    /// <summary>The provider factory (Java's <c>Driver</c>).</summary>
    DbProviderFactory GetDriver();

    /// <summary>The default port.</summary>
    int GetStandardPort();

    /// <summary>The connection URL for a connection definition.</summary>
    string GetConnectionURL(CConnection connection);

    /// <summary>The connection URL from its parts.</summary>
    string GetConnectionURL(string dbHost, int dbPort, string dbName, string userName);

    /// <summary>The connection URL for an existing URL and a user.</summary>
    string GetConnectionURL(string connectionURL, string userName);

    /// <summary>The catalog.</summary>
    string? GetCatalog();

    /// <summary>The schema.</summary>
    string? GetSchema();

    /// <summary>Whether BLOBs are supported.</summary>
    bool SupportsBLOB();

    /// <summary>Converts an Oracle statement to this dialect.</summary>
    string ConvertStatement(string oraStatement);

    /// <summary>Whether the SQL is supported by this dialect.</summary>
    bool IsSupported(string sql);

    /// <summary>The constraint type of an index.</summary>
    string? GetConstraintType(DbConnection conn, string tableName, string ixName);

    /// <summary>An alternative SQL for a failed statement.</summary>
    string? GetAlternativeSQL(int reExNo, string? msg, string sql);

    /// <summary>The system user.</summary>
    string GetSystemUser();

    /// <summary>The system database name.</summary>
    string GetSystemDatabase(string databaseName);

    /// <summary>Quotes a timestamp as a date literal.</summary>
    string TO_DATE(DateTime? time, bool dayOnly);

    /// <summary>Builds a TO_CHAR expression for a column.</summary>
    string TO_CHAR(string columnName, int displayType, string? adLanguage);

    /// <summary>Quotes a number.</summary>
    string TO_NUMBER(decimal? number, int displayType);

    /// <summary>The next id of a sequence.</summary>
    int GetNextID(string name);

    /// <summary>Creates a sequence.</summary>
    bool CreateSequence(string name, int increment, int minValue, int maxValue, int start, string? trxName);

    /// <summary>The OS commands for a create/drop operation.</summary>
    string[]? GetCommands(int cmdType);

    /// <summary>A pooled connection.</summary>
    DbConnection GetFromConnectionPool(CConnection connection, bool autoCommit, int transactionIsolation);

    /// <summary>A pooled connection for short-running work.</summary>
    DbConnection GetFromConnectionPoolShortRunning(CConnection connection, bool autoCommit,
        int transactionIsolation);

    /// <summary>A direct driver connection.</summary>
    DbConnection GetDriverConnection(CConnection connection);

    /// <summary>A direct driver connection for URL/credentials.</summary>
    DbConnection GetDriverConnection(string dbUrl, string dbUid, string dbPwd);

    /// <summary>The data source for this database.</summary>
    DbDataSource GetDataSource(CConnection connection);

    /// <summary>The status text.</summary>
    string? GetStatus();

    /// <summary>Closes all pooled connections.</summary>
    void Close();

    /// <summary>The SQL converter of this dialect.</summary>
    ConvertDb GetConvert();

    /// <summary>Whether query timeouts are supported.</summary>
    bool IsQueryTimeoutSupported();

    /// <summary>Whether paging is supported in SQL.</summary>
    bool IsPagingSupported();

    /// <summary>Adds paging to a SQL statement.</summary>
    string? AddPagingSQL(string sql, int start, int end);

    /// <summary>Locks a record for update.</summary>
    bool ForUpdate(PO po, int timeout);

    /// <summary>The name of a unique-constraint error, or <see langword="null"/>.</summary>
    string? GetNameOfUniqueConstraintError(Exception e);
}
