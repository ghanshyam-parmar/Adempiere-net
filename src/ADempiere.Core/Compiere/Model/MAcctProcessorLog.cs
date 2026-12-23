using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model for AcctProcessorLog.
/// Port of <c>org.compiere.model.MAcctProcessorLog</c>.
/// </summary>
public class MAcctProcessorLog : X_C_AcctProcessorLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MAcctProcessorLog(IDictionary<string, object?> ctx, int mAcctProcessorLogId, string? trxName = null)
        : base(ctx, mAcctProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    /// <summary>Creates the log entry of a processor run (Java <c>MAcctProcessorLog(MAcctProcessor, String, String)</c>).</summary>
    /// <param name="parent">the processor.</param>
    /// <param name="summary">the summary.</param>
    /// <param name="trxName">the transaction.</param>
    public MAcctProcessorLog(MAcctProcessor parent, string? summary, string? trxName)
        : base(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("C_AcctProcessor_ID", parent.C_AcctProcessor_ID);
        Summary = summary;
    }

    public MAcctProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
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