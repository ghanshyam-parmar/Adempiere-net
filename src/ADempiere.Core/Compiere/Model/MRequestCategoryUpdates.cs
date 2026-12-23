using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestCategoryUpdates.
/// Port of <c>org.compiere.model.MRequestCategoryUpdates</c>.
/// </summary>
public class MRequestCategoryUpdates : X_R_CategoryUpdates
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestCategoryUpdates(IDictionary<string, object?> ctx, int mRequestCategoryUpdatesId, string? trxName = null)
        : base(ctx, mRequestCategoryUpdatesId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestCategoryUpdates(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}