using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Workflow processor scheduled task.
/// Port of <c>org.compiere.model.MWorkflowProcessor</c>.
/// </summary>
public class MWorkflowProcessor : X_AD_WorkflowProcessor, AdempiereProcessor
{
    /// <summary>The active workflow processors.</summary>
    public static MWorkflowProcessor[] GetActive(IDictionary<string, object?> ctx)
    {
        var list = new Query(ctx, Table_Name, null, null)
            .SetOnlyActiveRecords(true)
            .List<MWorkflowProcessor>();
        return [.. list];
    }

    /// <summary>Loads a workflow processor by ID.</summary>
    public MWorkflowProcessor(IDictionary<string, object?> ctx, int adWorkflowProcessorId, string? trxName = null)
        : base(ctx, adWorkflowProcessorId, trxName)
    {
    }

    /// <summary>Creates a workflow processor from the current reader row.</summary>
    public MWorkflowProcessor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The server id of the processor.</summary>
    public string GetServerID() => "WorkflowProcessor" + GetID();

    /// <summary>The next-run date, optionally re-read from the database.</summary>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }

        return DateNextRun;
    }

    /// <summary>The processor log entries.</summary>
    public AdempiereProcessorLog[]? GetLogs()
    {
        var list = new Query(GetCtx(), MWorkflowProcessorLog.Table_Name, "AD_WorkflowProcessor_ID=?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_WorkflowProcessor_ID")))
            .SetOrderBy("Created DESC")
            .List<MWorkflowProcessorLog>();
        return [.. list.Cast<AdempiereProcessorLog>()];
    }

    /// <summary>Deletes old log entries.</summary>
    public int DeleteLog()
    {
        var keepLogDays = Get_ValueAsInt(GetColumnIndex("KeepLogDays"));
        if (keepLogDays < 1)
        {
            return 0;
        }

        var sql = "DELETE FROM AD_WorkflowProcessorLog "
                  + "WHERE AD_WorkflowProcessor_ID=" + Get_ValueAsInt(GetColumnIndex("AD_WorkflowProcessor_ID"))
                  + " AND (Created+" + keepLogDays + ") < CURRENT_TIMESTAMP";
        return DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
    }

    /// <inheritdoc />
    public string? GetName() => Name;

    /// <inheritdoc />
    public string? GetDescription() => Description;

    /// <inheritdoc />
    public string? GetFrequencyType() => FrequencyType;

    /// <inheritdoc />
    public int GetFrequency() => Frequency;

    /// <inheritdoc />
    public void SetDateNextRun(DateTime? dateNextRun) => DateNextRun = dateNextRun;

    /// <inheritdoc />
    public DateTime? GetDateLastRun() => DateLastRun;

    /// <inheritdoc />
    public void SetDateLastRun(DateTime? dateLastRun) => DateLastRun = dateLastRun;
}
