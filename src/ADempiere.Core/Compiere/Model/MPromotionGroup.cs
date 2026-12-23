using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_PromotionGroup</c>.
/// Port of <c>org.compiere.model.MPromotionGroup</c>.
/// </summary>
public class MPromotionGroup : X_M_PromotionGroup
{
    /// <summary>Loads the record by ID.</summary>
    public MPromotionGroup(IDictionary<string, object?> ctx, int mPromotionGroupId, string? trxName = null)
        : base(ctx, mPromotionGroupId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPromotionGroup(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}