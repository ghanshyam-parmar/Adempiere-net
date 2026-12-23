using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Cost Engine: creates the material cost details of a document line/transaction for every accounting schema, cost type
/// and cost element, resolves the costing method that has to process the transaction, and clears the accounting of the
/// source documents.
/// Port of <c>org.adempiere.engine.CostEngine</c> (827 lines).
/// </summary>
/// <remarks>
/// <para>General Java → C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.math.BigDecimal</c> → <see cref="decimal"/>? (the generated columns are nullable);
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/> through <see cref="Math.Round(decimal,
/// int, MidpointRounding)"/>.</description></item>
/// <item><description><c>Env.ZERO</c>/<c>BigDecimal.ZERO</c> → <see cref="decimal.Zero"/> (the port's
/// <see cref="Env"/> declares no <c>ZERO</c>); <c>StringBuffer</c> → <see cref="StringBuilder"/>.</description></item>
/// <item><description>Java compares <c>BigDecimal.signum()</c>; because the port's amounts are nullable the private
/// <see cref="OrZero"/> accessor applies Java's "columns are never null" assumption explicitly.</description></item>
/// <item><description><c>AtomicReference&lt;BigDecimal&gt;</c> and the <c>stream().forEach()</c> of
/// <c>getParentActualCostByCostType</c> → a plain local accumulator and a <c>foreach</c> loop.</description></item>
/// <item><description>Java's <c>protected transient CLogger log</c> instance field is a <see langword="protected"/>
/// <see langword="static"/> <see cref="CLogger"/> here so that the static substitute helpers can log as well.</description></item>
/// <item><description>No explicit constructor is declared (Java has none either): the implicit parameterless one is what
/// <see cref="CostEngineFactory"/> instantiates.</description></item>
/// </list>
/// <para>Unported neighbour classes and how they are handled:</para>
/// <list type="bullet">
/// <item><description><c>org.compiere.model.MTransaction</c> is not ported. Every signature and local that takes a
/// transaction uses the generated <see cref="X_M_Transaction"/> instead (the substitution <c>MCostDetail</c> and the
/// costing methods already make). Its three helpers used here are reproduced with the same queries:
/// <c>getByDocumentLine</c> by <see cref="GetTransactionByDocumentLine"/>, <c>getByInOutLine</c> by
/// <see cref="GetTransactionsByInOutLine"/> (including the <c>M_InOutLineMA</c> split) and its private
/// <c>get(MInOutLine, M_ASI_ID)</c> by <see cref="GetTransactionByInOutLine"/>.
/// <c>MTransaction.getM_Warehouse_ID()</c> (locator → warehouse) is <see cref="GetWarehouseID"/>.</description></item>
/// <item><description><c>org.adempiere.engine.CostingMethodFactory</c> is not ported. It is implemented inline:
/// <see cref="GetCostingMethod"/> resolves the <c>ICostingMethod</c> from the built-in map
/// (Fifo/Lifo → <see cref="FifoLifoCostingMethod"/>, AverageInvoice → <see cref="AverageInvoiceCostingMethod"/>,
/// AveragePO → <see cref="AveragePOCostingMethod"/>, LastInvoice → <see cref="LastInvoiceCostingMethod"/>,
/// LastPOPrice → <see cref="LastPOPriceCostingMethod"/>, StandardCosting → <see cref="StandardCostingMethod"/>) and,
/// like the Java factory constructor, overrides the map with the active <c>M_CostType.Classname</c> types resolved
/// through <see cref="Type.GetType(string)"/> and <see cref="Activator.CreateInstance(Type)"/>; unresolvable class names
/// raise the same <see cref="AdempiereException"/>. Because the port's tables still store Java class names, a
/// <c>Classname</c> that is not a .NET type name resolvable in this assembly fails exactly like Java's
/// <c>ClassNotFoundException</c> path (documented gap).</description></item>
/// <item><description>The document classes (<c>MInOut</c>, <c>MInOutLine</c>, <c>MInventory</c>, <c>MInventoryLine</c>,
/// <c>MMovement</c>, <c>MMovementLine</c>, <c>MProduction</c>, <c>MProductionLine</c>, <c>MProjectIssue</c>,
/// <c>MMatchPO</c>, <c>MMatchInv</c>) are not ported. Their rows are loaded generically with
/// <c>MTable.Get(ctx, "&lt;Table&gt;")?.GetPO(id, trx)</c> (see <see cref="GetRow"/>, <see cref="GetParentRow"/>,
/// <see cref="LoadModel"/>) and their columns are read through <see cref="PO"/>'s generic accessors
/// (<see cref="GetColumnInt"/>, <see cref="GetColumnDecimal"/>, <see cref="GetColumnDateTime"/>). Their
/// <c>instanceof</c> tests become table-name comparisons (<see cref="IsTable(IDocumentLine, string)"/> and
/// <see cref="IsTable(PO, string)"/>). <c>MInOutLine.getDateAcct()</c> (parent <c>DateAcct</c>) and
/// <c>MInventoryLine/MMovementLine.getDateAcct()</c> (parent <c>MovementDate</c>) are reproduced by reading the header
/// columns. <c>MLandedCostAllocation</c> is likewise not ported: <c>getCostDetailForLandedCostAllocation</c> receives
/// the allocation as <see cref="IDocumentLine"/> (the interface it implements in Java) and reads its
/// <c>M_InOutLine_ID</c>/<c>M_CostElement_ID</c> columns generically.</description></item>
/// <item><description><c>MProductionLine.isParent()</c> and <c>MProduction.getLines()</c> are reproduced by
/// <see cref="IsProductionLineParent"/> and <see cref="GetProductionLines"/> (same <c>M_Production_ID=? ORDER BY
/// Line</c> query). <c>MProductionLine.getM_Production()</c> (plan → production) is
/// <see cref="GetProductionOfLine"/>.</description></item>
/// <item><description><c>MCostDetail.getCostByModel(...)</c> requires an <see cref="IDocumentLine"/>, which Java's
/// <c>MProductionLine</c> is but the generated <c>X_M_ProductionLine</c> is not. The same
/// <c>SUM(Amt+AmtLL)</c> of the cost details of the production line is executed by
/// <see cref="GetCostByModelForProductionLine"/> (identical where clause, client filter included).</description></item>
/// <item><description><c>Query.sum(...)</c> is not ported; <see cref="SumAggregate"/> builds the equivalent
/// <c>SELECT SUM(...)</c> with the client filter of <c>Query.setClient_ID()</c> and executes it through
/// <c>DB.GetSQLValueBDEx</c> (the same substitution <c>MCostDetail</c> makes).</description></item>
/// <item><description><c>MMatchPO.getInOutLine(MInOutLine)</c> and <c>MMatchInv.getInOutLine(MInOutLine)</c> are
/// reproduced by <see cref="GetInOutLineMatches"/> (the first with <c>setClient_ID</c>, the second without, as in
/// Java).</description></item>
/// <item><description><c>MClient.getC_Currency_ID()</c> (which reads the client info) becomes
/// <c>MClientInfo.Get(ctx).GetC_Currency_ID()</c>, the next hop of the Java chain; that member is itself a documented
/// gap of the port and currently returns 0, so the rate lookup of
/// <see cref="GetParentActualCostByCostType(MAcctSchema, int, int, X_PP_Cost_Collector)"/> bases on currency 0.</description></item>
/// <item><description><c>MAcctSchema.getM_CostType()</c> has no ported accessor; it is
/// <c>MCostType.Get(ctx, accountSchema.M_CostType_ID, trxName)</c>, the body of the Java method.</description></item>
/// <item><description><c>I_M_CostType</c>/<c>I_M_CostElement</c>/<c>I_M_Production</c> parameter types of Java are the
/// concrete <see cref="MCostType"/>/<see cref="MCostElement"/> (and a generic <see cref="PO"/> for the production)
/// here, because the generated <c>X_*</c> classes of this port do not implement the generated domain interfaces.
/// The other Java <c>I_*</c> references are only used for their table constants.</description></item>
/// <item><description>Constants that the generated domain classes of this port do not emit are private constants with
/// the Java values: <c>MOVEMENTTYPE_CustomerReturns</c>, <c>MOVEMENTTYPE_MovementFrom</c>,
/// <c>COSTCOLLECTORTYPE_MaterialReceipt</c>, <c>PRODUCTTYPE_Item</c>/<c>PRODUCTTYPE_Resource</c> and
/// <c>DOCBASETYPE_MatchInvoice</c>/<c>DOCBASETYPE_MatchPO</c>/<c>DOCBASETYPE_MaterialProduction</c>.</description></item>
/// <item><description><c>RoundingMode.HALF_DOWN</c> (Java line 182) has no <see cref="MidpointRounding"/> equivalent;
/// <see cref="RoundHalfDown"/> implements "nearest, ties toward zero" exactly.</description></item>
/// <item><description><c>DB.executeUpdate(sql, params, false, trxName)</c> → <c>DB.ExecuteUpdate(sql, params,
/// trxName)</c> (the port has no "ignore error" flag); <c>System.out.println</c> →
/// <see cref="Console.WriteLine(string)"/>. Java's stray semicolon in the PP cost collector branch of
/// <see cref="ClearAccounting(MAcctSchema, X_M_Transaction)"/> (<c>if (...); return;</c>) has no behavioural effect in
/// that last branch and is written as a plain conditional.</description></item>
/// <item><description>Java's duplicate/inconsistent table array entry (the id array lists
/// <c>I_M_Product</c> while the name array lists <c>I_M_Production</c> at index 3) is preserved for fidelity; the
/// arrays are public data and are not consumed by this class.</description></item>
/// <item><description>No member of the Java class is omitted; the unused <c>description</c> builder of
/// <c>createCostDetail(MTransaction, IDocumentLine)</c> is kept as in Java.</description></item>
/// </list>
/// </remarks>
public class CostEngine
{
    /// <summary>Logger of the cost engine.</summary>
    /// <remarks>
    /// Java declares it as a <see langword="protected"/> instance field initialized with
    /// <c>CLogger.getCLogger(getClass())</c>; it is <see langword="static"/> here so the static substitute helpers can
    /// log, and <see cref="object.GetType"/> cannot be used in a field initializer.
    /// </remarks>
    protected static readonly CLogger log = CLogger.GetCLogger(typeof(CostEngine));

