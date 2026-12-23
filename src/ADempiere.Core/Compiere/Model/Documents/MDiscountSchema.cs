using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Discount schema: flat discount, price breaks and price-list lines.
/// Port of <c>org.compiere.model.MDiscountSchema</c> (330 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.Optional</c> → a nullable reference; Java's
/// <c>stream().filter(...).sorted(Comparator.comparing(...)).findFirst()</c> → the equivalent LINQ
/// <c>Where</c>/<c>OrderBy</c>/<c>FirstOrDefault</c>; <c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the port has no
/// <c>Env.ZERO</c>); <c>BigDecimal.signum() == 0</c> → <c>== 0m</c>; <c>MathContext.DECIMAL128</c> division → plain
/// <see cref="decimal"/> division (the C# decimal has no 34-digit context, so the quotient is rounded to the decimal
/// range); <c>BigDecimal.doubleValue()</c> in the log argument → the <see cref="decimal"/>? value;
/// <c>BigDecimal.multiply</c> on possibly-null operands → <c>?? 0m</c> operands.</para>
/// <para>The discount-schema break type is not part of this staging folder; the already-ported
/// <c>Compiere.Model.MDiscountSchemaBreak</c> is used, and its <c>Applies(decimal?, int, int)</c> is exactly Java's
/// <c>MDSBreak.applies(BigDecimal, int, int)</c>.</para>
/// <para>Java's <c>PO.set_TrxName(PO[], String)</c> helper is not ported, so <see cref="GetBreaks"/> and
/// <see cref="GetLines"/> set the transaction name of each element in a loop (the same assignment the Java helper
/// makes).</para>
/// <para>Gaps: Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule). The <c>DISCOUNTTYPE_*</c> and <c>CUMULATIVELEVEL_Line</c> reference-list
/// constants are declared here with the Java values because the generator does not emit reference-list constants for
/// <c>X_M_DiscountSchema</c>; only the constants the Java class actually uses are declared.</para>
/// </remarks>
public class MDiscountSchema : X_M_DiscountSchema
{
    /// <summary>Discount type: flat percent.</summary>
    public const string DISCOUNTTYPE_FlatPercent = "F";

    /// <summary>Discount type: formula.</summary>
    public const string DISCOUNTTYPE_Formula = "S";

    /// <summary>Discount type: price list.</summary>
    public const string DISCOUNTTYPE_Pricelist = "P";

