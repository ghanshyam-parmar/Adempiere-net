using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model for IMPProcessorLog.
/// Port of <c>org.compiere.model.MIMPProcessorLog</c>.
/// </summary>
public class MIMPProcessorLog : X_IMP_ProcessorLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MIMPProcessorLog(IDictionary<string, object?> ctx, int mIMPProcessorLogId, string? trxName = null)
        : base(ctx, mIMPProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MIMPProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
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