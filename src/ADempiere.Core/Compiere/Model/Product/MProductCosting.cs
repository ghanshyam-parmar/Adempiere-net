using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Product costing record (per product and accounting schema).
/// Port of <c>org.compiere.model.MProductCosting</c>.
/// </summary>
public class MProductCosting : X_M_Product_Costing
{
    /// <summary>The costing records of a product.</summary>
    public static MProductCosting[] GetOfProduct(IDictionary<string, object?> ctx, int mProductId, string? trxName)
    {
        const string WhereClause = "M_Product_ID=?";
        var costs = new Query(ctx, I_M_Product_Costing.Table_Name, WhereClause, trxName)
            .SetParameters(mProductId)
            .List<MProductCosting>();
        return [.. costs];
    }

    /// <summary>The costing of a product and schema, or <see langword="null"/>.</summary>
    public static MProductCosting? Get(IDictionary<string, object?> ctx, int mProductId, int cAcctSchemaId,
        string? trxName)
    {
        const string WhereClause = "M_Product_ID=? AND C_AcctSchema_ID=?";
        return new Query(ctx, I_M_Product_Costing.Table_Name, WhereClause, trxName)
            .SetParameters(mProductId, cAcctSchemaId)
            .First<MProductCosting>();
    }

    /// <summary>Loads the multi-key record with Java's zero defaults.</summary>
    public MProductCosting(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, ignored, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }

        Set_ValueNoCheck("CostAverage", 0m);
        Set_ValueNoCheck("CostAverageCumAmt", 0m);
        Set_ValueNoCheck("CostAverageCumQty", 0m);
        Set_ValueNoCheck("CostStandard", 0m);
        Set_ValueNoCheck("CostStandardCumAmt", 0m);
        Set_ValueNoCheck("CostStandardCumQty", 0m);
        Set_ValueNoCheck("CostStandardPOAmt", 0m);
        Set_ValueNoCheck("CostStandardPOQty", 0m);
        Set_ValueNoCheck("CurrentCostPrice", 0m);
        Set_ValueNoCheck("FutureCostPrice", 0m);
        Set_ValueNoCheck("PriceLastInv", 0m);
        Set_ValueNoCheck("PriceLastPO", 0m);
        Set_ValueNoCheck("TotalInvAmt", 0m);
        Set_ValueNoCheck("TotalInvQty", 0m);
    }

    /// <summary>Creates the costing for a product and schema.</summary>
    public MProductCosting(MProduct product, int cAcctSchemaId)
        : this(product.GetCtx(), 0, product.Get_TrxName())
    {
        SetClientOrg(product);
        Set_ValueNoCheck("M_Product_ID", product.Get_ValueAsInt(product.GetColumnIndex("M_Product_ID")));
        Set_ValueNoCheck("C_AcctSchema_ID", cAcctSchemaId);
    }

    /// <summary>Creates the costing from the current reader row.</summary>
    public MProductCosting(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
