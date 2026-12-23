using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for SchedulerRecipient.
/// Port of <c>org.compiere.model.MSchedulerRecipient</c>.
/// </summary>
public class MSchedulerRecipient : X_AD_SchedulerRecipient
{
    /// <summary>Loads the record by ID.</summary>
    public MSchedulerRecipient(IDictionary<string, object?> ctx, int mSchedulerRecipientId, string? trxName = null)
        : base(ctx, mSchedulerRecipientId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MSchedulerRecipient(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}