using System.Data;
using System.Globalization;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Rolls up the current and future cost prices of the products that have a BOM from their sub-products.
/// Port of <c>org.compiere.process.RollUpCosts</c> (149 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port: the same three parameters (<c>M_Product_Category_ID</c>, <c>M_Product_ID</c>,
/// <c>M_CostElement_ID</c>) with the same record-id/parameter fallback in <c>prepare()</c>, the same
/// "single product / category / all products" dispatch, the same recursive BOM walk and the same two cost-price
/// <c>UPDATE M_Cost</c> statements, including the <c>processed</c> guard.
/// </para>
/// <para>Language and platform mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>java.util.HashSet&lt;Integer&gt;</c> → <see cref="HashSet{T}"/> of <see cref="int"/>;
/// <c>Env.getAD_Client_ID(getCtx())</c> → <see cref="Env.GetAD_Client_ID(IDictionary{string, object?}?)"/>;
/// <c>DB.executeUpdate(sql, get_TrxName())</c> →
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> with a null parameter list (the call
/// shape the ported <c>MInvoiceBatchLine</c> uses); <c>log.log(Level.SEVERE, …)</c> → the inherited
/// <c>CLogger.Log(LogLevel.Severe, …)</c>.</item>
/// <item><b>Row-set substitution</b>: Java's <c>DB.getRowSet(String)</c> returns a <c>javax.sql.RowSet</c>
/// (<c>TYPE_SCROLL_INSENSITIVE</c>/<c>CONCUR_READ_ONLY</c>, no transaction). The port has no JDBC row-set type; the
/// documented substitute is <see cref="CCachedRowSet.GetRowSet(string, string?)"/>, a read-only <see cref="DataTable"/>
/// snapshot (see the <see cref="CCachedRowSet"/> remarks and the <c>ReplicationLocal.GetRowSet</c> precedent). The
/// Java cursor calls map as: <c>results.next()</c> → <c>foreach (DataRow row in results.Rows)</c> (same row order),
/// <c>results.getInt(1)</c> → <see cref="Convert.ToInt32(object?, IFormatProvider)"/> of the first column, and
/// <c>results.close()</c> → nothing (a <see cref="DataTable"/> is fully materialized and has no cursor). Like Java's
/// helper, a failing query is logged at SEVERE and yields <see langword="null"/>; the port dereferences it with
/// <c>!</c> exactly where Java's <c>results.next()</c> would raise the <c>NullPointerException</c>.</item>
/// </list>
/// <para>Documented deviations forced by C# rules:</para>
/// <list type="bullet">
/// <item><c>rollUpCosts(int)</c> cannot keep its Java name: C# forbids a member with the same name as its enclosing
/// type (CS0542), so the method is <see cref="RollUpProductCosts"/>.</item>
/// <item>Java's <c>client_id</c>/<c>org_id</c>/<c>user_id</c> fields are assigned from <c>Env</c> in <c>doIt()</c> and
/// never read; an assigned-but-unread private field is CS0414, which this port treats as an error, so the three dead
/// fields and their assignments are omitted (the same rule the port applies to dead private state).</item>
/// <item><c>HashSet&lt;Integer&gt;</c> is initialised at the field declaration as well as in <see cref="CreateView"/>
/// (Java leaves it null until <c>createView()</c>; the method is always called first, so the observable order of
/// effects is unchanged and the nullable annotation is avoided).</item>
/// <item><c>protected</c> Java methods stay <c>protected</c> (Pascal-cased, like the ported process abstracts);
/// <c>createView()</c>/<c>deleteView()</c> keep their empty bodies because they exist only to bracket the recursion
/// (Java's <c>deleteView</c> is empty as well).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class RollUpCosts : SvrProcess
{
    /// <summary>Product category.</summary>
    private int category = 0;

    /// <summary>Product.</summary>
    private int productId = 0;

    /// <summary>Cost element.</summary>
    private int costElementId = 0;

    /// <summary>Products already rolled up (Java's <c>processed</c> set).</summary>
    private HashSet<int> processed = [];

    /// <inheritdoc />
    protected override void Prepare()
    {
        var chosenId = 0;

        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("M_Product_Category_ID".Equals(name))
            {
                category = para[i].GetParameterAsInt();
            }
            else if ("M_Product_ID".Equals(name))
            {
                chosenId = para[i].GetParameterAsInt();
            }
            else if ("M_CostElement_ID".Equals(name))
            {
                costElementId = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        productId = GetRecord_ID();
        if (productId == 0)
        {
            productId = chosenId;
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Java also assigned client_id, org_id and user_id here; those fields are never read (CS0414) - see the
        //	type remarks, the assignments are omitted with the fields.
        CreateView();
        var result = RollUp();
        DeleteView();
        return result;
    }

    /// <summary>
    /// Rolls up the costs of the selected product, the products of the selected category, or all products with a BOM.
    /// </summary>
    /// <returns>Result message.</returns>
    protected string RollUp()
    {
        if (productId != 0)	//	only for the product
        {
            RollUpProductCosts(productId);
        }
        else if (category != 0)	//	roll up for all categories
        {
            var sql = "SELECT M_PRODUCT_ID FROM M_PRODUCT WHERE M_PRODUCT_CATEGORY_ID = "
                + category + " AND AD_CLIENT_ID = " + Env.GetAD_Client_ID(GetCtx())
                + " AND M_PRODUCT_ID IN (SELECT b.M_PRODUCT_ID FROM PP_PRODUCT_BOM b JOIN PP_PRODUCT_BOMLINE bl ON b.PP_PRODUCT_BOM_ID = bl.PP_PRODUCT_BOM_ID)";
            //	Java: RowSet results = DB.getRowSet(sql);
            var results = CCachedRowSet.GetRowSet(sql)!;
            foreach (DataRow row in results.Rows)
            {
                RollUpProductCosts(Convert.ToInt32(row[0], CultureInfo.InvariantCulture));
            }
        }
        else	//	do it for all products
        {
            var sql = "SELECT M_PRODUCT_ID FROM M_PRODUCT WHERE AD_CLIENT_ID = " + Env.GetAD_Client_ID(GetCtx())
                + " AND M_PRODUCT_ID IN (SELECT b.M_PRODUCT_ID FROM PP_PRODUCT_BOM b JOIN PP_PRODUCT_BOMLINE bl ON b.PP_PRODUCT_BOM_ID = bl.PP_PRODUCT_BOM_ID)";
            //	Java: RowSet results = DB.getRowSet(sql);
            var results = CCachedRowSet.GetRowSet(sql)!;
            foreach (DataRow row in results.Rows)
            {
                RollUpProductCosts(Convert.ToInt32(row[0], CultureInfo.InvariantCulture));
            }
        }

        return "Roll Up Complete";
    }

    /// <summary>
    /// Brackets the recursion (Java creates the empty <c>processed</c> set here).
    /// </summary>
    protected void CreateView()
    {
        processed = [];
    }

    /// <summary>
    /// Brackets the recursion (empty in Java as well).
    /// </summary>
    protected void DeleteView()
    {
    }

    /// <summary>
    /// Rolls up the costs of one product from its BOM lines, recursing into the sub-products first.
    /// </summary>
    /// <param name="pId">Product id.</param>
    protected void RollUpProductCosts(int pId)
    {
        var sql = "SELECT bl.M_Product_ID FROM PP_Product_BOMLine bl JOIN PP_PRODUCT_BOM b "
            + " ON ( b.PP_PRODUCT_BOM_ID = bl.PP_PRODUCT_BOM_ID ) WHERE b.M_Product_ID = "
            + pId + " AND bl.AD_Client_ID = " + Env.GetAD_Client_ID(GetCtx());

        //	Java: RowSet results = DB.getRowSet(sql);
        var results = CCachedRowSet.GetRowSet(sql)!;

        foreach (DataRow row in results.Rows)
        {
            //	Java's guard tests p_id (the current product), not the sub-product; kept as written.
            if (!processed.Contains(pId))
            {
                RollUpProductCosts(Convert.ToInt32(row[0], CultureInfo.InvariantCulture));
            }
        }

        //	once the subproducts costs are accurate, calculate the costs for this product

        var update = "UPDATE M_Cost set CurrentCostPrice = COALESCE((select Sum (b.QtyBOM * c.currentcostprice)"
            + " FROM PP_Product_BOMLine b INNER JOIN M_Cost c ON (b.M_PRODUCT_ID = c.M_PRODUCT_ID) "
            + " JOIN PP_PRODUCT_BOM bom ON (bom.PP_PRODUCT_BOM_ID = b.PP_PRODUCT_BOM_ID) "
            + " WHERE bom.M_Product_ID = " + pId + " AND M_CostElement_ID = " + costElementId + "),0),"
            + " FutureCostPrice = COALESCE((select Sum (b.QtyBOM * c.futurecostprice) FROM PP_Product_BOMLine b "
            + " INNER JOIN M_Cost c ON (b.M_PRODUCT_ID = c.M_PRODUCT_ID) "
            + " JOIN PP_PRODUCT_BOM bom ON (bom.PP_PRODUCT_BOM_ID = b.PP_PRODUCT_BOM_ID) "
            + " WHERE bom.M_Product_ID = " + pId + " AND M_CostElement_ID = " + costElementId + "),0)"
            + " WHERE M_Product_ID = " + pId + " AND AD_Client_ID = " + Env.GetAD_Client_ID(GetCtx())
            + " AND M_CostElement_ID = " + costElementId
            + " AND M_PRODUCT_ID IN (SELECT b.M_PRODUCT_ID FROM PP_PRODUCT_BOM b JOIN PP_PRODUCT_BOMLINE bl ON b.PP_PRODUCT_BOM_ID = bl.PP_PRODUCT_BOM_ID)";

        DB.ExecuteUpdate(update, parameters: null, Get_TrxName());

        processed.Add(pId);
    }
}
