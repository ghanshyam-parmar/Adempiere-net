using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_PromotionPreCondition</c>.
/// Port of <c>org.compiere.model.MPromotionPreCondition</c>.
/// </summary>
public class MPromotionPreCondition : X_M_PromotionPreCondition
{
    /// <summary>Loads the record by ID.</summary>
    public MPromotionPreCondition(IDictionary<string, object?> ctx, int mPromotionPreConditionId, string? trxName = null)
        : base(ctx, mPromotionPreConditionId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPromotionPreCondition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}