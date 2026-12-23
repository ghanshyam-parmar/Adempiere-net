using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model for AlertProcessorLog.
/// Port of <c>org.compiere.model.MAlertProcessorLog</c>.
/// </summary>
public class MAlertProcessorLog  : X_AD_AlertProcessorLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MAlertProcessorLog(IDictionary<string, object?> ctx, int mAlertProcessorLogId, string? trxName = null)
        : base(ctx, mAlertProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    /// <summary>Creates the log entry of a processor run (Java <c>MAlertProcessorLog(MAlertProcessor, String, String)</c>).</summary>
    /// <param name="parent">the processor.</param>
    /// <param name="summary">the summary.</param>
    /// <param name="trxName">the transaction.</param>
    public MAlertProcessorLog(MAlertProcessor parent, string? summary, string? trxName)
        : base(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_AlertProcessor_ID", parent.AD_AlertProcessor_ID);
        Summary = summary;
    }

    public MAlertProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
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