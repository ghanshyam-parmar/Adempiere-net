using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_WorkflowProcessorLog</c>.
/// Port of <c>org.compiere.model.MWorkflowProcessorLog</c>.
/// </summary>
public class MWorkflowProcessorLog : X_AD_WorkflowProcessorLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MWorkflowProcessorLog(IDictionary<string, object?> ctx, int mWorkflowProcessorLogId, string? trxName = null)
        : base(ctx, mWorkflowProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    /// <summary>Creates the log entry of a processor run (Java <c>MWorkflowProcessorLog(MWorkflowProcessor, String, String)</c>).</summary>
    /// <param name="parent">the processor.</param>
    /// <param name="summary">the summary.</param>
    /// <param name="trxName">the transaction.</param>
    public MWorkflowProcessorLog(MWorkflowProcessor parent, string? summary, string? trxName)
        : base(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_WorkflowProcessor_ID", parent.AD_WorkflowProcessor_ID);
        Summary = summary;
    }

    public MWorkflowProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public DateTime? GetCreated() => Get_ValueAsDateTime(GetColumnIndex("Created"));

    /// <inheritdoc />
    public string? GetSummary() => Summary;

    /// <inheritdoc />
    public string? GetDescription() => Description;

    /// <inheritdoc />
    bool AdempiereProcessorLog.IsError() => Get_ValueAsString(GetColumnIndex("IsError")) == "Y";

    /// <inheritdoc />
    public string? GetReference() => Reference;

    /// <inheritdoc />
    public string? GetTextMsg() => TextMsg;
}