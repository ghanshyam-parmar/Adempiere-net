using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Db.Core;

/// <summary>
/// Class to Create a new Adempiere Database from a reference DB.
/// <code>
/// - Create User
/// - Create DDL (table, procedures, functions, etc.)
/// </code>
/// Port of <c>org.compiere.db.CreateAdempiere</c>.
/// </summary>
/// <remarks>
/// This is an interactive setup/maintenance class: it creates a database, copies the tables of the reference database
/// and copies the data. The Java implementation works through JDBC, JDBC catalogs/metadata and plain statements; the
/// port keeps the same sequence of operations on the ported <see cref="AdempiereDatabase"/>/<see cref="Database"/> and
/// ADO.NET APIs.
/// <para>
/// Mappings: <c>java.sql.Connection</c> → <see cref="DbConnection"/>; <c>PreparedStatement</c>/<c>Statement</c> →
/// <see cref="DbCommand"/> (created through <see cref="DB.PrepareStatement"/>, or <c>conn.CreateCommand()</c> for the
/// setup commands); <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>java.sql.DatabaseMetaData</c> →
/// <see cref="DbConnection.GetSchema(string, string[])"/>; <c>BigDecimal</c> → <see cref="decimal"/>;
/// <c>Timestamp</c> → <see cref="DateTime"/>; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>PrintWriter</c>/<c>FileWriter</c> → <see cref="StreamWriter"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/>; <c>SQLException</c> → <see cref="DbException"/>.
/// </para>
/// <para>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>DB.getDatabase()</c> (the source database) has no static counterpart in the port's <see cref="DB"/>; Java's
/// method is <c>CConnection.get().getDatabase()</c>, which is ported, so <see cref="InitDatabase"/> uses
/// <see cref="CConnection.Get"/>. It may return <see langword="null"/> when no connection is configured, exactly where
/// Java would throw a NullPointerException on first use.</item>
/// <item><c>DatabaseMetaData.getColumns(catalog, schema, table, filter)</c> →
/// <see cref="DbConnection.GetSchema(string, string[])"/> collection <c>"Columns"</c>. Providers name the result
/// columns differently (JDBC uses <c>COLUMN_NAME</c>, <c>TYPE_NAME</c>, <c>COLUMN_SIZE</c>, <c>DECIMAL_DIGITS</c>,
/// <c>COLUMN_DEF</c>, <c>NULLABLE</c>; ADO.NET's common schema uses <c>COLUMN_NAME</c>/<c>DATA_TYPE</c>/… and some
/// providers use lower-case names), so <see cref="SchemaValue"/> accepts the JDBC name first and then the ADO.NET
/// common names. Java's type mapping is Oracle-oriented (<c>NUMBER</c>, <c>DATE</c>, <c>BLOB</c>, <c>CLOB</c>,
/// <c>VARCHAR</c>); a provider that reports other type names takes Java's "Do not support data type" branch. Java also
/// upper-cases the table filter (<c>tableName.toUpperCase()</c>); that is kept, and it has the same (Oracle-oriented)
/// case-sensitivity gap on case-folding providers.</item>
/// <item><c>DatabaseMetaData.getPrimaryKeys(...)</c> has no provider-neutral ADO.NET counterpart (each provider exposes
/// keys through different <c>GetSchema</c> collections). The key columns are therefore read from the ADO_Column
/// dictionary through <see cref="MTable.GetKeyColumns"/> — the same rows the reference database was created from — and
/// the constraint name follows the dictionary convention <c>&lt;table&gt;_Key</c>, which is the name Java reads from
/// <c>PK_NAME</c> (<c>A_ASSET_KEY</c>).</item>
/// <item><c>DatabaseMetaData.getIndexInfo(...)</c> → <see cref="DbConnection.GetSchema(string, string[])"/> collection
/// <c>"IndexColumns"</c>. Java fetches the result into a local and never uses it; the port keeps that behaviour (the
/// result is discarded).</item>
/// <item><c>org.compiere.model.M_Element.getColumnName</c> is not ported (the port's <see cref="MElement"/> is
/// <c>C_Element</c>). <see cref="CheckColumnName"/> performs the same <c>AD_Element</c> lookup
/// (<c>UPPER(ColumnName)=?</c>) the Java method uses.</item>
/// <item>Java keeps the <c>AD_Table</c> <c>ResultSet</c> open while it reads the source metadata on the same
/// connection. ADO.NET allows a single active reader per connection, so <see cref="Copy"/> materializes the
/// <c>MTable</c> rows first and then processes them in the same order, using the connection opened by
/// <see cref="GetConnection"/> for the metadata (the Java code takes it from <c>pstmt.getConnection()</c>).</item>
/// <item>Java toggles <c>java.sql.Connection.setAutoCommit</c> around the setup commands. ADO.NET has no auto-commit
/// switch, so <see cref="ExecuteCommands"/> runs <c>batch=true</c> inside an explicit <see cref="DbTransaction"/> and
/// <c>batch=false</c> without one. On error Java leaves the batch transaction open (no rollback); the port disposes it
/// (rolling back) instead of leaking it.</item>
/// <item><c>Database.DB_NAMES</c>/<c>DB_CLASSES</c> with <c>Class.newInstance()</c> → the ported arrays with
/// <see cref="Activator.CreateInstance(Type)"/>.</item>
/// <item><c>SQLException.getSQLState()/getErrorCode()</c> → <see cref="DbException.SqlState"/>/<see cref="DbException.ErrorCode"/>.</item>
/// <item><c>File.createTempFile("create", ".log")</c> → <see cref="Path.GetTempFileName"/> (the name is only used for
/// diagnostics).</item>
/// <item>Java's <c>def.replaceAll("''", "\\'");</c> in <see cref="CreateTable"/> discards the result (the variable is
/// unchanged); the port keeps that behaviour as a comment instead of a no-op call.</item>
/// <item>Java's <see cref="TestConnection"/> never closes the probe connection; the port keeps that (the provider owns
/// the pooled connection).</item>
/// <item><c>main</c> is omitted: it is a developer harness (<c>Adempiere.startup</c>, <c>CLogMgt.setLoggerLevel</c>,
/// hard-coded PostgreSQL host/password, <c>copy("TableName &gt; 'C_RfQResponseLineQty'", false)</c>) and
/// <c>CLogMgt.setLoggerLevel</c> is not ported.</item>
/// </list>
/// </para>
/// </remarks>
public class CreateAdempiere
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CreateAdempiere));

    /// <summary>Adempiere Target Database.</summary>
    private AdempiereDatabase? m_dbTarget;

    /// <summary>Adempiere Source Database.</summary>
    private AdempiereDatabase? m_dbSource;
    //
    private string? m_databaseHost;
    private int m_databasePort;
    private string? m_systemPassword;
    private string? m_adempiereUser;
    private string? m_adempierePassword;
    private string? m_databaseName;
    private string? m_databaseDevice;
    //
    private readonly IDictionary<string, object?> m_ctx = new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Cached connection.</summary>
    private DbConnection? m_conn;

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="databaseType">AdempiereDatabase.TYPE_ (one of <see cref="Database.DB_NAMES"/>).</param>
    /// <param name="databaseHost">Database host.</param>
    /// <param name="databasePort">Database port, 0 for default.</param>
    /// <param name="systemPassword">System password.</param>
    public CreateAdempiere(string? databaseType, string? databaseHost, int databasePort,
        string? systemPassword)
    {
        InitDatabase(databaseType);
        m_databaseHost = databaseHost;
        if (databasePort == 0)
        {
            m_databasePort = m_dbTarget!.GetStandardPort();
        }
        else
        {
            m_databasePort = databasePort;
        }

        m_systemPassword = systemPassword;
        Log.Info(m_dbTarget!.GetName() + " on " + databaseHost);
    }   //  create

    /// <summary>
    /// Create Adempiere Database.
    /// </summary>
    /// <param name="databaseType">Database.DB_ (one of <see cref="Database.DB_NAMES"/>).</param>
    private void InitDatabase(string? databaseType)
    {
        try
        {
            for (var i = 0; i < Database.DB_NAMES.Length; i++)
            {
                if (Database.DB_NAMES[i].Equals(databaseType, StringComparison.Ordinal))
                {
                    m_dbTarget = (AdempiereDatabase?)Activator.CreateInstance(Database.DB_CLASSES[i]);
                    break;
                }
            }
        }
        catch (Exception e)
        {
            //	Java: log.severe(e.toString()); e.printStackTrace();
            Log.Severe(e.ToString());
        }

        if (m_dbTarget is null)
        {
            throw new InvalidOperationException("No database: " + databaseType);
        }

        //	Source Database - Java: m_dbSource = DB.getDatabase(); (DB.getDatabase() delegates to CConnection)
        m_dbSource = CConnection.Get().GetDatabase();
    }	//	InitDatabase

    /// <summary>
    /// Clean Start - drop &amp; re-create DB.
    /// </summary>
    public void CleanStart()
    {
        var conn = GetConnection(true, true);
        if (conn is null)
        {
            throw new InvalidOperationException("No Database");
        }

        //
        DropDatabase(conn);
        CreateUser(conn);
        CreateDatabase(conn);
        //
        try
        {
            conn.Close();
        }
        catch (Exception e2)
        {
            Log.Log(LogLevel.Severe, "close connection", e2);
        }

        conn = null;
    }	//	CleanStart

    /// <summary>
    /// Set Adempiere User.
    /// </summary>
    /// <param name="adempiereUser">Adempiere id.</param>
    /// <param name="adempierePassword">Adempiere password.</param>
    public void SetAdempiereUser(string? adempiereUser, string? adempierePassword)
    {
        m_adempiereUser = adempiereUser;
        m_adempierePassword = adempierePassword;
    }   //  SetAdempiereUser

    /// <summary>
    /// Set Database Name.
    /// </summary>
    /// <param name="databaseName">Db name.</param>
    /// <param name="databaseDevice">Device or table space.</param>
    public void SetDatabaseName(string? databaseName, string? databaseDevice)
    {
        m_databaseName = databaseName;
        m_databaseDevice = databaseDevice;
    }   //  SetDatabaseName

    /// <summary>
    /// Test Connection.
    /// </summary>
    /// <returns>Connection.</returns>
    /// <remarks>Java does not close the probe connection; see the class remarks.</remarks>
    public bool TestConnection()
    {
        var dbUrl = m_dbTarget!.GetConnectionURL(m_databaseHost!, m_databasePort,
            m_databaseName!, m_dbTarget!.GetSystemUser());	//	adempiere may not be defined yet
        Log.Info(dbUrl + " - " + m_dbTarget!.GetSystemUser() + "/" + m_systemPassword);
        try
        {
            var conn = m_dbTarget!.GetDriverConnection(dbUrl, m_dbTarget!.GetSystemUser(),
                m_systemPassword ?? "");
            //
            var info = new JDBCInfo(conn);
            if (CLogMgt.IsLevelFinest())
            {
                info.ListCatalogs();
                info.ListSchemas();
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "test", e);
            return false;
        }

        return true;
    }	//	TestConnection

    /// <summary>
    /// Create User.
    /// </summary>
    /// <param name="sysConn">System connection.</param>
    /// <returns>True if success.</returns>
    public bool CreateUser(DbConnection? sysConn)
    {
        Log.Info(m_adempiereUser + "/" + m_adempierePassword);
        return ExecuteCommands(m_dbTarget!.GetCommands(AdempiereDatabase.CMD_CREATE_USER),
            sysConn, true, false);
    }   //  CreateUser

    /// <summary>
    /// Create Database (User).
    /// </summary>
    /// <param name="sysConn">System connection.</param>
    /// <returns>True if success.</returns>
    public bool CreateDatabase(DbConnection? sysConn)
    {
        Log.Info(m_databaseName + "(" + m_databaseDevice + ")");
        return ExecuteCommands(m_dbTarget!.GetCommands(AdempiereDatabase.CMD_CREATE_DATABASE),
            sysConn, true, false);
    }   //  CreateDatabase

    /// <summary>
    /// Drop Database (User).
    /// </summary>
    /// <param name="sysConn">System connection.</param>
    /// <returns>True if success.</returns>
    public bool DropDatabase(DbConnection? sysConn)
    {
        Log.Info(m_databaseName ?? "");
        return ExecuteCommands(m_dbTarget!.GetCommands(AdempiereDatabase.CMD_DROP_DATABASE),
            sysConn, true, false);
    }   //  DropDatabase

    /// <summary>
    /// Create Tables and copy data.
    /// </summary>
    /// <param name="whereClause">Optional where clause.</param>
    /// <param name="dropFirst">Drop first.</param>
    /// <returns>True if executed.</returns>
    public bool Copy(string? whereClause, bool dropFirst)
    {
        Log.Info(whereClause ?? "");
        var conn = GetConnection(false, true);
        if (conn is null)
        {
            return false;
        }

        //
        var success = true;
        var count = 0;
        var list = new List<string>();
        var sql = "SELECT * FROM AD_Table";
        if (!string.IsNullOrEmpty(whereClause))
        {
            sql += " WHERE " + whereClause;
        }

        sql += " ORDER BY TableName";
        //
        var tables = new List<MTable>();
        try
        {
            using (var pstmt = DB.PrepareStatement(sql, trxName: null))
            {
                //jz: pstmt.getConnection() could be null
                if (pstmt.Command.Connection is null)
                {
                    //jz: globalization issue??
                    throw new DBException("No Connection");
                }

                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    tables.Add(new MTable(m_ctx, rs, null));
                }
            }

            //	ADO.NET allows a single active reader per connection, so the AD_Table rows are materialized first;
            //	Java keeps the ResultSet open while it reads the source table metadata (on the same connection).
            foreach (var table in tables)
            {
                if (!success)
                {
                    break;
                }

                if (table.IsView())
                {
                    continue;
                }

                if (dropFirst)
                {
                    ExecuteCommands(new[] { "DROP TABLE " + table.GetTableName() },
                        m_conn, false, false);
                }

                //
                if (CreateTable(table, conn))
                {
                    list.Add(table.GetTableName() ?? "");
                    count++;
                }
                else
                {
                    success = false;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            success = false;
        }

        if (!success)
        {
            return false;
        }

        //	Enable Contraints
        EnableConstraints(list);

        DatabaseBuild();

        Log.Info("#" + count);

        try
        {
            m_conn?.Close();
        }
        catch (Exception e2)
        {
            Log.Log(LogLevel.Severe, "close connection", e2);
        }

        m_conn = null;
        return success;
    }	//	Copy

    /// <summary>
    /// Execute Script.
    /// </summary>
    /// <param name="script">File with script.</param>
    /// <returns>True if executed.</returns>
    public bool Execute(FileInfo? script) => false;	//	Java body: return false;

    /// <summary>
    /// Create Table.
    /// </summary>
    /// <param name="mTable">Table model.</param>
    /// <param name="conn">Connection used for the source metadata (Java's <c>DatabaseMetaData</c>).</param>
    /// <returns>True if created.</returns>
    private bool CreateTable(MTable mTable, DbConnection conn)
    {
        var tableName = mTable.GetTableName() ?? "";
        Log.Info(tableName);
        var catalog = m_dbSource!.GetCatalog();
        var schema = m_dbSource!.GetSchema();
        var table = tableName.ToUpperInvariant();
        //
        var columns = mTable.GetColumns(false);

        var sb = new StringBuilder("CREATE TABLE ");
        sb.Append(tableName).Append(" (");
        try
        {
            //	Columns
            var first = true;
            var sourceColumns = conn.GetSchema("Columns",
                new string[] { catalog!, schema!, table, null! });
            foreach (DataRow sourceColumn in sourceColumns.Rows)
            {
                sb.Append(first ? "" : ", ");
                first = false;
                //	Case sensitive Column Name
                MColumn? column = null;
                var columnName = SchemaString(sourceColumn, "COLUMN_NAME", "column_name", "name") ?? "";
                foreach (var candidate in columns)
                {
                    var cn = candidate.GetColumnName() ?? "";
                    if (cn.Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        columnName = cn;
                        column = candidate;
                        break;
                    }
                }

                sb.Append(columnName).Append(' ');
                //	Data Type & Precision
                //	Java: int sqlType = sourceColumns.getInt ("DATA_TYPE"); - assigned and never read.
                var typeName = SchemaString(sourceColumn, "TYPE_NAME", "DATA_TYPE", "udt_name", "data_type") ?? "";
                var size = SchemaInt(sourceColumn, "COLUMN_SIZE", "CHARACTER_MAXIMUM_LENGTH",
                    "character_maximum_length");
                //	Java also reads DECIMAL_DIGITS (and resets it to -1 via wasNull), but uses it only in a
                //	commented-out Oracle branch; the unused variable is not ported.
                if (typeName == "NUMBER")
                {
                    var dt = column!.GetAD_Reference_ID();
                    if (DisplayType.IsID(dt))
                    {
                        sb.Append("INTEGER");
                    }
                    else
                    {
                        var scale = DisplayType.GetDefaultPrecision(dt);
                        sb.Append("DECIMAL(")
                            .Append(18 + scale).Append(",").Append(scale).Append(")");
                    }
                }
                else if (typeName is "DATE" or "BLOB" or "CLOB")
                {
                    sb.Append(typeName);
                }
                else if (typeName is "CHAR" || typeName.StartsWith("VARCHAR", StringComparison.Ordinal))
                {
                    sb.Append(typeName).Append("(").Append(size).Append(")");
                }
                else if (typeName.StartsWith("NCHAR", StringComparison.Ordinal)
                         || typeName.StartsWith("NVAR", StringComparison.Ordinal))
                {
                    sb.Append(typeName).Append("(").Append(size / 2).Append(")");
                }
                else if (typeName.StartsWith("TIMESTAMP", StringComparison.Ordinal))
                {
                    sb.Append("DATE");
                }
                else
                {
                    Log.Severe("Do not support data type " + typeName);
                }

                //	Default
                var def = SchemaString(sourceColumn, "COLUMN_DEF", "COLUMN_DEFAULT", "column_default");
                if (def is not null)
                {
                    //jz: replace '' to \', otherwise exception
                    //	Java: def.replaceAll("''", "\\'"); - the return value is discarded in Java, so the value the
                    //	database reports is used unchanged.
                    sb.Append(" DEFAULT ").Append(def);
                }

                //	Null
                if (SchemaNoNulls(sourceColumn))
                {
                    sb.Append(" NOT NULL");
                }
                else
                {
                    sb.Append(" NULL");
                }

                //	Check Contraints
            }	//	for all columns

            //	Primary Key
            //	Java: ResultSet sourcePK = md.getPrimaryKeys(catalog, schema, table); ... PK_NAME/COLUMN_NAME.
            //	ADO.NET has no provider-neutral primary-key metadata call (see the class remarks).
            first = true;
            var hasPK = false;
            var pkName = tableName.Length > 26 ? tableName[..26] + "_Key" : tableName + "_Key";
            foreach (var keyColumn in mTable.GetKeyColumns())
            {
                hasPK = true;
                if (first)
                {
                    sb.Append(", CONSTRAINT ").Append(pkName).Append(" PRIMARY KEY (");
                }
                else
                {
                    sb.Append(",");
                }

                first = false;
                sb.Append(CheckColumnName(keyColumn));
            }

            if (hasPK)	//	close constraint
            {
                sb.Append(")");	// USING INDEX TABLESPACE INDX
            }

            //
            sb.Append(")");	//	close create table
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "createTable", ex);
            return false;
        }

        //	Execute Create Table
        if (!ExecuteCommands(new[] { sb.ToString() }, m_conn, false, true))
        {
            return true;	// continue
        }

        //	Create Inexes
        CreateTableIndexes(mTable, conn);

        return CreateTableData(mTable);
    }	//	CreateTable

    /// <summary>
    /// Check Column Name.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>Column name with correct case.</returns>
    private static string CheckColumnName(string columnName)
    {
        //	Java: M_Element.getColumnName(columnName) - M_Element is not ported; same AD_Element lookup.
        if (string.IsNullOrEmpty(columnName))
        {
            return columnName;
        }

        var element = new Query(Env.GetCtx(), X_AD_Element.Table_Name, "UPPER(ColumnName)=?", null)
            .SetParameters(columnName.ToUpperInvariant())
            .First<X_AD_Element>();
        return element?.ColumnName ?? columnName;
    }	//	CheckColumnName

    /// <summary>
    /// Create Table Indexes.
    /// </summary>
    /// <param name="mTable">Table.</param>
    /// <param name="conn">Connection used for the source metadata (Java's <c>DatabaseMetaData</c>).</param>
    private void CreateTableIndexes(MTable mTable, DbConnection conn)
    {
        var tableName = mTable.GetTableName() ?? "";
        Log.Info(tableName);
        var catalog = m_dbSource!.GetCatalog();
        var schema = m_dbSource!.GetSchema();
        var table = tableName.ToUpperInvariant();
        try
        {
            //	Java: ResultSet sourceIndex = md.getIndexInfo(catalog, schema, table, false, false);
            //	The result was never read; the port fetches the ADO.NET counterpart and discards it as well.
            _ = conn.GetSchema("IndexColumns", new string[] { catalog!, schema!, table, null! });
        }
        catch (Exception)
        {
            //	Java's catch block is empty.
        }
    }	//	CreateTableIndexes

    /// <summary>
    /// Create/Copy Table Data.
    /// </summary>
    /// <param name="mTable">Model table.</param>
    /// <returns>True if data created/copied.</returns>
    private bool CreateTableData(MTable mTable)
    {
        var success = true;
        var count = 0;
        var errors = 0;
        var start = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        //	Get Table Data
        var sql = "SELECT * FROM " + mTable.GetTableName();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, trxName: mTable.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                if (CreateTableDataRow(rs, mTable))
                {
                    count++;
                }
                else
                {
                    errors++;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            success = false;
        }

        var elapsed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - start;
        Log.Config("Inserted=" + count + " - Errors=" + errors
                   + " - " + elapsed + " ms");
        return success;
    }	//	CreateTableData

    /// <summary>
    /// Create Table Data Row.
    /// </summary>
    /// <param name="rs">Result set.</param>
    /// <param name="mTable">Table.</param>
    /// <returns>True if created.</returns>
    private bool CreateTableDataRow(DbDataReader rs, MTable mTable)
    {
        var insert = new StringBuilder("INSERT INTO ")
            .Append(mTable.GetTableName()).Append(" (");
        var values = new StringBuilder();
        //
        var columns = mTable.GetColumns(false);
        for (var i = 0; i < columns.Length; i++)
        {
            if (i != 0)
            {
                insert.Append(",");
                values.Append(",");
            }

            var column = columns[i];
            var columnName = column.GetColumnName() ?? "";
            insert.Append(columnName);
            //
            var dt = column.GetAD_Reference_ID();
            try
            {
                var ordinal = rs.GetOrdinal(columnName);
                var value = rs.IsDBNull(ordinal) ? null : rs.GetValue(ordinal);
                if (value is null)
                {
                    values.Append("NULL");
                }
                else if (columnName.EndsWith("_ID", StringComparison.Ordinal)	// Record_ID, C_ProjectType defined as Button
                         || DisplayType.IsNumeric(dt)
                         || (DisplayType.IsID(dt) && !columnName.Equals("AD_Language", StringComparison.Ordinal)))
                {
                    var bd = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    var s = m_dbTarget!.TO_NUMBER(bd, dt);
                    values.Append(s);
                }
                else if (DisplayType.IsDate(dt))
                {
                    var ts = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
                    var tsString = m_dbTarget!.TO_DATE(ts, dt == DisplayType.Date);
                    values.Append(tsString);
                }
                else if (DisplayType.IsLOB(dt))
                {
                    // ignored
                    values.Append("NULL");
                }
                else if (DisplayType.IsText(dt) || dt == DisplayType.YesNo
                         || dt == DisplayType.List || dt == DisplayType.Button
                         || columnName.Equals("AD_Language", StringComparison.Ordinal))
                {
                    var s = Convert.ToString(value, CultureInfo.InvariantCulture);
                    values.Append(DB.To_String(s));
                }
                else
                {
                    Log.Warning("Unknown DisplayType=" + dt
                                + " - " + value + " [" + value.GetType().FullName + "]");
                    values.Append("NuLl");
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, columnName, e);
            }
        }	//	for all columns

        //
        insert.Append(") VALUES (").Append(values).Append(")");
        return ExecuteCommands(new[] { insert.ToString() },
            m_conn, false, false);	//	do not convert as text is converted
    }	//	CreateTableDataRow

    /// <summary>
    /// Enable Constraints.
    /// </summary>
    /// <param name="list">List.</param>
    /// <returns>True if constraints enabled/created.</returns>
    private bool EnableConstraints(List<string> list)
    {
        Log.Info("");
        return false;
    }	//	EnableConstraints

    /// <summary>
    /// Build the database script placeholder.
    /// </summary>
    private void DatabaseBuild()
    {
        //	Build Script
        //jz remove hard coded path later
        const string FileName = "C:\\Adempiere\\adempiere-all2\\db\\database\\DatabaseBuild.sql";
        var file = new FileInfo(FileName);
        if (!file.Exists)
        {
            Log.Severe("No file: " + FileName);
        }

        //	FileReader reader = new FileReader (file);
    }	//	DatabaseBuild

    /// <summary>
    /// Get Connection.
    /// </summary>
    /// <param name="asSystem">If true execute as db system administrator.</param>
    /// <param name="createNew">Create new connection.</param>
    /// <returns>Connection or <see langword="null"/>.</returns>
    private DbConnection? GetConnection(bool asSystem, bool createNew)
    {
        if (!createNew && m_conn is not null)
        {
            return m_conn;
        }

        //
        var dbUrl = m_dbTarget!.GetConnectionURL(m_databaseHost!, m_databasePort,
            asSystem ? m_dbTarget!.GetSystemDatabase(m_databaseName!) : m_databaseName!,
            asSystem ? m_dbTarget!.GetSystemUser() : m_adempiereUser!);
        try
        {
            if (asSystem)
            {
                m_conn = m_dbTarget!.GetDriverConnection(dbUrl, m_dbTarget!.GetSystemUser(),
                    m_systemPassword ?? "");
            }
            else
            {
                m_conn = m_dbTarget!.GetDriverConnection(dbUrl, m_adempiereUser!,
                    m_adempierePassword ?? "");
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, dbUrl, e);
        }

        return m_conn;
    }	//	GetConnection

    /// <summary>
    /// Execute Commands.
    /// </summary>
    /// <param name="cmds">Array of SQL commands.</param>
    /// <param name="conn">Connection.</param>
    /// <param name="batch">True to commit as batch.</param>
    /// <param name="doConvert">Convert to DB specific notation.</param>
    /// <returns>True if success.</returns>
    private bool ExecuteCommands(string[]? cmds, DbConnection? conn,
        bool batch, bool doConvert)
    {
        if (cmds is null || cmds.Length == 0)
        {
            Log.Warning("No Commands");
            return false;
        }

        DbCommand? stmt = null;
        DbTransaction? trx = null;
        string? cmd = null;
        string? cmdOriginal = null;
        try
        {
            if (conn is null)
            {
                conn = GetConnection(false, false);
                if (conn is null)
                {
                    return false;
                }
            }

            //	Java toggles java.sql.Connection.setAutoCommit; ADO.NET has no auto-commit switch (see class remarks).
            if (batch)
            {
                trx = conn.BeginTransaction();
            }

            stmt = conn.CreateCommand();
            stmt.Transaction = trx;

            //	Commands
            for (var i = 0; i < cmds.Length; i++)
            {
                cmd = cmds[i];
                cmdOriginal = cmds[i];
                if (cmd is null || cmd.Length == 0)
                {
                    continue;
                }

                //
                if (cmd.IndexOf('@', StringComparison.Ordinal) != -1)
                {
                    cmd = cmd.Replace("@SystemPassword@", m_systemPassword ?? "");
                    cmd = cmd.Replace("@AdempiereUser@", m_adempiereUser ?? "");
                    cmd = cmd.Replace("@AdempierePassword@", m_adempierePassword ?? "");
                    cmd = cmd.Replace("@SystemPassword@", m_systemPassword ?? "");
                    cmd = cmd.Replace("@DatabaseName@", m_databaseName ?? "");
                    if (m_databaseDevice is not null)
                    {
                        cmd = cmd.Replace("@DatabaseDevice@", m_databaseDevice ?? "");
                    }
                }

                if (doConvert)
                {
                    cmd = m_dbTarget!.ConvertStatement(cmd);
                }

                if (cmd is null)
                {
                    continue;
                }

                WriteLog(cmd);
                Log.Finer(cmd);
                stmt.CommandText = cmd;
                var no = stmt.ExecuteNonQuery();
                Log.Finest("# " + no);
            }

            //
            stmt.Dispose();
            stmt = null;
            //
            if (batch)
            {
                trx?.Commit();
                trx?.Dispose();
                trx = null;
            }

            //
            return true;
        }
        catch (Exception e)
        {
            var msg = e.Message;
            if (msg is null || msg.Length == 0)
            {
                msg = e.ToString();
            }

            msg += " (";
            if (e is DbException dbException)
            {
                msg += "State=" + dbException.SqlState
                       + ",ErrorCode=" + dbException.ErrorCode;
            }

            msg += ")";
            if (cmdOriginal is not null && !cmdOriginal.Equals(cmd, StringComparison.Ordinal))
            {
                msg += " - " + cmdOriginal;
            }

            msg += "\n=>" + cmd;
            Log.Log(LogLevel.Severe, msg);
        }

        //	Error clean up
        try
        {
            stmt?.Dispose();
        }
        catch (Exception e1)
        {
            Log.Log(LogLevel.Severe, "close statement", e1);
        }

        stmt = null;
        //	Java leaves the failed batch transaction open; disposing it rolls back instead of leaking it.
        trx?.Dispose();
        return false;
    }	//	ExecuteCommands

    /// <summary>
    /// Write to File Log.
    /// </summary>
    /// <param name="cmd">Cmd.</param>
    private void WriteLog(string cmd)
    {
        try
        {
            if (m_writer is null)
            {
                var file = Path.GetTempFileName();	//	Java: File.createTempFile("create", ".log")
                m_writer = new StreamWriter(file);
                Log.Info(file);
            }

            m_writer.WriteLine(cmd);
            m_writer.Flush();
        }
        catch (Exception e)
        {
            Log.Severe(e.ToString());
        }
    }	//	WriteLog

    private StreamWriter? m_writer;

    /// <summary>
    /// Returns the item at <paramref name="row"/> for the first result column that exists.
    /// </summary>
    /// <param name="row">Schema row.</param>
    /// <param name="names">Candidate column names, in lookup order.</param>
    /// <returns>The value, or <see langword="null"/> when no column exists or the value is NULL.</returns>
    private static object? SchemaValue(DataRow row, params string[] names)
    {
        foreach (var name in names)
        {
            if (!row.Table.Columns.Contains(name))
            {
                continue;
            }

            var value = row[name];
            return value is DBNull ? null : value;
        }

        return null;
    }	//	SchemaValue

    /// <summary>
    /// Returns a schema value as a string, or <see langword="null"/>.
    /// </summary>
    /// <param name="row">Schema row.</param>
    /// <param name="names">Candidate column names, in lookup order.</param>
    /// <returns>The value as a string, or <see langword="null"/>.</returns>
    private static string? SchemaString(DataRow row, params string[] names)
    {
        var value = SchemaValue(row, names);
        return value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
    }	//	SchemaString

    /// <summary>
    /// Returns a schema value as an integer, or 0.
    /// </summary>
    /// <param name="row">Schema row.</param>
    /// <param name="names">Candidate column names, in lookup order.</param>
    /// <returns>The value as an integer, or 0.</returns>
    private static int SchemaInt(DataRow row, params string[] names)
    {
        var value = SchemaValue(row, names);
        return value is null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }	//	SchemaInt

    /// <summary>
    /// Returns whether the column is reported as NOT NULL.
    /// </summary>
    /// <param name="row">Schema row.</param>
    /// <returns>Whether the column is not nullable.</returns>
    /// <remarks>
    /// JDBC reports <c>NULLABLE</c> (0 = <c>columnNoNulls</c>); ADO.NET's common schema reports <c>IS_NULLABLE</c>
    /// ("NO"/"YES"). The JDBC form is tried first so a provider that exposes it keeps the Java behaviour.
    /// </remarks>
    private static bool SchemaNoNulls(DataRow row)
    {
        if (SchemaValue(row, "NULLABLE", "nullable") is not null)
        {
            return SchemaInt(row, "NULLABLE", "nullable") == 0;
        }

        return string.Equals(SchemaString(row, "IS_NULLABLE", "is_nullable"), "NO",
            StringComparison.Ordinal);
    }	//	SchemaNoNulls

}   //  CreateAdempiere
