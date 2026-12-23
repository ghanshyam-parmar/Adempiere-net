using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_Product_Group</c>.
/// Port of <c>org.compiere.model.MProductGroup</c>.
/// </summary>
public class MProductGroup : X_M_Product_Group
{
    /// <summary>Loads the record by ID.</summary>
    public MProductGroup(IDictionary<string, object?> ctx, int mProductGroupId, string? trxName = null)
        : base(ctx, mProductGroupId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProductGroup(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}