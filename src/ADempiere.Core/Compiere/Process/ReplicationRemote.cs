using System.Data;
using System.Globalization;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Remote Data Replication.
/// Port of <c>org.compiere.process.ReplicationRemote</c> (314 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the whole Java class: <c>prepare</c> (46-58), <c>doIt</c> (65-79), <c>setupRemote</c>
/// (88-132), <c>setupRemoteAD_System</c> (140-146), <c>setupRemoteAD_Sequence</c> (153-172),
/// <c>setupRemoteC_DocType</c> (181-201), <c>setupRemoteAD_Table</c> (209-216), <c>mergeDataWithCentral</c> (226-257),
/// <c>receiveUpdateFromCentral</c> (266-297) and <c>exit</c> (306-312). Java extends <c>SvrProcess</c>; the port
/// overrides <see cref="SvrProcess.Prepare"/> and <see cref="SvrProcess.DoIt()"/> only, exactly like Java.</para>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> →
/// <see cref="DateTime"/>; <c>ArrayList</c>/arrays → <see cref="List{T}"/>/<c>object?[]</c>;
/// <c>System.currentTimeMillis()</c> → <see cref="DateTime.Now"/> (house convention for
/// <c>new Timestamp(System.currentTimeMillis())</c>, used by the <c>m_startDate</c> field initializer and by the
/// <c>pi.addLog(0,0,m_startDate,null,null)</c> call).</para>
/// <para><b>Remote-transport gap (the reason this class cannot run in this port yet).</b> Java is an EJB-style remote
/// process: <c>ReplicationLocal</c> builds a <see cref="ProcessInfo"/> whose serializable payload is a
/// <c>RemoteSetupVO</c>/<c>RemoteMergeDataVO</c>/<c>RemoteUpdateVO</c> (or the run <c>Timestamp</c>) and calls
/// <c>Server.process(ctx, pi)</c>; the application-server container then instantiates and runs this class on the other
/// side. The port has the pieces on both ends — <see cref="Compiere.Interfaces.Server"/>,
/// <see cref="ProcessInfo.SetSerializableObject(object?)"/> and the <see cref="SvrProcess"/> lifecycle — but <b>no
/// transport</b>:</para>
/// <list type="bullet">
/// <item><c>org.compiere.session.ServerBean</c> (the EJB implementation) is not ported; the ported
/// <see cref="Compiere.Util.EmbeddedServerProxy"/> resolves it by name (<c>Type.GetType("Compiere.Session.ServerBean")</c>)
/// and throws <see cref="InvalidOperationException"/> when the type is absent. No JNDI/Home interface exists in .NET, so
/// <see cref="Compiere.Db.Core.CConnection.GetServer"/> cannot deliver a <see cref="ProcessInfo"/> to this process
/// either.</item>
/// <item>The ported <see cref="SvrProcess.DoIt(string, string, object?[]?)"/> reflection helper is the same
/// <c>Class.forName</c>/<c>newInstance</c>/<c>invoke</c> mechanism as Java; the helper class
/// <c>com.adempiere.client.StartReplication</c> it calls with <c>"init"</c>, <c>"sync"</c> and <c>"exit"</c> is not
/// ported, so those calls fail with a <see cref="TypeLoadException"/> wrapped in
/// <see cref="SystemException"/> at exactly the point Java would report the missing class.</item>
/// </list>
/// <para>No RMI/EJB type is invented here: the payload still enters through
/// <see cref="ProcessInfo.GetSerializableObject"/>, <see cref="ProcessInfo.SetSerializableObject(object?)"/> and
/// <see cref="ProcessInfo.GetClassName"/> (the <see cref="SvrProcess"/> contract), which is what a future
/// <c>ServerBean</c> port would drive.</para>
/// <para><b>Transfer objects.</b> Java's <c>org.compiere.process.RemoteSetupVO</c> /
/// <c>RemoteMergeDataVO</c> / <c>RemoteUpdateVO</c> (base/src/org/compiere/process/Remote*VO.java, public top-level
/// classes, package-shared by both replication peers) are not ported as shared types: the ported
/// <c>ReplicationLocal</c> carries its own <b>private</b> nested copies, so they cannot be referenced here. This file
/// therefore declares the three carriers as public nested classes of <see cref="ReplicationRemote"/> with the same
/// public fields and <c>toString</c>, so the payload shape is unchanged and the carriers are constructible (all of the
/// branches below stay reachable/testable in-process). Consequence, documented deliberately: the
/// <c>instanceof</c> dispatch matches these carriers, while a payload built by <c>ReplicationLocal</c>'s private copies
/// is a different CLR type (Java shares one package-private class) and would fall into the "unknown VO" branch — the
/// same exception Java throws for an unknown payload. The gap closes either when <c>ReplicationLocal</c> is rebased
/// onto these carriers (its remarks already list that as pending) or when the transport deserializes the wire payload
/// into them.</para>
/// <para>Other documented substitutions:</para>
/// <list type="bullet">
/// <item><c>javax.sql.RowSet</c> is not ported: the cached, scrollable row set is the <see cref="DataTable"/> snapshot
/// of <see cref="ReplicationLocal.GetRowSet"/> (see that method's remarks). <c>rs.next()</c> → enumeration of
/// <see cref="DataTable.Rows"/>; JDBC's 1-based <c>getString(int)</c> → <see cref="ReadString"/> with the 0-based column
/// index. Java dereferences a null row set (<c>NPE</c> inside the <c>try</c>, caught by Java's own <c>catch</c>); the
/// null-forgiving dereference keeps that exact point.</item>
/// <item><c>MSystem</c> <b>is</b> ported (<see cref="MSystem"/>, which extends the generated <c>X_AD_System</c>), so
/// <c>MSystem.get(getCtx())</c> is <see cref="MSystem.Get"/> (same query, cache and <c>setInfo</c> branch) and
/// <c>setIDRangeStart</c>/<c>setIDRangeEnd</c>/<c>setReplicationType</c>/<c>saveEx</c> are the generated property
/// assignments and <see cref="PO.SaveEx()"/>. Java reaches <c>REPLICATIONTYPE_Merge</c> through
/// <c>MSystem</c>'s inherited generated constant; the C# generator does not emit that constant, so it is declared here
/// as the same literal <c>"M"</c> (the same substitution as the ported <c>ImportHelper</c> and
/// <c>EntityWrapperFactory</c>).</item>
/// <item><c>ReplicationLocal.START</c> is <c>protected</c> in the ported <c>ReplicationLocal</c>, so the Java constant
/// (the unported client class <c>com.adempiere.client.StartReplication</c>) is re-declared here as <see cref="START"/>
/// with the identical value; the reflection calls keep failing at the same place (see above).</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with <c>trxName: Get_TrxName()</c> (Java's <c>-1</c> return on error is preserved and checked, exactly as in Java);
/// <c>DB.TO_STRING(String)</c> → <see cref="DB.To_String(string?)"/>.</item>
/// <item><c>(Serializable)rowset</c>: <c>java.io.Serializable</c> is a marker interface with no CLR counterpart, and
/// <see cref="ProcessInfo.SetSerializableObject(object?)"/> takes <see cref="object"/>?, so the cast is dropped. The
/// Java cast could only fail with no transport in place, and this port performs no serialization.</item>
/// <item><c>Boolean.TRUE.equals(result)</c> / <c>Boolean.FALSE.equals(result)</c> → <see cref="object.Equals(object?,object?)"/>
/// with the boxed constants; <c>result == null</c> → <c>result is null</c>. <c>pi.getSerializableObject() instanceof
/// Timestamp</c> → <c>is DateTime</c>. <c>data.Test.booleanValue()</c> → <c>data.Test</c>: the carriers use
/// non-nullable <see cref="bool"/> (the Java <c>Boolean</c> default <c>FALSE</c>), so the possible
/// <c>NullPointerException</c> of the unboxing is unreachable here, as in the sibling <c>ReplicationLocal</c>;
/// Java's <c>Boolean</c> rendering is kept where the value is logged with the codebase's
/// <c>(value ? "true" : "false")</c> convention.</item>
/// <item>Java's five-argument <c>pi.addLog(0,0,m_startDate,null,null)</c> → <see cref="ProcessInfo.AddLog(int,int,DateTime?,decimal?,string?)"/>;
/// its four-argument overload <c>addLog(0,null,null,result.toString())</c> (message only) →
/// <see cref="ProcessInfo.AddLog(int,DateTime?,decimal?,string?)"/>.</item>
/// <item>Java declares three locals that are computed and never used — <c>int AD_Table_ID = rs.getInt(1)</c> in
/// <c>setupRemote</c>, and both <c>ProcessInfo pi</c> and <c>Object result</c> in <c>exit</c>. They are omitted
/// (C# unused-local rule); the side-effecting <c>doIt(...)</c> call itself is kept.</item>
/// <item>Java's checked <c>SQLException</c> / <c>throws Exception</c> have no C# counterpart: the methods propagate
/// <see cref="Exception"/> unchecked and the <c>catch (Exception)</c> blocks keep Java's blocks and log levels.
/// <c>Exception.toString()</c> stays <see cref="Exception.ToString"/>.</item>
/// <item>Java concatenates possibly-null values into SQL/messages (<c>rs.getString(...)</c> results);
/// C# renders <see langword="null"/> as an empty string where Java renders the literal <c>"null"</c>. Unlike Java,
/// there is no functional effect in these statements (an empty <c>TableName</c>/<c>ReplicationType</c> matches no
/// <c>AD_Table</c> row just as <c>"null"</c> would).</item>
/// </list>
/// </remarks>
public class ReplicationRemote : SvrProcess
{
    /// <summary>System Record.</summary>
    private MSystem? m_system;

