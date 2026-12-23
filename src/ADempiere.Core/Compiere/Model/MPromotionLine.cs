using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_PromotionLine</c>.
/// Port of <c>org.compiere.model.MPromotionLine</c>.
/// </summary>
public class MPromotionLine : X_M_PromotionLine
{
    /// <summary>Loads the record by ID.</summary>
    public MPromotionLine(IDictionary<string, object?> ctx, int mPromotionLineId, string? trxName = null)
        : base(ctx, mPromotionLineId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPromotionLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}