    /// <summary>Cumulative level: line.</summary>
    public const string CUMULATIVELEVEL_Line = "L";

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MDiscountSchema> s_cache = new("M_DiscountSchema", 20);

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDiscountSchema));

    /// <summary>Breaks.</summary>
    private List<MDiscountSchemaBreak>? breaks;

    /// <summary>Lines.</summary>
    private List<MDiscountSchemaLine>? lines;

    /// <summary>
    /// Gets the discount schema from the cache, loading it when needed.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mDiscountSchemaId">Discount schema.</param>
    /// <returns>The discount schema.</returns>
    public static MDiscountSchema Get(IDictionary<string, object?> ctx, int mDiscountSchemaId)
    {
        var retValue = s_cache.Get(mDiscountSchemaId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MDiscountSchema(ctx, mDiscountSchemaId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(mDiscountSchemaId, retValue);
        }

        return retValue;
    } // get

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mDiscountSchemaId">Discount schema.</param>
    /// <param name="trxName">Transaction.</param>
    public MDiscountSchema(IDictionary<string, object?> ctx, int mDiscountSchemaId, string? trxName = null)
        : base(ctx, mDiscountSchemaId, trxName)
    {
        if (mDiscountSchemaId == 0)
        {
            // setName();
            DiscountType = DISCOUNTTYPE_FlatPercent;
            FlatDiscount = 0m;
            IsBPartnerFlatDiscount = "N";
            IsQuantityBased = "Y"; // Y
            CumulativeLevel = CUMULATIVELEVEL_Line;
            // ValidFrom (new Timestamp(System.currentTimeMillis()));
        }
    } // MDiscountSchema

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MDiscountSchema(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } // MDiscountSchema

    /// <summary>
    /// Gets the breaks as a list, ordered by sequence.
    /// </summary>
    /// <param name="reload">Whether to reload the list.</param>
    /// <returns>The breaks.</returns>
    public List<MDiscountSchemaBreak> GetBreaksAsList(bool reload)
    {
        if (breaks is not null && !reload)
        {
            return breaks;
        }

        // Get from Query
        breaks = new Query(GetCtx(), I_M_DiscountSchemaBreak.Table_Name,
                I_M_DiscountSchemaBreak.COLUMNNAME_M_DiscountSchema_ID + " = ?", Get_TrxName())
            .SetParameters(M_DiscountSchema_ID)
            .SetOrderBy(I_M_DiscountSchemaBreak.COLUMNNAME_SeqNo)
            .List<MDiscountSchemaBreak>();
        return breaks;
    }

    /// <summary>
    /// Gets the lines as a list, ordered by sequence.
    /// </summary>
    /// <param name="reload">Whether to reload the list.</param>
    /// <returns>The lines.</returns>
    public List<MDiscountSchemaLine> GetLinesAsList(bool reload)
    {
        if (lines is not null && !reload)
        {
            return lines;
        }

        // Get from Query
        lines = new Query(GetCtx(), I_M_DiscountSchemaLine.Table_Name,
                I_M_DiscountSchemaLine.COLUMNNAME_M_DiscountSchema_ID + " = ?", Get_TrxName())
            .SetParameters(M_DiscountSchema_ID)
            .SetOrderBy(I_M_DiscountSchemaLine.COLUMNNAME_SeqNo)
            .List<MDiscountSchemaLine>();
        return lines;
    }

    /// <summary>
    /// Gets the breaks as an array.
    /// </summary>
    /// <param name="reload">Whether to reload.</param>
    /// <returns>The breaks.</returns>
    public MDiscountSchemaBreak[] GetBreaks(bool reload)
    {
        var breakList = GetBreaksAsList(reload);
        var breaksAsArray = new MDiscountSchemaBreak[breakList.Count];
        breakList.CopyTo(breaksAsArray);
        foreach (var breakRecord in breaksAsArray)
        {
            breakRecord.Set_TrxName(Get_TrxName());
        }

        return breaksAsArray;
    } // getBreaks

    /// <summary>
    /// Gets the lines as an array.
    /// </summary>
    /// <param name="reload">Whether to reload.</param>
    /// <returns>The lines.</returns>
    public MDiscountSchemaLine[] GetLines(bool reload)
    {
        var lineList = GetLinesAsList(reload);
        var linesAsArray = new MDiscountSchemaLine[lineList.Count];
        lineList.CopyTo(linesAsArray);
        foreach (var lineRecord in linesAsArray)
        {
            lineRecord.Set_TrxName(Get_TrxName());
        }

        return linesAsArray;
    } // getBreaks

    /// <summary>
    /// Calculates the discounted price.
    /// </summary>
    /// <param name="qty">Quantity.</param>
    /// <param name="price">Price.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="mProductCategoryId">Product category.</param>
    /// <param name="bPartnerFlatDiscount">Flat discount.</param>
    /// <returns>The discounted price, or the price when there is nothing to calculate.</returns>
    public decimal? CalculatePrice(decimal? qty, decimal? price,
        int mProductId, int mProductCategoryId,
        decimal? bPartnerFlatDiscount)
    {
        Log.Fine("Price=" + price + ",Qty=" + qty
                 + ",M_Product_ID=" + mProductId
                 + ",M_Product_Category_ID=" + mProductCategoryId
                 + ",BPartnerFlatDiscount=" + bPartnerFlatDiscount);

        if (price is not decimal priceValue || priceValue == 0m)
        {
            return price;
        }

        //
        var discount = CalculateDiscount(qty, priceValue,
            mProductId, mProductCategoryId, bPartnerFlatDiscount);
        Log.Fine("Discount=" + discount);
        // nothing to calculate
        if (discount is not decimal discountValue || discountValue == 0m)
        {
            return price;
        }

        //
        var onehundred = 100m;
        var multiplier = onehundred - discountValue;
        multiplier = multiplier / onehundred;
        var newPrice = priceValue * multiplier;
        Log.Fine("=>" + newPrice);
        return newPrice;
    } // calculatePrice

    /// <summary>
    /// Calculates the discount percentage.
    /// </summary>
    /// <param name="quantity">Quantity.</param>
    /// <param name="price">Price.</param>
    /// <param name="productId">Product.</param>
    /// <param name="productCategoryId">Product category.</param>
    /// <param name="bPartnerFlatDiscount">Flat discount.</param>
    /// <returns>The discount, or zero.</returns>
    public decimal? CalculateDiscount(decimal? quantity, decimal? price,
        int productId, int productCategoryId,
        decimal? bPartnerFlatDiscount)
    {
        bPartnerFlatDiscount ??= 0m;

        //
        if (DISCOUNTTYPE_FlatPercent.Equals(DiscountType))
        {
            if (IsBPartnerFlatDiscount == "Y")
            {
                return bPartnerFlatDiscount;
            }

            return FlatDiscount;
        }
        // Not supported
        else if (DISCOUNTTYPE_Formula.Equals(DiscountType)
                 || DISCOUNTTYPE_Pricelist.Equals(DiscountType))
        {
            Log.Info("Not supported (yet) DiscountType=" + DiscountType);
            return 0m;
        }

        // Price Breaks
        var breakList = GetBreaksAsList(true);
        var amount = (price ?? 0m) * (quantity ?? 0m);
        var basis = IsQuantityBased == "Y" ? quantity : amount;
        if (IsQuantityBased == "Y")
        {
            Log.Finer("Qty=" + quantity + ",M_Product_ID=" + productId + ",M_Product_Category_ID=" + productCategoryId);
        }
        else
        {
            Log.Finer("Amt=" + amount + ",M_Product_ID=" + productId + ",M_Product_Category_ID=" + productCategoryId);
        }

        // First for product
        var maybeDiscount = breakList
            .Where(breakLine => breakLine.IsActive == "Y" && breakLine.M_Product_ID > 0)
            .Where(breakLine => breakLine.Applies(basis, productId, productCategoryId))
            .OrderBy(breakLine => breakLine.SeqNo)
            .FirstOrDefault();
        // for Category
        if (maybeDiscount is null)
        {
            maybeDiscount = breakList
                .Where(breakLine => breakLine.IsActive == "Y" && breakLine.M_Product_Category_ID > 0)
                .Where(breakLine => breakLine.Applies(basis, productId, productCategoryId))
                .OrderBy(breakLine => breakLine.SeqNo)
                .FirstOrDefault();
        }
        // For any
        if (maybeDiscount is null)
        {
            maybeDiscount = breakList
                .Where(breakLine => breakLine.IsActive == "Y"
                                    && breakLine.M_Product_Category_ID == 0
                                    && breakLine.M_Product_ID == 0)
                .Where(breakLine => breakLine.Applies(basis, productId, productCategoryId))
                .OrderBy(breakLine => breakLine.SeqNo)
                .FirstOrDefault();
        }
        // If exist any match
        if (maybeDiscount is not null)
        {
            // Line applies
            decimal? discount;
            if (maybeDiscount.IsBPartnerFlatDiscount == "Y")
            {
                discount = bPartnerFlatDiscount;
            }
            else
            {
                discount = maybeDiscount.BreakDiscount;
            }

            Log.Fine("Discount=>" + discount);
            return discount;
        }

        return 0m;
    } // calculateDiscount

    /// <summary>
    /// Before save.
    /// </summary>
    /// <param name="newRecord">Whether the record is new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (ValidFrom is null)
        {
            ValidFrom = TimeUtil.GetDay((DateTime?)null);
        }

        return true;
    } // beforeSave

    /// <summary>
    /// Renumbers lines and breaks by tens.
    /// </summary>
    /// <returns>Number of records updated.</returns>
    public int ReSeq()
    {
        var count = 0;

        // Lines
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

        // Breaks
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
    } // reSeq
} // MDiscountSchema
