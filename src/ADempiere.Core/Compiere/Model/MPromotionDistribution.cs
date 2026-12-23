using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_PromotionDistribution</c>.
/// Port of <c>org.compiere.model.MPromotionDistribution</c>.
/// </summary>
public class MPromotionDistribution : X_M_PromotionDistribution
{
    /// <summary>Loads the record by ID.</summary>
    public MPromotionDistribution(IDictionary<string, object?> ctx, int mPromotionDistributionId, string? trxName = null)
        : base(ctx, mPromotionDistributionId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPromotionDistribution(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}