using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// FIFO / LIFO costing method: the inventory is valued from the cost queue layers of the cost dimension.
/// Port of <c>org.adempiere.engine.FifoLifoCostingMethod</c> (481 lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>;
/// <c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the port has no <c>Env.ZERO</c>); <c>Env.getContext(...)</c> →
/// <see cref="Env.GetContext"/>. Java's <c>BigDecimal.divide(value, scale, HALF_UP)</c> is <see cref="Divide"/>.</para>
/// <para>Unported neighbour classes and how they are handled:</para>
/// <list type="bullet">
/// <item><c>MTransaction</c> is not ported. Every signature that takes one takes the generated
/// <see cref="X_M_Transaction"/> instead, which exposes every column this class reads.</item>
/// <item><c>ProductCost</c> is not ported. Its <c>getProductCostsLayers(cost, orderLineId, zeroCostsOK)</c> only
/// null-checks the quantity/product and then delegates to <c>MCost.getCurrentCostLayers(cost, qty, orderLineId,
/// zeroCostsOK, trxName)</c>, so <see cref="Calculate"/> calls
/// <see cref="MCost.GetCurrentCostLayers(MCost, decimal?, int, bool, string?)"/> directly with the transaction
/// quantity, order line 0 and <c>zeroCostsOk = false</c> — the exact call chain of the Java code. The "No Costs for"
/// exception therefore reports the same product name.</item>
/// <item>The document line classes are not ported: Java's <c>this.model = transaction.getDocumentLine()</c> cannot be
/// reproduced (<see cref="X_M_Transaction"/> has no document-line instance), so the <c>model</c> argument of
/// <see cref="SetCostingMethod"/> is kept — callers pass exactly the line that method would have resolved.</item>
/// <item><c>MCostDetail.getLastTransaction(transaction, ...)</c> exists with an <see cref="X_M_Transaction"/> overload in
/// the port, so no substitution is needed there. <c>MAcctSchema.get</c> → <see cref="MAcctSchema.Get"/>.</item>
/// <item>Java's <c>new Timestamp(System.currentTimeMillis())</c> (accounting date of a synthesized last cost detail) is
/// <see cref="DateTime.Now"/>.</item>
/// <item>Java's <c>MCostQueue.getQueue/getQueueForAdjustment</c> are <c>MCostQueue.GetQueue</c> /
/// <c>MCostQueue.GetQueueForAdjustment</c>; <c>MCostQueue.add/adjustQty</c> are <c>MCostQueue.Add</c> /
/// <c>MCostQueue.AdjustQty</c> in the staged <c>MCostQueue</c> port. <c>CostDimension.isSameCostDimension</c> is
/// <see cref="CostDimension.IsSameCostDimension(MAcctSchema, X_M_Transaction, X_M_Transaction)"/> and
/// <see cref="CostDimension.IsSameCostDimension(MAcctSchema, IDocumentLine)"/>, ported in parallel.</item>
/// <item>Java's <c>List&lt;Object&gt; list</c> in <see cref="AdjustementQueue"/> is really a list of cost details (it
/// is cast back with <c>toArray(new MCostDetail[...])</c>); the port uses
/// <c>List&lt;MCostDetail&gt;</c> and iterates it. Java's <c>Query.firstOnly()</c> becomes
/// <c>Query.First&lt;T&gt;()</c> — the port has no "fail on multiple rows" variant.</item>
/// <item>Java's <c>BigDecimal.divide(BigDecimal)</c> without scale/rounding (<c>cd.getAmt().divide(cd.getQty())</c>,
/// and the queue price updates) throws <c>ArithmeticException</c> for a non-terminating quotient; <see cref="decimal"/>
/// division returns a rounded value instead. The explicit <c>divide(value, scale, HALF_UP)</c> sites use
/// <see cref="Divide"/>.</item>
/// <item>Java's generated <c>setCurrentCostPrice</c>/<c>setCurrentQty</c> on <c>MCost</c> are the generated properties;
/// the getter-only cumulated columns are written through the public <c>PO.Set_ValueOfColumn</c> (Java's
/// <c>set_ValueNoCheck</c> is <see langword="protected"/> here). <c>costDetail.setPrice(...)</c> writes the getter-only
/// <c>Price</c> column the same way; <c>setProcessed(false)</c> is the "N" flag.</item>
/// <item>The base class (<c>AbstractCostingMethod</c>, ported in parallel) supplies the state fields and the
/// <c>CreateReversalCostDetail</c>/<c>SetReversalCostDetail</c> helpers. Java declares
/// <c>updateInventoryValue()</c> <see langword="protected"/>; the C# base declares it <see langword="public"/>
/// <see langword="virtual"/> (an override cannot change accessibility), so this override is public — a documented
/// deviation forced by the language.</item>
/// <item>Columns Java reads through non-null <c>BigDecimal</c>s can be SQL null here and are read through
/// <see cref="OrZero"/>. Java's <c>adjustementQueue</c> spelling is kept (it is the Java member name).</item>
/// </list>
/// </remarks>
public class FifoLifoCostingMethod : AbstractCostingMethod
{
    private List<CostComponent>? m_calculatedCosts = null;

