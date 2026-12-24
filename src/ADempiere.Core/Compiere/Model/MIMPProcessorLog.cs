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

    /// <summary>Creates the log row of a processor run (Java <c>MIMPProcessorLog(MIMPProcessor, String, String)</c>).</summary>
    /// <param name="parent">the IMP_Processor row.</param>
    /// <param name="summary">the summary text.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    public MIMPProcessorLog(MIMPProcessor parent, string? summary, string? trxName)
        : base(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("IMP_Processor_ID", parent.IMP_Processor_ID);
        Summary = summary;
    }

    DateTime? AdempiereProcessorLog.GetCreated() => Created;

    string? AdempiereProcessorLog.GetSummary() => Summary;

    string? AdempiereProcessorLog.GetDescription() => Description;

    bool AdempiereProcessorLog.IsError() => IsError == "Y";

    string? AdempiereProcessorLog.GetReference() => Reference;

    string? AdempiereProcessorLog.GetTextMsg() => TextMsg;
}