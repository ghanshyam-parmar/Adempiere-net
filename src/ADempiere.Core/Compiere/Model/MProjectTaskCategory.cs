using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_C_ProjectTaskCategory</c>.
/// Port of <c>org.compiere.model.MProjectTaskCategory</c>.
/// </summary>
public class MProjectTaskCategory : X_C_ProjectTaskCategory
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectTaskCategory(IDictionary<string, object?> ctx, int mProjectTaskCategoryId, string? trxName = null)
        : base(ctx, mProjectTaskCategoryId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectTaskCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}