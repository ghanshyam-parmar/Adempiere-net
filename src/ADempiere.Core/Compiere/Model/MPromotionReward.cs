using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_PromotionReward</c>.
/// Port of <c>org.compiere.model.MPromotionReward</c>.
/// </summary>
public class MPromotionReward : X_M_PromotionReward
{
    /// <summary>Loads the record by ID.</summary>
    public MPromotionReward(IDictionary<string, object?> ctx, int mPromotionRewardId, string? trxName = null)
        : base(ctx, mPromotionRewardId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPromotionReward(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}