    /// <summary>
    /// Sets the costing method state for one document line and material transaction.
    /// </summary>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line being costed (Java reads it from the transaction).</param>
    /// <param name="dimension">Cost dimension (<c>M_Cost</c> record).</param>
    /// <param name="costThisLevel">Unit cost of this level.</param>
    /// <param name="costLowLevel">Unit cost of the lower level.</param>
    /// <param name="isSalesTransaction">Whether the transaction is a sales transaction (Java <c>Boolean</c>).</param>
    /// <remarks>
    /// Java ignores the <paramref name="model"/> argument and assigns <c>transaction.getDocumentLine()</c> instead;
    /// <c>MTransaction</c> is not ported and <see cref="X_M_Transaction"/> exposes no document-line instance, so the
    /// argument is kept (see the type remarks).
    /// </remarks>
    public override void SetCostingMethod(MAcctSchema accountSchema, X_M_Transaction transaction, IDocumentLine model,
        MCost dimension, decimal? costThisLevel, decimal? costLowLevel, bool? isSalesTransaction)
    {
        this.accountSchema = accountSchema;
        this.transaction = transaction;
        this.dimension = dimension;
        this.costThisLevel = costThisLevel ?? decimal.Zero;
        this.costLowLevel = costLowLevel ?? decimal.Zero;
        this.isSalesTransaction = isSalesTransaction;
        this.model = model;
        this.costingLevel = MProduct.Get(this.transaction.GetCtx(), this.transaction.M_Product_ID)
            ?.GetCostingLevel(accountSchema, this.transaction.AD_Org_ID);
        this.costDetail = MCostDetail.GetByTransaction(this.model, this.transaction,
            this.accountSchema.C_AcctSchema_ID, this.dimension.M_CostType_ID,
            this.dimension.M_CostElement_ID);
    }

    /// <summary>
    /// Calculates the cost components of the transaction quantity from the FIFO/LIFO cost queue layers.
    /// </summary>
    /// <remarks>
    /// <c>ProductCost</c> is not ported; the Java call chain
    /// <c>new ProductCost(...); pc.setQty(transaction.getMovementQty()); pc.getProductCostsLayers(dimension, 0, false)</c>
    /// ends in <c>MCost.getCurrentCostLayers</c>, which is called directly here.
    /// </remarks>
    public void Calculate()
    {
        var ccs = MCost.GetCurrentCostLayers(dimension!, transaction!.MovementQty, 0, false,
            transaction.Get_TrxName());
        if (ccs == null || ccs.Count == 0)
        {
            var product = MProduct.Get(Env.GetCtx(), model!.M_Product_ID);
            throw new AdempiereException("No Costs for " + product?.Name);
        }

        m_calculatedCosts = ccs;
    }

    /// <summary>
    /// Gets the calculated cost components, calculating them when that has not happened yet.
    /// </summary>
    /// <returns>The cost components of the last calculation (never <see langword="null"/> after
    /// <see cref="Calculate"/> succeeds).</returns>
    protected override List<CostComponent>? GetCalculatedCosts()
    {
        if (m_calculatedCosts == null)
        {
            Calculate();
        }

        return m_calculatedCosts;
    }

