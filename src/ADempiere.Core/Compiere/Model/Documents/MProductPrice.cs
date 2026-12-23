using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model.Documents;

/// <summary>
/// Product price of a price list version for one product.
/// Port of <c>org.compiere.model.MProductPrice</c> (166 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>? (the Java arguments
/// and results are non-null, so the price parameters are plain <see cref="decimal"/>); <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the port has no <c>Env.ZERO</c>);
/// <c>BigDecimal.setScale(n, RoundingMode.HALF_UP)</c> → <see cref="Math.Round(decimal,int,MidpointRounding)"/> with
/// <see cref="MidpointRounding.AwayFromZero"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</para>
/// <para>The C# generated base class emits no navigation getters, so Java's
/// <c>getM_PriceList_Version().getM_PriceList().getPricePrecision()</c> is reproduced by loading the version through its
/// <c>(ctx, id, trxName)</c> constructor (the same record) and asking it for its parent price list; that parent is
/// dereferenced exactly where Java would throw, so a missing version or price list fails the same way.</para>
/// <para>Gaps: Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted. Java's unused
/// <c>private static CLogger s_log</c> is omitted too: it is never read in the Java source and an unused member would break
/// the repository's warnings-as-errors rule. The getter-only generated columns <c>M_PriceList_Version_ID</c> and
/// <c>M_Product_ID</c> are written through <c>Set_ValueNoCheck</c> on this instance — exactly the calls the Java generated
/// setters make.</para>
/// </remarks>
public class MProductPrice : X_M_ProductPrice
{
    /// <summary>
    /// Gets the product price of a price list version for a product.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListVersionId">Price list version.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The product price, or <see langword="null"/>.</returns>
    public static MProductPrice? Get(IDictionary<string, object?> ctx, int mPriceListVersionId, int mProductId,
        string? trxName)
    {
        var whereClause = COLUMNNAME_M_PriceList_Version_ID + "=? AND " + COLUMNNAME_M_Product_ID + "=?";
        var retValue = new Query(ctx, I_M_ProductPrice.Table_Name, whereClause, trxName)
            .SetParameters(mPriceListVersionId, mProductId)
            .First<MProductPrice>();
        return retValue;
    } // get

    /// <summary>
    /// Persistency constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="productPriceId">Product price.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductPrice(IDictionary<string, object?> ctx, int productPriceId, string? trxName = null)
        : base(ctx, productPriceId, trxName)
    {
        if (productPriceId <= 0)
        {
            PriceLimit = 0m;
            PriceList = 0m;
            PriceStd = 0m;
        }
    } // MProductPrice

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductPrice(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } // MProductPrice

    /// <summary>
    /// New constructor for a price list version and product.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListVersionId">Price list version.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductPrice(IDictionary<string, object?> ctx, int mPriceListVersionId, int mProductId, string? trxName)
        : this(ctx, 0, trxName)
    {
        Set_ValueNoCheck(COLUMNNAME_M_PriceList_Version_ID, mPriceListVersionId); // FK
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, mProductId); // FK
    } // MProductPrice

    /// <summary>
    /// New constructor for a price list version, product and the three prices.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListVersionId">Price list version.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="priceList">List price.</param>
    /// <param name="priceStd">Standard price.</param>
    /// <param name="priceLimit">Limit price.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductPrice(IDictionary<string, object?> ctx, int mPriceListVersionId, int mProductId,
        decimal priceList, decimal priceStd, decimal priceLimit, string? trxName)
        : this(ctx, mPriceListVersionId, mProductId, trxName)
    {
        SetPrices(priceList, priceStd, priceLimit);
    } // MProductPrice

    /// <summary>
    /// Parent constructor for a price list version, product and the three prices.
    /// </summary>
    /// <param name="plv">Price list version.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="priceList">List price.</param>
    /// <param name="priceStd">Standard price.</param>
    /// <param name="priceLimit">Limit price.</param>
    public MProductPrice(MPriceListVersion plv, int mProductId,
        decimal priceList, decimal priceStd, decimal priceLimit)
        : this(plv.GetCtx(), 0, plv.Get_TrxName())
    {
        SetClientOrg(plv);
        Set_ValueNoCheck(COLUMNNAME_M_PriceList_Version_ID, plv.M_PriceList_Version_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, mProductId);
        SetPrices(priceList, priceStd, priceLimit);
    } // MProductPrice

    /// <summary>
    /// Sets the three prices rounded to the price precision of the price list.
    /// </summary>
    /// <param name="priceList">List price.</param>
    /// <param name="priceStd">Standard price.</param>
    /// <param name="priceLimit">Limit price.</param>
    public void SetPrices(decimal priceList, decimal priceStd, decimal priceLimit)
    {
        var pricePrecision = new MPriceListVersion(GetCtx(), M_PriceList_Version_ID, Get_TrxName())
            .GetPriceList()!.PricePrecision;
        PriceLimit = Math.Round(priceLimit, pricePrecision, MidpointRounding.AwayFromZero);
        PriceList = Math.Round(priceList, pricePrecision, MidpointRounding.AwayFromZero);
        PriceStd = Math.Round(priceStd, pricePrecision, MidpointRounding.AwayFromZero);
    } // setPrice

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MProductPrice[");
        sb.Append(M_PriceList_Version_ID)
            .Append(",M_Product_ID=").Append(M_Product_ID)
            .Append(",PriceList=").Append(PriceList)
            .Append("]");
        return sb.ToString();
    } // toString
} // MProductPrice
