using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Cost Multi-Level BOM &amp; Formula Review.
/// Port of <c>org.compiere.process.IndentedBOM</c> (192 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>List</c> → <see cref="List{T}"/>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Env.ZERO</c> / <c>Env.ONE</c> (constants of the Java <c>Env</c>) are written as <c>0m</c> / <c>1m</c>: the
/// ported <see cref="Env"/> has no numeric constants (the same substitution as the sibling ports).</item>
/// <item><c>StringUtils.repeat</c> is <see cref="Adempiere.Util.StringUtils.Repeat"/> (same Java class,
/// same semantics).</item>
/// <item>The cost values on the ported <see cref="MCost"/> are nullable columns while Java's
/// <c>getCurrentCostPrice()</c>/<c>getFutureCostPrice()</c> return a <c>BigDecimal</c>; the multiplications use
/// <c>?? 0m</c> for a NULL column (Java would throw a NullPointerException at the multiplication).</item>
/// <item>The product row is loaded with the nullable <c>MProduct.Get</c>; Java dereferences the result, so the
/// <c>!</c> keeps a missing product failing at the same place (<c>get_ID()</c>).</item>
/// <item>The accounting schema is loaded in <see cref="Prepare"/> into a nullable field; it is only non-null when the
/// <c>C_AcctSchema_ID</c> parameter is supplied. Java passes its (then null) field to <c>MCost.get</c> as well, which
/// fails there; the <c>!</c> keeps that failure at the same call.</item>
/// <item>The Java local <c>llCost ll</c> shadows the outer <c>BigDecimal llCost</c> (unusual but legal in Java, and
/// translated verbatim by the original author); C# forbids the shadowing local (CS0136), so the inner value is named
/// <c>componentCost</c> - the control flow and the arithmetic are unchanged.</item>
/// </list>
/// </remarks>
public class IndentedBOM : SvrProcess
{
    //
    private int p_AD_Org_ID = 0;
    private int p_C_AcctSchema_ID;
    private int p_M_Product_ID;
    private int p_M_CostElement_ID;
    //
    private int m_LevelNo;
    private int m_SeqNo;
    private MAcctSchema? m_as;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        foreach (var para in GetParameter())
        {
            var name = para.GetParameterName();
            if (para.GetParameter() == null)
            {
                continue;
            }

            if (name == MCost.COLUMNNAME_C_AcctSchema_ID)
            {
                p_C_AcctSchema_ID = para.GetParameterAsInt();
                m_as = MAcctSchema.Get(GetCtx(), p_C_AcctSchema_ID);
            }
            else if (name == MCost.COLUMNNAME_M_CostElement_ID)
            {
                p_M_CostElement_ID = para.GetParameterAsInt();
            }
            else if (name == MCost.COLUMNNAME_M_Product_ID)
            {
                p_M_Product_ID = para.GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    } // prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        if (p_M_Product_ID == 0)
        {
            throw new FillMandatoryException("M_Product_ID");
        }

        ExplodeProduct(p_M_Product_ID, 1m, 1m);
        //
        return "";
    } // doIt

    /// <summary>
    /// Generate an Explosion for this product.
    /// </summary>
    /// <param name="productId">Product.</param>
    /// <param name="qty">Component / header quantity.</param>
    /// <param name="accumQty">Accumulated quantity.</param>
    /// <returns>The low-level cost of the product.</returns>
    private LlCost ExplodeProduct(int productId, decimal qty, decimal accumQty)
    {
        //	Java dereferences the loaded product; a missing one fails at the same place.
        var product = MProduct.Get(GetCtx(), productId)!;

        var tboml = new X_T_BOM_Indented(GetCtx(), 0, Get_TrxName());

        tboml.AD_Org_ID = p_AD_Org_ID;
        tboml.C_AcctSchema_ID = p_C_AcctSchema_ID;
        tboml.AD_PInstance_ID = GetAD_PInstance_ID();
        tboml.M_CostElement_ID = p_M_CostElement_ID;
        tboml.Sel_Product_ID = product.GetID();
        tboml.M_Product_ID = productId;
        tboml.QtyBOM = qty;
        tboml.Qty = accumQty;
        //
        tboml.SeqNo = m_SeqNo;
        tboml.LevelNo = m_LevelNo;
        tboml.Levels = (m_LevelNo > 0 ? ":" : "") + StringUtils.Repeat("    ", m_LevelNo) + " " + product.Value;
        //
        // Set Costs:
        var cost = MCost.Get(product, 0, m_as!, p_AD_Org_ID, 0, p_M_CostElement_ID, Get_TrxName());
        tboml.CurrentCostPrice = cost.CurrentCostPrice;
        tboml.Cost = (cost.CurrentCostPrice ?? 0m) * accumQty;
        tboml.FutureCostPrice = cost.FutureCostPrice;
        tboml.CostFuture = (cost.FutureCostPrice ?? 0m) * accumQty;
        m_SeqNo++;

        decimal llCost = 0m;
        decimal llFutureCost = 0m;
        var list = GetBOMs(product);
        foreach (var bom in list)
        {
            m_LevelNo++;
            var componentCost = ExplodeProduct(bom.M_Product_ID, bom.QtyBOM ?? 0m,
                accumQty * (bom.QtyBOM ?? 0m));
            llCost += componentCost.CurrentCost * (accumQty * (bom.QtyBOM ?? 0m));
            llFutureCost += componentCost.FutureCost * (accumQty * (bom.QtyBOM ?? 0m));
            m_LevelNo--;
        }

        var retVal = new LlCost();
        if (list.Count == 0)
        {
            tboml.CurrentCostPriceLL = cost.CurrentCostPrice;
            tboml.FutureCostPriceLL = cost.FutureCostPrice;

            //
            retVal.CurrentCost = cost.CurrentCostPrice ?? 0m;
            retVal.FutureCost = cost.FutureCostPrice ?? 0m;
        }
        else
        {
            tboml.CurrentCostPriceLL = llCost;
            tboml.FutureCostPriceLL = llFutureCost;

            //
            retVal.CurrentCost = llCost;
            retVal.FutureCost = llFutureCost;
        }

        tboml.SaveEx();
        return retVal;
    }

    /// <summary>
    /// Get BOMs for given product.
    /// </summary>
    /// <param name="product">Product.</param>
    /// <returns>list of MProductBOM.</returns>
    private List<X_PP_Product_BOMLine> GetBOMs(MProduct product)
    {
        log.Severe(" PRODUCT NAME = " + product.Name);

        var whereClause = new StringBuilder();
        whereClause.Append(X_PP_Product_BOMLine.COLUMNNAME_PP_Product_BOM_ID);
        whereClause.Append(" IN ( SELECT PP_Product_BOM_ID FROM PP_Product_BOM ");
        whereClause.Append(" WHERE M_Product_ID = " + product.GetID() + " ) ");

        var list = new Query(GetCtx(), X_PP_Product_BOMLine.Table_Name, whereClause.ToString(), null)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_PP_Product_BOMLine.COLUMNNAME_Line)
            .List<X_PP_Product_BOMLine>();
        return list;
    }

    /// <summary>
    /// The Java inner class <c>llCost</c>.
    /// </summary>
    private sealed class LlCost
    {
        /// <summary>Current cost (Java <c>currentCost</c>).</summary>
        public decimal CurrentCost { get; set; } = 0m;	//	Java: Env.ZERO

        /// <summary>Future cost (Java <c>futureCost</c>).</summary>
        public decimal FutureCost { get; set; } = 0m;	//	Java: Env.ZERO
    }
}
