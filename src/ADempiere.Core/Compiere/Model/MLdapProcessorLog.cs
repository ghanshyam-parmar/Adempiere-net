using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model for LdapProcessorLog.
/// Port of <c>org.compiere.model.MLdapProcessorLog</c>.
/// </summary>
public class MLdapProcessorLog  : X_AD_LdapProcessorLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MLdapProcessorLog(IDictionary<string, object?> ctx, int mLdapProcessorLogId, string? trxName = null)
        : base(ctx, mLdapProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MLdapProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates the log row of a processor run (Java <c>MLdapProcessorLog(MLdapProcessor, String, String)</c>).</summary>
    /// <param name="parent">the AD_LdapProcessor row.</param>
    /// <param name="summary">the summary text.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    public MLdapProcessorLog(MLdapProcessor parent, string? summary, string? trxName)
        : base(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_LdapProcessor_ID", parent.AD_LdapProcessor_ID);
        Summary = summary;
    }

    DateTime? AdempiereProcessorLog.GetCreated() => Created;

    string? AdempiereProcessorLog.GetSummary() => Summary;

    string? AdempiereProcessorLog.GetDescription() => Description;

    bool AdempiereProcessorLog.IsError() => IsError == "Y";

    string? AdempiereProcessorLog.GetReference() => Reference;

    string? AdempiereProcessorLog.GetTextMsg() => TextMsg;
}