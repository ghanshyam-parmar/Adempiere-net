using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_Promotion</c>.
/// Port of <c>org.compiere.model.MPromotion</c>.
/// </summary>
public class MPromotion : X_M_Promotion
{
    /// <summary>Loads the record by ID.</summary>
    public MPromotion(IDictionary<string, object?> ctx, int mPromotionId, string? trxName = null)
        : base(ctx, mPromotionId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPromotion(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}