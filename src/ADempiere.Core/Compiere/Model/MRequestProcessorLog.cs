using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestProcessorLog.
/// Port of <c>org.compiere.model.MRequestProcessorLog</c>.
/// </summary>
public class MRequestProcessorLog : X_R_RequestProcessorLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestProcessorLog(IDictionary<string, object?> ctx, int mRequestProcessorLogId, string? trxName = null)
        : base(ctx, mRequestProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    /// <summary>Creates the log entry of a processor run (Java <c>MRequestProcessorLog(MRequestProcessor, String, String)</c>).</summary>
    /// <param name="parent">the processor.</param>
    /// <param name="summary">the summary.</param>
    /// <param name="trxName">the transaction.</param>
    public MRequestProcessorLog(MRequestProcessor parent, string? summary, string? trxName)
        : base(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("R_RequestProcessor_ID", parent.R_RequestProcessor_ID);
        Summary = summary;
    }

    public MRequestProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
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