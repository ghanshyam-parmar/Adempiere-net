using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Bill-of-material line of a product.
/// Port of <c>org.compiere.model.MProductBOM</c>.
/// </summary>
public class MProductBOM : X_M_Product_BOM
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MProductBOM));

    private MProduct? m_product;

    /// <summary>The BOM lines of a product, ordered by line.</summary>
    public static MProductBOM[] GetBOMLines(MProduct product)
        => GetBOMLines(product.GetCtx(), product.Get_ValueAsInt(product.GetColumnIndex("M_Product_ID")),
            product.Get_TrxName());

    /// <summary>The BOM lines of a product, ordered by line.</summary>
    public static MProductBOM[] GetBOMLines(IDictionary<string, object?> ctx, int mProductId, string? trxName)
    {
        // FR: [ 2214883 ] Remove SQL code and replace for Query - red1
        const string WhereClause = "M_Product_ID=?";
        var list = new Query(ctx, I_M_Product_BOM.Table_Name, WhereClause, trxName)
            .SetParameters(mProductId)
            .SetOrderBy("Line")
            .List<MProductBOM>();

        return [.. list];
    }

    /// <summary>Loads a BOM line by ID.</summary>
    public MProductBOM(IDictionary<string, object?> ctx, int mProductBomId, string? trxName = null)
        : base(ctx, mProductBomId, trxName)
    {
        if (mProductBomId == 0)
        {
            BOMQty = 0m; // 1
        }
    }

    /// <summary>Creates a BOM line from the current reader row.</summary>
    public MProductBOM(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The component product, or <see langword="null"/>.</summary>
    public MProduct? GetProduct()
    {
        if (m_product is null && Get_ValueAsInt(GetColumnIndex("M_ProductBOM_ID")) != 0)
        {
            m_product = MProduct.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_ProductBOM_ID")));
        }

        return m_product;
    }

    /// <summary>Sets the component product id and resets the cached product.</summary>
    public void SetM_ProductBOM_ID(int mProductBomId)
    {
        Set_ValueNoCheck("M_ProductBOM_ID", mProductBomId);
        m_product = null;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MProductBOM[");
        sb.Append(GetID()).Append(",Line=").Append(Get_ValueAsInt(GetColumnIndex("Line")))
            .Append(",Type=").Append(BOMType).Append(",Qty=").Append(BOMQty);
        if (m_product is null)
        {
            sb.Append(",M_Product_ID=").Append(Get_ValueAsInt(GetColumnIndex("M_ProductBOM_ID")));
        }
        else
        {
            sb.Append(',').Append(m_product);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Product line was changed.
        if (newRecord || Is_ValueChanged("M_ProductBOM_ID"))
        {
            // Invalidate BOM.
            var product = new MProduct(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_ID")), Get_TrxName());
            if (Get_TrxName() is not null)
            {
                product.Load(Get_TrxName());
            }

            if (product.IsVerified == "Y")
            {
                product.SetIsVerified(false);
                product.Save(Get_TrxName());
            }
            // Invalidate products where BOM is used.
        }

        return success;
    }
}
