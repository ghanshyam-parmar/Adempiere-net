using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request processor registration (routes and schedules request processing).
/// Port of <c>org.compiere.model.MRequestProcessor</c>.
/// </summary>
public class MRequestProcessor : X_R_RequestProcessor, AdempiereProcessor
{
    /// <summary>Frequency type: day.</summary>
    public const string FREQUENCYTYPE_Day = "D";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRequestProcessor));

    private MRequestProcessorRoute[]? m_routes;

    /// <summary>The active request processors.</summary>
    public static MRequestProcessor[] GetActive(IDictionary<string, object?> ctx)
    {
        var list = new List<MRequestProcessor>();
        const string Sql = "SELECT * FROM R_RequestProcessor WHERE IsActive='Y'";
        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRequestProcessor(ctx, reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        return [.. list];
    }

    /// <summary>Loads a request processor by ID.</summary>
    public MRequestProcessor(IDictionary<string, object?> ctx, int rRequestProcessorId, string? trxName = null)
        : base(ctx, rRequestProcessorId, trxName)
    {
        if (rRequestProcessorId == 0)
        {
            FrequencyType = FREQUENCYTYPE_Day;
            Frequency = 0;
            KeepLogDays = 7;
            OverdueAlertDays = 0;
            OverdueAssignDays = 0;
            RemindDays = 0;
        }
    }

    /// <summary>Creates a request processor from the current reader row.</summary>
    public MRequestProcessor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a request processor for a client.</summary>
    public MRequestProcessor(MClient parent, int supervisorId)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Name = parent.Name + " - " + Msg.Translate(GetCtx(), "R_RequestProcessor_ID");
        Set_ValueNoCheck("Supervisor_ID", supervisorId);
    }

    /// <summary>The routes of the processor, ordered by sequence.</summary>
    public MRequestProcessorRoute[] GetRoutes(bool reload)
    {
        if (m_routes is not null && !reload)
        {
            return m_routes;
        }

        const string Sql = "SELECT * FROM R_RequestProcessor_Route WHERE R_RequestProcessor_ID=? ORDER BY SeqNo";
        var list = new List<MRequestProcessorRoute>();
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("R_RequestProcessor_ID")) }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRequestProcessorRoute(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        m_routes = [.. list];
        return m_routes;
    }

    /// <summary>The processor logs, newest first.</summary>
    public AdempiereProcessorLog[] GetLogs()
    {
        var list = new List<MRequestProcessorLog>();
        const string Sql = "SELECT * "
                           + "FROM R_RequestProcessorLog "
                           + "WHERE R_RequestProcessor_ID=? "
                           + "ORDER BY Created DESC";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("R_RequestProcessor_ID")) }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRequestProcessorLog(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        return [.. list];
    }

    /// <summary>Deletes logs older than the retention period, returning the count.</summary>
    public int DeleteLog()
    {
        var keepLogDays = Get_ValueAsInt(GetColumnIndex("KeepLogDays"));
        if (keepLogDays < 1)
        {
            return 0;
        }

        var sql = "DELETE FROM R_RequestProcessorLog "
                  + "WHERE R_RequestProcessor_ID=" + Get_ValueAsInt(GetColumnIndex("R_RequestProcessor_ID"))
                  + " AND (Created+" + keepLogDays + ") < CURRENT_TIMESTAMP";
        return DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
    }

    /// <summary>The next run, optionally re-read from the database.</summary>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }

        return DateNextRun;
    }

    /// <summary>The server id.</summary>
    public string GetServerID() => "RequestProcessor" + GetID();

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