    /// <summary>Local Timestamp.</summary>
    /// <remarks>Java: <c>new Timestamp(System.currentTimeMillis())</c> field initializer → <see cref="DateTime.Now"/>.</remarks>
    private DateTime m_startDate = DateTime.Now;

    /// <summary>Replication type merge (Java <c>MSystem.REPLICATIONTYPE_Merge</c>; not emitted by the C# generator).</summary>
    private const string REPLICATIONTYPE_Merge = "M";

    /// <summary>Start-Replication client class (Java <c>ReplicationLocal.START</c>, protected in the ported class).</summary>
    private const string START = "com.adempiere.client.StartReplication";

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
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        m_system = MSystem.Get(GetCtx());
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    /// <remarks>
    /// Java <c>throws Exception</c>; the unknown-payload case throws exactly the same <see cref="Exception"/>.
    /// </remarks>
    protected override string? DoIt()
    {
        var pi = GetProcessInfo();
        log.Info("doIt - " + pi.GetTitle());
        var serializableObject = pi.GetSerializableObject();
        if (serializableObject is RemoteSetupVO)
        {
            return SetupRemote();
        }
        else if (serializableObject is RemoteMergeDataVO)
        {
            return MergeDataWithCentral();
        }
        else if (serializableObject is RemoteUpdateVO)
        {
            return ReceiveUpdateFromCentral();
        }
        else if (serializableObject is DateTime)
        {
            return Exit();
        }
        else
        {
            throw new Exception("ReplicationRemote - unknown VO - " + serializableObject);
        }
    }	//	doIt

