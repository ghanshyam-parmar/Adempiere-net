using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Accounting processor registration (schedules the accounting engine).
/// Port of <c>org.compiere.model.MAcctProcessor</c>.
/// </summary>
public class MAcctProcessor : X_C_AcctProcessor, AdempiereProcessor
{
    /// <summary>Frequency type: hour.</summary>
    public const string FREQUENCYTYPE_Hour = "H";

    /// <summary>The active accounting processors.</summary>
    public static MAcctProcessor[] GetActive(IDictionary<string, object?> ctx)
        => [.. new Query(ctx, I_C_AcctProcessor.Table_Name, null, null)
            .SetOnlyActiveRecords(true)
            .List<MAcctProcessor>()];

    /// <summary>Loads an accounting processor by ID.</summary>
    public MAcctProcessor(IDictionary<string, object?> ctx, int cAcctProcessorId, string? trxName = null)
        : base(ctx, cAcctProcessorId, trxName)
    {
        if (cAcctProcessorId == 0)
        {
            FrequencyType = FREQUENCYTYPE_Hour;
            Frequency = 1;
            KeepLogDays = 7;
        }
    }

    /// <summary>Creates an accounting processor from the current reader row.</summary>
    public MAcctProcessor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an accounting processor for a client.</summary>
    public MAcctProcessor(MClient client, int supervisorId)
        : this(client.GetCtx(), 0, client.Get_TrxName())
    {
        SetClientOrg(client);
        Name = client.Name + " - " + Msg.Translate(GetCtx(), "C_AcctProcessor_ID");
        Set_ValueNoCheck("Supervisor_ID", supervisorId);
    }

    /// <summary>The server id.</summary>
    public string GetServerID() => "AcctProcessor" + GetID();

    /// <summary>The next run, optionally re-read from the database.</summary>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }

        return DateNextRun;
    }

    /// <summary>The processor logs, newest first.</summary>
    public AdempiereProcessorLog[] GetLogs()
    {
        const string WhereClause = "C_AcctProcessor_ID=? ";
        return [.. new Query(GetCtx(), I_C_AcctProcessorLog.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_AcctProcessor_ID")))
            .SetOrderBy("Created DESC")
            .List<MAcctProcessorLog>()];
    }

    /// <summary>Deletes logs older than the retention period, returning the count.</summary>
    public int DeleteLog()
    {
        var keepLogDays = Get_ValueAsInt(GetColumnIndex("KeepLogDays"));
        if (keepLogDays < 1)
        {
            return 0;
        }

        var sql = "DELETE FROM C_AcctProcessorLog "
                  + "WHERE C_AcctProcessor_ID=" + Get_ValueAsInt(GetColumnIndex("C_AcctProcessor_ID"))
                  + " AND (Created+" + keepLogDays + ") < CURRENT_TIMESTAMP";
        return DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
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