    /// <summary>
    /// Updates the cumulated amount/quantity of the cost dimension.
    /// </summary>
    /// <remarks>
    /// Java declares this member <see langword="protected"/>; the port's base declares it public virtual, so the
    /// override is public (documented deviation). The getter-only cumulated columns are written through
    /// <c>PO.Set_ValueOfColumn</c>.
    /// </remarks>
    public override void UpdateInventoryValue()
    {
        dimension!.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedAmt, accumulatedAmount ?? decimal.Zero);
        dimension!.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedAmtLL, accumulatedAmountLowerLevel ?? decimal.Zero);
        dimension!.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedQty, accumulatedQuantity ?? decimal.Zero);
        dimension!.CurrentQty = accumulatedQuantity;
        dimension!.SaveEx();
    }

    /// <summary>
    /// Updates the current cost price/quantity of the cost dimension from the first cost queue layer of the cost detail.
    /// </summary>
    /// <param name="m_costdetail">Cost detail whose quantity is adjusted.</param>
    /// <remarks>
    /// Java's <c>dimension.getM_CostType()</c>/<c>dimension.getM_CostElement()</c> (generated foreign-key getters) are
    /// loaded with <see cref="MCostType.Get(IDictionary{string, object?}, int)"/> and
    /// <see cref="MCostElement.Get(IDictionary{string, object?}, int)"/>.
    /// </remarks>
    public void UpdateCurrentCost(MCostDetail m_costdetail)
    {
        MCostQueue[] cQueue = MCostQueue.GetQueue(dimension!, m_costdetail.DateAcct, m_costdetail.Get_TrxName());
        //TODO: need evaluate this!
        if (cQueue != null)
        {
            var ct = MCostType.Get(dimension!.GetCtx(), dimension.M_CostType_ID);
            if (cQueue.Length > 0 && ct.IsFifo())
            {
                dimension.CurrentCostPrice = cQueue[0].CurrentCostPrice;
            }
            else if (cQueue.Length > 0 && MCostElement.COSTELEMENTTYPE_LandedCost.Equals(
                         MCostElement.Get(dimension.GetCtx(), dimension.M_CostElement_ID).CostElementType))
            {
                dimension.CurrentCostPrice = cQueue[0].CurrentCostPrice;
            }
        }

        dimension!.CurrentQty = OrZero(dimension.CurrentQty) + OrZero(m_costdetail.Qty);

        if (cQueue != null && cQueue.Length > 0)
        {
            var cAmt = OrZero(cQueue[0].CurrentCostPrice) * OrZero(m_costdetail.Qty);
            dimension.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedAmt, OrZero(dimension.CumulatedAmt) + cAmt);
            dimension.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedQty,
                OrZero(dimension.CumulatedQty) + OrZero(m_costdetail.Qty));
        }

        log.Finer("QtyAdjust - FiFo/Lifo - " + dimension);
        dimension.SaveEx();
    }

    /// <summary>
    /// Processes the cost detail of this method.
    /// </summary>
    /// <returns>The cost detail, or <see langword="null"/> when none was processed.</returns>
    public override MCostDetail? Process()
    {
        ProcessCostDetail();
        return costDetail;
    }

    /// <summary>
    /// Processes the cost detail: finds the last cost detail, handles reversals and either creates the cost details of
    /// the document line or recalculates the existing one.
    /// </summary>
    /// <remarks>
    /// <c>MTransaction</c> → <see cref="X_M_Transaction"/>; <c>MCostDetail.getLastTransaction(transaction, ...)</c> uses
    /// the ported <see cref="X_M_Transaction"/> overload; <c>createCostDetails()</c> is the base class member;
    /// <c>CostDimension.isSameCostDimension</c> is <see cref="CostDimension.IsSameCostDimension(MAcctSchema, IDocumentLine)"/>;
    /// <c>costDetail.getDateAcct().compareTo(...)</c> is the lifted <see cref="DateTime"/> comparison, which yields
    /// <see langword="false"/> for a null date where Java would throw. <c>new Timestamp(System.currentTimeMillis())</c>
    /// is <see cref="DateTime.Now"/>.
    /// </remarks>
    public void ProcessCostDetail()
    {
        //check if document is entered with delay
        lastCostDetail = MCostDetail.GetLastTransaction(transaction!, accountSchema!.C_AcctSchema_ID,
            dimension!.M_CostType_ID, dimension.M_CostElement_ID, costingLevel);
        if (lastCostDetail == null)
        {
            lastCostDetail = new MCostDetail(transaction!, accountSchema!.C_AcctSchema_ID,
                dimension!.M_CostType_ID, dimension.M_CostElement_ID, decimal.Zero, decimal.Zero, decimal.Zero,
                transaction!.Get_TrxName());
            lastCostDetail.DateAcct = DateTime.Now;
        }

        if (model!.GetReversalLine_ID() > 0)
        {
            CreateReversalCostDetail();
            var cq = MCostQueue.GetQueueForAdjustment(costDetail!, dimension!, model.Get_TrxName());
            if (OrZero(cq.CurrentQty) > OrZero(costDetail!.Qty)
                || OrZero(cq.CurrentQty) == OrZero(costDetail!.CurrentQty))
            {
                cq.CurrentQty = OrZero(cq.CurrentQty) + OrZero(costDetail.Qty);
                dimension!.CurrentQty = OrZero(dimension.CurrentQty) + OrZero(costDetail.Qty);
                cq.SaveEx();
                dimension.SaveEx();
            }
            else
            {
                ProcessCostDetail(costDetail);
            }

            return;
        }

        if (costDetail == null)
        {
            foreach (var cost in CreateCostDetails())
            {
                if (CostDimension.IsSameCostDimension(accountSchema!, model)
                    && ("M+".Equals(transaction!.MovementType, StringComparison.Ordinal)
                        || "M-".Equals(transaction.MovementType, StringComparison.Ordinal)))
                {
                    costDetail = cost;
                    continue;
                }

                ProcessCostDetail(cost);

                if (costDetail?.DateAcct < lastCostDetail!.DateAcct)
                {
                    AdjustementQueue(cost);
                }
            }
        }
        else
        {
            amount = OrZero(transaction!.MovementQty) * (OrZero(costThisLevel) + OrZero(costLowLevel));
            amountLowerLevel = OrZero(transaction.MovementQty) * OrZero(costLowLevel);
            accumulatedQuantity = dimension!.CumulatedQty;
            adjustCost = OrZero(amount) - OrZero(costDetail.Amt);
            accumulatedAmount = OrZero(costDetail.CumulatedAmt) + OrZero(amount) + OrZero(adjustCost);
            accumulatedAmountLowerLevel = OrZero(GetNewAccumulatedAmountLowerLevel(lastCostDetail!))
                                          + OrZero(amountLowerLevel);
            if (OrZero(accumulatedAmount) != decimal.Zero)
            {
                currentCostPrice = Divide(OrZero(accumulatedAmount),
                    OrZero(accumulatedQuantity) != decimal.Zero ? OrZero(accumulatedQuantity) : decimal.One,
                    accountSchema!.GetCostingPrecision());
            }
            else
            {
                currentCostPrice = decimal.Zero;
            }

            if (OrZero(accumulatedAmountLowerLevel) != decimal.Zero)
            {
                currentCostPriceLowerLevel = Divide(OrZero(accumulatedAmountLowerLevel),
                    OrZero(accumulatedQuantity) != decimal.Zero ? OrZero(accumulatedQuantity) : decimal.One,
                    accountSchema!.GetCostingPrecision());
            }
            else
            {
                currentCostPriceLowerLevel = decimal.Zero;
            }

            if (OrZero(adjustCost) != decimal.Zero)
            {
                costDetail.CostAdjustment = adjustCost;
                costDetail.Processed = "N";
                costDetail.Description = "Adjust Cost:" + adjustCost;
                costDetail.CostAdjustmentDate = model.GetDateAcct();
                costDetail.SaveEx();
            }

            costDetail.SaveEx();
            if (costDetail.CostAdjustmentDate != null)
            {
                if ("Y".Equals(accountSchema!.IsAdjustCOGS, StringComparison.Ordinal))
                {
                    AdjustementQueue(costDetail);
                }
            }
        }
    }

    /// <summary>
    /// Processes one cost detail: adds or consumes cost queue layers and updates the dimension.
    /// </summary>
    /// <param name="costDetail">Cost detail to process (Java shadows the field with this parameter).</param>
    /// <remarks>
    /// <c>MAcctSchema.get</c> → <see cref="MAcctSchema.Get"/>; <c>MProduct.get</c> → <see cref="MProduct.Get"/>;
    /// <c>MCostQueue.add</c> → <see cref="MCostQueue.Add"/>; <c>MCostQueue.adjustQty</c> →
    /// <see cref="MCostQueue.AdjustQty"/>; the getter-only <c>Price</c> column is written through
    /// <c>PO.Set_ValueOfColumn</c>. Java assigns <c>CumulatedAmt</c> from <c>dimension.getCumulatedQty()</c> (an
    /// upstream defect); the port keeps that assignment for line-for-line fidelity.
    /// </remarks>
    public void ProcessCostDetail(MCostDetail costDetail)
    {
        var addition = OrZero(costDetail.Qty) > decimal.Zero;
        var as_ = MAcctSchema.Get(costDetail.GetCtx(), costDetail.C_AcctSchema_ID);
        var precision = as_.GetCostingPrecision();
        var product = MProduct.Get(costDetail.GetCtx(), costDetail.M_Product_ID);
        var price = costDetail.Amt;

        if (OrZero(costDetail.Qty) != decimal.Zero)
        {
            price = Divide(OrZero(costDetail.Amt), OrZero(costDetail.Qty), precision);
        }

        var AD_Org_ID = costDetail.AD_Org_ID;
        var M_ASI_ID = costDetail.M_AttributeSetInstance_ID;

        if (costDetail.C_OrderLine_ID != 0 && !(model!.GetReversalLine_ID() > 0))
        {
            log.Finer("Inv - FiFo/LiFo - amt=" + costDetail.Amt + ", qty=" + costDetail.Qty + " [NOTHING TO DO]");
        }

        else if (costDetail.M_InOutLine_ID != 0 //	AR Shipment Detail Record
                 || costDetail.M_MovementLine_ID != 0
                 || costDetail.M_InventoryLine_ID != 0
                 || costDetail.M_ProductionLine_ID != 0
                 || costDetail.C_ProjectIssue_ID != 0
                 || costDetail.PP_Cost_Collector_ID != 0
                 || costDetail.C_LandedCostAllocation_ID != 0)
        {
            if (addition)
            {
                MCostQueue.Add(product!, M_ASI_ID,
                    as_, AD_Org_ID, costDetail.M_CostElement_ID,
                    costDetail.Amt, costDetail.Qty, precision,
                    costDetail, costDetail.Get_TrxName());
            }
            else
            {
                var amtQueue = MCostQueue.AdjustQty(dimension!,
                    -OrZero(costDetail.Qty), costDetail.DateAcct, costDetail.Get_TrxName());
                amtQueue = -OrZero(amtQueue); // outgoing amt should be negative
                if (OrZero(costDetail.Amt) != OrZero(amtQueue))
                {
                    var priceQueue = decimal.Zero;
                    if (OrZero(costDetail.Qty) != decimal.Zero)
                    {
                        priceQueue = Divide(OrZero(amtQueue), OrZero(costDetail.Qty), precision);
                    }

                    log.Warning("Amt not match " + this + ": price=" + price + ", priceQueue=" + priceQueue
                                                                        + " [ADJUSTED]");
                    // FIXME: teo_sarca: should not happen
                    if ("Y".Equals(Env.GetContext(costDetail.GetCtx(), "#M_CostDetail_CorrectAmt"),
                            StringComparison.Ordinal))
                    {
                        costDetail.Amt = amtQueue;
                        costDetail.Amt = amtQueue;
                        costDetail.Set_ValueOfColumn(X_M_CostDetail.COLUMNNAME_Price, priceQueue);
                    }
                    else
                    {
                        throw new AdempiereException("Amt not match " + this + ": price=" + price
                                                                       + ", priceQueue=" + priceQueue);
                    }
                }
            }

            costDetail.CumulatedQty = dimension!.CumulatedQty;
            costDetail.CumulatedAmt = dimension.CumulatedQty;
            costDetail.CumulatedAmtLL = GetNewAccumulatedAmountLowerLevel(lastCostDetail!);
            costDetail.CurrentCostPrice = dimension.CurrentCostPrice;
            UpdateCurrentCost(costDetail);
            costDetail.SaveEx();
            this.costDetail = costDetail;
        }
    }

    /// <summary>
    /// Adjusts the cost queue layers of the cost details that follow an adjustment.
    /// </summary>
    /// <param name="costDetail">Cost detail whose later details are adjusted.</param>
    /// <remarks>
    /// Java's <c>List&lt;Object&gt;</c> becomes <c>List&lt;MCostDetail&gt;</c> (see the type remarks);
    /// <c>get(cd)</c>/<c>getPrevious(trx)</c>/<c>getNext(trx)</c> are the static helpers below;
    /// <c>CostDimension.isSameCostDimension</c> is <see cref="CostDimension.IsSameCostDimension(MAcctSchema, X_M_Transaction, X_M_Transaction)"/>;
    /// Java's unrounded <c>divide</c> is a plain <see cref="decimal"/> division here. The two identical branches of
    /// Java's <c>if (costDetail.getCostAdjustmentDate() != null) ... else ...</c> (both call
    /// <c>MCostDetail.getAfterDate(costDetail, costingLevel)</c>) are kept.
    /// </remarks>
    public void AdjustementQueue(MCostDetail costDetail)
    {
        List<MCostDetail> cds;
        if (costDetail.CostAdjustmentDate != null)
        {
            cds = MCostDetail.GetAfterDate(costDetail, costingLevel);
        }
        else
        {
            cds = MCostDetail.GetAfterDate(costDetail, costingLevel);
        }

        var list = new List<MCostDetail>();

        foreach (var cd in cds)
        {
            if (cd == null)
            {
                throw new AdempiereException("Error do not exist adjustment");
            }

            var cq = MCostQueue.GetQueueForAdjustment(cd, dimension!, model!.Get_TrxName());
            var trx = Get(cd);
            //first condition - cost adjustement
            //second condition - delayed transaction
            if ((OrZero(cq.CurrentQty) != decimal.Zero
                 && ("C-".Equals(trx!.MovementType, StringComparison.Ordinal)
                     || "I+".Equals(trx.MovementType, StringComparison.Ordinal)
                     || "I-".Equals(trx.MovementType, StringComparison.Ordinal))
                 && cd.CostAdjustmentDate != null)
                || (("C-".Equals(trx!.MovementType, StringComparison.Ordinal)
                     || "I+".Equals(trx.MovementType, StringComparison.Ordinal)
                     || "I-".Equals(trx.MovementType, StringComparison.Ordinal))
                    && (transaction!.MovementType ?? "").EndsWith("+", StringComparison.Ordinal)))
            {
                cq.AddCurrentQty(-OrZero(cd.Qty));
                cq.SaveEx();
                cd.Processed = "N";
                cd.Amt = OrZero(cd.Qty) * (OrZero(costThisLevel) + OrZero(costLowLevel));
                cd.SaveEx();
                list.Add(cd);
            }
            else if ("V+".Equals(trx!.MovementType, StringComparison.Ordinal)
                     && costDetail.CostAdjustmentDate != null)
            {
                cd.Processed = "N";
                cd.Amt = amount;
                cd.SaveEx();
                cq.CurrentCostPrice = OrZero(cd.Amt) / OrZero(cd.Qty);
                cq.SaveEx();
                break;
            }
            else if ("M+".Equals(trx!.MovementType, StringComparison.Ordinal)
                     || "M-".Equals(trx.MovementType, StringComparison.Ordinal))
            {
                X_M_Transaction? trxTo;
                if ("M+".Equals(trx.MovementType, StringComparison.Ordinal))
                {
                    trxTo = GetPrevious(trx);
                }
                else
                {
                    trxTo = GetNext(trx);
                }

                cd.Processed = "N";
                if (CostDimension.IsSameCostDimension(accountSchema!, trx, trxTo!))
                {
                    cd.Amt = OrZero(cd.Qty) * (OrZero(costThisLevel) + OrZero(costLowLevel));
                    cd.SaveEx();
                }
                else
                {
                    cq.AddCurrentQty(-OrZero(cd.Qty));
                    cd.Amt = OrZero(cd.Qty) * (OrZero(costThisLevel) + OrZero(costLowLevel));
                    cd.SaveEx();
                    if ("M+".Equals(trx.MovementType, StringComparison.Ordinal))
                    {
                        cq.CurrentCostPrice = OrZero(cd.Amt) / OrZero(cd.Qty);
                    }

                    if (OrZero(cq.CurrentCostPrice) == decimal.Zero)
                    {
                        cq.CurrentCostPrice = cd.CurrentCostPrice;
                    }

                    cq.SaveEx();
                    list.Add(cd);
                }
            }
            else
            {
                continue;
            }
        }

        foreach (var cd in list)
        {
            ProcessCostDetail(cd);
        }
    }

    /// <summary>
    /// Gets the material transaction that matches the product, transaction and quantity of a cost detail.
    /// </summary>
    /// <remarks>
    /// <c>MTransaction</c> → <see cref="X_M_Transaction"/>; Java's <c>Query.firstOnly()</c> (which throws on more than
    /// one row) becomes <c>Query.First&lt;T&gt;()</c>, since the port's <see cref="Query"/> has no "only" variant.
    /// </remarks>
    /// <param name="cd">Cost detail.</param>
    /// <returns>The matching transaction, or <see langword="null"/> when none matches.</returns>
    public static X_M_Transaction? Get(MCostDetail cd)
    {
        var whereClause = X_M_Transaction.COLUMNNAME_M_Product_ID + "=? AND "
                          + X_M_Transaction.COLUMNNAME_M_Transaction_ID + "=? AND "
                          + X_M_Transaction.COLUMNNAME_MovementQty + "=?";
        var trx = new Query(cd.GetCtx(), X_M_Transaction.Table_Name, whereClause, cd.Get_TrxName())
            .SetClient_ID()
            .SetParameters(cd.M_Product_ID, cd.M_Transaction_ID, cd.Qty)
            .First<X_M_Transaction>();
        return trx;
    }

    /// <summary>
    /// Gets the previous transaction (lower id, opposite quantity) of a material transaction.
    /// </summary>
    /// <remarks><c>MTransaction</c> → <see cref="X_M_Transaction"/>.</remarks>
    /// <param name="trx">Reference transaction.</param>
    /// <returns>The previous matching transaction, or <see langword="null"/>.</returns>
    public static X_M_Transaction? GetPrevious(X_M_Transaction trx)
    {
        var whereClause = X_M_Transaction.COLUMNNAME_M_Transaction_ID + "<? AND "
                          + X_M_Transaction.COLUMNNAME_M_Product_ID + "=? AND "
                          + X_M_Transaction.COLUMNNAME_MovementQty + "=?";
        return new Query(trx.GetCtx(), X_M_Transaction.Table_Name, whereClause, trx.Get_TrxName())
            .SetClient_ID()
            .SetParameters(trx.M_Transaction_ID, trx.M_Product_ID, -OrZero(trx.MovementQty))
            .First<X_M_Transaction>();
    }

    /// <summary>
    /// Gets the next transaction (higher id, opposite quantity) of a material transaction.
    /// </summary>
    /// <remarks><c>MTransaction</c> → <see cref="X_M_Transaction"/>.</remarks>
    /// <param name="trx">Reference transaction.</param>
    /// <returns>The next matching transaction, or <see langword="null"/>.</returns>
    public static X_M_Transaction? GetNext(X_M_Transaction trx)
    {
        var whereClause = X_M_Transaction.COLUMNNAME_M_Transaction_ID + ">? AND "
                          + X_M_Transaction.COLUMNNAME_M_Product_ID + "=? AND "
                          + X_M_Transaction.COLUMNNAME_MovementQty + "=?";
        return new Query(trx.GetCtx(), X_M_Transaction.Table_Name, whereClause, trx.Get_TrxName())
            .SetClient_ID()
            .SetParameters(trx.M_Transaction_ID, trx.M_Product_ID, -OrZero(trx.MovementQty))
            .First<X_M_Transaction>();
    }

    /// <summary>
    /// Gets the New Current Cost Price This Level (deprecated rounding-mode overload).
    /// </summary>
    /// <param name="cd">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Java <c>RoundingMode</c> ordinal; mapped to
    /// <see cref="MidpointRounding.AwayFromZero"/>.</param>
    /// <returns>New current cost price of this level.</returns>
    public override decimal? GetNewCurrentCostPrice(MCostDetail cd, int scale, int roundingMode)
        => GetNewCurrentCostPrice(cd, scale, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Gets the New Current Cost Price This Level.
    /// </summary>
    /// <param name="cd">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>New current cost price of this level.</returns>
    public override decimal? GetNewCurrentCostPrice(MCostDetail cd, int scale, MidpointRounding roundingMode)
    {
        if (OrZero(GetNewAccumulatedQuantity(cd)) != decimal.Zero
            && OrZero(GetNewAccumulatedAmount(cd)) != decimal.Zero)
        {
            return Divide(OrZero(GetNewAccumulatedAmount(cd)), OrZero(GetNewAccumulatedQuantity(cd)), scale);
        }

        return decimal.Zero;
    }

    /// <summary>
    /// Gets the New Cumulated Amt This Level.
    /// </summary>
    /// <param name="cd">Cost detail.</param>
    /// <returns>New cumulated amount of this level.</returns>
    public override decimal? GetNewAccumulatedAmount(MCostDetail cd)
    {
        var cumulatedAmt = decimal.Zero;
        if (OrZero(cd.Qty) > decimal.Zero)
        {
            cumulatedAmt = OrZero(cd.CumulatedAmt) + OrZero(cd.CostAmt) + OrZero(cd.CostAdjustment);
        }
        else
        {
            cumulatedAmt = OrZero(cd.CumulatedAmt) - OrZero(cd.CostAmt) - OrZero(cd.CostAdjustment);
        }

        return cumulatedAmt;
    }

    /// <summary>
    /// Gets the New Current Cost Price low level (deprecated rounding-mode overload).
    /// </summary>
    /// <param name="cd">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Java <c>RoundingMode</c> ordinal; mapped to
    /// <see cref="MidpointRounding.AwayFromZero"/>.</param>
    /// <returns>New current cost price of the lower level.</returns>
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cd, int scale, int roundingMode)
        => GetNewCurrentCostPriceLowerLevel(cd, scale, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Gets the New Current Cost Price low level.
    /// </summary>
    /// <param name="cd">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>New current cost price of the lower level.</returns>
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cd, int scale, MidpointRounding roundingMode)
    {
        if (OrZero(GetNewAccumulatedQuantity(cd)) != decimal.Zero
            && OrZero(GetNewAccumulatedAmountLowerLevel(cd)) != decimal.Zero)
        {
            return Divide(OrZero(GetNewAccumulatedAmountLowerLevel(cd)),
                OrZero(GetNewAccumulatedQuantity(cd)), scale);
        }

        return decimal.Zero;
    }

    /// <summary>
    /// Gets the new Cumulated Amt Low Level.
    /// </summary>
    /// <param name="cd">Cost detail.</param>
    /// <returns>New cumulated amount of the lower level.</returns>
    public override decimal? GetNewAccumulatedAmountLowerLevel(MCostDetail cd)
    {
        var cumulatedAmtLL = decimal.Zero;
        if (OrZero(cd.Qty) > decimal.Zero)
        {
            cumulatedAmtLL = OrZero(cd.CumulatedAmtLL) + OrZero(cd.CostAmtLL) + OrZero(cd.CostAdjustmentLL);
        }
        else
        {
            cumulatedAmtLL = OrZero(cd.CumulatedAmtLL) - OrZero(cd.CostAmtLL) - OrZero(cd.CostAdjustmentLL);
        }

        return cumulatedAmtLL;
    }

    /// <summary>
    /// Gets the new Cumulated Qty.
    /// </summary>
    /// <param name="cd">Cost detail.</param>
    /// <returns>New accumulated quantity.</returns>
    public override decimal? GetNewAccumulatedQuantity(MCostDetail cd) => OrZero(cd.CumulatedQty) + OrZero(cd.Qty);

    /// <summary>
    /// Updates the cost amount of the current cost detail from the cost of this and the lower level.
    /// </summary>
    /// <remarks>
    /// Java uses <c>String.contains</c> on the movement type (<c>"+"</c>, <c>"-"</c>), not only <c>endsWith</c> as in
    /// the average methods; that is reproduced here.
    /// </remarks>
    public override void UpdateAmountCost()
    {
        if ((transaction!.MovementType ?? "").Contains("+", StringComparison.Ordinal))
        {
            costDetail!.CostAmt = Math.Abs(OrZero(costThisLevel) * OrZero(transaction.MovementQty));
            costDetail!.CostAmtLL = Math.Abs(OrZero(costLowLevel) * OrZero(transaction.MovementQty));
        }

        if ((transaction.MovementType ?? "").Contains("-", StringComparison.Ordinal))
        {
            costDetail!.CostAmt = costDetail!.Amt;
            costDetail!.CostAmtLL = costDetail!.AmtLL;
        }
    }

    /// <summary>
    /// Returns <paramref name="value"/>, or zero when it is <see langword="null"/>.
    /// </summary>
    /// <remarks>Substitution for Java's assumption that <c>BigDecimal</c> columns are non-null.</remarks>
    /// <param name="value">Nullable amount or quantity.</param>
    /// <returns>The value, or <see cref="decimal.Zero"/>.</returns>
    private static decimal OrZero(decimal? value) => value ?? decimal.Zero;

    /// <summary>
    /// Java's <c>BigDecimal.divide(divisor, scale, RoundingMode.HALF_UP)</c>.
    /// </summary>
    /// <remarks>
    /// <see cref="decimal"/> division followed by <see cref="Math.Round(decimal, int, MidpointRounding)"/> with
    /// <see cref="MidpointRounding.AwayFromZero"/>.
    /// </remarks>
    /// <param name="dividend">Dividend.</param>
    /// <param name="divisor">Divisor.</param>
    /// <param name="scale">Number of decimals.</param>
    /// <returns>The rounded quotient.</returns>
    private static decimal Divide(decimal dividend, decimal divisor, int scale)
        => Math.Round(dividend / divisor, scale, MidpointRounding.AwayFromZero);
}