    /*************************************************************************/

    /// <summary>
    /// Setup Remote AD_System/AD_Table/AD_Sequence for Remote Management.
    /// </summary>
    /// <returns>"" or error message.</returns>
    private string SetupRemote()
    {
        var pi = GetProcessInfo();
        var data = (RemoteSetupVO)pi.GetSerializableObject()!;
        log.Info("setupRemote Start (" + pi + ") " + data);

        var rs = data.ReplicationTable;
        try
        {
            //	Update AD_System	****
            if (data.IDRangeStart is null || data.IDRangeEnd is null)
            {
                throw new Exception("setupRemote - IDRange cannot be null");
            }

            if (!data.Test)
            {
                SetupRemoteAD_System(data.IDRangeStart, data.IDRangeEnd);
                //	Update AD_Sequence	****
                SetupRemoteAD_Sequence(data.IDRangeStart);
                //	Update DocNo Prefix/Suffix	****
                SetupRemoteC_DocType(data.AD_Client_ID, data.Prefix, data.Suffix);
            }

            //	Update Tables	****
            //	Java also reads the first column into the unused local AD_Table_ID; the C# unused local is omitted.
            foreach (DataRow row in rs!.Rows)
            {
                var replicationType = ReadString(row, 1);
                var tableName = ReadString(row, 2);
                log.Fine("setupRemote - " + tableName + " - " + replicationType);
                if (!data.Test)
                {
                    SetupRemoteAD_Table(tableName, replicationType);
                }
            }

            pi.SetSummary("OK - Test=" + (data.Test ? "true" : "false"), false);
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "setupRemote", ex);
            pi.SetSummary(ex.ToString(), true);
        }