    /// <summary>AD_Table_ID's of the costed documents.</summary>
    /// <remarks>Java's <c>public final static int[]</c>.</remarks>
    public static readonly int[] documentsTableID =
    [
        I_M_InOut.Table_ID,
        I_M_Inventory.Table_ID,
        I_M_Movement.Table_ID,
        I_M_Product.Table_ID,
        I_C_ProjectIssue.Table_ID,
        I_PP_Cost_Collector.Table_ID,
        I_M_MatchPO.Table_ID,
        I_M_MatchInv.Table_ID,
    ];

    /// <summary>Table names of the costed documents.</summary>
    /// <remarks>
    /// Java's <c>public final static String[]</c>. Index 3 is <c>M_Production</c> while the id array names
    /// <c>M_Product</c> at the same position, exactly as in Java.
    /// </remarks>
    public static readonly string[] documentsTableName =
    [
        I_M_InOut.Table_Name,
        I_M_Inventory.Table_Name,
        I_M_Movement.Table_Name,
        I_M_Production.Table_Name,
        I_C_ProjectIssue.Table_Name,
        I_PP_Cost_Collector.Table_Name,
        I_M_MatchPO.Table_Name,
        I_M_MatchInv.Table_Name,
    ];

    /// <summary>Reference-list value of the <c>MovementType</c> of a customer return transaction.</summary>
    /// <remarks>The generated <see cref="X_M_Transaction"/> does not declare the <c>MOVEMENTTYPE_*</c> constants.</remarks>
    private const string MovementType_CustomerReturns = "C+";

    /// <summary>Reference-list value of the <c>MovementType</c> of a movement-from transaction.</summary>
    /// <remarks>The generated <see cref="X_M_Transaction"/> does not declare the <c>MOVEMENTTYPE_*</c> constants.</remarks>
    private const string MovementType_MovementFrom = "M-";

    /// <summary>Reference-list value of the <c>CostCollectorType</c> of a PP material receipt.</summary>
    /// <remarks>The generated <see cref="X_PP_Cost_Collector"/> does not declare the <c>COSTCOLLECTORTYPE_*</c>
    /// constants.</remarks>
    private const string CostCollectorType_MaterialReceipt = "100";

    /// <summary>Reference-list value of <c>M_Product.ProductType</c> for stocked goods.</summary>
    /// <remarks>The generated <see cref="X_M_Product"/> does not declare the <c>PRODUCTTYPE_*</c> constants.</remarks>
    private const string ProductType_Item = "I";

    /// <summary>Reference-list value of <c>M_Product.ProductType</c> for resources.</summary>
    /// <remarks>See <see cref="ProductType_Item"/>.</remarks>
    private const string ProductType_Resource = "R";

    /// <summary>Document base type used to test the open period of an invoice match.</summary>
    /// <remarks>The generated <see cref="X_C_PeriodControl"/> does not declare the <c>DOCBASETYPE_*</c> constants.</remarks>
    private const string DocBaseType_MatchInvoice = "MXI";

    /// <summary>Document base type used to test the open period of a purchase order match.</summary>
    /// <remarks>See <see cref="DocBaseType_MatchInvoice"/>.</remarks>
    private const string DocBaseType_MatchPO = "MXP";

    /// <summary>Document base type used to test the open period of a material production.</summary>
    /// <remarks>See <see cref="DocBaseType_MatchInvoice"/>.</remarks>
    private const string DocBaseType_MaterialProduction = "MMP";

    /// <summary>
    /// Built-in and configured costing methods, keyed by <c>M_CostType.CostingMethod</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for the singleton map of the unported <c>org.adempiere.engine.CostingMethodFactory</c>; the map is
    /// built lazily, exactly once, with the same built-ins and the same scan of the active cost types.
    /// </remarks>
    private static readonly Lazy<Dictionary<string, Type>> s_costingMethods = new(CreateCostingMethodMap);

    /// <summary>Gets the seed cost of a product from its current purchase-product data.</summary>
    /// <remarks>
    /// <c>MProductPO.getOfProduct</c> is the ported accessor; <c>isCurrentVendor</c> is the generated
    /// <c>"Y"</c>/<c>"N"</c> flag and the nullable prices are treated as zero instead of throwing, as Java's
    /// <c>BigDecimal</c> columns never are.
    /// </remarks>
    /// <param name="context">Context.</param>
    /// <param name="productId">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The seed cost, or zero when the product has no current vendor price.</returns>
    public static decimal GetSeedCost(IDictionary<string, object?> context, int productId, string? trxName)
    {
        var costThisLevel = decimal.Zero;
        foreach (var productPO in MProductPO.GetOfProduct(context, productId, trxName))
        {
            if ("Y".Equals(productPO.IsCurrentVendor, StringComparison.Ordinal))
            {
                if (OrZero(productPO.PriceLastInv) != decimal.Zero)
                {
                    costThisLevel = OrZero(productPO.PriceLastInv);
                }
                else if (OrZero(productPO.PriceLastPO) != decimal.Zero)
                {
                    costThisLevel = OrZero(productPO.PriceLastPO);
                }
                else if (OrZero(productPO.PricePO) != decimal.Zero)
                {
                    costThisLevel = OrZero(productPO.PricePO);
                }
                else
                {
                    costThisLevel = OrZero(productPO.PriceList);
                }

                return costThisLevel;
            }
        }

        return costThisLevel;
    }

    /// <summary>
    /// Gets the actual cost of the parent product of a cost collector, based on cost type and cost element.
    /// </summary>
    /// <remarks>
    /// <para><c>MTransaction</c> is not ported: the delivered quantity is summed with
    /// <see cref="SumAggregate"/> (Java's <c>Query.sum</c>) on <c>M_Transaction</c>. The
    /// <c>AtomicReference</c>/<c>stream</c> accumulation is a plain local. Java's <c>HALF_DOWN</c> division is
    /// <see cref="RoundHalfDown"/>; a <c>null</c> rate leaves the cost unchanged as in Java.</para>
    /// <para><c>MClient.getC_Currency_ID()</c> is <c>MClientInfo.Get(ctx).GetC_Currency_ID()</c> (see the class
    /// remarks).</para>
    /// </remarks>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="costElementId">Cost element.</param>
    /// <param name="costCollector">PP cost collector whose parent order is costed.</param>
    /// <returns>The actual cost per delivered unit, in the accounting schema currency.</returns>
    public static decimal GetParentActualCostByCostType(MAcctSchema accountSchema, int costTypeId, int costElementId,
        X_PP_Cost_Collector costCollector)
    {
        var whereClause = new StringBuilder()
            .Append(MCostDetail.COLUMNNAME_C_AcctSchema_ID).Append("=? AND ")
            .Append(MCostDetail.COLUMNNAME_M_CostType_ID).Append("=? AND ")
            .Append(MCostDetail.COLUMNNAME_M_CostElement_ID).Append("=? AND ")
            .Append(MCostDetail.COLUMNNAME_PP_Cost_Collector_ID)
            .Append(" IN (SELECT PP_Cost_Collector_ID FROM PP_Cost_Collector cc WHERE cc.PP_Order_ID=? AND ")
            .Append(" cc.CostCollectorType <> '").Append(CostCollectorType_MaterialReceipt).Append("')");

        var componentsIssue = new Query(costCollector.GetCtx(), MCostDetail.Table_Name, whereClause.ToString(),
                costCollector.Get_TrxName())
            .SetClient_ID()
            .SetParameters(accountSchema.C_AcctSchema_ID, costTypeId, costElementId, costCollector.PP_Order_ID)
            .List<MCostDetail>();

        var actualCost = decimal.Zero;
        foreach (var costDetail in componentsIssue)
        {
            if (OrZero(costDetail.Qty) < decimal.Zero)
            {
                actualCost -= OrZero(costDetail.Amt) + OrZero(costDetail.AmtLL);
            }
            else
            {
                actualCost += OrZero(costDetail.Amt) + OrZero(costDetail.AmtLL);
            }
        }

        whereClause = new StringBuilder();
        whereClause
            .Append(" EXISTS (SELECT 1 FROM PP_Cost_Collector cc ")
            .Append(" WHERE PP_Cost_Collector_ID=M_Transaction.PP_Cost_Collector_ID AND cc.PP_Order_ID=? AND cc.M_Product_ID=? )");
        var qtyDelivered = SumAggregate(I_M_Transaction.Table_Name, X_M_Transaction.COLUMNNAME_MovementQty,
            whereClause.ToString(),
            [costCollector.PP_Order_ID, costCollector.M_Product_ID],
            costCollector.GetCtx(), costCollector.Get_TrxName());

        // Java's null test on the accumulated cost is vacuous (it starts from BigDecimal.ZERO); the nullable
        // quantity is treated as zero, where Java would throw on the signum() of a null aggregate.
        if (OrZero(qtyDelivered) != decimal.Zero)
        {
            actualCost = RoundHalfDown(actualCost / OrZero(qtyDelivered), accountSchema.GetCostingPrecision());
        }

        var conversionTypeId = MConversionType.GetDefault(costCollector.AD_Client_ID);
        var currencyId = MClientInfo.Get(costCollector.GetCtx()).GetC_Currency_ID();
        var rate = MConversionRate.GetRate(currencyId, currencyId, costCollector.DateAcct, conversionTypeId,
            costCollector.AD_Client_ID, costCollector.AD_Org_ID);
        if (rate is not null)
        {
            actualCost *= rate.Value;
            if (DecimalScale(actualCost) > accountSchema.GetCostingPrecision())
            {
                actualCost = Math.Round(actualCost, accountSchema.GetCostingPrecision(),
                    MidpointRounding.AwayFromZero);
            }
        }

        return actualCost;
    }

