using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model.Cost;

/// <summary>
/// Product PO Model — the vendor-specific purchasing data of a product.
/// Port of <c>org.compiere.model.MProductPO</c> (141 lines).
/// </summary>
/// <remarks>
/// <para>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Cost</c> with the rest of the costing staging folder, and <c>ADempiere.Core.csproj</c> currently
/// excludes <c>Compiere/Model/Cost/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>List&lt;Object&gt;</c> → <see cref="List{T}"/> of <see cref="object"/>?; <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/>; <c>StringBuilder</c> stays.</para>
/// <para>The generated <see cref="X_M_Product_PO"/> exposes getter-only properties for the table's key columns
/// (<c>M_Product_ID</c>, <c>C_BPartner_ID</c>), so the writes Java performs through the generated setters go through
/// <c>PO.Set_ValueNoCheck</c> with the generated <c>COLUMNNAME_*</c> constants — exactly the call the Java generated
/// setters make. The member is <see langword="protected"/> but is reachable here because access happens from inside
/// this derived class on this instance only.</para>
/// <para>Gaps and deviations:</para>
/// <list type="bullet">
/// <item>Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule).</item>
/// <item><c>Optional.ofNullable(partnerId).filter(id -&gt; id &gt; 0).ifPresent(...)</c> becomes a plain
/// <c>if (partnerId is &gt; 0)</c>; the generated WHERE clause and the parameter order are unchanged.</item>
/// <item><c>getByPartner</c> keeps Java's null test on the <c>Query.list()</c> result by declaring the local
/// <see cref="List{T}"/> nullable, even though the port's <c>Query.List&lt;T&gt;()</c> never returns
/// <see langword="null"/>; the branch preserves the Java flow and documents that an empty list is returned rather than
/// <see langword="null"/>.</item>
/// <item>Java's boolean setters (<c>setIsCurrentVendor(true)</c>) are the generated <c>"Y"</c>/<c>"N"</c> string
/// properties here, so those calls are written <c>IsCurrentVendor = "Y"</c>.</item>
/// <item>Java passes <see cref="int"/> boxed <c>Integer</c> arguments (<c>Integer partnerId</c>, <c>Integer
/// productId</c>); they stay nullable here, and <c>productId</c> is still added to the parameter list unconditionally,
/// as in Java.</item>
/// </list>
/// </remarks>
public class MProductPO : X_M_Product_PO
{
    /// <summary>
    /// Returns the purchase-product records of a product, optionally restricted to one business partner.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="partnerId">Business partner, or <see langword="null"/>/0 for any partner.</param>
    /// <param name="productId">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records; never <see langword="null"/>.</returns>
    public static List<MProductPO> GetByPartner(IDictionary<string, object?> ctx, int? partnerId, int? productId,
        string? trxName)
    {
        List<object?> parameters = [];
        var whereClause = new StringBuilder();
        if (partnerId is > 0)
        {
            whereClause.Append(COLUMNNAME_C_BPartner_ID).Append("=? AND ");
            parameters.Add(partnerId.Value);
        }

        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=?");
        parameters.Add(productId);
        List<MProductPO>? purchaseProducts = new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetParameters([.. parameters])
            .SetOrderBy(COLUMNNAME_IsCurrentVendor)
            .List<MProductPO>();
        if (purchaseProducts is null)
        {
            return [];
        }
        else
        {
            return purchaseProducts;
        }
    }

    /// <summary>
    /// Get current PO of Product.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>PO — current vendor first.</returns>
    public static MProductPO[] GetOfProduct(IDictionary<string, object?> ctx, int mProductId, string? trxName)
    {
        const string WhereClause = "M_Product_ID=?";
        var list = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(mProductId)
            .SetOnlyActiveRecords(true)
            .SetOrderBy("IsCurrentVendor DESC")
            .List<MProductPO>();
        return [.. list];
    } //	getOfProduct

    /// <summary>
    /// Persistency Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="ignored">Ignored; must be 0.</param>
    /// <param name="trxName">Transaction.</param>
    /// <exception cref="ArgumentException">The ignored multi-key argument is not 0.</exception>
    public MProductPO(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
        else
        {
            //	setM_Product_ID (0);	// @M_Product_ID@
            //	setC_BPartner_ID (0);	// 0
            //	setVendorProductNo (null);	// @Value@
            IsCurrentVendor = "Y"; // Y
        }
    } //	MProduct_PO

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="productId">Product.</param>
    /// <param name="partnerId">Business partner.</param>
    /// <param name="currencyId">Currency.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductPO(IDictionary<string, object?> ctx, int productId, int partnerId, int currencyId, string? trxName)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, productId);
        Set_ValueNoCheck(COLUMNNAME_C_BPartner_ID, partnerId);
        C_Currency_ID = currencyId;
        IsCurrentVendor = "Y";
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductPO(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MProductPO
} //	MProductPO