        var result = DoIt(START, "init", new object?[] { m_system });
        if (result is null || !Equals(result, true))
        {
            throw new Exception("setupRemote - Init Error - " + result);
        }

        pi.SetSerializableObject(null);
        pi.AddLog(0, 0, m_startDate, null, null);
        log.Info("setupRemote End (" + pi + ") " + data);
        return "Remote SetupRemote OK";
    }	//	setupRemote

    /// <summary>
    /// Update Replication Type and ID Range of AD_System.
    /// </summary>
    /// <param name="IDRangeStart">start.</param>
    /// <param name="IDRangeEnd">end.</param>
    private void SetupRemoteAD_System(decimal? IDRangeStart, decimal? IDRangeEnd)
    {
        //	Java dereferences the record loaded in prepare; the null-forgiving access keeps the same failure point.
        m_system!.IDRangeStart = IDRangeStart;
        m_system.IDRangeEnd = IDRangeEnd;
        m_system.ReplicationType = REPLICATIONTYPE_Merge;
        m_system.SaveEx();
    }	//	setupRemoteAD_System

    /// <summary>
    /// Update StartNo/CurrentNext/CurrentNextSys in AD_Sequence.
    /// </summary>
    /// <param name="IDRangeStart">start.</param>
    private void SetupRemoteAD_Sequence(decimal? IDRangeStart)
    {
        var sql = "UPDATE AD_Sequence SET StartNo = " + IDRangeStart
                  + " WHERE IsTableID='Y' AND StartNo < " + IDRangeStart;
        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new Exception("setupRemoteAD_Sequence_Start");
        }

        //
        sql = "UPDATE AD_Sequence SET CurrentNext = " + IDRangeStart
              + " WHERE IsTableID='Y' AND CurrentNext < " + IDRangeStart;
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new Exception("setupRemoteAD_Sequence_Next");
        }

        //
        sql = "UPDATE AD_Sequence SET CurrentNextSys = -1"
              + " WHERE IsTableID='Y' AND CurrentNextSys <> -1";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new Exception("setupRemoteAD_Sequence_Sys");
        }
    }	//	setupRemoteAD_Sequence

    /// <summary>
    /// Update Document Prefix/Suffix.
    /// </summary>
    /// <param name="AD_Client_ID">client.</param>
    /// <param name="Prefix">prefix.</param>
    /// <param name="Suffix">suffix.</param>
    private void SetupRemoteC_DocType(int AD_Client_ID, string? Prefix, string? Suffix)
    {
        if (Prefix is null)
        {
            Prefix = "";
        }

        if (Suffix is null)
        {
            Suffix = "";
        }

        //	DocNoSequence_ID
        var sql = "UPDATE AD_Sequence SET Prefix=" + DB.To_String(Prefix) + ", Suffix=" + DB.To_String(Suffix)
                  + " WHERE AD_Sequence_ID IN (SELECT DocNoSequence_ID FROM C_DocType"
                  + " WHERE AD_Client_ID=" + AD_Client_ID + " AND DocNoSequence_ID IS NOT NULL)";
        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new Exception("setupRemoteC_DocType_DocNo");
        }

        //	 BatchNoSequence_ID
        sql = "UPDATE AD_Sequence SET Prefix=" + DB.To_String(Prefix) + ", Suffix=" + DB.To_String(Suffix)
              + " WHERE AD_Sequence_ID IN (SELECT BatchNoSequence_ID FROM C_DocType"
              + " WHERE AD_Client_ID=" + AD_Client_ID + " AND BatchNoSequence_ID IS NOT NULL)";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new Exception("setupRemoteC_DocType_Batch");
        }
    }	//	setupRemoteC_DocType

    /// <summary>
    /// Set ReplicationType of AD_Table.
    /// </summary>
    /// <param name="TableName">table name.</param>
    /// <param name="ReplicationType">replication type.</param>
    private void SetupRemoteAD_Table(string? TableName, string? ReplicationType)
    {
        var sql = "UPDATE AD_Table SET ReplicationType = '" + ReplicationType
                  + "' WHERE TableName='" + TableName + "' AND ReplicationType <> '" + ReplicationType + "'";
        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no == -1)
        {
            throw new Exception("setupRemoteAD_Table");
        }
    }	//	setupRemoteAD_Table

    /*************************************************************************/

    /// <summary>
    /// Send new Data from Remote. Transaction Data changed.
    /// </summary>
    /// <returns>info.</returns>
    private string MergeDataWithCentral()
    {
        var pi = GetProcessInfo();
        var data = (RemoteMergeDataVO)pi.GetSerializableObject()!;
        log.Info("mergeDataWithCentral Start (" + pi + ") " + data);
        //	Merge Data from Central
        var sourceRS = data.CentralData;
        if (sourceRS is null)
        {
            log.Log(LogLevel.Severe, "mergeDataWithCentral - No Data - " + data);
        }
        else if (!data.Test)
        {
            //	Java passes the possibly-null Sql straight into getRowSet, where preparing the statement throws.
            var targetRS = ReplicationLocal.GetRowSet(data.Sql!, null);
            var result = DoIt(START, "sync", new object?[]	//	Merge
                { data.TableName, data.KeyColumns, sourceRS, targetRS, data.Test, true });
            log.Fine("receiveUpdateFromCentral - " + data.TableName + " - " + result);
            pi.SetSerializableObject(null);
            var replicated = ReplicationLocal.IsReplicated(result);
            if (!replicated)
            {
                pi.SetError(true);
            }

            if (result is not null)
            {
                pi.AddLog(0, null, null, result.ToString());
            }

            if (Equals(result, false))
            {
                throw new Exception("receiveUpdateFromCentral - " + data.TableName + " - " + result);
            }
        }

        //	Local Remote Data
        var rowset = ReplicationLocal.GetRowSet(data.Sql!, null);
        //	Result
        pi.SetSerializableObject(rowset);
        log.Info("mergeDataWithCentral End (" + pi + ") " + data);
        return "Remote MergeDataWithCentral - " + data.TableName;
    }	//	sendNewDataToCentral

    /*************************************************************************/

    /// <summary>
    /// Receive Update from Central.
    /// </summary>
    /// <returns>info.</returns>
    private string ReceiveUpdateFromCentral()
    {
        var pi = GetProcessInfo();
        var data = (RemoteUpdateVO)pi.GetSerializableObject()!;
        log.Info("receiveUpdateFromCentral Start (" + pi + ") - " + data);
        //
        var sourceRS = data.CentralData;
        if (sourceRS is null)
        {
            log.Log(LogLevel.Severe, "receiveUpdateFromCentral - No Data - " + data);
            pi.SetSummary("NoData", true);
        }
        else if (!data.Test)
        {
            //	Java passes the possibly-null Sql straight into getRowSet, where preparing the statement throws.
            var targetRS = ReplicationLocal.GetRowSet(data.Sql!, null);
            var result = DoIt(START, "sync", new object?[]	//	Sync
                { data.TableName, data.KeyColumns, sourceRS, targetRS, data.Test, false });
            log.Fine("receiveUpdateFromCentral - " + data.TableName + " - " + result);
            pi.SetSerializableObject(null);
            var replicated = ReplicationLocal.IsReplicated(result);
            if (!replicated)
            {
                pi.SetError(true);
            }

            if (result is not null)
            {
                pi.AddLog(0, null, null, result.ToString());
            }

            if (Equals(result, false))
            {
                throw new Exception("receiveUpdateFromCentral - " + data.TableName + " - " + result);
            }
        }

        //
        pi.SetSerializableObject(null);
        log.Info("receiveUpdateFromCentral End (" + pi + ") - " + data);
        return "Remote Receive Update from Central OK";
    }	//	receiveUpdateFromCentral

    /*************************************************************************/

    /// <summary>
    /// Clean up resources (connections).
    /// </summary>
    /// <returns>exit.</returns>
    private string Exit()
    {
        log.Info("exit");
        //	Java's unused ProcessInfo pi and the ignored doIt result are omitted; the call itself is kept.
        DoIt(START, "exit", null);
        return "exit";
    }	//	exit

    /// <summary>
    /// Reads a cached-row-set column as text (JDBC <c>RowSet.getString(int)</c>; the Java index is 1-based, the
    /// <see cref="DataRow"/> index is 0-based).
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="ordinal">Zero-based column ordinal.</param>
    /// <returns>The value, or <see langword="null"/> for a database NULL.</returns>
    private static string? ReadString(DataRow row, int ordinal)
        => row.IsNull(ordinal)
            ? null
            : Convert.ToString(row[ordinal], CultureInfo.InvariantCulture);

    /// <summary>
    /// Transfer object of the remote setup call (Java <c>RemoteSetupVO</c>).
    /// </summary>
    /// <remarks>
    /// Same public fields and same <c>toString</c> as <c>base/src/org/compiere/process/RemoteSetupVO.java</c>. Public
    /// nested (rather than package-level like Java) so this file stays self-contained; see the type remarks for the
    /// type-identity gap with the private copies in <c>ReplicationLocal</c>.
    /// </remarks>
    public sealed class RemoteSetupVO
    {
        /// <summary>Test flag (Java <c>Boolean Test</c>, default <c>FALSE</c>).</summary>
        public bool Test;

        /// <summary>Replication table rows (Java <c>RowSet ReplicationTable</c> → snapshot).</summary>
        public DataTable? ReplicationTable;

        /// <summary>ID range start.</summary>
        public decimal? IDRangeStart;

        /// <summary>ID range end.</summary>
        public decimal? IDRangeEnd;

        /// <summary>Remote client (Java default <c>-1</c>).</summary>
        public int AD_Client_ID = -1;

        /// <summary>Remote organization (Java default <c>-1</c>). Unused by this process; kept for payload parity.</summary>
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
            => "RemoteSetupVO[test=" + (Test ? "true" : "false")
                                      + ",IDRange=" + IDRangeStart + "-" + IDRangeEnd
                                      + ",AD_Client_ID=" + AD_Client_ID + ",AD_Org_ID=" + AD_Org_ID
                                      + ",Prefix=" + Prefix + ",Suffix=" + Suffix
                                      + "]";
    }

    /// <summary>
    /// Transfer object of the merge call (Java <c>RemoteMergeDataVO</c>).
    /// </summary>
    /// <remarks>Same public fields and same <c>toString</c> as <c>RemoteMergeDataVO.java</c>.</remarks>
    public sealed class RemoteMergeDataVO
    {
        /// <summary>Test flag (Java <c>Boolean Test</c>, default <c>FALSE</c>).</summary>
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
            => "RemoteNewDataVO[test=" + (Test ? "true" : "false")
                                      + "-" + TableName
                                      + "]";
    }

    /// <summary>
    /// Transfer object of the update call (Java <c>RemoteUpdateVO</c>).
    /// </summary>
    /// <remarks>Same public fields and same <c>toString</c> as <c>RemoteUpdateVO.java</c>.</remarks>
    public sealed class RemoteUpdateVO
    {
        /// <summary>Test flag (Java <c>Boolean Test</c>, default <c>FALSE</c>).</summary>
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
            => "RemoteUpdateVO[test=" + (Test ? "true" : "false")
                                      + "-" + TableName
                                      + "]";
    }
}	//	ReplicationRemote