    /// <summary>
    /// Gets the actual cost of the parent product of a production, based on cost type and cost element (BOM cost).
    /// </summary>
    /// <remarks>
    /// <para><c>MProduction</c>/<c>MProductionLine</c> are not ported: the production is received as the generic
    /// <see cref="PO"/> of its row and its lines are the generated <see cref="X_M_ProductionLine"/> records of the same
    /// <c>M_Production_ID</c> ordered by <c>Line</c> (<see cref="GetProductionLines"/>), the query Java's
    /// <c>MProduction.getLines()</c> runs.</para>
    /// <para><c>productionLine.getM_Product().getProductType()</c> is read from the product record;
    /// <c>getM_Locator().getM_Warehouse_ID()</c> resolves the locator. <c>MCostDetail.getCostByModel(...)</c> cannot
    /// take the generated production line (it is not an <see cref="IDocumentLine"/>), so
    /// <see cref="GetCostByModelForProductionLine"/> sums the same amount columns.</para>
    /// </remarks>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="costType">Cost type.</param>
    /// <param name="costElement">Cost element.</param>
    /// <param name="production">Production header row.</param>
    /// <returns>The unit cost per production quantity, zero when no line has a cost.</returns>
    public static decimal GetParentActualCostByCostType(MAcctSchema accountSchema, MCostType costType,
        MCostElement costElement, PO production)
    {
        //	Get BOM Cost - Sum of individual lines
        var totalCost = decimal.Zero;
        foreach (var productionLine in GetProductionLines(production))
        {
            if (IsProductionLineParent(productionLine))
            {
                continue;
            }

            var productType = MProduct.Get(productionLine.GetCtx(), productionLine.M_Product_ID)?.ProductType;

            var cost = decimal.Zero;

            if (string.Equals(ProductType_Item, productType, StringComparison.Ordinal))
            {
                cost = GetCostByModelForProductionLine(accountSchema.C_AcctSchema_ID, costType.M_CostType_ID,
                    costElement.M_CostElement_ID, productionLine) ?? decimal.Zero;
            }
            else if (string.Equals(ProductType_Resource, productType, StringComparison.Ordinal))
            {
                var locator = MLocator.Get(productionLine.GetCtx(), productionLine.M_Locator_ID);
                var costDimension = MCost.ValidateCostForCostType(accountSchema, costType, costElement,
                    productionLine.M_Product_ID, productionLine.AD_Org_ID, locator?.M_Warehouse_ID ?? 0,
                    productionLine.M_AttributeSetInstance_ID, productionLine.Get_TrxName());

                if (OrZero(costDimension.CurrentCostPrice) != decimal.Zero)
                {
                    var movementQty = OrZero(productionLine.MovementQty);
                    cost = OrZero(costDimension.CurrentCostPrice) * -movementQty;
                }
            }

            if (cost != decimal.Zero)
            {
                totalCost += cost;
            }
        }

        var unitCost = decimal.Zero;
        var productionQty = OrZero(GetColumnDecimal(production, "ProductionQty"));
        if (productionQty != decimal.Zero && totalCost != decimal.Zero)
        {
            unitCost = Divide(totalCost, productionQty, accountSchema.GetCostingPrecision());
        }

        return unitCost;
    }

    /// <summary>Rounds a cost price to the costing precision of an accounting schema.</summary>
    /// <remarks>
    /// Java's <c>price.setScale(precision, RoundingMode.HALF_UP)</c> is only applied when the value has more decimals
    /// than the precision; a <see langword="null"/> price is treated as zero (Java would throw).
    /// </remarks>
    /// <param name="price">Cost price.</param>
    /// <param name="accountSchemaId">Accounting schema (supplies the precision).</param>
    /// <returns>The rounded price.</returns>
    public static decimal? RoundCost(decimal? price, int accountSchemaId)
    {
        // Fix Cost Precision
        var precision = MAcctSchema.Get(Env.GetCtx(), accountSchemaId).GetCostingPrecision();
        var priceRounded = OrZero(price);
        if (DecimalScale(priceRounded) > precision)
        {
            priceRounded = Math.Round(priceRounded, precision, MidpointRounding.AwayFromZero);
        }

        return priceRounded;
    }

