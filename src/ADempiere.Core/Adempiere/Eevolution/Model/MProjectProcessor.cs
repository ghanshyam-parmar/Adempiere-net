using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Eevolution.Model;

/// <summary>
/// Project Processor (schedules the project processing).
/// Line-for-line port of <c>org.eevolution.model.MProjectProcessor</c> (175 Java lines), Java package
/// <c>org.eevolution.model</c> → C# namespace <see cref="Adempiere.Eevolution.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: Java <c>extends X_C_ProjectProcessor</c> (the generated row from
/// <c>org.adempiere.core.domains.models</c>); the ported generated <see cref="X_C_ProjectProcessor"/> is the base, so
/// <c>Table_Name</c> and the <c>COLUMNNAME_*</c> constants are inherited unchanged. The generated Java getters used by the
/// class become the generated properties: <c>getName()</c> → <see cref="X_C_ProjectProcessor.Name"/>,
/// <c>setName</c>/<c>setSupervisor_ID</c> → the settable <see cref="X_C_ProjectProcessor.Name"/>/
/// <see cref="X_C_ProjectProcessor.Supervisor_ID"/>, <c>getKeepLogDays()</c> → <see cref="X_C_ProjectProcessor.KeepLogDays"/>,
/// <c>getDateNextRun()</c> → <see cref="X_C_ProjectProcessor.DateNextRun"/>,
/// <c>getC_ProjectProcessor_ID()</c> → <see cref="X_C_ProjectProcessor.C_ProjectProcessor_ID"/> and <c>get_ID()</c> →
/// <see cref="PO.GetID"/>.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor (44-46), the load constructor (48-50),
/// <c>getActive</c> (58-65), the parent constructor (72-78), <c>getLogs</c> (84-120), <c>deleteLog</c> (126-135),
/// <c>getDateNextRun</c> (142-147), <c>getServerID</c> (153-156) and <c>getProcessorLogs</c> (164-174).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.util.ArrayList</c>/<c>java.util.List</c> → <see cref="List{T}"/>
/// (<c>list.toArray(...)</c> → <see cref="List{T}.CopyTo(T[])"/>); <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> with a positional id parameter and
/// <see cref="System.Data.Common.DbDataReader"/> (the <c>close</c> calls become <c>using</c>); <c>DB.executeUpdate(sql,
/// trxName)</c> → <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/>; <c>Msg.translate(ctx,
/// text)</c> → <see cref="Msg.Translate(IDictionary{string,object?},string?)"/>; <c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>load(trxName)</c> → <see cref="PO.Load(string?)"/>; the
/// inherited Java <c>log</c> field → the private static <c>s_log</c> logger; <c>serialVersionUID</c> is omitted (no Java
/// <para><b>Interface</b>: Java <c>implements AdempiereProcessor</c>; the ported <see cref="Compiere.Util.AdempiereProcessor"/>
/// is implemented here, and <c>getLogs()</c> returns the ported <see cref="MProjectProcessorLog"/> records (the real log model,
/// which implements <see cref="AdempiereProcessorLog"/>), exactly as Java does.</para>
/// <para><b>SQL</b>: <c>deleteLog</c> keeps Java's statement text exactly (including the missing <c>FROM</c> keyword the
/// Java source has); only <c>SysDate</c> is written as <c>CURRENT_TIMESTAMP</c>, the substitution the ported
/// <c>MAcctProcessor</c> makes for the same Java statement (the port's <c>DB</c> does not translate the Oracle
/// keyword).</para>
/// </remarks>
public class MProjectProcessor : X_C_ProjectProcessor, Compiere.Util.AdempiereProcessor
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MProjectProcessor));

    /// <summary>Standard Constructor (Java <c>MProjectProcessor(Properties, int, String)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectProcessor_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectProcessor(IDictionary<string, object?> ctx, int C_ProjectProcessor_ID, string? trxName)
        : base(ctx, C_ProjectProcessor_ID, trxName)
    {
    }

    /// <summary>Load Constructor (Java <c>MProjectProcessor(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectProcessor(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get Active Project Processors (Java <c>getActive</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <returns>array of processors.</returns>
    public static MProjectProcessor[] GetActive(IDictionary<string, object?> ctx)
    {
        List<MProjectProcessor> processors = new Query(ctx, Table_Name, "IsActive='Y'", null)
            .List<MProjectProcessor>();
        MProjectProcessor[] retValue = new MProjectProcessor[processors.Count];
        processors.CopyTo(retValue);
        return retValue;
    } //	getActive

    /// <summary>
    /// Parent Constructor (Java <c>MProjectProcessor(MClient, int)</c>).
    /// </summary>
    /// <param name="parent">parent client.</param>
    /// <param name="supervisorId">supervisor.</param>
    public MProjectProcessor(MClient parent, int supervisorId)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Name = parent.Name + " - "
               + Msg.Translate(GetCtx(), "C_ProjectProcessor_ID");
        Supervisor_ID = supervisorId;
    } //	MProjectProcessor

    /// <summary>
    /// Get Logs (Java <c>getLogs</c>).
    /// </summary>
    /// <returns>array of logs, newest first.</returns>
    /// <remarks>Java returns <c>MProjectProcessorLog[]</c> through <c>AdempiereProcessorLog[]</c>.</remarks>
    public MProjectProcessorLog[] GetLogs()
    {
        List<MProjectProcessorLog> list = new List<MProjectProcessorLog>();
        const string Sql = "SELECT * "
                           + "FROM C_ProjectProcessorLog "
                           + "WHERE C_ProjectProcessor_ID=? "
                           + "ORDER BY Created DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { C_ProjectProcessor_ID }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MProjectProcessorLog(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }
        MProjectProcessorLog[] retValue = new MProjectProcessorLog[list.Count];
        list.CopyTo(retValue);
        return retValue;
    } //	getLogs

    /// <summary>
    /// Delete old Project Log (Java <c>deleteLog</c>).
    /// </summary>
    /// <returns>number of records.</returns>
    public int DeleteLog()
    {
        if (KeepLogDays < 1)
        {
            return 0;
        }
        var sql = "DELETE C_ProjectProcessorLog "
                  + "WHERE C_ProjectProcessor_ID=" + C_ProjectProcessor_ID
                  + " AND (Created+" + KeepLogDays + ") < CURRENT_TIMESTAMP";
        return DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
    } //	deleteLog

    /// <summary>
    /// Get the date Next run (Java <c>getDateNextRun(boolean)</c>).
    /// </summary>
    /// <param name="requery">requery database.</param>
    /// <returns>date next run.</returns>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }
        return DateNextRun;
    } //	getDateNextRun

    /// <summary>
    /// Get Unique ID (Java <c>getServerID</c>).
    /// </summary>
    /// <returns>unique ID.</returns>
    public string GetServerID()
    {
        return "ProjectProcessor" + GetID();
    } //	getServerID

    /// <summary>
    /// Get Logs filtered by a where clause (Java <c>getProcessorLogs</c>, FR [ 2202 ]).
    /// </summary>
    /// <param name="whereClause">where clause.</param>
    /// <returns>array of logs.</returns>
    /// <remarks>Java returns <c>MProjectProcessorLog[]</c>.</remarks>
    public MProjectProcessorLog[] GetProcessorLogs(string whereClause)
    {
        whereClause += " AND C_ProjectProcessor_ID = ? ";
        List<MProjectProcessorLog> logs = new Query(GetCtx(), X_C_ProjectProcessorLog.Table_Name, whereClause
                , Get_TrxName())
            .SetParameters(C_ProjectProcessor_ID)
            .List<MProjectProcessorLog>();
        MProjectProcessorLog[] retValue = new MProjectProcessorLog[logs.Count];
        logs.CopyTo(retValue);
        return retValue;

    }

    // Explicit implementations because the generated class exposes these as properties,
    // while Java's AdempiereProcessor declares them as getters/setters.
    int Compiere.Util.AdempiereProcessor.GetAD_Client_ID() => AD_Client_ID;

    string? Compiere.Util.AdempiereProcessor.GetName() => Name;

    string? Compiere.Util.AdempiereProcessor.GetDescription() => Description;

    IDictionary<string, object?> Compiere.Util.AdempiereProcessor.GetCtx() => GetCtx();

    string? Compiere.Util.AdempiereProcessor.GetFrequencyType() => FrequencyType;

    int Compiere.Util.AdempiereProcessor.GetFrequency() => Frequency;

    void Compiere.Util.AdempiereProcessor.SetDateNextRun(DateTime? dateNextRun)
        => Set_ValueOfColumn("DateNextRun", dateNextRun);

    DateTime? Compiere.Util.AdempiereProcessor.GetDateLastRun()
        => Get_ValueAsDateTime(GetColumnIndex("DateLastRun"));

    void Compiere.Util.AdempiereProcessor.SetDateLastRun(DateTime? dateLastRun)
        => Set_ValueOfColumn("DateLastRun", dateLastRun);

    bool Compiere.Util.AdempiereProcessor.Save() => Save();

    void Compiere.Util.AdempiereProcessor.SaveEx() => SaveEx();

    void Compiere.Util.AdempiereProcessor.Set_TrxName(string? trxName) => Set_TrxName(trxName);

    AdempiereProcessorLog[]? Compiere.Util.AdempiereProcessor.GetLogs() => GetLogs();

    string? Compiere.Util.AdempiereProcessor.GetServerID() => GetServerID();
}
