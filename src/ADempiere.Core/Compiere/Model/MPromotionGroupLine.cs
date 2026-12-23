using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_PromotionGroupLine</c>.
/// Port of <c>org.compiere.model.MPromotionGroupLine</c>.
/// </summary>
public class MPromotionGroupLine : X_M_PromotionGroupLine
{
    /// <summary>Loads the record by ID.</summary>
    public MPromotionGroupLine(IDictionary<string, object?> ctx, int mPromotionGroupLineId, string? trxName = null)
        : base(ctx, mPromotionGroupLineId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPromotionGroupLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}