    /// <summary>Generates the cost details of a material transaction for every schema, cost type and cost element.</summary>
    /// <remarks>
    /// <c>MTransaction</c> → <see cref="X_M_Transaction"/>; <c>new ArrayList(Arrays.asList(...))</c> →
    /// <c>new List&lt;MAcctSchema&gt;(array)</c>; the cost type active flag is the generated <c>"Y"</c>/<c>"N"</c>
    /// string; <c>MClient.isCostImmediate()</c> is the generated <c>IsCostImmediate</c> flag.
    /// </remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line, or <see langword="null"/> when the transaction has none.</param>
    public void CreateCostDetail(X_M_Transaction transaction, IDocumentLine? model)
    {
        var client = MClient.Get(transaction.GetCtx());
        var description = new StringBuilder();
        if (model is not null && model.GetDescription() is not null && !global::Compiere.Util.Util.IsEmpty(model.GetDescription(), true))
        {
            description.Append(model.GetDescription()!);
        }

        if (model is not null)
        {
            description.Append(model.IsSOTrx() ? "(|->)" : "(|<-)");
        }

        var acctSchemas = new List<MAcctSchema>(MAcctSchema.GetClientAcctSchema(transaction.GetCtx(),
            transaction.AD_Client_ID, transaction.Get_TrxName()));

        var costElements = MCostElement.GetCostElement(transaction.GetCtx(), transaction.Get_TrxName());
        var costTypes = MCostType.Get(transaction.GetCtx(), transaction.Get_TrxName());
        var costImmediate = "Y".Equals(client.IsCostImmediate, StringComparison.Ordinal);
        foreach (var accountSchema in acctSchemas)
        {
            foreach (var costType in costTypes)
            {
                if (!"Y".Equals(costType.IsActive, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var costElement in costElements)
                {
                    CreateCostDetail(accountSchema, costType, costElement, transaction, model!, costImmediate);
                }
            }
        }
    }

    /// <summary>Creates the cost detail of one transaction for one cost dimension.</summary>
    /// <remarks>
    /// <para>Substitutions (see the class remarks): <c>MTransaction</c> → <see cref="X_M_Transaction"/>;
    /// <c>MMatchInv</c>/<c>MMatchPO</c>/<c>MInventoryLine</c>/<c>MMovementLine</c>/<c>MInOutLine</c>/
    /// <c>MLandedCostAllocation</c>/<c>MProductionLine</c> <c>instanceof</c> tests → table-name comparisons;
    /// <c>X_PP_Cost_Collector</c> is reloaded by id instead of cast; the inventory and production line columns are read
    /// through the generic <see cref="PO"/> accessors; <c>model.isSOTrx()</c> is <see cref="IDocumentLine.IsSOTrx"/>.</para>
    /// <para>Java line 403's second <c>if</c> is a new statement (the misleading indentation does not nest it under the
    /// first one); the same flat sequence is kept. Java's null checks on non-null <c>BigDecimal</c> results and its
    /// <c>getCurrentCostPrice()</c> of a cost record are <see cref="OrZero"/> asks.</para>
    /// <para>The model is declared non-nullable as in Java (it is dereferenced by the <c>instanceof</c> chain); it may
    /// only be <see langword="null"/> when <paramref name="force"/> is <see langword="false"/>, because Java returns
    /// before the first use of the model in that case.</para>
    /// </remarks>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="costType">Cost type.</param>
    /// <param name="costElement">Cost element.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line being costed.</param>
    /// <param name="force">Whether the cost detail may be created immediately (Java's <c>client.isCostImmediate()</c>).
    /// </param>
    public void CreateCostDetail(MAcctSchema accountSchema, MCostType costType, MCostElement costElement,
        X_M_Transaction transaction, IDocumentLine model, bool force)
    {
        if (!force)
        {
            return;
        }

        var costThisLevel = decimal.Zero;
        var costLowLevel = decimal.Zero;
        var costingLevel = MProduct.Get(transaction.GetCtx(), transaction.M_Product_ID)!
            .GetCostingLevel(accountSchema, transaction.AD_Org_ID);

        // The Change of price in the Invoice Line is not generated cost
        // adjustment for Average PO Costing method
        if (IsTable(model, "M_MatchInv")
            && MCostType.COSTINGMETHOD_AveragePO.Equals(costType.CostingMethod))
        {
            return;
        }

        // The Change of price in the Invoice Line is not generated cost
        // adjustment for Average PO Costing method
        if (IsTable(model, "M_MatchPO")
            && MCostType.COSTINGMETHOD_AverageInvoice.Equals(costType.CostingMethod))
        {
            return;
        }

        if (IsTable(model, "C_LandedCostAllocation"))
        {
            costThisLevel = OrZero(model.GetPriceActual());
        }

        var cost = MCost.ValidateCostForCostType(accountSchema, costType, costElement, transaction.M_Product_ID,
            transaction.AD_Org_ID, GetWarehouseID(transaction), transaction.M_AttributeSetInstance_ID,
            transaction.Get_TrxName());

        // get the cost for positive transaction
        if ((MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType)
             || MCostElement.COSTELEMENTTYPE_LandedCost.Equals(costElement.CostElementType))
            && (transaction.MovementType?.Contains('+') ?? false)
            && !MCostType.COSTINGMETHOD_StandardCosting.Equals(costType.CostingMethod))
        {
            if (IsTable(model, "M_MovementLine")
                || IsTable(model, "M_InventoryLine")
                || (IsTable(model, "M_InOutLine") && MovementType_CustomerReturns.Equals(transaction.MovementType)))
            {
                costThisLevel = GetCostThisLevel(accountSchema, costType, costElement, transaction, model,
                    costingLevel) ?? decimal.Zero;
                costLowLevel = GetCostLowLevel(accountSchema, costType, costElement, transaction, model,
                    costingLevel) ?? decimal.Zero;
                if (IsTable(model, "M_InventoryLine"))
                {
                    var inventoryLine = LoadModel(model);
                    // If cost this level is zero and is a physical inventory then
                    // try get cost from physical inventory
                    if (costThisLevel == decimal.Zero
                        && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
                    {
                        // Use the current cost only for Physical Inventory
                        if (OrZero(GetColumnDecimal(inventoryLine, "QtyInternalUse")) == decimal.Zero
                            && GetColumnDecimal(inventoryLine, "CurrentCostPrice") is { } currentCostPrice
                            && currentCostPrice > decimal.Zero)
                        {
                            costThisLevel = ConvertCostToSchemaCurrency(accountSchema, model,
                                model.GetPriceActualCurrency()) ?? decimal.Zero;
                        }

                        if (costThisLevel == decimal.Zero)
                        {
                            costThisLevel = GetCostThisLevel(accountSchema, costType, costElement, transaction, model,
                                costingLevel) ?? decimal.Zero;
                        }
                    }

                    // If cost Low level is zero and is a physical inventory then
                    // try get cost low level from physical inventory
                    if (costLowLevel == decimal.Zero
                        && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
                    {
                        // Use the current cost only for Physical Inventory
                        if (OrZero(GetColumnDecimal(inventoryLine, "QtyInternalUse")) == decimal.Zero
                            && GetColumnDecimal(inventoryLine, "CurrentCostPriceLL") is { } currentCostPriceLL
                            && currentCostPriceLL > decimal.Zero)
                        {
                            costLowLevel = ConvertCostToSchemaCurrency(accountSchema, model, currentCostPriceLL)
                                           ?? decimal.Zero;
                        }

                        if (costLowLevel == decimal.Zero)
                        {
                            costLowLevel = GetCostLowLevel(accountSchema, costType, costElement, transaction, model,
                                costingLevel) ?? decimal.Zero;
                        }
                    }
                }

                // Get cost from movement from if it > that zero replace cost This Level
                if (IsTable(model, "M_MovementLine"))
                {
                    var transactionFrom = GetTransactionByDocumentLine(model, MovementType_MovementFrom);
                    var costMovementFrom = GetCostThisLevel(accountSchema, costType, costElement,
                        transactionFrom ?? transaction, model, costingLevel) ?? decimal.Zero;
                    if (costMovementFrom > decimal.Zero)
                    {
                        costThisLevel = costMovementFrom;
                    }

                    var costMovementFromLL = GetCostLowLevel(accountSchema, costType, costElement,
                        transactionFrom ?? transaction, model, costingLevel) ?? decimal.Zero;
                    if (costMovementFromLL > decimal.Zero)
                    {
                        costLowLevel = costMovementFromLL;
                    }
                }
            }
            else if (MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
            {
                costThisLevel = ConvertCostToSchemaCurrency(accountSchema, model, model.GetPriceActualCurrency())
                                ?? decimal.Zero;
            }
        }

        if (!MCostType.COSTINGMETHOD_StandardCosting.Equals(costType.CostingMethod))
        {
            if (IsTable(model, I_PP_Cost_Collector.Table_Name))
            {
                // Java casts the document line; the generated cost collector is reloaded by the line id.
                var costCollector = new X_PP_Cost_Collector(model.GetCtx(), model.GetID(), model.Get_TrxName());
                if (string.Equals(CostCollectorType_MaterialReceipt, costCollector.CostCollectorType,
                        StringComparison.Ordinal))
                {
                    // get Actual Cost for Cost Type and Cost Element
                    costThisLevel = GetCostThisLevel(accountSchema, costType, costElement, transaction, model,
                        costingLevel) ?? decimal.Zero;
                    costLowLevel = GetParentActualCostByCostType(accountSchema, costType.M_CostType_ID,
                        costElement.M_CostElement_ID, costCollector);
                }
            }

            if (IsTable(model, "M_ProductionLine"))
            {
                var productionLine = LoadModel(model);
                var isParent = IsProductionLineParent(productionLine);
                if (isParent)
                {
                    costThisLevel = GetParentActualCostByCostType(accountSchema, costType, costElement,
                        GetProductionOfLine(productionLine)!);
                }

                if (costThisLevel == decimal.Zero)
                {
                    costThisLevel = OrZero(cost.CurrentCostPrice);
                }

                if (costThisLevel == decimal.Zero
                    && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
                {
                    costThisLevel = GetSeedCost(transaction.GetCtx(), transaction.M_Product_ID,
                        transaction.Get_TrxName());
                }

                // Material Receipt for Production light
                if (isParent)
                {
                    // get Actual Cost for Cost Type and Cost Element
                    // if the product is purchase then no use low level
                    var product = MProduct.Get(transaction.GetCtx(), GetColumnInt(productionLine, "M_Product_ID"));
                    if (!"Y".Equals(product?.IsPurchased, StringComparison.Ordinal))
                    {
                        costLowLevel = costThisLevel;
                        costThisLevel = decimal.Zero;
                    }
                }
                else if (OrZero(GetColumnDecimal(productionLine, "MovementQty")) < decimal.Zero)
                {
                    costLowLevel = decimal.Zero;
                }
            }
        }
        else if (MCostType.COSTINGMETHOD_StandardCosting.Equals(costType.CostingMethod))
        {
            costThisLevel = OrZero(cost.CurrentCostPrice);
            costLowLevel = OrZero(cost.CurrentCostPriceLL);
            //Define Cost Inventory Line
            if (IsTable(model, "M_InventoryLine"))
            {
                var inventoryLine = LoadModel(model);
                //Define Current Cost Level
                if (costThisLevel == decimal.Zero
                    && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
                {
                    // Use the current cost only for Physical Inventory
                    if (OrZero(GetColumnDecimal(inventoryLine, "QtyInternalUse")) == decimal.Zero
                        && GetColumnDecimal(inventoryLine, "CurrentCostPrice") is { } currentCostPrice
                        && currentCostPrice > decimal.Zero)
                    {
                        costThisLevel = ConvertCostToSchemaCurrency(accountSchema, model,
                            model.GetPriceActualCurrency()) ?? decimal.Zero;
                        cost.SetCurrentCostPrice(costThisLevel);
                        cost.SaveEx();
                    }

                    if (costThisLevel == decimal.Zero)
                    {
                        costThisLevel = GetCostThisLevel(accountSchema, costType, costElement, transaction, model,
                            costingLevel) ?? decimal.Zero;
                    }
                }

                //Define Current Cost Low Level
                if (costLowLevel == decimal.Zero
                    && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
                {
                    // Use the cost only for Physical Inventory
                    if (OrZero(GetColumnDecimal(inventoryLine, "QtyInternalUse")) == decimal.Zero
                        && GetColumnDecimal(inventoryLine, "CurrentCostPriceLL") is { } currentCostPriceLL
                        && currentCostPriceLL > decimal.Zero)
                    {
                        costLowLevel = ConvertCostToSchemaCurrency(accountSchema, model, currentCostPriceLL)
                                       ?? decimal.Zero;

                        cost.CurrentCostPriceLL = costLowLevel;
                        cost.SaveEx();
                    }

                    if (costLowLevel == decimal.Zero)
                    {
                        costLowLevel = GetCostLowLevel(accountSchema, costType, costElement, transaction, model,
                            costingLevel) ?? decimal.Zero;
                    }
                }
            }

            if (IsTable(model, "M_MovementLine"))
            {
                var transactionFrom = GetTransactionByDocumentLine(model, MovementType_MovementFrom);
                var costMovementFrom = GetCostThisLevel(accountSchema, costType, costElement,
                    transactionFrom ?? transaction, model, costingLevel) ?? decimal.Zero;
                if (costThisLevel == decimal.Zero
                    && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
                {
                    if (costMovementFrom > decimal.Zero)
                    {
                        costThisLevel = costMovementFrom;
                    }
                }

                if (costLowLevel == decimal.Zero
                    && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
                {
                    var costMovementFromLL = GetCostLowLevel(accountSchema, costType, costElement,
                        transactionFrom ?? transaction, model, costingLevel) ?? decimal.Zero;
                    if (costMovementFromLL > decimal.Zero)
                    {
                        costLowLevel = costMovementFromLL;
                    }
                }
            }

            if (costThisLevel == decimal.Zero
                && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
            {
                costThisLevel = GetSeedCost(transaction.GetCtx(), transaction.M_Product_ID,
                    transaction.Get_TrxName());
                if (costThisLevel == decimal.Zero)
                {
                    if (IsTable(model, "M_InOutLine") && !model.IsSOTrx())
                    {
                        costThisLevel = ConvertCostToSchemaCurrency(accountSchema, model,
                            model.GetPriceActualCurrency()) ?? decimal.Zero;
                    }
                }

                if (costThisLevel != decimal.Zero)
                {
                    cost.SetCurrentCostPrice(costThisLevel);
                    cost.SaveEx();
                }
            }

            if (costLowLevel != decimal.Zero)
            {
                cost.CurrentCostPriceLL = costLowLevel;
                cost.SaveEx();
            }
        }

        var method = GetCostingMethod(costType.CostingMethod);
        method.SetCostingMethod(accountSchema, transaction, model, cost, costThisLevel, costLowLevel,
            model.IsSOTrx());
        method.Process();
    }

    /// <summary>Converts a cost to the currency of the accounting schema.</summary>
    /// <remarks>
    /// Java's <c>acctSchema</c> parameter is unused there as well; the conversion is
    /// <c>MConversionRate.convertBase</c> with the document line's currency, date, conversion type and client/organization.
    /// </remarks>
    /// <param name="acctSchema">Accounting schema (unused, as in Java).</param>
    /// <param name="model">Document line (supplies the conversion attributes).</param>
    /// <param name="cost">Cost to convert.</param>
    /// <returns>The converted cost, or <see langword="null"/> when no rate exists.</returns>
    private static decimal? ConvertCostToSchemaCurrency(MAcctSchema acctSchema, IDocumentLine model, decimal? cost)
    {
        var totalCostThisLevel = MConversionRate.ConvertBase(
            model.GetCtx(),
            cost,
            model.C_Currency_ID,
            model.GetDateAcct(),
            model.C_ConversionType_ID,
            model.AD_Client_ID,
            model.AD_Org_ID);
        return totalCostThisLevel;
    }

    /// <summary>Creates the cost details of a landed cost allocation for all its transactions.</summary>
    /// <remarks>
    /// <c>MLandedCostAllocation</c> is not ported: the allocation is received as <see cref="IDocumentLine"/> (the
    /// interface it implements in Java) and its <c>M_InOutLine_ID</c>/<c>M_CostElement_ID</c> columns are read
    /// generically. <c>MTransaction.getByInOutLine</c> is <see cref="GetTransactionsByInOutLine"/>; the cost element
    /// is the cached <see cref="MCostElement"/>, as in the other ports of the costing closure.
    /// </remarks>
    /// <param name="allocation">Landed cost allocation.</param>
    public void CreateCostDetailForLandedCostAllocation(IDocumentLine allocation)
    {
        var inOutLineId = GetModelColumn(allocation, "M_InOutLine_ID");

        foreach (var transaction in GetTransactionsByInOutLine(allocation.GetCtx(), inOutLineId,
                     allocation.Get_TrxName()))
        {
            foreach (var accountSchema in MAcctSchema.GetClientAcctSchema(
                         allocation.GetCtx(), allocation.AD_Client_ID))
            {
                var costTypes = MCostType.Get(allocation.GetCtx(), allocation.Get_TrxName());

                foreach (var costType in costTypes)
                {
                    var costElement = MCostElement.Get(allocation.GetCtx(),
                        GetModelColumn(allocation, "M_CostElement_ID"));
                    CostEngineFactory.GetCostEngine(allocation.AD_Client_ID)
                        .CreateCostDetail(accountSchema, costType, costElement, transaction, allocation, true);
                }
            }
        }
    }

    /// <summary>Gets whether a cost element is an activity-controlled element.</summary>
    /// <remarks>
    /// Java takes <c>I_M_CostElement</c>; the generated cost element class of this port does not implement it, so the
    /// concrete <see cref="MCostElement"/> is used.
    /// </remarks>
    /// <param name="element">Cost element.</param>
    /// <returns><see langword="true"/> for resource, overhead, burden or outside-processing elements.</returns>
    public static bool IsActivityControlElement(MCostElement element)
    {
        var costElementType = element.CostElementType;
        return MCostElement.COSTELEMENTTYPE_Resource.Equals(costElementType)
               || MCostElement.COSTELEMENTTYPE_Overhead.Equals(costElementType)
               || MCostElement.COSTELEMENTTYPE_BurdenMOverhead.Equals(costElementType)
               || MCostElement.COSTELEMENTTYPE_OutsideProcessing.Equals(costElementType);
    }

    /// <summary>Gets the accounting schemas of a record that are not skipped by the only-org restriction.</summary>
    /// <param name="po">Any persistent object of the client/organization.</param>
    /// <returns>The applicable schemas.</returns>
    public static List<MAcctSchema> GetAcctSchema(PO po)
    {
        var adOrgId = po.GetAD_Org_ID();
        var ass = MAcctSchema.GetClientAcctSchema(po.GetCtx(), po.GetAD_Client_ID());
        var list = new List<MAcctSchema>(ass.Length);
        foreach (var as_ in ass)
        {
            if (!as_.IsSkipOrg(adOrgId))
            {
                list.Add(as_);
            }
        }

        return list;
    }

    /// <summary>Gets the id column of the cost detail of a document line.</summary>
    /// <remarks>
    /// The match-PO/match-invoice document lines point at their order line / invoice line instead of their own table;
    /// their <c>instanceof</c> tests are table-name comparisons.
    /// </remarks>
    /// <param name="model">Document line.</param>
    /// <returns>The id column name.</returns>
    public static string GetIDColumnName(IDocumentLine model)
    {
        var idColumnName = (model.Get_TableName() ?? "") + "_ID";
        if (IsTable(model, "M_MatchPO"))
        {
            idColumnName = I_C_OrderLine.COLUMNNAME_C_OrderLine_ID;
        }

        if (IsTable(model, "M_MatchInv"))
        {
            idColumnName = I_C_InvoiceLine.COLUMNNAME_C_InvoiceLine_ID;
        }

        return idColumnName;
    }

    /// <summary>Gets the id to store in the cost detail of a document line.</summary>
    /// <remarks>See <see cref="GetIDColumnName"/>; the line ids are read through the generic <see cref="PO"/>
    /// accessors.</remarks>
    /// <param name="model">Document line.</param>
    /// <returns>The record id, or the order line / invoice line id for the match document lines.</returns>
    public static int GetIDColumn(IDocumentLine model)
    {
        var id = model.GetID();

        if (IsTable(model, "M_MatchPO"))
        {
            id = GetModelColumn(model, "C_OrderLine_ID");
        }

        if (IsTable(model, "M_MatchInv"))
        {
            id = GetModelColumn(model, "C_InvoiceLine_ID");
        }

        return id;
    }

    /// <summary>Gets the cost price of this level from the last cost detail of a document line.</summary>
    /// <remarks>
    /// <c>MTransaction</c> → <see cref="X_M_Transaction"/>; the nullable amounts of the last cost detail are treated as
    /// zero; <c>divide(..., HALF_UP)</c> is <see cref="Divide"/>. The result is declared nullable because the callers
    /// combine it with nullable columns; Java's <c>BigDecimal</c> is never null here (zero is returned instead).
    /// </remarks>
    /// <param name="accountSchema">Accounting schema (supplies the costing precision).</param>
    /// <param name="costType">Cost type.</param>
    /// <param name="costElement">Cost element.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line.</param>
    /// <param name="costingLevel">Costing level of the product.</param>
    /// <returns>The unit cost of this level, zero when no last cost detail exists.</returns>
    public static decimal? GetCostThisLevel(MAcctSchema accountSchema, MCostType costType, MCostElement costElement,
        X_M_Transaction transaction, IDocumentLine model, string? costingLevel)
    {
        var costThisLevel = decimal.Zero;
        var lastCostDetail = MCostDetail.GetLastTransaction(model,
            transaction, accountSchema.C_AcctSchema_ID, costType.M_CostType_ID,
            costElement.M_CostElement_ID, model.GetDateAcct(), costingLevel);
        if (lastCostDetail is not null)
        {
            // Return of unit cost from last transaction
            // transaction quantity is different of zero
            // then cost this level is equal that:
            // (Total Cost transaction + cost adjustments) divide by transaction quantity
            if (OrZero(lastCostDetail.Qty) != decimal.Zero)
            {
                costThisLevel = Math.Abs(Divide(
                    OrZero(lastCostDetail.CostAmt) + OrZero(lastCostDetail.CostAdjustment),
                    OrZero(lastCostDetail.Qty), accountSchema.GetCostingPrecision()));
            }
            // return unit cost from last transaction
            // transaction quantity is zero
            // the cost this level is equal that:
            // (Total Cost Transaction + cost adjustments + accumulate cost) divide between on hand quantity
            else if (OrZero(lastCostDetail.CumulatedQty) + OrZero(lastCostDetail.Qty) != decimal.Zero)
            {
                costThisLevel = Math.Abs(Divide(
                    OrZero(lastCostDetail.CostAmt) + OrZero(lastCostDetail.CostAdjustment)
                                                       + OrZero(lastCostDetail.CumulatedAmt),
                    OrZero(lastCostDetail.CumulatedQty) + OrZero(lastCostDetail.Qty),
                    accountSchema.GetCostingPrecision()));

                return costThisLevel;
            }
            // Return of unit cost from inventory value
            // Cumulated quantity is different of zero
            // then cost this level is equal that:
            // (Total Cost transaction + cost adjustments + Cumulated amount) divide by On hand Quantity
            else if (OrZero(lastCostDetail.CumulatedQty) != decimal.Zero)
            {
                costThisLevel = Math.Abs(Divide(OrZero(lastCostDetail.CumulatedAmt),
                    OrZero(lastCostDetail.CumulatedQty), accountSchema.GetCostingPrecision()));

                return costThisLevel;
            }
        }

        return costThisLevel;
    }

    /// <summary>Gets the cost price of the lower level from the last cost detail of a document line.</summary>
    /// <remarks>
    /// The second-currency counterpart of <see cref="GetCostThisLevel"/>; same substitutions, including the nullable
    /// return type (Java's <c>BigDecimal</c> is never null here).
    /// </remarks>
    /// <param name="accountSchema">Accounting schema (supplies the costing precision).</param>
    /// <param name="costType">Cost type.</param>
    /// <param name="costElement">Cost element.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line.</param>
    /// <param name="costingLevel">Costing level of the product.</param>
    /// <returns>The unit cost of the lower level, zero when no last cost detail exists.</returns>
    public static decimal? GetCostLowLevel(MAcctSchema accountSchema, MCostType costType, MCostElement costElement,
        X_M_Transaction transaction, IDocumentLine model, string? costingLevel)
    {
        var costLowLevel = decimal.Zero;
        var lastCostDetail = MCostDetail.GetLastTransaction(model,
            transaction, accountSchema.C_AcctSchema_ID, costType.M_CostType_ID,
            costElement.M_CostElement_ID, model.GetDateAcct(), costingLevel);
        if (lastCostDetail is not null)
        {
            // Return of unit cost from last transaction
            // transaction quantity is different of zero
            // then cost this level is equal that:
            // (Total Cost transaction + cost adjustments) divide by transaction quantity
            if (OrZero(lastCostDetail.Qty) != decimal.Zero)
            {
                costLowLevel = Math.Abs(Divide(
                    OrZero(lastCostDetail.CostAmtLL) + OrZero(lastCostDetail.CostAdjustmentLL),
                    OrZero(lastCostDetail.Qty), accountSchema.GetCostingPrecision()));
            }
            // return unit cost from last transaction
            // transaction quantity is zero
            // the cost this level is equal that:
            // (Total Cost Transaction + cost adjustments + accumulate cost) divide between on hand quantity
            else if (OrZero(lastCostDetail.CumulatedQty) + OrZero(lastCostDetail.Qty) != decimal.Zero)
            {
                costLowLevel = Math.Abs(Divide(
                    OrZero(lastCostDetail.CostAmtLL) + OrZero(lastCostDetail.CostAdjustmentLL)
                                                         + OrZero(lastCostDetail.CumulatedAmtLL),
                    OrZero(lastCostDetail.CumulatedQty) + OrZero(lastCostDetail.Qty),
                    accountSchema.GetCostingPrecision()));

                return costLowLevel;
            }
            // Return of unit cost from inventory value
            // Cumulated quantity is different of zero
            // then cost this level is equal that:
            // (Total Cost transaction + cost adjustments + Cumulated amount) divide by On hand Quantity
            else if (OrZero(lastCostDetail.CumulatedQty) != decimal.Zero)
            {
                costLowLevel = Math.Abs(Divide(OrZero(lastCostDetail.CumulatedAmtLL),
                    OrZero(lastCostDetail.CumulatedQty), accountSchema.GetCostingPrecision()));

                return costLowLevel;
            }
        }

        return costLowLevel;
    }

    /// <summary>Clears the accounting of the documents a material transaction belongs to.</summary>
    /// <remarks>
    /// <para>Substitutions: <c>MTransaction</c> → <see cref="X_M_Transaction"/>; the in-out/inventory/movement/production
    /// document rows and the in-out matches are loaded generically (see the class remarks). The
    /// <c>MInOutLine.getParent()</c> call is the header row of the line's <c>M_InOut_ID</c> (or <c>M_Inventory_ID</c> /
    /// <c>M_Movement_ID</c>); <c>MProductionLine.getM_ProductionPlan().getM_Production()</c> is resolved through the plan.
    /// The <c>MProjectIssue</c> branch uses the line's <c>MovementDate</c>; the PP cost collector branch uses the
    /// generated <see cref="X_PP_Cost_Collector"/>.</para>
    /// <para>Java calls <c>accountSchema.getM_CostType()</c> in every branch; the identical cost type is resolved once
    /// here. Java's stray semicolon after the PP cost collector check (<c>if (...); return;</c>) is written as a plain
    /// conditional: it is the last branch, so the behaviour is the same.</para>
    /// </remarks>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="transaction">Material transaction.</param>
    public void ClearAccounting(MAcctSchema accountSchema, X_M_Transaction transaction)
    {
        var costType = MCostType.Get(accountSchema.GetCtx(), accountSchema.M_CostType_ID,
            accountSchema.Get_TrxName());

        if (transaction.M_InOutLine_ID > 0)
        {
            var line = GetRow(transaction.GetCtx(), "M_InOutLine", transaction.M_InOutLine_ID,
                transaction.Get_TrxName());
            var header = GetParentRow(line, "M_InOut", "M_InOut_ID");
            if (header is null)
            {
                return;
            }

            var dateAcct = GetColumnDateTime(header, "DateAcct");
            if (!ClearAccounting(accountSchema, costType, header, transaction.M_Product_ID, dateAcct))
            {
                return;
            }

            // get Purchase matches
            foreach (var match in GetInOutLineMatches(transaction.GetCtx(), "M_MatchPO",
                         transaction.M_InOutLine_ID, transaction.Get_TrxName(), onlyClientId: true))
            {
                if (!ClearAccounting(accountSchema, costType, match, transaction.M_Product_ID, dateAcct))
                {
                    return;
                }
            }

            // get invoice matches
            foreach (var match in GetInOutLineMatches(transaction.GetCtx(), "M_MatchInv",
                         transaction.M_InOutLine_ID, transaction.Get_TrxName(), onlyClientId: false))
            {
                if (!ClearAccounting(accountSchema, costType, match, transaction.M_Product_ID, dateAcct))
                {
                    return;
                }
            }
        }
        else if (transaction.C_ProjectIssue_ID > 0)
        {
            var line = GetRow(transaction.GetCtx(), "C_ProjectIssue", transaction.C_ProjectIssue_ID,
                transaction.Get_TrxName());
            if (line is null)
            {
                return;
            }

            if (!ClearAccounting(accountSchema, costType, line, transaction.M_Product_ID,
                    GetColumnDateTime(line, "MovementDate")))
            {
                return;
            }
        }
        else if (transaction.M_InventoryLine_ID > 0)
        {
            var line = GetRow(transaction.GetCtx(), "M_InventoryLine", transaction.M_InventoryLine_ID,
                transaction.Get_TrxName());
            var header = GetParentRow(line, "M_Inventory", "M_Inventory_ID");
            if (header is null)
            {
                return;
            }

            if (!ClearAccounting(accountSchema, costType, header, transaction.M_Product_ID,
                    GetColumnDateTime(header, "MovementDate")))
            {
                return;
            }
        }
        else if (transaction.M_MovementLine_ID > 0)
        {
            var line = GetRow(transaction.GetCtx(), "M_MovementLine", transaction.M_MovementLine_ID,
                transaction.Get_TrxName());
            var header = GetParentRow(line, "M_Movement", "M_Movement_ID");
            if (header is null)
            {
                return;
            }

            if (!ClearAccounting(accountSchema, costType, header, transaction.M_Product_ID,
                    GetColumnDateTime(header, "MovementDate")))
            {
                return;
            }
        }
        else if (transaction.M_ProductionLine_ID > 0)
        {
            var line = GetRow(transaction.GetCtx(), "M_ProductionLine", transaction.M_ProductionLine_ID,
                transaction.Get_TrxName());
            var plan = GetParentRow(line, "M_ProductionPlan", "M_ProductionPlan_ID");
            var production = GetParentRow(plan, "M_Production", "M_Production_ID");
            if (production is null)
            {
                return;
            }

            if (!ClearAccounting(accountSchema, costType, production, transaction.M_Product_ID,
                    GetColumnDateTime(production, "MovementDate")))
            {
                return;
            }
        }
        else if (transaction.PP_Cost_Collector_ID > 0)
        {
            var costCollector = new X_PP_Cost_Collector(transaction.GetCtx(), transaction.PP_Cost_Collector_ID,
                transaction.Get_TrxName());
            if (!ClearAccounting(accountSchema, costType, costCollector, costCollector.M_Product_ID,
                    costCollector.DateAcct))
            {
                return;
            }
        }
        else
        {
            log.Info("Document does not exist :" + transaction);
        }
    }

    /// <summary>Clears the accounting of one document when its period is open.</summary>
    /// <remarks>
    /// <para><c>instanceof</c> tests become table-name comparisons; <c>MPeriodControl.DOCBASETYPE_*</c> constants are
    /// private constants (see the class remarks); <c>MProductCategoryAcct</c>,
    /// <c>MDocType.get(ctx, C_DocType_ID)</c> and <c>MPeriod.isOpen</c> use their ported signatures. String comparisons
    /// of the costing methods are null-safe, where Java would throw on a null costing method.</para>
    /// <para><c>DB.executeUpdate(sql, params, false, trxName)</c> is <c>DB.ExecuteUpdate(sql, params, trxName)</c>
    /// (no "ignore error" flag exists in the port) and <c>System.out.println</c> is
    /// <see cref="Console.WriteLine(string)"/>.</para>
    /// </remarks>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="costType">Cost type.</param>
    /// <param name="model">Document header or match row whose accounting is cleared.</param>
    /// <param name="productId">Product (resolves the product category accounting).</param>
    /// <param name="dateAcct">Accounting date used to test the period.</param>
    /// <returns><see langword="true"/> when the document was cleared, <see langword="false"/> otherwise.</returns>
    public bool ClearAccounting(MAcctSchema accountSchema, MCostType costType, PO model, int productId,
        DateTime? dateAcct)
    {
        // check if costing type need reset accounting
        if (!string.Equals(accountSchema.CostingMethod, costType.CostingMethod, StringComparison.Ordinal))
        {
            var product = MProduct.Get(accountSchema.GetCtx(), productId)!;
            var productCategoryAcct = MProductCategoryAcct.Get(accountSchema.GetCtx(),
                product.M_Product_Category_ID, accountSchema.GetID(), model.Get_TrxName());
            if (productCategoryAcct is null
                || !string.Equals(costType.CostingMethod, productCategoryAcct.CostingMethod, StringComparison.Ordinal))
            {
                return false;
            }
        }

        string? docBaseType;
        // check if account period is open
        if (IsTable(model, "M_MatchInv"))
        {
            docBaseType = DocBaseType_MatchInvoice;
        }
        else if (IsTable(model, "M_MatchPO"))
        {
            docBaseType = DocBaseType_MatchPO;
        }
        else if (IsTable(model, "M_Production"))
        {
            docBaseType = DocBaseType_MaterialProduction;
        }
        else
        {
            var docType = MDocType.Get(model.GetCtx(), GetColumnInt(model, MDocType.COLUMNNAME_C_DocType_ID));
            docBaseType = docType.DocBaseType;
        }

        var openPeriod = MPeriod.IsOpen(model.GetCtx(), dateAcct, docBaseType, model.GetAD_Org_ID());
        if (!openPeriod)
        {
            Console.WriteLine("Period closed.");
            return false;
        }

        var tableName = model.Get_TableName() ?? "";
        var sqlUpdate = "UPDATE " + tableName + " SET Posted = 'N' WHERE " + tableName + "_ID=?";
        DB.ExecuteUpdate(sqlUpdate, new object?[] { model.GetID() }, model.Get_TrxName());
        //Delete account
        const string sqldelete = "DELETE FROM Fact_Acct WHERE Record_ID =? AND AD_Table_ID=?";
        DB.ExecuteUpdate(sqldelete, new object?[] { model.GetID(), model.Get_Table_ID() },
            model.Get_TrxName());
        return true;
    }

    /// <summary>
    /// Builds the map of the costing method implementations: the built-ins first, then the active
    /// <c>M_CostType.Classname</c> overrides, exactly like the constructor of the Java factory.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>org.adempiere.engine.CostingMethodFactory</c>'s constructor. Java's
    /// <c>Class.forName(className)</c> becomes <see cref="Type.GetType(string)"/> (the type must live in this assembly);
    /// <c>HashMap</c> allows a <see langword="null"/> key, so a cost type without a costing method is registered under
    /// the empty string here (documented deviation). A <c>Classname</c> that is not an <see cref="ICostingMethod"/>
    /// raises the same <see cref="AdempiereException"/> as Java's failed cast.
    /// </remarks>
    /// <returns>The costing method map keyed by <c>M_CostType.CostingMethod</c>.</returns>
    private static Dictionary<string, Type> CreateCostingMethodMap()
    {
        var map = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            [MCostType.COSTINGMETHOD_Fifo] = typeof(FifoLifoCostingMethod),
            [MCostType.COSTINGMETHOD_Lifo] = typeof(FifoLifoCostingMethod),
            [MCostType.COSTINGMETHOD_AverageInvoice] = typeof(AverageInvoiceCostingMethod),
            [MCostType.COSTINGMETHOD_AveragePO] = typeof(AveragePOCostingMethod),
            [MCostType.COSTINGMETHOD_LastInvoice] = typeof(LastInvoiceCostingMethod),
            [MCostType.COSTINGMETHOD_LastPOPrice] = typeof(LastPOPriceCostingMethod),
            [MCostType.COSTINGMETHOD_StandardCosting] = typeof(StandardCostingMethod),
        };

        foreach (var costType in MCostType.Get(Env.GetCtx(), null))
        {
            var className = costType.Classname;
            if (global::Compiere.Util.Util.IsEmpty(className))
            {
                continue;
            }

            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!);
            if (clazz is null || !typeof(ICostingMethod).IsAssignableFrom(clazz))
            {
                throw new AdempiereException("No implementation found for costing method "
                                             + costType.CostingMethod + " - " + className);
            }

            map[costType.CostingMethod ?? ""] = clazz;
        }

        return map;
    }

    /// <summary>Resolves the costing method implementation of a costing method code.</summary>
    /// <remarks>
    /// Substitution for <c>CostingMethodFactory.get().getCostingMethod(...)</c>: the same lookup, the same
    /// <see cref="Activator.CreateInstance(Type)"/> instantiation and the same <see cref="AdempiereException"/> when the
    /// method has no implementation.
    /// </remarks>
    /// <param name="costingMethod">Costing method code (<c>M_CostType.CostingMethod</c>).</param>
    /// <returns>A new instance of the costing method.</returns>
    /// <exception cref="AdempiereException">No implementation is registered for the costing method.</exception>
    private static ICostingMethod GetCostingMethod(string? costingMethod)
    {
        if (costingMethod is null || !s_costingMethods.Value.TryGetValue(costingMethod, out var clazz))
        {
            throw new AdempiereException("No implementation found for costing method " + costingMethod);
        }

        ICostingMethod cm;
        try
        {
            cm = (ICostingMethod)Activator.CreateInstance(clazz)!;
        }
        catch (Exception e) when (e is not AdempiereException)
        {
            throw new AdempiereException(e);
        }

        return cm;
    }

    /// <summary>
    /// Reproduces <c>MTransaction.getByDocumentLine(IDocumentLine, String)</c>, which is not ported.
    /// </summary>
    /// <remarks>The document line's <c>&lt;Table&gt;_ID</c> column and the movement type identify the transaction;
    /// the query keeps Java's client filter.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="movementType">Movement type.</param>
    /// <returns>The first matching transaction, or <see langword="null"/>.</returns>
    private static X_M_Transaction? GetTransactionByDocumentLine(IDocumentLine model, string movementType)
    {
        var columnId = (model.Get_TableName() ?? "") + "_ID";
        var whereClause = columnId + "=? AND " + X_M_Transaction.COLUMNNAME_MovementType + "=? ";
        return new Query(model.GetCtx(), X_M_Transaction.Table_Name, whereClause, model.Get_TrxName())
            .SetClient_ID()
            .SetParameters(model.GetID(), movementType)
            .First<X_M_Transaction>();
    }

    /// <summary>
    /// Reproduces <c>MTransaction.getByInOutLine(MInOutLine)</c>, which is not ported.
    /// </summary>
    /// <remarks>
    /// Java splits the in-out line by its <c>M_InOutLineMA</c> attribute-set allocations and looks one transaction up
    /// per allocation (or for the line's own attribute-set instance when there are none); the same queries are made
    /// here with the line's <c>M_Product_ID</c> and <c>M_AttributeSetInstance_ID</c> read from the row.
    /// </remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="mInOutLineId">In-out line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The transactions of the in-out line; empty when none match.</returns>
    private static List<X_M_Transaction> GetTransactionsByInOutLine(IDictionary<string, object?> ctx,
        int mInOutLineId, string? trxName)
    {
        var transactions = new List<X_M_Transaction>();
        if (mInOutLineId <= 0)
        {
            return transactions;
        }

        var productId = DB.GetSQLValue(trxName,
            "SELECT M_Product_ID FROM M_InOutLine WHERE M_InOutLine_ID=?", mInOutLineId);
        var mass = new Query(ctx, X_M_InOutLineMA.Table_Name, "M_InOutLine_ID=?", trxName)
            .SetClient_ID()
            .SetParameters(mInOutLineId)
            .GetIDsAsList();
        if (mass.Count == 0)
        {
            var attributeSetInstanceId = DB.GetSQLValue(trxName,
                "SELECT M_AttributeSetInstance_ID FROM M_InOutLine WHERE M_InOutLine_ID=?", mInOutLineId);
            var transaction = GetTransactionByInOutLine(ctx, productId, mInOutLineId, attributeSetInstanceId,
                trxName);
            if (transaction is not null && transaction.GetID() > 0)
            {
                transactions.Add(transaction);
            }

            return transactions;
        }

        var maTable = MTable.Get(ctx, X_M_InOutLineMA.Table_Name);
        foreach (var maId in mass)
        {
            var ma = maTable?.GetPO(maId, trxName);
            var transaction = GetTransactionByInOutLine(ctx, productId, mInOutLineId,
                GetColumnInt(ma, "M_AttributeSetInstance_ID"), trxName);
            if (transaction is not null && transaction.GetID() > 0)
            {
                transactions.Add(transaction);
            }
        }

        return transactions;
    }

    /// <summary>Reproduces <c>MTransaction.get(MInOutLine, M_ASI_ID)</c>, which is not ported.</summary>
    /// <remarks>The query is Java's: product, in-out line and attribute-set instance, with the client filter.</remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="productId">Product of the in-out line.</param>
    /// <param name="mInOutLineId">In-out line.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching transaction, or <see langword="null"/>.</returns>
    private static X_M_Transaction? GetTransactionByInOutLine(IDictionary<string, object?> ctx, int productId,
        int mInOutLineId, int mAttributeSetInstanceId, string? trxName)
    {
        var whereClause = X_M_Transaction.COLUMNNAME_M_Product_ID + "=? AND "
                          + X_M_Transaction.COLUMNNAME_M_InOutLine_ID + "=? AND "
                          + X_M_Transaction.COLUMNNAME_M_AttributeSetInstance_ID + "=?";
        return new Query(ctx, X_M_Transaction.Table_Name, whereClause, trxName)
            .SetClient_ID()
            .SetParameters(productId, mInOutLineId, mAttributeSetInstanceId)
            .First<X_M_Transaction>();
    }

    /// <summary>Gets the warehouse of a material transaction through its locator.</summary>
    /// <remarks>Reproduces <c>MTransaction.getM_Warehouse_ID()</c>; <c>MTransaction</c> is not ported.</remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <returns>The warehouse id, or 0 when the locator cannot be loaded.</returns>
    private static int GetWarehouseID(X_M_Transaction transaction)
    {
        var locator = MLocator.Get(transaction.GetCtx(), transaction.M_Locator_ID);
        return locator?.M_Warehouse_ID ?? 0;
    }

    /// <summary>Gets whether a document line belongs to a table.</summary>
    /// <remarks>Replacement for the Java <c>instanceof</c> tests against the unported document classes.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="tableName">Table name to compare.</param>
    /// <returns><see langword="true"/> when the table names match.</returns>
    private static bool IsTable(IDocumentLine model, string tableName)
        => string.Equals(model.Get_TableName(), tableName, StringComparison.Ordinal);

    /// <summary>Gets whether a persistent object belongs to a table.</summary>
    /// <remarks>Replacement for the Java <c>instanceof</c> tests against the unported document classes.</remarks>
    /// <param name="model">Persistent object.</param>
    /// <param name="tableName">Table name to compare.</param>
    /// <returns><see langword="true"/> when the table names match.</returns>
    private static bool IsTable(PO model, string tableName)
        => string.Equals(model.Get_TableName(), tableName, StringComparison.Ordinal);

    /// <summary>Loads the unported document line row generically.</summary>
    /// <remarks>The document classes are not ported; the row is loaded with
    /// <c>MTable.Get(ctx, "&lt;Table&gt;")?.GetPO(id, trx)</c> and its columns are read through <see cref="PO"/>'s
    /// generic accessors.</remarks>
    /// <param name="model">Document line.</param>
    /// <returns>The persistent row, or <see langword="null"/> when the table/row cannot be loaded.</returns>
    private static PO? LoadModel(IDocumentLine model)
    {
        var table = MTable.Get(model.GetCtx(), model.Get_TableName());
        return table?.GetPO(model.GetID(), model.Get_TrxName());
    }

    /// <summary>Reads an integer column of an unported document line.</summary>
    /// <remarks>Replacement for the class-specific getters of the unported document classes.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or 0 when the column/row is unavailable.</returns>
    private static int GetModelColumn(IDocumentLine model, string columnName)
        => GetColumnInt(LoadModel(model), columnName);

    /// <summary>Loads a document/document line row generically by id.</summary>
    /// <remarks>Replacement for the unported document classes' static/cached loads.</remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="id">Record id; 0 or less yields <see langword="null"/>.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The persistent row, or <see langword="null"/>.</returns>
    private static PO? GetRow(IDictionary<string, object?> ctx, string tableName, int id, string? trxName)
    {
        if (id <= 0)
        {
            return null;
        }

        return MTable.Get(ctx, tableName)?.GetPO(id, trxName);
    }

    /// <summary>Loads the header a document line points at (Java's navigation getter).</summary>
    /// <remarks>Replacement for <c>MInOutLine.getParent()</c>, <c>MInventoryLine.getParent()</c>,
    /// <c>MMovementLine.getParent()</c>, <c>MProductionPlan.getM_Production()</c> and the like.</remarks>
    /// <param name="line">Document line (or plan).</param>
    /// <param name="parentTableName">Header table name.</param>
    /// <param name="idColumnName">Foreign-key column on the line.</param>
    /// <returns>The header row, or <see langword="null"/>.</returns>
    private static PO? GetParentRow(PO? line, string parentTableName, string idColumnName)
    {
        if (line is null)
        {
            return null;
        }

        return GetRow(line.GetCtx(), parentTableName, GetColumnInt(line, idColumnName), line.Get_TrxName());
    }

    /// <summary>Reads an integer column of a persistent object.</summary>
    /// <remarks>Replacement for the class-specific getters of the unported document classes; a missing column or row
    /// yields 0 where Java would not compile.</remarks>
    /// <param name="po">Persistent object, possibly <see langword="null"/>.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or 0.</returns>
    private static int GetColumnInt(PO? po, string columnName)
    {
        if (po is null)
        {
            return 0;
        }

        var index = po.GetColumnIndex(columnName);
        return index < 0 ? 0 : po.Get_ValueAsInt(index);
    }

    /// <summary>Reads a numeric column of a persistent object.</summary>
    /// <remarks>See <see cref="GetColumnInt"/>.</remarks>
    /// <param name="po">Persistent object, possibly <see langword="null"/>.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or <see langword="null"/>.</returns>
    private static decimal? GetColumnDecimal(PO? po, string columnName)
    {
        if (po is null)
        {
            return null;
        }

        var index = po.GetColumnIndex(columnName);
        return index < 0 ? null : po.Get_ValueAsDecimal(index);
    }

    /// <summary>Reads a date column of a persistent object.</summary>
    /// <remarks>See <see cref="GetColumnInt"/>.</remarks>
    /// <param name="po">Persistent object, possibly <see langword="null"/>.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or <see langword="null"/>.</returns>
    private static DateTime? GetColumnDateTime(PO? po, string columnName)
    {
        if (po is null)
        {
            return null;
        }

        var index = po.GetColumnIndex(columnName);
        return index < 0 ? null : po.Get_ValueAsDateTime(index);
    }

    /// <summary>Gets the lines of a production.</summary>
    /// <remarks>
    /// Substitution for <c>MProduction.getLines()</c>: the same <c>M_Production_ID=?</c> query ordered by
    /// <c>Line</c>, returning the generated production-line records.
    /// </remarks>
    /// <param name="production">Production header row.</param>
    /// <returns>The production lines, ordered by line number.</returns>
    private static List<X_M_ProductionLine> GetProductionLines(PO production)
        => new Query(production.GetCtx(), X_M_ProductionLine.Table_Name, "M_Production_ID=?",
                production.Get_TrxName())
            .SetParameters(GetColumnInt(production, "M_Production_ID"))
            .SetOrderBy(X_M_ProductionLine.COLUMNNAME_Line)
            .List<X_M_ProductionLine>();

    /// <summary>Gets whether a production line is the parent (end-product) line.</summary>
    /// <remarks>
    /// Reproduces <c>MProductionLine.isParent()</c>: the line's product equals the product of its production plan, or
    /// else the product of its production. Java would throw when the line has no plan; a missing plan/product is
    /// treated as 0 here (documented deviation).
    /// </remarks>
    /// <param name="productionLine">Production line row.</param>
    /// <returns><see langword="true"/> for the parent line.</returns>
    private static bool IsProductionLineParent(PO? productionLine)
    {
        if (productionLine is null)
        {
            return false;
        }

        var productId = GetColumnInt(productionLine, "M_Product_ID");
        var planId = GetColumnInt(productionLine, "M_ProductionPlan_ID");
        var planProductId = 0;
        if (planId > 0)
        {
            planProductId = GetColumnInt(
                GetRow(productionLine.GetCtx(), "M_ProductionPlan", planId, productionLine.Get_TrxName()),
                "M_Product_ID");
        }

        if (productId == planProductId)
        {
            return true;
        }

        return productId == GetColumnInt(GetProductionOfLine(productionLine), "M_Product_ID");
    }

    /// <summary>Gets the production a production line belongs to.</summary>
    /// <remarks>
    /// Reproduces <c>MProductionLine.getM_Production()</c>: through the line's production plan when it has one,
    /// otherwise through the line's own <c>M_Production_ID</c>.
    /// </remarks>
    /// <param name="productionLine">Production line row.</param>
    /// <returns>The production header row, or <see langword="null"/>.</returns>
    private static PO? GetProductionOfLine(PO? productionLine)
    {
        if (productionLine is null)
        {
            return null;
        }

        var planId = GetColumnInt(productionLine, "M_ProductionPlan_ID");
        if (planId > 0)
        {
            var plan = GetRow(productionLine.GetCtx(), "M_ProductionPlan", planId, productionLine.Get_TrxName());
            return GetParentRow(plan, "M_Production", "M_Production_ID");
        }

        return GetParentRow(productionLine, "M_Production", "M_Production_ID");
    }

    /// <summary>
    /// Sums the amounts of the cost details of a production line.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MCostDetail.getCostByModel(...)</c>, which requires an <see cref="IDocumentLine"/> and cannot
    /// take the generated production line: the same <c>SUM(Amt+AmtLL)</c> with the cost-dimension columns, the
    /// <c>M_ProductionLine_ID</c> and the client filter.
    /// </remarks>
    /// <param name="accountSchemaId">Accounting schema.</param>
    /// <param name="costTypeId">Cost type.</param>
    /// <param name="costElementId">Cost element.</param>
    /// <param name="productionLine">Production line.</param>
    /// <returns>The summed amount, or <see langword="null"/> when no row matches or the query fails.</returns>
    private static decimal? GetCostByModelForProductionLine(int accountSchemaId, int costTypeId, int costElementId,
        X_M_ProductionLine productionLine)
    {
        var whereClause = new StringBuilder()
            .Append(X_M_CostDetail.COLUMNNAME_C_AcctSchema_ID).Append("=? AND ")
            .Append(X_M_CostDetail.COLUMNNAME_M_CostType_ID).Append("=? AND ")
            .Append(X_M_CostDetail.COLUMNNAME_M_CostElement_ID).Append("=? AND ")
            .Append(X_M_CostDetail.COLUMNNAME_M_ProductionLine_ID).Append("=?")
            .ToString();
        return SumAggregate(X_M_CostDetail.Table_Name,
            "(" + X_M_CostDetail.COLUMNNAME_Amt + "+" + X_M_CostDetail.COLUMNNAME_AmtLL + ")",
            whereClause,
            [accountSchemaId, costTypeId, costElementId, productionLine.M_ProductionLine_ID],
            productionLine.GetCtx(), productionLine.Get_TrxName());
    }

    /// <summary>Loads the match rows of an in-out line.</summary>
    /// <remarks>
    /// Reproduces <c>MMatchPO.getInOutLine(MInOutLine)</c> (with the client filter) and
    /// <c>MMatchInv.getInOutLine(MInOutLine)</c> (without it); the match classes are not ported, so the rows are loaded
    /// generically by id.
    /// </remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Match table name (<c>M_MatchPO</c> or <c>M_MatchInv</c>).</param>
    /// <param name="mInOutLineId">In-out line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <param name="onlyClientId">Whether <c>setClient_ID()</c> applies (as in Java).</param>
    /// <returns>The match rows; empty when none match.</returns>
    private static List<PO> GetInOutLineMatches(IDictionary<string, object?> ctx, string tableName, int mInOutLineId,
        string? trxName, bool onlyClientId)
    {
        var query = new Query(ctx, tableName, "M_InOutLine_ID=?", trxName).SetParameters(mInOutLineId);
        if (onlyClientId)
        {
            query.SetClient_ID();
        }

        var matches = new List<PO>();
        var table = MTable.Get(ctx, tableName);
        foreach (var id in query.GetIDsAsList())
        {
            var match = table?.GetPO(id, trxName);
            if (match is not null)
            {
                matches.Add(match);
            }
        }

        return matches;
    }

    /// <summary>Returns <paramref name="value"/>, or zero when it is <see langword="null"/>.</summary>
    /// <remarks>Substitution for Java's assumption that <c>BigDecimal</c> columns are non-null.</remarks>
    /// <param name="value">Nullable amount or quantity.</param>
    /// <returns>The value, or <see cref="decimal.Zero"/>.</returns>
    private static decimal OrZero(decimal? value) => value ?? decimal.Zero;

    /// <summary>Java's <c>BigDecimal.divide(divisor, scale, RoundingMode.HALF_UP)</c>.</summary>
    /// <remarks><see cref="decimal"/> division followed by <see cref="Math.Round(decimal, int,
    /// MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>.</remarks>
    /// <param name="dividend">Dividend.</param>
    /// <param name="divisor">Divisor.</param>
    /// <param name="scale">Number of decimals.</param>
    /// <returns>The rounded quotient.</returns>
    private static decimal Divide(decimal dividend, decimal divisor, int scale)
        => Math.Round(dividend / divisor, scale, MidpointRounding.AwayFromZero);

    /// <summary>Java's <c>setScale(scale, RoundingMode.HALF_DOWN)</c>.</summary>
    /// <remarks>
    /// <see cref="MidpointRounding"/> has no "half down" member; this rounds to the nearest value and lets exact
    /// midpoints fall toward zero, which is the Java semantics (used by Java line 182).
    /// </remarks>
    /// <param name="value">Value to round.</param>
    /// <param name="scale">Number of decimals.</param>
    /// <returns>The rounded value.</returns>
    private static decimal RoundHalfDown(decimal value, int scale)
    {
        var factor = 1m;
        for (var i = 0; i < scale; i++)
        {
            factor *= 10m;
        }

        var scaled = value * factor;
        var truncated = decimal.Truncate(scaled);
        var fraction = scaled - truncated;
        if (Math.Abs(fraction) > 0.5m)
        {
            truncated += Math.Sign(scaled);
        }

        return truncated / factor;
    }

    /// <summary>Returns the scale (number of decimal places) of a value, like <c>BigDecimal.scale()</c>.</summary>
    /// <param name="value">Value whose scale is returned.</param>
    /// <returns>The scale, 0 through 28.</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>Executes the aggregate that Java's <c>Query.sum(...)</c> builds.</summary>
    /// <remarks>
    /// The port's <see cref="Query"/> has no aggregate support, so the same
    /// <c>SELECT SUM(expression) FROM &lt;table&gt; WHERE (...) AND AD_Client_ID IN (0, ?)</c> is built here and executed
    /// through <c>DB.GetSQLValueBDEx</c>; failures are logged and yield <see langword="null"/>, as Java's query wrapper
    /// does.
    /// </remarks>
    /// <param name="tableName">Table name.</param>
    /// <param name="aggregateExpression">Expression to sum.</param>
    /// <param name="whereClause">Where clause (without the client filter).</param>
    /// <param name="parameters">Where-clause parameters.</param>
    /// <param name="ctx">Context (supplies the client id of the filter).</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The aggregate, or <see langword="null"/> when the query fails.</returns>
    private static decimal? SumAggregate(string tableName, string aggregateExpression, string whereClause,
        IReadOnlyList<object?> parameters, IDictionary<string, object?> ctx, string? trxName)
    {
        var sql = new StringBuilder("SELECT SUM(").Append(aggregateExpression).Append(") FROM ").Append(tableName)
            .Append(" WHERE (").Append(whereClause).Append(") AND AD_Client_ID IN (0, ?)");
        var values = new List<object?>(parameters) { Env.GetAD_Client_ID(ctx) };

        try
        {
            return DB.GetSQLValueBDEx(trxName, sql.ToString(), [.. values]);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
            return null;
        }
    }
}
