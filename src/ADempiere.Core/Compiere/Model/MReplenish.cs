using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Replenishment rule of a product.
/// Port of <c>org.compiere.model.MReplenish</c>.
/// </summary>
public class MReplenish : X_M_Replenish
{
    /// <summary>Loads a replenishment rule by ID.</summary>
    public MReplenish(IDictionary<string, object?> ctx, int mReplenishId, string? trxName = null)
        : base(ctx, mReplenishId, trxName)
    {
    }

    /// <summary>Creates a replenishment rule from the current reader row.</summary>
    public MReplenish(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The replenishment rules of a product for the current organization (or all orgs).</summary>
    public static List<MReplenish> GetForProduct(IDictionary<string, object?> ctx, int mProductId, string? trxName)
    {
        const string WhereClause = "M_Product_ID=? AND AD_Org_ID IN (0, ?) ";
        return new Query(ctx, I_M_Replenish.Table_Name, WhereClause, trxName)
            .SetParameters(mProductId, Env.GetAD_Org_ID(ctx))
            .SetClient_ID()
            .SetOrderBy("AD_Org_ID")
            .SetOnlyActiveRecords(true)
            .List<MReplenish>();
    }
}
