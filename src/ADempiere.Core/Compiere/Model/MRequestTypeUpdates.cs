using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestTypeUpdates.
/// Port of <c>org.compiere.model.MRequestTypeUpdates</c>.
/// </summary>
public class MRequestTypeUpdates : X_R_RequestTypeUpdates
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestTypeUpdates(IDictionary<string, object?> ctx, int mRequestTypeUpdatesId, string? trxName = null)
        : base(ctx, mRequestTypeUpdatesId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestTypeUpdates(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}