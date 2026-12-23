using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for KCategory.
/// Port of <c>org.compiere.model.MKCategory</c>.
/// </summary>
public class MKCategory : X_K_Category
{
    /// <summary>Loads the record by ID.</summary>
    public MKCategory(IDictionary<string, object?> ctx, int mKCategoryId, string? trxName = null)
        : base(ctx, mKCategoryId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MKCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}