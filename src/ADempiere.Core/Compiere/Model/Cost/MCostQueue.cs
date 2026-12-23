using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Engine;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Cost;

/// <summary>
/// Cost queue model: the FIFO/LIFO cost layers (quantity and price) of a cost record.
/// Port of <c>org.compiere.model.MCostQueue</c> (673 lines).
/// </summary>
/// <remarks>
/// <para>Substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>PreparedStatement</c> → the provider-neutral
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> statement (positional parameters are bound when the
/// statement is created instead of with <c>setInt</c>); <c>ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the port has no <c>Env.ZERO</c>);
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>;
/// <c>IllegalStateException</c> → <see cref="InvalidOperationException"/>;
/// <c>CLogMgt.isLevelFine()</c> → <c>CLogMgt.IsEnabled(LogLevel.Fine)</c>;
/// <c>getClass().getSimpleName()</c> → <c>GetType().Name</c>; <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/>. The Java <c>serialVersionUID</c> has no .NET counterpart and is
/// omitted.</para>
/// <para>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Cost</c> with the rest of the costing staging folder, and <c>ADempiere.Core.csproj</c> currently
/// excludes <c>Compiere/Model/Cost/**</c> from compilation, so this file is staged rather than built. Its companions
/// <c>MCost</c> (namespace <c>Compiere.Model.Product</c>) and <c>MCostDetail</c> (namespace
/// <c>Compiere.Model.Cost</c>) are staged by the same closure.</para>
/// <para>The generated <see cref="X_M_CostQueue"/> exposes getter-only properties for the key columns
/// (<c>C_AcctSchema_ID</c>, <c>M_CostType_ID</c>, <c>M_Product_ID</c>, <c>M_AttributeSetInstance_ID</c>,
/// <c>M_CostElement_ID</c>), so the writes that Java performs through the generated setters in the parent
/// constructor go through <c>PO.Set_ValueNoCheck</c> with the generated <c>COLUMNNAME_*</c> constants — exactly the
/// call the Java generated setters make for non-updateable columns. The member is <see langword="protected"/> but is
/// reachable here because access happens from inside this derived class on <see cref="MCostQueue"/> instances only.
/// The updateable <c>CurrentCostPrice</c>/<c>CurrentQty</c>/<c>DateAcct</c> columns keep their generated setters.
/// The generated getters of the nullable numeric columns are read with <c>?? decimal.Zero</c>, so a missing column
/// value behaves like Java's <c>BigDecimal.ZERO</c> instead of raising a <see cref="NullReferenceException"/>.</para>
/// <para>Gaps and deviations:</para>
/// <list type="bullet">
/// <item><c>MCostDetailAlloc</c> is not ported. Its two calls in Java (lines 314 and 663) are already commented out
/// in the Java source, so they remain comments here and no logic is lost.</item>
/// <item><c>org.adempiere.exceptions.CostInsufficientQtyException</c> is not ported; <see cref="AdjustQty"/> throws
/// <see cref="AdempiereException"/> with the same message text that the Java exception's <c>createMessage</c>
/// produces (<c>@M_Product_ID@ : value - name, @Qty@ : qty, @RemainingQty@ : remaining (ASI:id)</c>).</item>
/// <item>Java's <c>cost.getM_CostType()</c> uses a generated foreign-key object getter that the port's generated
/// classes do not emit; <see cref="GetQueue(MCost, DateTime?, string?)"/> loads the same row with
/// <c>MCostType.Get(ctx, M_CostType_ID)</c>.</item>
/// <item>Java's <c>MCost.getSeedCosts(...)</c> is called on the staged <c>MCost</c> port; the call is kept as written
/// and, together with the <c>MCost</c>/<c>MCostDetail</c> parameter types of <see cref="GetQueueForAdjustment"/> and
/// <see cref="Add"/>, is the known compile dependency that has to land with that closure.</item>
/// <item>Two dead Java locals are omitted (they would trip the repository's warnings-as-errors rule): the unused
/// <c>oldQty</c> locals in the deprecated <see cref="GetCosts(MProduct, int, MAcctSchema, int, int, MCostElement, decimal?, string?)"/>
/// and the <c>firstPrice</c> local that Java assigns but never reads.</item>
/// <item>Java's explicit <c>pstmt.close()</c> blocks (including the defensive second one) are replaced by
/// <c>using</c> statements, which dispose the statement and its reader deterministically.</item>
/// <item>The two Java <c>@deprecated</c> entry points are ported with the Java signature and documented as
/// deprecated, but are not marked <see cref="ObsoleteAttribute"/>: ported callers still bind to them and CS0618
/// would be an error here.</item>
/// </list>
/// </remarks>
public class MCostQueue : X_M_CostQueue
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCostQueue));

    /// <summary>
    /// Gets or creates the cost queue record of a product / attribute set instance / accounting schema / organization
    /// / cost element combination. The costing level is not validated.
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Real attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Real organization.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The existing or newly created cost queue record.</returns>
    public static MCostQueue Get(MProduct product, int mAttributeSetInstanceId,
        MAcctSchema as_, int adOrgId, int mCostElementId, string? trxName)
    {
        const string whereClause = "AD_Client_ID=? AND AD_Org_ID=? "
                                   + "AND " + COLUMNNAME_M_Product_ID + "=? "
                                   + "AND " + COLUMNNAME_M_AttributeSetInstance_ID + "=? "
                                   + "AND " + COLUMNNAME_M_CostType_ID + "=? "
                                   + "AND " + COLUMNNAME_C_AcctSchema_ID + "=? "
                                   + "AND " + COLUMNNAME_M_CostElement_ID + "=? ";
        object?[] parameters =
        [
            product.AD_Client_ID, adOrgId,
            product.GetID(), mAttributeSetInstanceId,
            as_.M_CostType_ID, as_.GetID(),
            mCostElementId
        ];
        var costQ = new Query(product.GetCtx(), Table_Name, whereClause, trxName)
            .SetParameters(parameters)
            .First<MCostQueue>();
        //	New
        if (costQ is null)
        {
            costQ = new MCostQueue(product, mAttributeSetInstanceId, as_, adOrgId, mCostElementId, trxName);
        }

        return costQ;
    } //	get

    /// <summary>
    /// Gets the cost queue layer that matches the price and accounting date of a cost detail, creating an empty layer
    /// when none exists.
    /// </summary>
    /// <param name="cd">Cost detail providing the price and the accounting date.</param>
    /// <param name="cost">Cost record that identifies client, organization, product, schema and cost element.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching cost queue record, or a new empty one when none matched.</returns>
    public static MCostQueue GetQueueForAdjustment(MCostDetail cd, MCost cost, string? trxName)
    {
        var ce = MCostElement.Get(cost.GetCtx(), cost.M_CostElement_ID);

        var parameters = new List<object?>();
        var whereClause = new StringBuilder();

        whereClause.Append("AD_Client_ID=? AND AD_Org_ID=? ");
        parameters.Add(cost.AD_Client_ID);
        parameters.Add(cost.AD_Org_ID);

        whereClause.Append("AND " + COLUMNNAME_M_Product_ID + "=? ");
        parameters.Add(cost.M_Product_ID);

        var as_ = MAcctSchema.Get(cost.GetCtx(), cost.C_AcctSchema_ID);
        whereClause.Append("AND " + COLUMNNAME_M_CostType_ID + "=? AND " + COLUMNNAME_C_AcctSchema_ID + "=? ");
        parameters.Add(as_.M_CostType_ID);
        parameters.Add(as_.GetID());

        whereClause.Append("AND " + COLUMNNAME_M_CostElement_ID + "=? ");
        parameters.Add(ce.GetID());

        whereClause.Append("AND " + COLUMNNAME_CurrentCostPrice + "=? ");
        parameters.Add(cd.Price);

        whereClause.Append("AND " + COLUMNNAME_DateAcct + "=? ");
        parameters.Add(cd.DateAcct);

        if (cost.M_AttributeSetInstance_ID > 0)
        {
            whereClause.Append("AND " + COLUMNNAME_M_AttributeSetInstance_ID + "=? ");
            parameters.Add(cost.M_AttributeSetInstance_ID);
        }

        var cq = new Query(cost.GetCtx(), Table_Name, whereClause.ToString(), trxName)
            .SetParameters([.. parameters])
            .SetOrderBy(COLUMNNAME_M_CostQueue_ID + " DESC")
            .First<MCostQueue>();
        if (cq is null)
        {
            s_log.Warning("Not found cost queue for " + cost);
            var product = MProduct.Get(cost.GetCtx(), cost.M_Product_ID)!;
            cq = new MCostQueue(product, cost.M_AttributeSetInstance_ID, as_,
                cost.AD_Org_ID, cost.M_CostElement_ID, trxName);
            cq.DateAcct = cd.DateAcct;
        }

        return cq;
    }

    /// <summary>
    /// Gets the cost queue records of a cost record in FIFO (ascending) or LIFO (descending) accounting-date order.
    /// </summary>
    /// <param name="cost">Cost record that identifies client, organization, product, schema and cost element.</param>
    /// <param name="dateAcct">Accounting date (kept for signature compatibility; not part of the where clause).</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching cost queue records in costing order.</returns>
    /// <exception cref="ArgumentException">Neither the cost type nor the cost element selects FIFO or LIFO.</exception>
    public static MCostQueue[] GetQueue(MCost cost, DateTime? dateAcct, string? trxName)
    {
        var ct = MCostType.Get(cost.GetCtx(), cost.M_CostType_ID);
        var ce = MCostElement.Get(cost.GetCtx(), cost.M_CostElement_ID);

        string? orderByFlag = null;
        if (ct.CostingMethod is not null)
        {
            if (MCostElement.COSTINGMETHOD_Fifo.Equals(ct.CostingMethod))
            {
                orderByFlag = " ASC";
            }
            else if (MCostElement.COSTINGMETHOD_Lifo.Equals(ct.CostingMethod))
            {
                orderByFlag = " DESC";
            }
        }
        else if (ce is not null && ct.IsFifo())
        {
            orderByFlag = " ASC";
        }
        else if (ce is not null && ct.IsLifo())
        {
            orderByFlag = " DESC";
        }

        /*else if (ce.isLandedCost())
        {
            orderByFlag = " ASC";
        }*/
        if (orderByFlag is null)
        {
            throw new ArgumentException("Cost element should be FIFO or LIFO - " + ce + ", CostingMethod=" + ct.CostingMethod);
        }

        var orderBy = COLUMNNAME_DateAcct + orderByFlag
                      + "," + COLUMNNAME_M_CostQueue_ID + orderByFlag;
        //
        var parameters = new List<object?>();
        var whereClause = new StringBuilder();

        whereClause.Append("AD_Client_ID=? AND AD_Org_ID=? ");
        parameters.Add(cost.AD_Client_ID);
        parameters.Add(cost.AD_Org_ID);

        whereClause.Append("AND " + COLUMNNAME_M_Product_ID + "=? ");
        parameters.Add(cost.M_Product_ID);

        var as_ = MAcctSchema.Get(cost.GetCtx(), cost.C_AcctSchema_ID);
        whereClause.Append("AND " + COLUMNNAME_M_CostType_ID + "=? AND " + COLUMNNAME_C_AcctSchema_ID + "=? ");
        parameters.Add(as_.M_CostType_ID);
        parameters.Add(as_.GetID());

        whereClause.Append("AND " + COLUMNNAME_M_CostElement_ID + "=? ");
        parameters.Add(ce!.GetID());

        if (cost.M_AttributeSetInstance_ID > 0)
        {
            whereClause.Append("AND " + COLUMNNAME_M_AttributeSetInstance_ID + "=? ");
            parameters.Add(cost.M_AttributeSetInstance_ID);
        }

        var list = new Query(cost.GetCtx(), Table_Name, whereClause.ToString(), trxName)
            .SetParameters([.. parameters])
            .SetOrderBy(orderBy)
            .List<MCostQueue>();
        //
        return [.. list];
    } //	getQueue

    /// <summary>
    /// Gets the cost queue records with a non-zero quantity of a product in Lifo/Fifo order.
    /// </summary>
    /// <remarks>
    /// Deprecated in Java. The costing level is not validated and the records are selected with a plain SQL query
    /// ordered by attribute set instance.
    /// </remarks>
    /// <param name="product">Product.</param>
    /// <param name="mAsiId">Costing-level attribute set instance; 0 retrieves all instances.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="orgId">Costing-level organization.</param>
    /// <param name="ce">Cost element.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching cost queue records (empty when none match or on error).</returns>
    public static MCostQueue[] GetQueue(MProduct product, int mAsiId,
        MAcctSchema as_, int orgId, MCostElement ce, string? trxName)
    {
        var list = new List<MCostQueue>();
        var sql = "SELECT * FROM M_CostQueue "
                  + "WHERE AD_Client_ID=? AND AD_Org_ID=? "
                  + "AND M_Product_ID=? "
                  + "AND M_CostType_ID=? AND C_AcctSchema_ID=? "
                  + "AND M_CostElement_ID=? ";
        if (mAsiId != 0)
        {
            sql += "AND M_AttributeSetInstance_ID=? ";
        }

        sql += "AND CurrentQty<>0 "
               + "ORDER BY M_AttributeSetInstance_ID ";
        if (!ce.IsFifo())
        {
            sql += "DESC";
        }

        var parameters = new List<object?>
        {
            product.AD_Client_ID,
            orgId,
            product.M_Product_ID,
            as_.M_CostType_ID,
            as_.C_AcctSchema_ID,
            ce.M_CostElement_ID
        };
        if (mAsiId != 0)
        {
            parameters.Add(mAsiId);
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MCostQueue(product.GetCtx(), reader, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return [.. list];
    } //	getQueue

    /// <summary>
    /// Adjusts the quantity based on the Lifo/Fifo order: reduces the quantity of the cost queue layers and returns
    /// the cost of the adjusted quantity.
    /// </summary>
    /// <remarks>
    /// A negative <paramref name="qty"/> adds the quantity to the first layer. Java throws
    /// <c>CostInsufficientQtyException</c> when the layers do not cover the requested quantity; the port throws
    /// <see cref="AdempiereException"/> with the same message text (the exception class is not ported).
    /// </remarks>
    /// <param name="cost">Cost record that identifies client, organization, product, schema and cost element.</param>
    /// <param name="qty">Quantity to be reduced (negative adds).</param>
    /// <param name="dateAcct">Accounting date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The cost of the adjusted quantity, or <see langword="null"/> on error.</returns>
    /// <exception cref="AdempiereException">The cost queue layers do not hold the requested quantity.</exception>
    public static decimal? AdjustQty(MCost cost, decimal? qty, DateTime? dateAcct, string? trxName)
    {
        var qtyRequested = qty ?? decimal.Zero;
        if (qtyRequested == 0)
        {
            return decimal.Zero;
        }

        //
        var costQ = GetQueue(cost, dateAcct, trxName);
        var costAmt = decimal.Zero;
        var remainingQty = qtyRequested;
        for (var i = 0; i < costQ.Length; i++)
        {
            var queue = costQ[i];
            //	Negative Qty i.e. add
            if (remainingQty < 0)
            {
                var oldQty = queue.CurrentQty ?? decimal.Zero;
                var newQty = oldQty - remainingQty;
                queue.CurrentQty = newQty;
                queue.SaveEx();
                s_log.Fine("Qty=" + remainingQty
                           + "(!), ASI=" + queue.M_AttributeSetInstance_ID
                           + " - " + oldQty + " -> " + newQty);
                var lastPrice = queue.CurrentCostPrice ?? decimal.Zero;
                costAmt += lastPrice * remainingQty;
                return costAmt;
            }

            //	Positive queue
            if ((queue.CurrentQty ?? decimal.Zero) > 0)
            {
                var reduction = remainingQty;
                if (reduction > (queue.CurrentQty ?? decimal.Zero))
                {
                    reduction = queue.CurrentQty ?? decimal.Zero;
                }

                var oldQty = queue.CurrentQty ?? decimal.Zero;
                var newQty = oldQty - reduction;
                queue.CurrentQty = newQty;
                queue.SaveEx();
                s_log.Fine("Qty=" + reduction
                           + ", ASI=" + queue.M_AttributeSetInstance_ID
                           + " - " + oldQty + " -> " + newQty);
                remainingQty -= reduction;
                //
                // arhipac: teo_sarca: begin --------------------------------------------------------------------------------------
                //MCostDetailAlloc.create(cd, queue, reduction.negate());
                var lastPrice = queue.CurrentCostPrice ?? decimal.Zero;
                costAmt += reduction * lastPrice;
                // arhipac: teo_sarca: end ----------------------------------------------------------------------------------------
                //
                if (remainingQty == 0)
                {
                    return costAmt;
                }
            }
        } //	for queue

        s_log.Fine("RemainingQty=" + remainingQty);
        // arhipac: teo_sarca: begin
        if (remainingQty != 0)
        {
            var product = MProduct.Get(Env.GetCtx(), cost.M_Product_ID);
            throw new AdempiereException(
                "@M_Product_ID@ : " + (product?.Value ?? "?") + " - " + (product?.Name ?? "?")
                + ", @Qty@ : " + qtyRequested
                + ", @RemainingQty@ : " + remainingQty
                + " (ASI:" + cost.M_AttributeSetInstance_ID + ")");
        }
        // arhipac: teo_sarca: end
        return null;
    } //	adjustQty

    /// <summary>
    /// Calculates the cost of a quantity based on the Lifo/Fifo order.
    /// </summary>
    /// <param name="cost">Cost record that identifies client, organization, product, schema and cost element.</param>
    /// <param name="qty">Quantity to be costed.</param>
    /// <param name="dateAcct">Accounting date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The cost of the quantity, or <see langword="null"/> on error.</returns>
    /// <exception cref="InvalidOperationException">The layers do not add up to the requested quantity.</exception>
    public static decimal? GetCosts(MCost cost, decimal? qty, DateTime? dateAcct, string? trxName)
    {
        var list = GetCostLayers(cost, qty, dateAcct, trxName);
        if (list is null)
        {
            return null;
        }

        //
        var costs = decimal.Zero;
        var qtyCalc = decimal.Zero;
        foreach (var cc in list)
        {
            costs += cc.GetAmount();
            qtyCalc += cc.qty;
        }

        if (qtyCalc != (qty ?? decimal.Zero))
        {
            throw new InvalidOperationException("Invalid Qty - Required=" + qty + ", Calculated=" + qtyCalc);
        }

        return costs;
    }

    /// <summary>
    /// Calculates the cost of a quantity based on the Lifo/Fifo order (product-based overload).
    /// </summary>
    /// <remarks>
    /// Deprecated in Java. The two dead Java locals (<c>oldQty</c> in both branches and <c>firstPrice</c>) are
    /// omitted; they are never read in the Java source.
    /// </remarks>
    /// <param name="product">Product.</param>
    /// <param name="mAsiId">Costing-level attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="orgId">Costing-level organization.</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="ce">Cost element.</param>
    /// <param name="qty">Quantity to be costed.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The cost, or <see langword="null"/> when no price is found.</returns>
    public static decimal? GetCosts(MProduct product, int mAsiId,
        MAcctSchema as_, int orgId, int mWarehouseId, MCostElement ce, decimal? qty,
        string? trxName)
    {
        var remainingQty = qty ?? decimal.Zero;
        if (remainingQty == 0)
        {
            return decimal.Zero;
        }

        var costQ = GetQueue(product, mAsiId,
            as_, orgId, ce, trxName);
        //
        var cost = decimal.Zero;
        decimal? lastPrice = null;
        //
        for (var i = 0; i < costQ.Length; i++)
        {
            var queue = costQ[i];
            //	Negative Qty i.e. add
            if (remainingQty <= 0)
            {
                lastPrice = queue.CurrentCostPrice;
                var costBatch = (lastPrice ?? decimal.Zero) * remainingQty;
                cost += costBatch;
                s_log.Config("ASI=" + queue.M_AttributeSetInstance_ID
                             + " - Cost=" + lastPrice + " * Qty=" + remainingQty + "(!) = " + costBatch);
                return cost;
            }

            //	Positive queue
            if ((queue.CurrentQty ?? decimal.Zero) > 0)
            {
                var reduction = remainingQty;
                if (reduction > (queue.CurrentQty ?? decimal.Zero))
                {
                    reduction = queue.CurrentQty ?? decimal.Zero;
                }

                lastPrice = queue.CurrentCostPrice;
                var costBatch = (lastPrice ?? decimal.Zero) * reduction;
                cost += costBatch;
                s_log.Fine("ASI=" + queue.M_AttributeSetInstance_ID
                           + " - Cost=" + lastPrice + " * Qty=" + reduction + " = " + costBatch);
                remainingQty -= reduction;
                //	Done
                if (remainingQty == 0)
                {
                    s_log.Config("Cost=" + cost);
                    return cost;
                }
            }
        } //	for queue

        if (lastPrice is null)
        {
            lastPrice = MCost.GetSeedCosts(product, mAsiId, as_, orgId, mWarehouseId,
                ce.CostingMethod, 0);
            if (lastPrice is null)
            {
                s_log.Info("No Price found");
                return null;
            }

            s_log.Info("No Cost Queue");
        }

        var costBatchLast = lastPrice.Value * remainingQty;
        s_log.Fine("RemainingQty=" + remainingQty + " * LastPrice=" + lastPrice + " = " + costBatchLast);
        cost += costBatchLast;
        s_log.Config("Cost=" + cost);
        return cost;
    } //	getCosts

    /// <summary>
    /// Gets the cost components of a quantity based on the Lifo/Fifo order.
    /// </summary>
    /// <param name="cost">Cost record that identifies client, organization, product, schema and cost element.</param>
    /// <param name="qty">Quantity to be costed.</param>
    /// <param name="dateAcct">Accounting date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The cost components, or <see langword="null"/> when no price is found.</returns>
    public static List<CostComponent>? GetCostLayers(MCost cost, decimal? qty,
        DateTime? dateAcct, string? trxName)
    {
        var list = new List<CostComponent>();
        var remainingQty = qty ?? decimal.Zero;
        if (remainingQty == 0)
        {
            return list;
        }

        var costQ = GetQueue(cost, dateAcct, trxName);
        //
        var costAmt = decimal.Zero;
        decimal? lastPrice = null;
        //		BigDecimal firstPrice = null;
        //

        for (var i = 0; i < costQ.Length; i++)
        {
            var queue = costQ[i];
            //	Negative Qty i.e. add
            /*if (remainingQty.signum() <= 0 && queue.getCurrentQty().signum() != 0)
        {
            BigDecimal reduction = remainingQty;//anca
            if (reduction.negate().compareTo(queue.getCurrentQty()) > 0)//anca
                reduction = queue.getCurrentQty().negate();//anca
            lastPrice = queue.getCurrentCostPrice();
            BigDecimal costBatch = lastPrice.multiply(reduction);
            list.add(new CostComponent(reduction, lastPrice));
            cost = cost.add(costBatch);
            s_log.config("ASI=" + queue.getM_AttributeSetInstance_ID()
                + " - Cost=" + lastPrice + " * Qty=" + reduction+ "(!) = " + costBatch);
            //return cost;
            remainingQty = remainingQty.subtract(reduction);//anca
            if (queue.getCurrentQty().equals(Env.ZERO))
            {
                return list;
            }

        }*/
            //	Positive queue
            if ((queue.CurrentQty ?? decimal.Zero) > 0)
            {
                var reduction = remainingQty;
                if (-reduction > (queue.CurrentQty ?? decimal.Zero))
                {
                    reduction = -(queue.CurrentQty ?? decimal.Zero);
                }

                // BigDecimal oldQty = queue.getCurrentQty();
                lastPrice = queue.CurrentCostPrice ?? decimal.Zero;
                var costBatch = lastPrice.Value * reduction;
                list.Add(new CostComponent(reduction, lastPrice.Value));
                costAmt += costBatch;
                s_log.Fine("ASI=" + queue.M_AttributeSetInstance_ID
                           + " - Cost=" + lastPrice + " * Qty=" + reduction + " = " + costBatch);
                remainingQty -= reduction;
                //	Done
                if (remainingQty == 0)
                {
                    s_log.Config("Cost=" + cost);
                    return list;
                }
                //				if (firstPrice == null)
                //					firstPrice = lastPrice;
            }
        }
        //	for queue

        // TODO: arhipac: teo_sarca: implement "Insufficient Qty Cost Option"
        if (lastPrice is null)
        {
            lastPrice = MCost.GetSeedCosts(
                MProduct.Get(cost.GetCtx(), cost.M_Product_ID)!,
                cost.M_AttributeSetInstance_ID,
                MAcctSchema.Get(cost.GetCtx(), cost.C_AcctSchema_ID),
                cost.AD_Org_ID,
                cost.M_Warehouse_ID,
                cost.CostingMethod,
                0 // C_OrderLine_ID
            );
            if (lastPrice is null)
            {
                s_log.Info("No Price found");
                return null;
            }

            s_log.Info("No Cost Queue");
        }

        var costBatchLast = lastPrice.Value * remainingQty;
        s_log.Fine("RemainingQty=" + remainingQty + " * LastPrice=" + lastPrice + " = " + costBatchLast);
        costAmt += costBatchLast;
        list.Add(new CostComponent(remainingQty, lastPrice.Value));
        s_log.Config("Cost=" + cost);
        return list;
    } //	getCosts

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="ignored">Multi-key; must be 0 because the table has a single key.</param>
    /// <param name="trxName">Transaction.</param>
    /// <exception cref="ArgumentException">A non-zero multi-key was supplied.</exception>
    public MCostQueue(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, ignored, trxName)
    {
        if (ignored == 0)
        {
            //	setC_AcctSchema_ID (0);
            //	setM_AttributeSetInstance_ID (0);
            //	setM_CostElement_ID (0);
            //	setM_CostType_ID (0);
            //	setM_Product_ID (0);
            CurrentCostPrice = decimal.Zero;
            CurrentQty = decimal.Zero;
        }
        else
        {
            throw new ArgumentException("Multi-Key");
        }
    } //	MCostQueue

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row to load.</param>
    /// <param name="trxName">Transaction.</param>
    public MCostQueue(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MCostQueue

    /// <summary>
    /// Parent constructor: creates a cost queue record for a product / attribute set instance / accounting schema /
    /// organization / cost element combination.
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="trxName">Transaction.</param>
    public MCostQueue(MProduct product, int mAttributeSetInstanceId,
        MAcctSchema as_, int adOrgId, int mCostElementId, string? trxName)
        : this(product.GetCtx(), 0, trxName)
    {
        SetClientOrg(product.AD_Client_ID, adOrgId);
        Set_ValueNoCheck(COLUMNNAME_C_AcctSchema_ID, as_.C_AcctSchema_ID);
        Set_ValueNoCheck(COLUMNNAME_M_CostType_ID, as_.M_CostType_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, product.M_Product_ID);
        Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
        Set_ValueNoCheck(COLUMNNAME_M_CostElement_ID, mCostElementId);
    } //	MCostQueue

    /// <summary>
    /// Updates the record with a weighted average: <c>((OldAvg*OldQty)+(Price*Qty)) / (OldQty+Qty)</c>.
    /// </summary>
    /// <param name="amt">Total amount.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="precision">Costing precision.</param>
    public void SetCosts(decimal? amt, decimal? qty, int precision)
    {
        var oldSum = (CurrentCostPrice ?? decimal.Zero) * (CurrentQty ?? decimal.Zero);
        var newSum = amt ?? decimal.Zero; //	is total already
        var sumAmt = oldSum + newSum;
        var sumQty = (CurrentQty ?? decimal.Zero) + (qty ?? decimal.Zero);
        if (sumQty != 0)
        {
            var cost = Math.Round(sumAmt / sumQty, precision, MidpointRounding.AwayFromZero);
            CurrentCostPrice = cost;
        }

        //
        CurrentQty = (CurrentQty ?? decimal.Zero) + (qty ?? decimal.Zero);
    } //	update

    /// <summary>
    /// Returns the string representation of this record.
    /// </summary>
    /// <returns>The info string.</returns>
    /// <remarks>Java's <c>@category arhipac</c>.</remarks>
    public override string ToString()
        => GetType().Name + "[" + GetID()
           + ", AD_Org_ID=" + AD_Org_ID
           + ", M_Product_ID=" + M_Product_ID
           + ", M_ASI_ID=" + M_AttributeSetInstance_ID
           + ", Price=" + CurrentCostPrice
           + ", Qty=" + CurrentQty
           + ", DateAcct=" + DateAcct
           + "]";

    /// <summary>
    /// Pushes amounts and quantities to a new cost queue record. The costing level is not validated.
    /// </summary>
    /// <remarks>Java's <c>@category arhipac</c>. Its <c>MCostDetailAlloc.create(cd, cq, qty)</c> call is a
    /// comment in the Java source and remains one here (<c>MCostDetailAlloc</c> is not ported).</remarks>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="amt">Total amount.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="precision">Costing precision.</param>
    /// <param name="cd">Cost detail providing the accounting date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The saved cost queue record.</returns>
    public static MCostQueue Add(MProduct product, int mAttributeSetInstanceId,
        MAcctSchema as_, int adOrgId, int mCostElementId,
        decimal? amt, decimal? qty, int precision,
        MCostDetail cd,
        string? trxName)
    {
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            s_log.Fine("Entering: org=" + adOrgId + ", product=" + product.GetID()
                       + ", asi=" + mAttributeSetInstanceId + ", amt=" + amt + ", qty=" + qty
                       + ", precision=" + precision);
        }

        //
        var cq = new MCostQueue(product, mAttributeSetInstanceId, as_, adOrgId, mCostElementId, trxName);
        cq.SetCosts(amt, qty, precision);
        cq.DateAcct = cd.DateAcct;
        cq.SaveEx();
        //MCostDetailAlloc.create(cd, cq, qty);
        //
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            s_log.Fine("Leaving: " + cq);
        }

        return cq;
    }

    /// <summary>
    /// Adds a delta to the current quantity.
    /// </summary>
    /// <param name="delta">Quantity delta.</param>
    public void AddCurrentQty(decimal? delta)
    {
        CurrentQty = (CurrentQty ?? decimal.Zero) + (delta ?? decimal.Zero);
    }
} //	MCostQueue
