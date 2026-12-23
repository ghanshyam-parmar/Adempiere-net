using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_C_ProjectStatusCategory</c>.
/// Port of <c>org.compiere.model.MProjectStatusCategory</c>.
/// </summary>
public class MProjectStatusCategory : X_C_ProjectStatusCategory
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectStatusCategory(IDictionary<string, object?> ctx, int mProjectStatusCategoryId, string? trxName = null)
        : base(ctx, mProjectStatusCategoryId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectStatusCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}