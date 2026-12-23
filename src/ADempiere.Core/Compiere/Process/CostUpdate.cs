using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Standard Cost Update.
/// Port of <c>org.compiere.process.CostUpdate</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/> (nullable); <c>BigDecimal.signum() != 0</c> is written as a
/// declaration pattern that unwraps the nullable value, so no <c>Value</c>/<c>HasValue</c> access is needed.</item>
/// <item><c>AdempiereUserError</c> / <c>AdempiereSystemError</c> are not ported as separate types; the port's base
/// exception <see cref="AdempiereException"/> is used for both, exactly as <see cref="SvrProcess"/> uses it for
/// <c>AdempiereException</c>.</item>
/// <item><c>MCost.setCurrentCostPrice(BigDecimal)</c> is an override in Java (null is stored as zero); the generated
/// C# property cannot be overridden, so <see cref="MCost.SetCurrentCostPrice"/> is called, which carries the same
/// override behaviour. <c>setFutureCostPrice</c> has no Java override and maps to the
/// <c>X_M_Cost.FutureCostPrice</c> property.</item>
/// <item><c>MCost.getM_Product()</c> (the generated navigation getter) is not exposed by the generated C# class;
/// <see cref="MProduct.Get"/> performs the same cached load and is null-asserted where Java would fail on the
/// cast.</item>
/// <item><c>PreparedStatement</c> → <see cref="SqlStatement"/> from
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> with Java-style <c>?</c> parameters;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; the explicit <c>close()</c> calls and
/// <c>finally</c> blocks become <c>using</c> declarations, so the Java code's second "close in finally" block is
/// redundant and not repeated.</item>
/// <item><c>rs.getBigDecimal(i)</c> returns <see langword="null"/> for SQL NULL in Java; the port checks
/// <see cref="System.Data.Common.DbDataReader.IsDBNull"/> first.</item>
/// <item>Omitted: the private field <c>costElements</c> (<c>HashMap&lt;String,MCostElement&gt;</c>) and the commented
/// out <c>getCostElement(String)</c> method. The map is only referenced from that commented-out method in Java, so it
/// would be an unused field here.</item>
/// <item>Omitted: the dead local <c>String toTarget = to;</c> in <c>isValid</c> (assigned and never read in Java).</item>
/// <item><c>log</c> is the protected <see cref="CLogger"/> field inherited from <see cref="SvrProcess"/>.</item>
/// </list>
/// </remarks>
public class CostUpdate : SvrProcess
{
    /// <summary>Product Category.</summary>
    private int p_M_Product_Category_ID;

    /// <summary>Future Costs.</summary>
    private string? p_SetFutureCostTo;

    /// <summary>Standard Costs.</summary>
    private string? p_SetStandardCostTo;

    /// <summary>PLV.</summary>
    private int p_M_PriceList_Version_ID;

    /// <summary>Average PO.</summary>
    private const string TO_AveragePO = "A";

    /// <summary>Average Invoice History.</summary>
    private const string TO_AverageInvoiceHistory = "DI";

    /// <summary>Average PO History.</summary>
    private const string TO_AveragePOHistory = "DP";

    /// <summary>FiFo.</summary>
    private const string TO_FiFo = "F";

    /// <summary>Average Invoice.</summary>
    private const string TO_AverageInvoice = "I";

    /// <summary>LiFo.</summary>
    private const string TO_LiFo = "L";

    /// <summary>Price List Limit.</summary>
    private const string TO_PriceListLimit = "LL";

    /// <summary>Standard Cost.</summary>
    private const string TO_StandardCost = "S";

    /// <summary>Future Standard Cost.</summary>
    private const string TO_FutureStandardCost = "f";

    /// <summary>Last Invoice Price.</summary>
    private const string TO_LastInvoicePrice = "i";

    /// <summary>Last PO Price.</summary>
    private const string TO_LastPOPrice = "p";

