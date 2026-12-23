using System.Data;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Db.Core;
using Compiere.Interfaces;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Local (Central) Data Replication.
/// Port of <c>org.compiere.process.ReplicationLocal</c> (603 lines).
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>System.currentTimeMillis()</c> → a Unix-epoch millisecond value
/// (<see cref="DateTimeOffset.ToUnixTimeMilliseconds()"/>), so the elapsed-seconds calculation stays integer
/// milliseconds / 1000 exactly as in Java.
/// <para>
/// Substitutions for classes that are not on disk:
/// <list type="bullet">
/// <item><c>javax.sql.RowSet</c> and <c>CCachedRowSet.getRowSet(ResultSet)</c> are not ported. The cached, scrollable
/// row set becomes a <see cref="DataTable"/> snapshot (<see cref="GetRowSet"/>); JDBC's 1-based
/// <c>getInt(int)</c>/<c>getString(int)</c> become the 0-based <see cref="DataRow"/> column index (see the
/// <c>ReadInt</c>/<c>ReadString</c> helpers). <c>rowset.next()</c> → enumeration of <see cref="DataTable.Rows"/>;
/// <c>rowset.close()</c> → <see cref="DataTable.Dispose()"/>; <c>last()/getRow()/beforeFirst()</c> in
/// <c>sendUpdatesTable</c> → <see cref="DataTable.Rows"/>'s count (the snapshot has no cursor to rewind). Java's
/// <c>RuntimeException</c> on a query failure becomes <see cref="SystemException"/>.</item>
/// <item><c>MSystem</c> is not ported. <c>MSystem.get(ctx)</c> becomes <see cref="GetSystem"/> with the same query
/// (<c>AD_System</c> ordered by <c>AD_System_ID</c>, first row) returning the generated <see cref="X_AD_System"/>, and
/// <c>isValid()</c> becomes <see cref="IsSystemValid"/> (same name/password/info length checks and warnings). The
/// Java <c>setInfo()</c> migration-info branch of <c>MSystem.get</c> and its cache are not reproduced.</item>
/// <item><c>MReplication</c>, <c>MReplicationRun</c> and <c>MReplicationLog</c> <b>are</b> on disk. The Java
/// <c>MReplicationLog(ctx, AD_Replication_Run_ID, AD_ReplicationTable_ID, P_Msg, trxName)</c> constructor is absent
/// from the port, so <see cref="NewReplicationLog"/> reproduces its body on a new record (the run column is
/// getter-only in the generated class and is written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/>).</item>
/// <item><c>RemoteSetupVO</c>, <c>RemoteMergeDataVO</c> and <c>RemoteUpdateVO</c> are package helpers of
/// <c>org.compiere.process</c> and are not on disk. They are reproduced here as private nested classes of the same
/// names with the same public fields, so the payload handed to
/// <see cref="ProcessInfo.SetSerializableObject(object?)"/> is unchanged in shape; they are only consumed by the
/// (unported) remote process.</item>
/// <item><c>org.compiere.process.ReplicationRemote</c> is not ported. The Java class name
/// <c>org.compiere.process.ReplicationRemote</c> is carried as the port's conventional name
/// <c>Compiere.Process.ReplicationRemote</c>; the remote call therefore surfaces the gap at call time, exactly where
/// Java would report a missing class. <c>com.adempiere.client.StartReplication</c> (a client helper class) is
/// likewise not ported and its Java name is kept in <see cref="START"/>; the <see cref="SvrProcess.DoIt(string, string, object?[])"/>
/// reflection calls fail at the same point.</item>
/// <item><c>CConnection</c> and the <c>Server</c> contract are on disk; <c>connection.getServer()</c>,
/// the <c>NoServer</c> check and <c>server.process(ctx, pi)</c> are the ported members. Java's empty
/// <c>new Properties()</c> argument becomes an empty <see cref="Dictionary{TKey,TValue}"/>.</item>
/// <item><c>getRowSet</c> in Java opens the shared read-only connection, binds the optional arguments by type
/// (Integer/Timestamp/BigDecimal, otherwise <c>toString()</c>) and closes the cursor; the port delegates the binding
/// to <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> and reads the snapshot into a
/// <see cref="DataTable"/>. Java's null return is impossible here (the table is created before the reader is
/// consumed and a failure throws, as Java's <c>RuntimeException</c> does), so the Java "no row set" guard is omitted;
/// the <c>CentralData is null</c> guards are kept as in Java even though they cannot trigger.</item>
/// <item>Java's <c>catch (SQLException)</c> and <c>throws Exception</c> have no checked counterpart; those blocks
/// catch <see cref="Exception"/> and the methods propagate it unchecked.</item>
/// <item>The Java fields <c>m_replication</c>/<c>m_replicationRun</c>/<c>m_serverRemote</c> are assigned before use
/// and dereferenced without checks after <see cref="ConnectRemote"/> throws on failure; the port declares them
/// non-nullable with a <c>null!</c> initializer (the same convention as <c>SvrProcess.ctx</c>) and keeps Java's
/// failure point. <c>m_system</c> stays nullable because Java checks it in <c>doIt</c>.</item>
/// </list>
/// </para>
/// </remarks>
public class ReplicationLocal : SvrProcess
{
    /// <summary>System Record.</summary>
    private X_AD_System? m_system;

