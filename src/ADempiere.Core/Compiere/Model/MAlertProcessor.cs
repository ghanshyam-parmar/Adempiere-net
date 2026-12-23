using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Alert Processor.
/// Line-for-line port of <c>org.compiere.model.MAlertProcessor</c> (180 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>DB.prepareStatement</c> → the parameterised
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> overload; the inherited Java
/// <c>log</c> field → a private logger (no instance logger on <see cref="PO"/>).</para>
/// <para>Absent class — <c>MAlert</c>: the alert model is not ported, so <see cref="GetAlerts"/> returns the generated
/// <see cref="X_AD_Alert"/> rows from the same table, client filter, processor parameter and active-record filter as
/// Java. The cache (<c>s_cacheAlerts</c>) therefore stores <see cref="X_AD_Alert"/> arrays. Java's <c>Query</c> over
/// <c>I_AD_Alert.Table_Name</c> is used unchanged.</para>
/// <para>Existing compiled class — <c>MAlertProcessorLog</c>: unlike the sibling <c>MAcctProcessorLog</c>/
/// <c>MRequestProcessorLog</c> proxies, the already-ported <c>MAlertProcessorLog</c> does not (yet) declare
/// <see cref="AdempiereProcessorLog"/>, and this batch must not edit that compiled file. <see cref="GetLogs"/> still
/// returns Java's <see cref="AdempiereProcessorLog"/>[] contract: each loaded <c>MAlertProcessorLog</c> is exposed
/// through the private <see cref="AlertProcessorLogEntry"/> view, which forwards the six interface members to the same
/// row (no data is copied or changed). When the proxy is completed, the view can be deleted and the rows returned
/// directly.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the declared but never used
/// <c>s_log</c> field (the port has no unused members; Java never logs through it). The Java constructor parameter name
/// <c>AD_AlertProcessorLog_ID</c> (a copy/paste bug in the original) is kept.</para>
/// </remarks>
public class MAlertProcessor : X_AD_AlertProcessor, AdempiereProcessor
{
    /// <summary>Get Active - assumes null transaction.</summary>
    /// <param name="ctx">context.</param>
    /// <returns>active processors.</returns>
    public static MAlertProcessor[] GetActive(IDictionary<string, object?> ctx)
        => GetActive(ctx, null);

    /// <summary>Get Active.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="trxName">the transaction name.</param>
    /// <returns>active processors.</returns>
    public static MAlertProcessor[] GetActive(IDictionary<string, object?> ctx, string? trxName)
    {
        var list = new Query(ctx, I_AD_AlertProcessor.Table_Name, null, trxName)
            .SetOnlyActiveRecords(true)
            .List<MAlertProcessor>();
        return [.. list];
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_AlertProcessorLog_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MAlertProcessor(IDictionary<string, object?> ctx, int AD_AlertProcessorLog_ID, string? trxName)
        : base(ctx, AD_AlertProcessorLog_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MAlertProcessor(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Cache: AD_AlertProcessor → Alerts array.</summary>
    private static readonly CCache<int, X_AD_Alert[]> s_cacheAlerts = new("AD_Alert_ForProcessor", 10);

    /// <summary>Get Server ID.</summary>
    /// <returns>id.</returns>
    public string GetServerID()
        => "AlertProcessor" + GetID();

    /// <summary>Get Date Next Run.</summary>
    /// <param name="requery">requery.</param>
    /// <returns>date next run.</returns>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }

        return DateNextRun;
    }

    /// <summary>Get Logs.</summary>
    /// <returns>logs.</returns>
    public AdempiereProcessorLog[] GetLogs()
    {
        const string WhereClause = "AD_AlertProcessor_ID=?";
        List<MAlertProcessorLog> list = new Query(GetCtx(), I_AD_AlertProcessorLog.Table_Name, WhereClause,
                Get_TrxName())
            .SetParameters(AD_AlertProcessor_ID)
            .SetOrderBy("Created DESC")
            .List<MAlertProcessorLog>();
        return [.. list];
    }

    /// <summary>Delete old Request Log.</summary>
    /// <returns>number of records.</returns>
    public int DeleteLog()
    {
        if (KeepLogDays < 1)
        {
            return 0;
        }

        var sql = "DELETE FROM AD_AlertProcessorLog "
                  + "WHERE AD_AlertProcessor_ID=" + AD_AlertProcessor_ID
                  + " AND (Created+" + KeepLogDays + ") < CURRENT_TIMESTAMP";
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        return no;
    }

    /// <summary>Get Alerts.</summary>
    /// <param name="reload">reload data.</param>
    /// <returns>array of alerts.</returns>
    public X_AD_Alert[] GetAlerts(bool reload)
    {
        var cached = s_cacheAlerts.Get(GetID());
        if (cached is not null && !reload)
        {
            return cached;
        }

        const string WhereClause = "AD_AlertProcessor_ID=?";
        List<X_AD_Alert> list = new Query(GetCtx(), I_AD_Alert.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(AD_AlertProcessor_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_Alert>();

        //
        var alerts = list.ToArray();
        s_cacheAlerts.Put(GetID(), alerts);
        return alerts;
    }


    // Explicit implementations because the generated class exposes these as properties,
    // while Java's AdempiereProcessor declares them as getters/setters.
    int AdempiereProcessor.GetAD_Client_ID() => AD_Client_ID;

    string? AdempiereProcessor.GetName() => Name;

    string? AdempiereProcessor.GetDescription() => Description;

    IDictionary<string, object?> AdempiereProcessor.GetCtx() => GetCtx();

    string? AdempiereProcessor.GetFrequencyType() => FrequencyType;

    int AdempiereProcessor.GetFrequency() => Frequency;

    void AdempiereProcessor.SetDateNextRun(DateTime? dateNextRun) => Set_ValueNoCheck("DateNextRun", dateNextRun);

    DateTime? AdempiereProcessor.GetDateLastRun() => Get_ValueAsDateTime(GetColumnIndex("DateLastRun"));

    void AdempiereProcessor.SetDateLastRun(DateTime? dateLastRun) => Set_ValueNoCheck("DateLastRun", dateLastRun);

    bool AdempiereProcessor.Save() => Save();

    void AdempiereProcessor.SaveEx() => SaveEx();

    void AdempiereProcessor.Set_TrxName(string? trxName) => Set_TrxName(trxName);

    AdempiereProcessorLog[]? AdempiereProcessor.GetLogs() => GetLogs();

    string? AdempiereProcessor.GetServerID() => GetServerID();
}
