using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model for SchedulerLog.
/// Port of <c>org.compiere.model.MSchedulerLog</c>.
/// </summary>
public class MSchedulerLog  : X_AD_SchedulerLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MSchedulerLog(IDictionary<string, object?> ctx, int mSchedulerLogId, string? trxName = null)
        : base(ctx, mSchedulerLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    /// <summary>Creates the log entry of a scheduler run (Java <c>MSchedulerLog(MScheduler, String, String)</c>).</summary>
    /// <param name="parent">the scheduler.</param>
    /// <param name="summary">the summary.</param>
    /// <param name="trxName">the transaction.</param>
    public MSchedulerLog(MScheduler parent, string? summary, string? trxName)
        : base(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_Scheduler_ID", parent.AD_Scheduler_ID);
        Summary = summary;
    }

    public MSchedulerLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    DateTime? AdempiereProcessorLog.GetCreated() => Created;

    string? AdempiereProcessorLog.GetSummary() => Summary;

    string? AdempiereProcessorLog.GetDescription() => Description;

    bool AdempiereProcessorLog.IsError() => IsError == "Y";

    string? AdempiereProcessorLog.GetReference() => Reference;

    string? AdempiereProcessorLog.GetTextMsg() => TextMsg;
}