    /// <summary>Replication Info.</summary>
    private MReplication m_replication = null!;

    /// <summary>Replication Run.</summary>
    private MReplicationRun m_replicationRun = null!;

    /// <summary>Test Flag.</summary>
    private bool m_test;

    /// <summary>Replication Flag.</summary>
    private bool m_replicated = true;

    /// <summary>Remote Server.</summary>
    private Server m_serverRemote = null!;

    /// <summary>Start time in Unix-epoch milliseconds.</summary>
    private readonly long m_start;

    /// <summary>Date Run on Remote.</summary>
    private DateTime m_replicationStart;

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ReplicationLocal));

    /// <summary>Remote class.</summary>
    private const string REMOTE = "Compiere.Process.ReplicationRemote";

    /// <summary>Start-Replication client class (Java name kept; the class is not ported).</summary>
    protected const string START = "com.adempiere.client.StartReplication";

    /// <summary>
    /// Creates the process and initializes the start timestamps, as the Java field initializers do.
    /// </summary>
    public ReplicationLocal()
    {
        m_start = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        m_replicationStart = DateTimeOffset.FromUnixTimeMilliseconds(m_start).LocalDateTime;
    }

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (parameters[i].GetParameter() is null)
            {
                //	no value
            }
            else if (name == "IsTest")
            {
                m_test = parameters[i].GetParameterAsString() == "Y";
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        m_system = GetSystem();
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        if (m_system is null || !IsSystemValid(m_system))
        {
            return "SystemNotSetupForReplication";
        }

        //
        log.Info("doIt - Record_ID=" + GetRecord_ID() + ", test=" + m_test);
        ConnectRemote();
        //
        SetupRemote();
        MergeData();
        SendUpdates();

        //	Save Info
        log.Info("doIt - Replicated=" + m_replicated + " - " + m_replicationStart);
        m_replicationRun.SetIsReplicated(m_replicated);
        double sec = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - m_start;
        sec /= 1000;
        m_replicationRun.Description = sec + " s";
        m_replicationRun.SaveEx();
        if (m_replicated)
        {
            m_replication.SetDateLastRun(m_replicationStart);
            m_replication.SaveEx();
        }

        //
        Exit();
        return m_replicated ? "Replicated" : "Replication Error";
    }   //	doIt

    /// <summary>
    /// Connect to Remote Server.
    /// </summary>
    private void ConnectRemote()
    {
        //	Replication Info
        m_replication = new MReplication(GetCtx(), GetRecord_ID(), Get_TrxName());
        //
        var appsHost = m_replication.HostAddress;
        var appsPort = m_replication.HostPort;

        var connection = new CConnection(appsHost);
        connection.SetAppsPort(appsPort);
        log.Info(appsHost + ":" + appsPort);
        try
        {
            var server = connection.GetServer();
            if (server is null)
            {
                throw new Exception("NoServer");
            }

            m_serverRemote = server;
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "connectRemote", ex);
            throw new Exception(ex.Message, ex);
        }
    }   //	connectRemote

    /// <summary>
    /// Setup Remote AD_System/AD_Table/AD_Sequence for Remote Management.
    /// </summary>
    private void SetupRemote()
    {
        log.Info("setupRemote");
        //
        const string sql = "SELECT rt.AD_Table_ID, rt.ReplicationType, t.TableName "
                           + "FROM AD_ReplicationTable rt"
                           + " INNER JOIN AD_Table t ON (rt.AD_Table_ID=t.AD_Table_ID) "
                           + "WHERE rt.IsActive='Y' AND t.IsActive='Y'"
                           + " AND AD_ReplicationStrategy_ID=?"	//	#1
                           + "ORDER BY t.LoadSeq";
        var rowset = GetRowSet(sql, new object?[] { m_replication.AD_ReplicationStrategy_ID });

        //	Data Info
        var data = new RemoteSetupVO
        {
            Test = m_test,
            ReplicationTable = rowset,
            IDRangeStart = m_replication.IDRangeStart,
            IDRangeEnd = m_replication.IDRangeEnd,
            AD_Client_ID = m_replication.Remote_Client_ID,
            AD_Org_ID = m_replication.Remote_Org_ID,
            Prefix = m_replication.Prefix,
            Suffix = m_replication.Suffix
        };
        //	Process Info
        var pi = new ProcessInfo(data.ToString(), 0);
        pi.SetClassName(REMOTE);
        pi.SetSerializableObject(data);
        var result = DoIt(START, "init", new object?[] { m_system });
        if (result is null || !Equals(result, true))
        {
            throw new Exception("setupRemote - Init Error - " + result);
        }

        //	send it
        pi = m_serverRemote.Process(new Dictionary<string, object?>(), pi);
        var logs = pi.GetLogs();
        DateTime? dateRun = null;
        if (logs is not null && logs.Length > 0)
        {
            dateRun = logs[0].GetP_Date();	//	User Remote Timestamp!
        }

        //
        log.Info("setupRemote - " + pi + " - Remote Timestamp = " + dateRun);
        if (dateRun is DateTime remoteDateRun)
        {
            m_replicationStart = remoteDateRun;
        }

        m_replicationRun = new MReplicationRun(GetCtx(), m_replication.AD_Replication_ID, m_replicationStart, Get_TrxName());
        m_replicationRun.SaveEx();
    }   //	setupRemote

    /*************************************************************************/

    /// <summary>
    /// Receive new Data from Remote.
    /// </summary>
    private void MergeData()
    {
        log.Info("mergeData");
        //
        const string sql = "SELECT rt.AD_Table_ID, rt.ReplicationType, t.TableName, rt.AD_ReplicationTable_ID "
                           + "FROM AD_ReplicationTable rt"
                           + " INNER JOIN AD_Table t ON (rt.AD_Table_ID=t.AD_Table_ID) "
                           + "WHERE rt.IsActive='Y' AND t.IsActive='Y'"
                           + " AND AD_ReplicationStrategy_ID=?"	//	#1
                           + " AND rt.ReplicationType='M' "		//	Merge
                           + "ORDER BY t.LoadSeq";
        var rowset = GetRowSet(sql, new object?[] { m_replication.AD_ReplicationStrategy_ID });
        try
        {
            foreach (DataRow row in rowset.Rows)
            {
                MergeDataTable(ReadInt(row, 0), ReadString(row, 2) ?? "", ReadInt(row, 3));
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "mergeData", ex);
            m_replicated = false;
        }
    }   //	mergeData

    /// <summary>
    /// Receive New Data from Remote (and send local updates).
    /// </summary>
    /// <param name="AD_Table_ID">Table id.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="AD_ReplicationTable_ID">Replication table id.</param>
    /// <returns>true if success.</returns>
    private bool MergeDataTable(int AD_Table_ID, string tableName, int AD_ReplicationTable_ID)
    {
        var data = new RemoteMergeDataVO
        {
            Test = m_test,
            TableName = tableName
        };
        //	Create SQL
        var sql = new StringBuilder("SELECT * FROM ")
            .Append(tableName)
            .Append(" WHERE AD_Client_ID=").Append(m_replication.Remote_Client_ID);
        if (m_replication.Remote_Org_ID != 0)
        {
            sql.Append(" AND AD_Org_ID IN (0,").Append(m_replication.Remote_Org_ID).Append(')');
        }

        if (m_replication.DateLastRun is DateTime dateLastRun)
        {
            sql.Append(" AND Updated >= ").Append(DB.To_Date(dateLastRun, false));
        }

        sql.Append(" ORDER BY ");
        //	Java's getKeyColumns always returns an array (never null), so only the length is checked below.
        var keyColumns = GetKeyColumns(AD_Table_ID);
        data.KeyColumns = keyColumns;
        if (keyColumns.Length == 0)
        {
            log.Log(LogLevel.Severe, "mergeDataTable - No KeyColumns for " + tableName);
            m_replicated = false;
            return false;
        }

        for (var i = 0; i < keyColumns.Length; i++)
        {
            if (i > 0)
            {
                sql.Append(',');
            }

            sql.Append(keyColumns[i]);
        }

        var centralSql = sql.ToString();
        data.Sql = centralSql;
        //	New Central Data
        data.CentralData = GetRowSet(centralSql, null);
        if (data.CentralData is null)
        {
            log.Fine("mergeDataTable - CentralData is Null - " + tableName);
            m_replicated = false;
            return false;
        }

        //	Process Info
        var pi = new ProcessInfo("MergeData", 0);
        pi.SetClassName(REMOTE);
        pi.SetSerializableObject(data);
        //	send it
        pi = m_serverRemote.Process(new Dictionary<string, object?>(), pi);
        var logs = pi.GetLogs();
        var msg = "< ";
        if (logs is not null && logs.Length > 0)
        {
            msg += logs[0].GetP_Msg();	//	Remote Message
        }

        log.Info("mergeDataTable - " + pi);
        //
        var rLog = NewReplicationLog(m_replicationRun.AD_Replication_Run_ID, AD_ReplicationTable_ID, msg, Get_TrxName());
        if (pi.IsError())
        {
            log.Severe("mergeDataTable Error - " + pi);
            m_replicated = false;
            rLog.IsReplicated = "N";
        }
        else	//	import data fom remote
        {
            var sourceRS = pi.GetSerializableObject() as DataTable;
            var targetRS = GetRowSet(centralSql, null);
            var result = DoIt(START, "sync", new object?[]	//	Merge
                { data.TableName, data.KeyColumns, sourceRS, targetRS, m_test, true });
            var replicated = IsReplicated(result);
            if (replicated)
            {
                log.Fine("mergeDataTable -> " + tableName + " - " + result);
            }
            else
            {
                m_replicated = false;
                log.Severe("mergeDataTable -> " + tableName + " - " + result);
            }

            rLog.IsReplicated = replicated ? "Y" : "N";
            if (result is not null)
            {
                rLog.P_Msg = "< " + result;
            }

            sourceRS?.Dispose();
            targetRS.Dispose();
        }

        rLog.SaveEx();
        return !pi.IsError();
    }   //	mergeDataTable

    /// <summary>
    /// Get Key Columns (PK or FK) of Table.
    /// </summary>
    /// <param name="AD_Table_ID">Table id.</param>
    /// <returns>Key Columns.</returns>
    public string[] GetKeyColumns(int AD_Table_ID)
    {
        var list = new List<string>();
        try
        {
            //	Get Keys
            const string sqlKey = "SELECT ColumnName FROM AD_Column "
                                  + "WHERE AD_Table_ID=?"
                                  + " AND IsKey='Y'";
            {
                using var pstmt = DB.PrepareStatement(sqlKey, new object?[] { AD_Table_ID }, Get_TrxName());
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    list.Add(rs.GetString(0));
                }
            }

            //	no keys - search for parents
            if (list.Count == 0)
            {
                const string sqlParent = "SELECT ColumnName FROM AD_Column "
                                         + "WHERE AD_Table_ID=?"
                                         + " AND IsParent='Y'";
                using var pstmt = DB.PrepareStatement(sqlParent, new object?[] { AD_Table_ID }, Get_TrxName());
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    list.Add(rs.GetString(0));
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "getKeyColumns", e);
        }
        //	Convert to Array
        return list.ToArray();
    }   //	getKeyColumns

    /*************************************************************************/

    /// <summary>
    /// Send Updates to Remote (i.e. r/o on remote).
    /// </summary>
    private void SendUpdates()
    {
        log.Info("sendUpdates");
        //
        const string sql = "SELECT rt.AD_Table_ID, rt.ReplicationType, t.TableName, rt.AD_ReplicationTable_ID "
                           + "FROM AD_ReplicationTable rt"
                           + " INNER JOIN AD_Table t ON (rt.AD_Table_ID=t.AD_Table_ID) "
                           + "WHERE rt.IsActive='Y' AND t.IsActive='Y'"
                           + " AND AD_ReplicationStrategy_ID=?"	//	#1
                           + " AND rt.ReplicationType='R' "		//	Reference
                           + "ORDER BY t.LoadSeq";
        var rowset = GetRowSet(sql, new object?[] { m_replication.AD_ReplicationStrategy_ID });
        try
        {
            foreach (DataRow row in rowset.Rows)
            {
                SendUpdatesTable(ReadInt(row, 0), ReadString(row, 2) ?? "", ReadInt(row, 3));
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "sendUpdates", ex);
            m_replicated = false;
        }
    }   //	sendUpdates

    /// <summary>
    /// Send Updates to Remote.
    /// </summary>
    /// <param name="AD_Table_ID">Table id.</param>
    /// <param name="tableName">Table.</param>
    /// <param name="AD_ReplicationTable_ID">id.</param>
    /// <returns>true if success.</returns>
    private bool SendUpdatesTable(int AD_Table_ID, string tableName, int AD_ReplicationTable_ID)
    {
        var data = new RemoteUpdateVO
        {
            Test = m_test,
            TableName = tableName
        };
        //	Create SQL
        var sql = new StringBuilder("SELECT * FROM ")
            .Append(tableName)
            .Append(" WHERE AD_Client_ID=").Append(m_replication.Remote_Client_ID);
        if (m_replication.Remote_Org_ID != 0)
        {
            sql.Append(" AND AD_Org_ID IN (0,").Append(m_replication.Remote_Org_ID).Append(')');
        }

        if (m_replication.DateLastRun is DateTime dateLastRun)
        {
            sql.Append(" AND Updated >= ").Append(DB.To_Date(dateLastRun, false));
        }

        sql.Append(" ORDER BY ");
        //	Java's getKeyColumns always returns an array (never null), so only the length is checked below.
        var keyColumns = GetKeyColumns(AD_Table_ID);
        data.KeyColumns = keyColumns;
        if (keyColumns.Length == 0)
        {
            log.Log(LogLevel.Severe, "sendUpdatesTable - No KeyColumns for " + tableName);
            m_replicated = false;
            return false;
        }

        for (var i = 0; i < keyColumns.Length; i++)
        {
            if (i > 0)
            {
                sql.Append(',');
            }

            sql.Append(keyColumns[i]);
        }

        var centralSql = sql.ToString();
        data.Sql = centralSql;
        //	New Data
        var centralData = GetRowSet(centralSql, null);
        data.CentralData = centralData;
        if (centralData is null)
        {
            log.Fine("sendUpdatesTable - Null - " + tableName);
            m_replicated = false;
            return false;
        }

        //	Java reads the row count through the scrollable RowSet (last()/getRow()) and rewinds (beforeFirst());
        //	the DataTable snapshot already has the count and no cursor, so both are the count of its rows.
        var rows = centralData.Rows.Count;
        if (rows == 0)
        {
            log.Fine("No Rows - " + tableName);
            return true;
        }

        log.Fine(tableName + " #" + rows);

        //	Process Info
        var pi = new ProcessInfo("SendUpdates", 0);
        pi.SetClassName(REMOTE);
        pi.SetSerializableObject(data);
        //	send it
        pi = m_serverRemote.Process(new Dictionary<string, object?>(), pi);
        log.Info("sendUpdatesTable - " + pi);
        var logs = pi.GetLogs();
        var msg = "> ";
        if (logs is not null && logs.Length > 0)
        {
            msg += logs[0].GetP_Msg();	//	Remote Message
        }

        //
        var rLog = NewReplicationLog(m_replicationRun.AD_Replication_Run_ID, AD_ReplicationTable_ID, msg, Get_TrxName());
        if (pi.IsError())
        {
            m_replicated = false;
        }

        rLog.IsReplicated = !pi.IsError() ? "Y" : "N";
        rLog.SaveEx();
        return !pi.IsError();
    }   //	sendUpdatesTable

    /// <summary>
    /// Clean up resources (connections).
    /// </summary>
    private void Exit()
    {
        log.Info("exit");
        DoIt(START, "exit", null);
        var pi = new ProcessInfo("Exit", 0);
        pi.SetClassName(REMOTE);
        pi.SetSerializableObject(m_replicationStart);
        //	send it
        try
        {
            m_serverRemote.Process(new Dictionary<string, object?>(), pi);
        }
        catch (Exception)
        {
            //	Java ignores the exception
        }
    }   //	exit

    /**************************************************************************
     * 	Get RowSet of Local Connection
     *	@param sql sql
     *  @param args optional argument array - supported: Integer, Timestamp, BigDecimal - rest is converted to String
     *	@return row set
     */
    /// <summary>
    /// Gets a cached, scrollable snapshot of the given query.
    /// </summary>
    /// <remarks>
    /// Substitution for the Java <c>CCachedRowSet.getRowSet(ResultSet)</c>: the reader is loaded into a
    /// <see cref="DataTable"/>. Arguments are bound by
    /// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> (the port's positional binding).
    /// Java returns a possibly-null <c>RowSet</c> and throws a <c>RuntimeException</c> only on error; here a failure
    /// throws <see cref="SystemException"/> and the returned table is never null.
    /// </remarks>
    /// <param name="sql">SQL.</param>
    /// <param name="args">Optional argument array.</param>
    /// <returns>The cached row set.</returns>
    public static DataTable GetRowSet(string sql, object?[]? args)
    {
        try
        {
            using var pstmt = DB.PrepareStatement(sql, args, trxName: null);
            var rowSet = new DataTable();
            using var rs = pstmt.ExecuteReader();
            rowSet.Load(rs);
            return rowSet;
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
            throw new SystemException(ex.Message, ex);
        }
    }   //	getRowSet

    /// <summary>
    /// Is data successful replicated.
    /// </summary>
    /// <param name="result">sync return value.</param>
    /// <returns>true if replicated.</returns>
    public static bool IsReplicated(object? result)
    {
        var replicated = result is not null && !Equals(result, false);
        if (replicated && result is not null)
        {
            replicated = result.ToString()?.EndsWith("Errors=0", StringComparison.Ordinal) ?? false;
        }

        return replicated;
    }   //	isReplicated

    /// <summary>
    /// Reads the <c>AD_System</c> row with the query of <c>MSystem.get(ctx)</c>.
    /// </summary>
    /// <returns>The system record, or <see langword="null"/>.</returns>
    private X_AD_System? GetSystem()
        => new Query(GetCtx(), X_AD_System.Table_Name, null, null)
            .SetOrderBy(X_AD_System.COLUMNNAME_AD_System_ID)
            .First<X_AD_System>();

    /// <summary>
    /// Reproduces <c>MSystem.isValid()</c>.
    /// </summary>
    /// <param name="system">System record.</param>
    /// <returns>true if valid.</returns>
    private static bool IsSystemValid(X_AD_System system)
    {
        if (system.Name is null || system.Name.Length < 2)
        {
            s_log.Log(LogLevel.Warning, "Name not valid: " + system.Name);
            return false;
        }

        if (system.Password is null || system.Password.Length < 2)
        {
            s_log.Log(LogLevel.Warning, "Password not valid: " + system.Password);
            return false;
        }

        if (system.Info is null || system.Info.Length < 2)
        {
            s_log.Log(LogLevel.Warning, "Need to run Migration once");
            return false;
        }

        return true;
    }   //	isValid

    /// <summary>
    /// Creates a replication log with the body of the absent
    /// <c>MReplicationLog(ctx, AD_Replication_Run_ID, AD_ReplicationTable_ID, P_Msg, trxName)</c> constructor.
    /// </summary>
    /// <param name="AD_Replication_Run_ID">Run.</param>
    /// <param name="AD_ReplicationTable_ID">Replication table.</param>
    /// <param name="pMsg">Message.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The new log, unsaved.</returns>
    private MReplicationLog NewReplicationLog(int AD_Replication_Run_ID, int AD_ReplicationTable_ID, string? pMsg,
        string? trxName)
    {
        var replicationLog = new MReplicationLog(GetCtx(), 0, trxName);
        replicationLog.Set_ValueOfColumn(X_AD_Replication_Log.COLUMNNAME_AD_Replication_Run_ID, AD_Replication_Run_ID);
        replicationLog.AD_ReplicationTable_ID = AD_ReplicationTable_ID;
        replicationLog.IsReplicated = "N";
        replicationLog.P_Msg = pMsg;
        return replicationLog;
    }

    /// <summary>
    /// Reads a cached-row-set column as integer (JDBC <c>RowSet.getInt(int)</c> with a 0-based index).
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="ordinal">Zero-based column ordinal.</param>
    /// <returns>The value.</returns>
    private static int ReadInt(DataRow row, int ordinal)
        => row.IsNull(ordinal) ? 0 : Convert.ToInt32(row[ordinal], System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads a cached-row-set column as text (JDBC <c>RowSet.getString(int)</c> with a 0-based index).
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="ordinal">Zero-based column ordinal.</param>
    /// <returns>The value.</returns>
    private static string? ReadString(DataRow row, int ordinal)
        => row.IsNull(ordinal)
            ? null
            : Convert.ToString(row[ordinal], System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Transfer object of the remote setup call (Java <c>RemoteSetupVO</c>).</summary>
    /// <remarks>
    /// Substitution for the absent <c>org.compiere.process.RemoteSetupVO</c>: same public fields, same
    /// <c>toString</c>, carried as the payload of the remote <see cref="ProcessInfo"/>.
    /// </remarks>
    private sealed class RemoteSetupVO
    {
        /// <summary>Test flag.</summary>
        public bool Test;

        /// <summary>Replication table rows.</summary>
        public DataTable? ReplicationTable;

        /// <summary>ID range start.</summary>
        public decimal? IDRangeStart;

        /// <summary>ID range end.</summary>
        public decimal? IDRangeEnd;

        /// <summary>Remote client.</summary>
        public int AD_Client_ID = -1;

        /// <summary>Remote organization.</summary>
        public int AD_Org_ID = -1;

        /// <summary>Prefix.</summary>
        public string? Prefix;

        /// <summary>Suffix.</summary>
        public string? Suffix;

        /// <summary>
        /// String Representation.
        /// </summary>
        /// <returns>info.</returns>
        public override string ToString()
            => "RemoteSetupVO[test=" + Test
                                     + ",IDRange=" + IDRangeStart + "-" + IDRangeEnd
                                     + ",AD_Client_ID=" + AD_Client_ID + ",AD_Org_ID=" + AD_Org_ID
                                     + ",Prefix=" + Prefix + ",Suffix=" + Suffix
                                     + "]";
    }

    /// <summary>Transfer object of the merge call (Java <c>RemoteMergeDataVO</c>).</summary>
    /// <remarks>
    /// Substitution for the absent <c>org.compiere.process.RemoteMergeDataVO</c>: same public fields, same
    /// <c>toString</c>.
    /// </remarks>
    private sealed class RemoteMergeDataVO
    {
        /// <summary>Test flag.</summary>
        public bool Test;

        /// <summary>Table name.</summary>
        public string? TableName;

        /// <summary>SQL.</summary>
        public string? Sql;

        /// <summary>Key columns.</summary>
        public string[]? KeyColumns;

        /// <summary>Central data.</summary>
        public DataTable? CentralData;

        /// <summary>
        /// String Representation.
        /// </summary>
        /// <returns>info.</returns>
        public override string ToString()
            => "RemoteNewDataVO[test=" + Test
                                     + "-" + TableName
                                     + "]";
    }

    /// <summary>Transfer object of the update call (Java <c>RemoteUpdateVO</c>).</summary>
    /// <remarks>
    /// Substitution for the absent <c>org.compiere.process.RemoteUpdateVO</c>: same public fields, same
    /// <c>toString</c>.
    /// </remarks>
    private sealed class RemoteUpdateVO
    {
        /// <summary>Test flag.</summary>
        public bool Test;

        /// <summary>Table name.</summary>
        public string? TableName;

        /// <summary>SQL.</summary>
        public string? Sql;

        /// <summary>Key columns.</summary>
        public string[]? KeyColumns;

        /// <summary>Central data.</summary>
        public DataTable? CentralData;

        /// <summary>
        /// String Representation.
        /// </summary>
        /// <returns>info.</returns>
        public override string ToString()
            => "RemoteUpdateVO[test=" + Test
                                     + "-" + TableName
                                     + "]";
    }
}   //	ReplicationLocal