    /// <summary>Old Standard Cost.</summary>
    private const string TO_OldStandardCost = "x";

    /// <summary>Standard Cost Element.</summary>
    private MCostElement m_ce = null!;

    /// <summary>Client Accounting Schema.</summary>
    private MAcctSchema[] m_ass = null!;

    /// <summary>Client.</summary>
    private MClient client = null!;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        client = MClient.Get(GetCtx());
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	log.fine("prepare - " + para[i]);
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("M_Product_Category_ID".Equals(name))
            {
                p_M_Product_Category_ID = para[i].GetParameterAsInt();
            }
            else if ("SetFutureCostTo".Equals(name))
            {
                p_SetFutureCostTo = (string)para[i].GetParameter()!;
            }
            else if ("SetStandardCostTo".Equals(name))
            {
                p_SetStandardCostTo = (string)para[i].GetParameter()!;
            }
            else if ("M_PriceList_Version_ID".Equals(name))
            {
                p_M_PriceList_Version_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>Process.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("M_Product_Category_ID=" + p_M_Product_Category_ID
                 + ", Future=" + p_SetFutureCostTo
                 + ", Standard=" + p_SetStandardCostTo
                 + "; M_PriceList_Version_ID=" + p_M_PriceList_Version_ID);
        p_SetFutureCostTo ??= string.Empty;
        p_SetStandardCostTo ??= string.Empty;
        var futureCostTo = p_SetFutureCostTo ?? string.Empty;
        var standardCostTo = p_SetStandardCostTo ?? string.Empty;
        //	Nothing to Do
        if (futureCostTo.Length == 0 && standardCostTo.Length == 0)
        {
            return "-";
        }

        //	PLV required
        if (p_M_PriceList_Version_ID == 0
            && (futureCostTo.Equals(TO_PriceListLimit) || standardCostTo.Equals(TO_PriceListLimit)))
        {
            throw new AdempiereException("@FillMandatory@  @M_PriceList_Version_ID@");
        }

        //	Validate Source
        if (!IsValid(futureCostTo))
        {
            throw new AdempiereException("@NotFound@ @M_CostElement_ID@ (Future) " + futureCostTo);
        }

        if (!IsValid(standardCostTo))
        {
            throw new AdempiereException("@NotFound@ @M_CostElement_ID@ (Standard) " + standardCostTo);
        }

        //	Prepare
        m_ce = MCostElement.GetMaterialCostElement(client);
        if (m_ce.GetID() == 0)
        {
            throw new AdempiereException("@NotFound@ @M_CostElement_ID@ (StdCost)");
        }

        log.Config(m_ce.ToString());
        m_ass = MAcctSchema.GetClientAcctSchema(GetCtx(), client.GetAD_Client_ID());
        for (var i = 0; i < m_ass.Length; i++)
        {
            CreateNew(m_ass[i]);
        }

        CommitEx();

        //	Update Cost
        var counter = Update();

        return "#" + counter;
    }   //	doIt

    /// <summary>Costing Method must exist.</summary>
    /// <param name="to">Where to get costs from.</param>
    /// <returns><see langword="true"/> valid.</returns>
    private bool IsValid(string to)
    {
        if ((p_SetFutureCostTo ?? string.Empty).Length == 0)
        {
            return true;
        }

        if (to.Equals(TO_AverageInvoiceHistory))
        {
            to = TO_AverageInvoice;
        }

        if (to.Equals(TO_AveragePOHistory))
        {
            to = TO_AveragePO;
        }

        if (to.Equals(TO_FutureStandardCost))
        {
            to = TO_StandardCost;
        }

        //
        if (to.Equals(TO_AverageInvoice)
            || to.Equals(TO_AveragePO)
            || to.Equals(TO_FiFo)
            || to.Equals(TO_LiFo)
            || to.Equals(TO_StandardCost))
        {
            var ce = MCostElement.GetByMaterialCostElementType(client);
            return ce is not null;
        }

        return true;
    }   //	isValid

