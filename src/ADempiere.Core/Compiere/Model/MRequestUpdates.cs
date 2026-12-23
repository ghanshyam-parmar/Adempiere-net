using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestUpdates.
/// Port of <c>org.compiere.model.MRequestUpdates</c>.
/// </summary>
public class MRequestUpdates : X_R_RequestUpdates
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestUpdates(IDictionary<string, object?> ctx, int mRequestUpdatesId, string? trxName = null)
        : base(ctx, mRequestUpdatesId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestUpdates(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}