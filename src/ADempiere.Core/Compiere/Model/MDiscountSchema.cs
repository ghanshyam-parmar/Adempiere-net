using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Discount schema (price breaks and price-list lines).
/// Port of <c>org.compiere.model.MDiscountSchema</c>.
/// </summary>
public class MDiscountSchema : X_M_DiscountSchema
{
    /// <summary>Discount type: flat percent.</summary>
    public const string DISCOUNTTYPE_FlatPercent = "F";

    /// <summary>Discount type: formula.</summary>
    public const string DISCOUNTTYPE_Formula = "S";

    /// <summary>Discount type: breaks.</summary>
    public const string DISCOUNTTYPE_Breaks = "B";

    /// <summary>Discount type: price list.</summary>
    public const string DISCOUNTTYPE_Pricelist = "P";

    /// <summary>Cumulative level: line.</summary>
    public const string CUMULATIVELEVEL_Line = "L";
    private static readonly CCache<int, MDiscountSchema> s_cache = new("M_DiscountSchema", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDiscountSchema));

    private List<MDiscountSchemaBreak>? breaks;
    private List<MDiscountSchemaLine>? lines;

    /// <summary>Returns the cached schema, loading it when needed.</summary>
    public static MDiscountSchema Get(IDictionary<string, object?> ctx, int mDiscountSchemaId)
    {
        var cached = s_cache.Get(mDiscountSchemaId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MDiscountSchema(ctx, mDiscountSchemaId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(mDiscountSchemaId, retValue);
        }

        return retValue;
    }

    /// <summary>Creates a discount schema from the current reader row.</summary>
    public MDiscountSchema(IDictionary<string, object?> ctx, int mDiscountSchemaId, string? trxName = null)
        : base(ctx, mDiscountSchemaId, trxName)
    {
        if (mDiscountSchemaId == 0)
        {
            DiscountType = DISCOUNTTYPE_FlatPercent;
            FlatDiscount = 0m;
            IsBPartnerFlatDiscount = "N";
            IsQuantityBased = "Y";
            CumulativeLevel = CUMULATIVELEVEL_Line;
        }
    }

    /// <summary>Creates a discount schema from the current reader row.</summary>
    public MDiscountSchema(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The breaks of the schema, ordered by sequence.</summary>
    public List<MDiscountSchemaBreak> GetBreaksAsList(bool reload)
    {
        if (breaks is not null && !reload)
        {
            return breaks;
        }

        breaks = new Query(GetCtx(), I_M_DiscountSchemaBreak.Table_Name,
                I_M_DiscountSchemaBreak.COLUMNNAME_M_DiscountSchema_ID + " = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("M_DiscountSchema_ID")))
            .SetOrderBy(I_M_DiscountSchemaBreak.COLUMNNAME_SeqNo)
            .List<MDiscountSchemaBreak>();

        return breaks;
    }

    /// <summary>The price lines of the schema, ordered by sequence.</summary>
    public List<MDiscountSchemaLine> GetLinesAsList(bool reload)
    {
        if (lines is not null && !reload)
        {
            return lines;
        }

        lines = new Query(GetCtx(), I_M_DiscountSchemaLine.Table_Name,
                I_M_DiscountSchemaLine.COLUMNNAME_M_DiscountSchema_ID + " = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("M_DiscountSchema_ID")))
            .SetOrderBy(I_M_DiscountSchemaLine.COLUMNNAME_SeqNo)
            .List<MDiscountSchemaLine>();

        return lines;
    }

    /// <summary>The breaks as an array.</summary>
    public MDiscountSchemaBreak[] GetBreaks(bool reload) => [.. GetBreaksAsList(reload)];

    /// <summary>The lines as an array.</summary>
    public MDiscountSchemaLine[] GetLines(bool reload) => [.. GetLinesAsList(reload)];

    /// <summary>Applies the schema to a price.</summary>
    public decimal? CalculatePrice(decimal? qty, decimal? price, int mProductId, int mProductCategoryId,
        decimal? bPartnerFlatDiscount)
    {
        Log.Fine("Price=" + price + ",Qty=" + qty
                 + ",M_Product_ID=" + mProductId
                 + ",M_Product_Category_ID=" + mProductCategoryId
                 + ",BPartnerFlatDiscount=" + bPartnerFlatDiscount);

        if (price is null || price.Value == 0m)
        {
            return price;
        }

        var discount = CalculateDiscount(qty, price, mProductId, mProductCategoryId, bPartnerFlatDiscount);
        Log.Fine("Discount=" + discount);

        // Nothing to calculate.
        if (discount is null || discount.Value == 0m)
        {
            return price;
        }

        var multiplier = (100m - discount.Value) / 100m;
        var newPrice = price.Value * multiplier;
        Log.Fine("=>" + newPrice);
        return newPrice;
    }

    /// <summary>Calculates the discount rate for a quantity/amount.</summary>
    public decimal? CalculateDiscount(decimal? quantity, decimal? price, int productId, int productCategoryId,
        decimal? bPartnerFlatDiscount)
    {
        bPartnerFlatDiscount ??= 0m;

        if (DiscountType == DISCOUNTTYPE_FlatPercent)
        {
            return IsBPartnerFlatDiscount == "Y" ? bPartnerFlatDiscount : FlatDiscount;
        }

        // Not supported.
        if (DiscountType is DISCOUNTTYPE_Formula or DISCOUNTTYPE_Pricelist)
        {
            Log.Info("Not supported (yet) DiscountType=" + DiscountType);
            return 0m;
        }

        // Price breaks.
        var breakList = GetBreaksAsList(true);
        var amount = (price ?? 0m) * (quantity ?? 0m);
        var basis = IsQuantityBased == "Y" ? quantity ?? 0m : amount;

        // First for product.
        var found = breakList
            .Where(b => b.IsActive == "Y" && b.Get_ValueAsInt(b.GetColumnIndex("M_Product_ID")) > 0)
            .Where(b => b.Applies(basis, productId, productCategoryId))
            .OrderBy(b => b.SeqNo)
            .FirstOrDefault();

        // For category.
        found ??= breakList
            .Where(b => b.IsActive == "Y" && b.Get_ValueAsInt(b.GetColumnIndex("M_Product_Category_ID")) > 0)
            .Where(b => b.Applies(basis, productId, productCategoryId))
            .OrderBy(b => b.SeqNo)
            .FirstOrDefault();

        // For any.
        found ??= breakList
            .Where(b => b.IsActive == "Y"
                        && b.Get_ValueAsInt(b.GetColumnIndex("M_Product_Category_ID")) == 0
                        && b.Get_ValueAsInt(b.GetColumnIndex("M_Product_ID")) == 0)
            .Where(b => b.Applies(basis, productId, productCategoryId))
            .OrderBy(b => b.SeqNo)
            .FirstOrDefault();

        // If there is any match.
        if (found is not null)
        {
            var discount = found.IsBPartnerFlatDiscount == "Y" ? bPartnerFlatDiscount : found.BreakDiscount;
            Log.Fine("Discount=>" + discount);
            return discount;
        }

        return 0m;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsDateTime(GetColumnIndex("ValidFrom")) is null)
        {
            Set_ValueNoCheck("ValidFrom", TimeUtil.GetDay((DateTime?)null));
        }

        return true;
    }

    /// <summary>Renumbers lines and breaks by tens, returning the number updated.</summary>
    public int ReSeq()
    {
        var count = 0;

        // Lines.
        var lineList = GetLines(true);
        for (var i = 0; i < lineList.Length; i++)
        {
            var line = (i + 1) * 10;
            if (line != lineList[i].SeqNo)
            {
                lineList[i].SeqNo = line;
                if (lineList[i].Save())
                {
                    count++;
                }
            }
        }

        lines = null;

        // Breaks.
        var breakList = GetBreaks(true);
        for (var i = 0; i < breakList.Length; i++)
        {
            var line = (i + 1) * 10;
            if (line != breakList[i].SeqNo)
            {
                breakList[i].SeqNo = line;
                if (breakList[i].Save())
                {
                    count++;
                }
            }
        }

        breaks = null;
        return count;
    }
}