    /**************************************************************************
     * 	Create New Standard Costs
     * 	@param as accounting schema
     */
    /// <summary>Create New Standard Costs.</summary>
    /// <param name="as_">Accounting schema.</param>
    private void CreateNew(MAcctSchema as_)
    {
        if (!MAcctSchema.COSTINGLEVEL_Client.Equals(as_.CostingLevel))
        {
            var txt = "Costing Level prevents creating new Costing records for " + as_.Name;
            log.Warning(txt);
            AddLog(0, null, null, txt);
            return;
        }

        var sql = "SELECT * FROM M_Product p "
                  + "WHERE NOT EXISTS (SELECT * FROM M_Cost c WHERE c.M_Product_ID=p.M_Product_ID"
                  + " AND c.M_CostType_ID=? AND c.C_AcctSchema_ID=? AND c.M_CostElement_ID=?"
                  + " AND c.M_AttributeSetInstance_ID=0) "
                  + "AND AD_Client_ID=?";
        if (p_M_Product_Category_ID != 0)
        {
            sql += " AND M_Product_Category_ID=?";
        }

        var counter = 0;
        try
        {
            var parameters = new List<object?>
            {
                as_.M_CostType_ID,
                as_.C_AcctSchema_ID,
                m_ce.M_CostElement_ID,
                as_.GetAD_Client_ID(),
            };
            if (p_M_Product_Category_ID != 0)
            {
                parameters.Add(p_M_Product_Category_ID);
            }

            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                if (CreateNew(new MProduct(GetCtx(), rs, null), as_))
                {
                    counter++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Info("#" + counter);
        AddLog(0, null, counter, "Created for " + as_.Name);
    }   //	createNew

    /// <summary>Create New Client level Costing Record.</summary>
    /// <param name="product">Product.</param>
    /// <param name="as_">Acct schema.</param>
    /// <returns><see langword="true"/> if created.</returns>
    private bool CreateNew(MProduct product, MAcctSchema as_)
    {
        var dimension = MCost.GetOrCreate(product, 0, as_, 0, 0, as_.M_CostType_ID, m_ce.M_CostElement_ID);
        if (dimension.Is_New())
        {
            return dimension.Save();
        }

        return false;
    }   //	createNew

    /**************************************************************************
     * 	Update Cost Records
     * 	@return no updated
     */
    /// <summary>Update Cost Records.</summary>
    /// <returns>Number of updated records.</returns>
    private int Update()
    {
        var counter = 0;
        var sql = "SELECT * FROM M_Cost c WHERE M_CostElement_ID=?";
        if (p_M_Product_Category_ID != 0)
        {
            sql += " AND EXISTS (SELECT * FROM M_Product p "
                   + "WHERE c.M_Product_ID=p.M_Product_ID AND p.M_Product_Category_ID=?)";
        }

        try
        {
            var parameters = new List<object?> { m_ce.M_CostElement_ID };
            if (p_M_Product_Category_ID != 0)
            {
                parameters.Add(p_M_Product_Category_ID);
            }

            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var cost = new MCost(GetCtx(), rs, Get_TrxName());
                for (var i = 0; i < m_ass.Length; i++)
                {
                    //	Update Costs only for default Cost Type
                    if (m_ass[i].C_AcctSchema_ID == cost.C_AcctSchema_ID
                        && m_ass[i].M_CostType_ID == cost.M_CostType_ID)
                    {
                        if (Update(cost))
                        {
                            counter++;
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Info("#" + counter);
        AddLog(0, null, counter, "@Updated@");
        return counter;
    }   //	update

    /// <summary>Update Cost Records.</summary>
    /// <param name="cost">Cost.</param>
    /// <returns><see langword="true"/> if updated.</returns>
    private bool Update(MCost cost)
    {
        var updated = false;
        var futureCostTo = p_SetFutureCostTo ?? string.Empty;
        var standardCostTo = p_SetStandardCostTo ?? string.Empty;
        if (futureCostTo.Equals(standardCostTo))
        {
            var costs = GetCosts(cost, futureCostTo);
            if (costs is decimal costsValue && costsValue != 0m)
            {
                cost.FutureCostPrice = costsValue;
                cost.SetCurrentCostPrice(costsValue);
                updated = true;
            }
        }
        else
        {
            if (standardCostTo.Length > 0)
            {
                var costs = GetCosts(cost, standardCostTo);
                if (costs is decimal costsValue && costsValue != 0m)
                {
                    cost.SetCurrentCostPrice(costsValue);
                    updated = true;
                }
            }

            if (futureCostTo.Length > 0)
            {
                var costs = GetCosts(cost, futureCostTo);
                if (costs is decimal costsValue && costsValue != 0m)
                {
                    cost.FutureCostPrice = costsValue;
                    updated = true;
                }
            }
        }

        if (updated)
        {
            updated = cost.Save();
        }

        return updated;
    }   //	update

    /// <summary>Get Costs.</summary>
    /// <param name="cost">Cost.</param>
    /// <param name="to">Where to get costs from.</param>
    /// <returns>Costs (could be 0) or <see langword="null"/> if not found.</returns>
    private decimal? GetCosts(MCost cost, string to)
    {
        decimal? retValue = null;

        var costElement = MCostElement.GetByMaterialCostElementType(cost);
        if (costElement is null)
        {
            throw new AdempiereException("@M_CostElement_ID@ @NotFound@: ");
        }

        //	Average Invoice
        if (to.Equals(TO_AverageInvoice))
        {
            if (costElement is null)
            {
                throw new AdempiereException("CostElement not found: " + TO_AverageInvoice);
            }

            var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
            if (costDimension is not null)
            {
                retValue = costDimension.CurrentCostPrice;
            }
        }
        //	Average Invoice History
        else if (to.Equals(TO_AverageInvoiceHistory))
        {
            if (costElement is null)
            {
                throw new AdempiereException("CostElement not found: " + TO_AverageInvoice);
            }

            var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
            if (costDimension is not null)
            {
                retValue = costDimension.GetHistoryAverage();
            }
        }

        //	Average PO
        else if (to.Equals(TO_AveragePO))
        {
            if (costElement is null)
            {
                throw new AdempiereException("CostElement not found: " + TO_AveragePO);
            }

            var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
            if (costDimension is not null)
            {
                retValue = costDimension.CurrentCostPrice;
            }
        }
        //	Average PO History
        else if (to.Equals(TO_AveragePOHistory))
        {
            if (costElement is null)
            {
                throw new AdempiereException("CostElement not found: " + TO_AveragePO);
            }

            var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
            if (costDimension is not null)
            {
                retValue = costDimension.GetHistoryAverage();
            }
        }

        //	FiFo
        else if (to.Equals(TO_FiFo))
        {
            if (costElement is null)
            {
                throw new AdempiereException("CostElement not found: " + TO_FiFo);
            }

            var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
            if (costDimension is not null)
            {
                retValue = costDimension.CurrentCostPrice;
            }
        }

        //	Future Std Costs
        else if (to.Equals(TO_FutureStandardCost))
        {
            retValue = cost.FutureCostPrice;
        }

        //	Last Inv Price
        else if (to.Equals(TO_LastInvoicePrice))
        {
            if (costElement is not null)
            {
                var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
                if (costDimension is not null)
                {
                    retValue = costDimension.CurrentCostPrice;
                }
            }

            if (retValue is null)
            {
                var product = MProduct.Get(GetCtx(), cost.M_Product_ID)!;
                var as_ = MAcctSchema.Get(GetCtx(), cost.C_AcctSchema_ID);
                retValue = MCost.GetLastInvoicePrice(product,
                    cost.M_AttributeSetInstance_ID, cost.GetAD_Org_ID(), as_.C_Currency_ID);
            }
        }

        //	Last PO Price
        else if (to.Equals(TO_LastPOPrice))
        {
            if (costElement is not null)
            {
                var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
                if (costDimension is not null)
                {
                    retValue = costDimension.CurrentCostPrice;
                }
            }

            if (retValue is null)
            {
                var product = MProduct.Get(GetCtx(), cost.M_Product_ID)!;
                var as_ = MAcctSchema.Get(GetCtx(), cost.C_AcctSchema_ID);
                retValue = MCost.GetLastPOPrice(product,
                    cost.M_AttributeSetInstance_ID, cost.GetAD_Org_ID(), as_.C_Currency_ID);
            }
        }

        //	FiFo
        else if (to.Equals(TO_LiFo))
        {
            if (costElement is null)
            {
                throw new AdempiereException("CostElement not found: " + TO_LiFo);
            }

            var costDimension = GetDimension(cost, costElement.M_CostElement_ID);
            if (costDimension is not null)
            {
                retValue = costDimension.CurrentCostPrice;
            }
        }

        //	Old Std Costs
        else if (to.Equals(TO_OldStandardCost))
        {
            retValue = GetOldCurrentCostPrice(cost);
        }

        //	Price List
        else if (to.Equals(TO_PriceListLimit))
        {
            retValue = GetPrice(cost);
        }

        //	Standard Costs
        else if (to.Equals(TO_StandardCost))
        {
            retValue = cost.CurrentCostPrice;
        }

        return retValue;
    }   //	getCosts

    /// <summary>Get Dimension cost.</summary>
    /// <param name="dimension">Cost dimension.</param>
    /// <param name="costElementId">Cost element.</param>
    /// <returns>The dimensional cost record, or <see langword="null"/>.</returns>
    /// <remarks>Java casts <c>dimension.getM_Product()</c>; the generated navigation getter is not ported, so the
    /// cached product load is null-asserted where Java would throw on the failed cast.</remarks>
    private MCost? GetDimension(MCost dimension, int costElementId)
    {
        return MCost.GetDimension(
            MProduct.Get(GetCtx(), dimension.M_Product_ID)!,
            dimension.C_AcctSchema_ID,
            dimension.AD_Org_ID,
            dimension.M_Warehouse_ID,
            dimension.M_AttributeSetInstance_ID,
            dimension.M_CostType_ID,
            costElementId);
    }

    /// <summary>Get Old Current Cost Price.</summary>
    /// <param name="cost">Costs.</param>
    /// <returns>Price if found.</returns>
    private decimal? GetOldCurrentCostPrice(MCost cost)
    {
        decimal? retValue = null;
        var sql = "SELECT CostStandard, CurrentCostPrice "
                  + "FROM M_Product_Costing "
                  + "WHERE M_Product_ID=? AND C_AcctSchema_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(
                sql, new object?[] { cost.M_Product_ID, cost.C_AcctSchema_ID }, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = rs.IsDBNull(0) ? null : rs.GetDecimal(0);
                if (retValue is null || retValue == 0m)
                {
                    retValue = rs.IsDBNull(1) ? null : rs.GetDecimal(1);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return retValue;
    }   //	getOldCurrentCostPrice

    /// <summary>Get Price from Price List.</summary>
    /// <param name="cost">Cost record.</param>
    /// <returns>Price or <see langword="null"/>.</returns>
    private decimal? GetPrice(MCost cost)
    {
        decimal? retValue = null;
        var sql = "SELECT PriceLimit "
                  + "FROM M_ProductPrice "
                  + "WHERE M_Product_ID=? AND M_PriceList_Version_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(
                sql, new object?[] { cost.M_Product_ID, p_M_PriceList_Version_ID }, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = rs.IsDBNull(0) ? null : rs.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return retValue;
    }   //	getPrice
}   //	CostUpdate
