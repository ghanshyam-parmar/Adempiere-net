using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_C_ProjectCategory</c>.
/// Port of <c>org.compiere.model.MProjectCategory</c>.
/// </summary>
public class MProjectCategory : X_C_ProjectCategory
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectCategory(IDictionary<string, object?> ctx, int mProjectCategoryId, string? trxName = null)
        : base(ctx, mProjectCategoryId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}