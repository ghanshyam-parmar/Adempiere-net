using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestGroupUpdates.
/// Port of <c>org.compiere.model.MRequestGroupUpdates</c>.
/// </summary>
public class MRequestGroupUpdates : X_R_GroupUpdates
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestGroupUpdates(IDictionary<string, object?> ctx, int mRequestGroupUpdatesId, string? trxName = null)
        : base(ctx, mRequestGroupUpdatesId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestGroupUpdates(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}