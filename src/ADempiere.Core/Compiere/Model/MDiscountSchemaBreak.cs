using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Discount schema break (threshold with a discount or fixed price).
/// Port of <c>org.compiere.model.MDiscountSchemaBreak</c>.
/// </summary>
public class MDiscountSchemaBreak : X_M_DiscountSchemaBreak
{
    /// <summary>Loads a discount schema break by ID.</summary>
    public MDiscountSchemaBreak(IDictionary<string, object?> ctx, int mDiscountSchemaBreakId, string? trxName = null)
        : base(ctx, mDiscountSchemaBreakId, trxName)
    {
    }

    /// <summary>Creates a break from the current reader row.</summary>
    public MDiscountSchemaBreak(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Whether the break applies to the value/product/category.</summary>
    public bool Applies(decimal? value, int productId, int productCategoryId)
    {
        if (IsActive != "Y")
        {
            return false;
        }

        // Below break value.
        if ((value ?? 0m) < (BreakValue ?? 0m))
        {
            return false;
        }

        // No product/category.
        if (Get_ValueAsInt(GetColumnIndex("M_Product_ID")) == 0
            && Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")) == 0)
        {
            return true;
        }

        // Product.
        if (Get_ValueAsInt(GetColumnIndex("M_Product_ID")) == productId)
        {
            return true;
        }

        // Category.
        if (productCategoryId != 0
            && Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")) == productCategoryId)
        {
            return true;
        }

        // Look up category of product.
        return MProductCategory.IsCategory(Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")), productId);
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // If product and category are set, the product has priority.
        if (Get_ValueAsInt(GetColumnIndex("M_Product_ID")) > 0
            && Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")) > 0)
        {
            Set_ValueNoCheck("M_Product_Category_ID", 0);
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MDiscountSchemaBreak[");
        sb.Append(GetID()).Append("-Seq=").Append(Get_ValueAsInt(GetColumnIndex("SeqNo")));
        if (Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")) != 0)
        {
            sb.Append(",M_Product_Category_ID=").Append(Get_ValueAsInt(GetColumnIndex("M_Product_Category_ID")));
        }

        if (Get_ValueAsInt(GetColumnIndex("M_Product_ID")) != 0)
        {
            sb.Append(",M_Product_ID=").Append(Get_ValueAsInt(GetColumnIndex("M_Product_ID")));
        }

        sb.Append(",Break=").Append(BreakValue);
        if (IsBPartnerFlatDiscount == "Y")
        {
            sb.Append(",FlatDiscount");
        }
        else
        {
            sb.Append(",Discount=").Append(BreakDiscount);
        }

        sb.Append(']');
        return sb.ToString();
    }
}
