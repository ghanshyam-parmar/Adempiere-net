using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Average purchase-order costing method: the inventory is valued with the weighted average of the purchase order
/// prices matched to the receipt.
/// Port of <c>org.adempiere.engine.AveragePOCostingMethod</c> (656 lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>; <c>Env.ZERO</c> →
/// <see cref="decimal.Zero"/> (the port has no <c>Env.ZERO</c>); <c>Env.getCtx()</c> → <see cref="Env.GetCtx"/>.
/// Java's <c>BigDecimal.divide(value, scale, HALF_UP)</c> is <see cref="Divide"/>.</para>
/// <para>Unported neighbour classes and how they are handled:</para>
/// <list type="bullet">
/// <item><c>MTransaction</c> is not ported. Every signature that takes one takes the generated
/// <see cref="X_M_Transaction"/> instead, which exposes every column this class reads.</item>
/// <item><c>MMatchInv</c>, <c>MMatchPO</c>, <c>MLandedCostAllocation</c> and <c>MInOutLine</c> are not ported. Their
/// <c>instanceof</c> tests are reproduced by comparing <see cref="IDocumentLine.Get_TableName"/> with the table name
/// (<see cref="IsTable"/>), and the class-specific getters the Java code calls are reproduced by loading the row
/// generically — <c>MTable.Get(ctx, "&lt;Table&gt;")?.GetPO(id, trx)</c> plus a column read
/// (<see cref="GetModelColumn"/>), the convention for unported document classes.</item>
/// <item><c>MTransaction.getDocumentLine().get_C_DocType_ID()</c> needs the unported document line classes;
/// <see cref="GetDocumentTypeId"/> joins the transaction's <c>*_Line_ID</c> to its document header for the in-out,
/// inventory, movement, production and PP cost collector cases and returns 0 otherwise.</item>
/// <item><c>CostEngine</c> is not ported: <c>CostEngine.getIDColumnName(IDocumentLine)</c>,
/// <c>CostEngine.getIDColumn(IDocumentLine)</c> and <c>CostEngine.getCostThisLevel(...)</c> are inlined here as
/// <see cref="GetIDColumnName"/>, <see cref="GetIDColumn"/> and <see cref="GetCostThisLevel"/>.</item>
/// <item><c>CostEngineFactory.getCostEngine(...).createCostDetail(...)</c> is not ported either, so Java's
/// <c>adjustCostDetail(MCostDetail)</c> override is <b>omitted</b> (every branch of it dispatches through
/// <c>CostEngineFactory</c> and casts <c>transaction.getDocumentLine()</c> to unported document line classes). The base
/// class member is inherited; <see cref="CreateCostAdjustment"/> keeps the Java renumbering logic and records the
/// missing recalculation call in place.</item>
/// <item>The base class (<c>AbstractCostingMethod</c>, ported in parallel) supplies the state fields and the
/// <c>CreateReversalCostDetail</c>/<c>SetReversalCostDetail</c> helpers; the C# names follow that port
/// (<c>UpdateAmountCost</c>, <c>UpdateInventoryValue</c> public virtual, both rounding-mode overloads).</item>
/// <item>Java's deprecated <c>getNewCurrentCostPrice/getNewCurrentCostPriceLowerLevel(MCostDetail, int, int)</c>
/// overloads convert the <see cref="int"/> with <c>RoundingMode.valueOf(roundingMode)</c>; the Java enum ordinal has
/// no .NET counterpart and every caller in this package passes <c>HALF_UP</c>, so the port maps them to
/// <see cref="MidpointRounding.AwayFromZero"/>.</item>
/// <item>The generated <c>X_M_Cost</c> exposes <c>CumulatedAmt</c>/<c>CumulatedAmtLL</c>/<c>CumulatedQty</c> as
/// getter-only, so those writes use the public <c>PO.Set_ValueOfColumn</c> (Java's <c>set_ValueNoCheck</c> is
/// <see langword="protected"/> in this port and unreachable from here).</item>
/// <item>Columns Java reads through non-null <c>BigDecimal</c>s can be SQL null here and are read through
/// <see cref="OrZero"/>; <c>BigDecimal.ZERO</c> literals become <see cref="decimal.Zero"/>.</item>
/// <item>A dead Java local is omitted (warnings-as-errors rule): <c>int costDetailAdjustmentNo</c> of
/// <see cref="CreateCostAdjustment"/> (incremented, never read). Java's <c>getCalculatedCosts()</c> is a TODO stub
/// returning <see langword="null"/>; the nullable base contract keeps that return value.</item>
/// <item>Nullable dates are compared with the lifted comparison operators instead of Java's <c>compareTo</c>.</item>
/// </list>
/// </remarks>
public class AveragePOCostingMethod : AbstractCostingMethod, ICostingMethod
{
    /// <summary>
    /// Sets the costing method state for one document line and material transaction.
    /// </summary>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line being costed.</param>
    /// <param name="dimension">Cost dimension (<c>M_Cost</c> record).</param>
    /// <param name="costThisLevel">Unit cost of this level.</param>
    /// <param name="costLowLevel">Unit cost of the lower level.</param>
    /// <param name="isSalesTransaction">Whether the transaction is a sales transaction (Java <c>Boolean</c>).</param>
    /// <remarks>
    /// The lead-in <c>model instanceof MMatchInv</c> block is a table-name test; its invoice line column is read
    /// generically. <c>MTransaction</c> → <see cref="X_M_Transaction"/>; the document type for the period check comes
    /// from <see cref="GetDocumentTypeId"/>.
    /// </remarks>
    public override void SetCostingMethod(MAcctSchema accountSchema, X_M_Transaction transaction, IDocumentLine model,
        MCost dimension, decimal? costThisLevel, decimal? costLowLevel, bool? isSalesTransaction)
    {
        if (IsTable(model, "M_MatchInv"))
        {
            if (costDetail != null && costDetail.GetID() > 0)
            {
                costDetail.C_InvoiceLine_ID = GetModelColumn(model, "C_InvoiceLine_ID");
                costDetail.SaveEx();
            }

            return;
        }

        this.accountSchema = accountSchema;
        this.transaction = transaction;
        this.dimension = dimension;
        this.costThisLevel = costThisLevel ?? decimal.Zero;
        this.costLowLevel = costLowLevel ?? decimal.Zero;
        this.isSalesTransaction = isSalesTransaction;
        this.model = model;
        this.costingLevel = MProduct.Get(this.transaction.GetCtx(), this.transaction.M_Product_ID)
            ?.GetCostingLevel(accountSchema, transaction.AD_Org_ID);
        // find if this transaction exist into cost detail
        this.costDetail = MCostDetail.GetByTransaction(this.model, this.transaction,
            this.accountSchema.C_AcctSchema_ID, this.dimension.M_CostType_ID,
            this.dimension.M_CostElement_ID);

        // Setting Accounting period status
        var documentType = new MDocType(transaction.GetCtx(), GetDocumentTypeId(transaction), transaction.Get_TrxName());
        this.isOpenPeriod = MPeriod.IsOpen(transaction.GetCtx(), model.GetDateAcct(), documentType.DocBaseType,
            transaction.AD_Org_ID);

        // Setting Date Accounting based on Open Period
        if (this.isOpenPeriod == true)
        {
            this.dateAccounting = model.GetDateAcct();
        }
        else
        {
            this.dateAccounting = null; // Is Necessary define that happen in this case when period is close
        }

        this.movementQuantity = transaction.MovementQty;
    }

    /// <summary>
    /// Calculates the cost of the document line (weighted average over the accumulated quantity and amount).
    /// </summary>
    /// <remarks>
    /// <c>MTransaction</c> → <see cref="X_M_Transaction"/>; the <c>MMatchPO</c>/<c>MLandedCostAllocation</c> instance
    /// tests become table-name comparisons and their getters are read generically; <c>CostEngine.getCostThisLevel</c>
    /// is inlined as <see cref="GetCostThisLevel"/>.
    /// </remarks>
    public void Calculate()
    {
        // try find the last cost detail transaction
        lastCostDetail = MCostDetail.GetLastTransaction(model!, transaction!,
            accountSchema!.C_AcctSchema_ID, dimension!.M_CostType_ID,
            dimension.M_CostElement_ID, dateAccounting,
            costingLevel);

        // If model is reversal then no calculate cost
        // Validate if model have a reverses and processing of reverse
        if (model!.GetReversalLine_ID() > 0 && costDetail == null)
        {
            return;
        }
        else if (costDetail != null && "Y".Equals(costDetail.IsReversal, StringComparison.Ordinal)
                                     && model.GetReversalLine_ID() > 0 && !model.IsReversalParent())
        {
            SetReversalCostDetail();
            return;
        }

        // created a new instance cost detail to process calculated cost
        if (lastCostDetail == null)
        {
            lastCostDetail = new MCostDetail(transaction!,
                accountSchema!.C_AcctSchema_ID, dimension!.M_CostType_ID,
                dimension.M_CostElement_ID, decimal.Zero, decimal.Zero,
                decimal.Zero, transaction!.Get_TrxName());
            lastCostDetail.DateAcct = dateAccounting;
        }

        var quantityOnHand = GetNewAccumulatedQuantity(lastCostDetail);

        // The cost detail was created before then is necessary to update cost by
        // generate adjustment
        if (transaction!.M_Transaction_ID == lastCostDetail.M_Transaction_ID)
        {
            movementQuantity = decimal.Zero;

            // Processing provision of purchase cost
            // Provision is calculated when the last cost detail  is a material receipt and not exist of invoice line
            // if an invoice line exist for this cost detail then an invoice line was processed for this material receipt
            // and not exist different between purchase cost and invoice cost, this logic was implemented to prevent
            // that a provision of purchase cost decreases more than one times in a cost adjustment
            decimal? provisionOfPurchaseCost = decimal.Zero;
            decimal? provisionOfPurchaseCostLL = decimal.Zero;
            // Quantity accumulated from last cost transaction
            accumulatedQuantity = OrZero(GetNewAccumulatedQuantity(lastCostDetail)) + OrZero(movementQuantity);

            if (IsTable(model, "M_MatchPO"))
            {
                provisionOfPurchaseCost = lastCostDetail.CostAmt;
                provisionOfPurchaseCostLL = lastCostDetail.CostAmtLL;
                lastCostDetail.C_InvoiceLine_ID = GetModelColumn(model, "C_InvoiceLine_ID");
                lastCostDetail.SaveEx();
                // reset the accumulated quantity with last cost detail
                if (lastCostDetail != null && lastCostDetail.M_CostDetail_ID > 0)
                {
                    accumulatedQuantity = GetNewAccumulatedQuantity(lastCostDetail);
                }
            }

            adjustCost = OrZero(model.GetMovementQty()) * OrZero(costThisLevel) - OrZero(provisionOfPurchaseCost);
            adjustCostLowerLevel = OrZero(model.GetMovementQty()) * OrZero(costLowLevel) - OrZero(provisionOfPurchaseCostLL);

            accumulatedAmount = GetNewAccumulatedAmount(lastCostDetail!);
            accumulatedAmount = OrZero(accumulatedQuantity) > decimal.Zero
                ? OrZero(accumulatedAmount) + OrZero(adjustCost)
                : OrZero(accumulatedAmount) - OrZero(adjustCost);

            accumulatedAmountLowerLevel = GetNewAccumulatedAmountLowerLevel(lastCostDetail!);
            accumulatedAmountLowerLevel = OrZero(accumulatedQuantity) > decimal.Zero
                ? OrZero(accumulatedAmountLowerLevel) + OrZero(adjustCostLowerLevel)
                : OrZero(accumulatedAmountLowerLevel) - OrZero(adjustCostLowerLevel);

            currentCostPrice = Divide(OrZero(accumulatedAmount),
                OrZero(accumulatedQuantity) != decimal.Zero ? OrZero(accumulatedQuantity) : decimal.One,
                accountSchema!.GetCostingPrecision());
            currentCostPriceLowerLevel = Divide(OrZero(accumulatedAmountLowerLevel),
                OrZero(accumulatedQuantity) != decimal.Zero ? OrZero(accumulatedQuantity) : decimal.One,
                accountSchema!.GetCostingPrecision());

            if (OrZero(adjustCost) + OrZero(adjustCostLowerLevel) == decimal.Zero)
            {
                return;
            }

            // validation when the cost detail is reprocess
            if (costDetail == null)
            {
                return;
            }

            // reset with the current values
            costDetail.CostAdjustment = adjustCost;
            costDetail.Amt = OrZero(costDetail.CostAmt) + OrZero(costDetail.CostAdjustment);
            costDetail.CostAdjustmentLL = adjustCostLowerLevel;
            costDetail.AmtLL = OrZero(costDetail.CostAmtLL) + OrZero(costDetail.CostAdjustmentLL);

            UpdateAmountCost();

            return;
        }

        // calculated costing
        if ((transaction.MovementType ?? "").EndsWith("+", StringComparison.Ordinal))
        {
            // Project of cost if a cost was entry in zero, the inventory is revalued using the fist cost
            // Example ; Quantity On hand 2.00 , Total Cost : 0.00 , Transaction Quantity 4.00 , Cost Total Transaction 17.8196
            // cost This Level = ( (17.8196 / 4)  * 6 ) / 4 | (costThisLevel * costThisLevel) / lastCostDetail.getQty()

            // Detect Inventory with zero value
            // the On hand is different zero and inventory values is zero then
            if (OrZero(quantityOnHand) != decimal.Zero
                && OrZero(GetNewAccumulatedAmount(lastCostDetail!)) == decimal.Zero
                && OrZero(costThisLevel) != decimal.Zero
               )
            {
                adjustCost = (OrZero(quantityOnHand) + OrZero(movementQuantity)) * OrZero(costThisLevel)
                             - OrZero(costThisLevel) * OrZero(movementQuantity);
            } // Logic to calculate adjustment when inventory is negative
            else if (OrZero(quantityOnHand) + OrZero(movementQuantity) < decimal.Zero
                     && OrZero(GetNewCurrentCostPrice(lastCostDetail, accountSchema!.GetCostingPrecision(),
                         MidpointRounding.AwayFromZero)) != decimal.Zero
                     && OrZero(costThisLevel) == decimal.Zero)
            {
                currentCostPrice = GetNewCurrentCostPrice(lastCostDetail, accountSchema!.GetCostingPrecision(),
                    MidpointRounding.AwayFromZero);
                adjustCost = Math.Abs(OrZero(currentCostPrice) * OrZero(movementQuantity));
            }

            // If period is not open then an adjustment cost is create based on quantity on hand of attribute instance
            // the amount difference is apply to adjustment cost account, the reason is because is import distribute
            // proportionally
            if (IsTable(model, "C_LandedCostAllocation") || IsTable(model, "M_MatchPO"))
            {
                if (isOpenPeriod != true)
                {
                    var attributeSetInstanceId = 0;
                    if (IsTable(model, "C_LandedCostAllocation"))
                    {
                        attributeSetInstanceId = GetModelColumn(model, "M_AttributeSetInstance_ID");
                    }

                    if (IsTable(model, "M_MatchPO"))
                    {
                        attributeSetInstanceId = GetModelColumn(model, "M_AttributeSetInstance_ID");
                    }

                    this.movementQuantity = MCostDetail.GetQtyOnHandByASIAndSeqNo(
                        transaction.GetCtx(),
                        transaction.M_Product_ID,
                        dimension.M_CostType_ID,
                        dimension.M_CostElement_ID,
                        attributeSetInstanceId,
                        lastCostDetail.SeqNo,
                        transaction.Get_TrxName());

                    accumulatedQuantity = GetNewAccumulatedQuantity(lastCostDetail);
                    currentCostPrice = OrZero(movementQuantity) * OrZero(costThisLevel);
                    currentCostPriceLowerLevel = OrZero(movementQuantity) * OrZero(costLowLevel);
                    adjustCost = currentCostPrice;
                    adjustCostLowerLevel = currentCostPriceLowerLevel;
                }
            }
            else
            {
                accumulatedQuantity = OrZero(GetNewAccumulatedQuantity(lastCostDetail)) + OrZero(movementQuantity);
                currentCostPrice = costThisLevel;
                currentCostPriceLowerLevel = costLowLevel;
            }

            amount = OrZero(movementQuantity) * OrZero(costThisLevel);
            amountLowerLevel = OrZero(movementQuantity) * OrZero(costLowLevel);

            accumulatedAmount = GetNewAccumulatedAmount(lastCostDetail!);
            accumulatedAmount = OrZero(accumulatedQuantity) > decimal.Zero
                ? OrZero(accumulatedAmount) + OrZero(amount)
                : OrZero(accumulatedAmount) - OrZero(amount);

            accumulatedAmountLowerLevel = GetNewAccumulatedAmountLowerLevel(lastCostDetail!);
            accumulatedAmountLowerLevel = OrZero(accumulatedQuantity) > decimal.Zero
                ? OrZero(accumulatedAmountLowerLevel) + OrZero(amountLowerLevel)
                : OrZero(accumulatedAmountLowerLevel) - OrZero(amountLowerLevel);
        }
        else if ((transaction.MovementType ?? "").EndsWith("-", StringComparison.Ordinal))
        {
            // Use the last current cost price for out transaction
            if (OrZero(quantityOnHand) + OrZero(movementQuantity) >= decimal.Zero)
            {
                currentCostPrice = GetNewCurrentCostPrice(lastCostDetail, accountSchema!.GetCostingPrecision(),
                    MidpointRounding.AwayFromZero);
                currentCostPriceLowerLevel = GetNewCurrentCostPriceLowerLevel(lastCostDetail,
                    accountSchema!.GetCostingPrecision(), MidpointRounding.AwayFromZero);
            }
            else
            {
                currentCostPrice = GetCostThisLevel(accountSchema!,
                    MCostType.Get(dimension.GetCtx(), dimension.M_CostType_ID),
                    MCostElement.Get(dimension.GetCtx(), dimension.M_CostElement_ID),
                    transaction, model, costingLevel);
            }

            amount = OrZero(transaction.MovementQty) * OrZero(currentCostPrice);
            amountLowerLevel = OrZero(movementQuantity) * OrZero(currentCostPriceLowerLevel);

            accumulatedQuantity = OrZero(GetNewAccumulatedQuantity(lastCostDetail)) + OrZero(movementQuantity);

            accumulatedAmount = GetNewAccumulatedAmount(lastCostDetail!);
            accumulatedAmount = OrZero(accumulatedQuantity) > decimal.Zero
                ? OrZero(accumulatedAmount) + OrZero(amount)
                : OrZero(accumulatedAmount) - OrZero(amount);

            accumulatedAmountLowerLevel = GetNewAccumulatedAmountLowerLevel(lastCostDetail!);
            accumulatedAmountLowerLevel = OrZero(accumulatedQuantity) > decimal.Zero
                ? OrZero(accumulatedAmountLowerLevel) + OrZero(amountLowerLevel)
                : OrZero(accumulatedAmountLowerLevel) - OrZero(amountLowerLevel);

            if (costDetail != null)
            {
                costDetail.Amt = OrZero(currentCostPrice) * Math.Abs(OrZero(movementQuantity));
                costDetail.AmtLL = Math.Abs(OrZero(currentCostPriceLowerLevel) * OrZero(movementQuantity));
            }
        }

        //create new cost
        if (costDetail == null)
        {
            return;
        }

        UpdateAmountCost();
    }

    /// <summary>
    /// Creates the cost detail of the current document line when none exists or an adjustment is required.
    /// </summary>
    /// <remarks>
    /// The match-PO / landed-cost tests are table-name comparisons; <c>Msg.parseTranslation</c> →
    /// <see cref="Msg.ParseTranslation"/>.
    /// </remarks>
    private void CreateCostDetail()
    {
        // Ignore reversal transaction because is created based on the original
        // transaction
        // Validate if model have a reverses and processing of reverse
        if (model!.GetReversalLine_ID() > 0 && costDetail == null && !model.IsReversalParent())
        {
            CreateReversalCostDetail();
            return;
        }
        else if (model.GetReversalLine_ID() > 0 && !model.IsReversalParent())
        {
            return;
        }

        var seqNo = lastCostDetail!.SeqNo + 10;
        // create a new cost detail or is necessary create a new cost detail for
        // adjustment
        if ((transaction!.M_Transaction_ID != lastCostDetail.M_Transaction_ID
             && costDetail == null)
            || (OrZero(adjustCost) + OrZero(adjustCostLowerLevel) != decimal.Zero
                && costDetail == null))
        {
            // set Movement Qty in Zero because is a adjustment
            // if exist adjustment cost for Landed Cost Allocation or Match Inv then set the movement qty to zero
            if ((OrZero(adjustCost) + OrZero(adjustCostLowerLevel) != decimal.Zero && costDetail != null)
                || (IsTable(model, "C_LandedCostAllocation") || IsTable(model, "M_MatchPO")))
            {
                movementQuantity = decimal.Zero;
            }

            // create new cost detail
            costDetail = new MCostDetail(transaction, accountSchema!.C_AcctSchema_ID,
                dimension!.M_CostType_ID,
                dimension.M_CostElement_ID, Math.Abs(OrZero(currentCostPrice) * OrZero(movementQuantity)),
                Math.Abs(OrZero(currentCostPriceLowerLevel) * OrZero(movementQuantity)),
                movementQuantity, transaction.Get_TrxName());
            // set account date for this cost detail
            costDetail.DateAcct = dateAccounting;
            costDetail.SeqNo = seqNo;

            // set transaction id
            if (transaction != null)
            {
                costDetail.M_Transaction_ID = transaction.M_Transaction_ID;
            }

            // set if transaction is sales order type or not
            if (isSalesTransaction == true)
            {
                costDetail.IsSOTrx = "Y";
            }
            else if (isSalesTransaction == false)
            {
                costDetail.IsSOTrx = model.IsSOTrx() ? "Y" : "N";
            }

            if (OrZero(adjustCost) != decimal.Zero || OrZero(adjustCostLowerLevel) != decimal.Zero)
            {
                var description = costDetail.Description ?? "";
                // update adjustment cost this level
                if (OrZero(adjustCost) != decimal.Zero)
                {
                    costDetail.CostAdjustmentDate = model.GetDateAcct();
                    costDetail.CostAdjustment = adjustCost;
                    costDetail.CostAmt = decimal.Zero;
                    costDetail.Amt = OrZero(costDetail.Amt) + OrZero(costDetail.CostAdjustment);
                    costDetail.Description = description + Msg.ParseTranslation(Env.GetCtx(), "@CostAdjustment@ ")
                                                          + OrZero(adjustCost);
                }

                // update adjustment cost lower level
                if (OrZero(adjustCostLowerLevel) != decimal.Zero)
                {
                    description = costDetail.Description ?? "";
                    costDetail.CostAdjustmentDateLL = model.GetDateAcct();
                    costDetail.CostAdjustmentLL = adjustCostLowerLevel;
                    costDetail.CostAmtLL = decimal.Zero;
                    costDetail.AmtLL = OrZero(costDetail.CostAmtLL) + OrZero(costDetail.CostAdjustmentLL);
                    costDetail.Description = description + Msg.ParseTranslation(Env.GetCtx(), "@CostAdjustmentLL@ ")
                                                          + OrZero(adjustCost);
                }
            }

            UpdateAmountCost();
            return;
        }
    }

    /// <summary>
    /// Processes the cost detail: calculate, create, update the inventory value and create the cost adjustment.
    /// </summary>
    /// <returns>The cost detail of this method, or <see langword="null"/> when nothing was created.</returns>
    /// <remarks>
    /// Java's trailing commented-out <c>DB.executeUpdate</c> of the <c>Processing</c> flag is kept as a comment; it is
    /// dead code in Java as well.
    /// </remarks>
    public override MCostDetail? Process()
    {
        Calculate();
        CreateCostDetail();
        UpdateInventoryValue();
        CreateCostAdjustment();
        // if (costDetail != null && costDetail.getM_CostDetail_ID() > 0)
        //     DB.executeUpdate("UPDATE M_CostDetail SET Processing='N' WHERE M_CostDetail_ID=?", costDetail.getM_CostDetail_ID(), costDetail.get_TrxName());

        return costDetail;
    }

    /// <summary>
    /// Renumbers and re-processes the cost details that follow this one when the accounting schema adjusts COGS.
    /// </summary>
    /// <remarks>
    /// Java's second loop calls the <c>adjustCostDetail(MCostDetail)</c> override, which is not ported here (it needs
    /// <c>CostEngineFactory</c> and the unported document line classes); the processing flag reset that Java performs
    /// after that call is kept. Java's dead <c>costDetailAdjustmentNo</c> counter is omitted (warnings-as-errors).
    /// </remarks>
    public void CreateCostAdjustment()
    {
        // only re process cost detail if account schema need adjust cost
        if (!"Y".Equals(accountSchema!.IsAdjustCOGS, StringComparison.Ordinal))
        {
            return;
        }

        // void the cycle process, only process the adjustment
        if (costDetail == null || "Y".Equals(costDetail.Processing, StringComparison.Ordinal))
        {
            return;
        }

        // Check if cost detail is an earlier transaction
        // get the cost details that need be re process before this cost
        // transaction
        List<MCostDetail> costDetails = MCostDetail.GetAfterDate(costDetail, costingLevel);
        if (costDetails == null || costDetails.Count == 0)
        {
            return;
        }

        var lastCostDetail = costDetail;
        costDetail = null;

        /*System.out.println(
        "-----------------------------------ADJUSTMENT COST -------------------------------------------------"
        ); System.out.println(last_cd); System.out.println(
        "----------------------------------------------------------------------------------------------------"
        );*/

        // Renumber sequence
        foreach (var cost in costDetails)
        {
            cost.SeqNo = lastCostDetail.SeqNo + 10; // remunerate sequence
            cost.Processing = "Y";
            cost.SaveEx();
            lastCostDetail = cost;
            // Only uncomment to debug
            // Trx.get(cd.get_TrxName(), false).commit();
        }

        foreach (var cost in costDetails)
        {
            // Java: adjustCostDetail(cost);  -- omitted, see the type remarks (CostEngineFactory is not ported).
            cost.Processing = "N";
            cost.SaveEx();
            //clearAccounting(cd);
        }
    }

    /// <summary>
    /// Gets the calculated cost components of this method; Java's implementation is a TODO stub returning
    /// <see langword="null"/>.
    /// </summary>
    /// <returns>Always <see langword="null"/>, as in Java.</returns>
    protected override List<CostComponent>? GetCalculatedCosts()
    {
        // TODO Auto-generated method stub
        return null;
    }

    /// <summary>
    /// Average Invoice Get the New Current Cost Price This Level (deprecated rounding-mode overload).
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Java <c>RoundingMode</c> ordinal; mapped to
    /// <see cref="MidpointRounding.AwayFromZero"/>.</param>
    /// <returns>New current cost price of this level.</returns>
    public override decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, int roundingMode)
        => GetNewCurrentCostPrice(cost, scale, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Average Invoice Get the New Current Cost Price This Level.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>New current cost price of this level.</returns>
    public override decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, MidpointRounding roundingMode)
    {
        if (OrZero(GetNewAccumulatedQuantity(cost)) != decimal.Zero
            && OrZero(GetNewAccumulatedAmount(cost)) != decimal.Zero)
        {
            return Divide(OrZero(GetNewAccumulatedAmount(cost)), OrZero(GetNewAccumulatedQuantity(cost)), scale);
        }

        return decimal.Zero;
    }

    /// <summary>
    /// Average PO Get the New Cumulated Amt This Level.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>New cumulated amount of this level.</returns>
    public override decimal? GetNewAccumulatedAmount(MCostDetail cost)
    {
        var accumulatedAmount = decimal.Zero;
        if (OrZero(cost.Qty) > decimal.Zero)
        {
            accumulatedAmount = OrZero(cost.CumulatedAmt) + OrZero(cost.CostAmt) + OrZero(cost.CostAdjustment);
        }
        else if (OrZero(cost.Qty) < decimal.Zero)
        {
            accumulatedAmount = OrZero(cost.CumulatedAmt) - OrZero(cost.CostAmt) - OrZero(cost.CostAdjustment);
        }
        else if (OrZero(cost.Qty) == decimal.Zero)
        {
            if (OrZero(GetNewAccumulatedQuantity(cost)) > decimal.Zero)
            {
                accumulatedAmount = OrZero(cost.CumulatedAmt) + OrZero(cost.CostAmt) + OrZero(cost.CostAdjustment);
            }
            else if (OrZero(GetNewAccumulatedQuantity(cost)) < decimal.Zero)
            {
                accumulatedAmount = OrZero(cost.CumulatedAmt) - OrZero(cost.CostAmt) - OrZero(cost.CostAdjustment);
            }
        }

        return accumulatedAmount;
    }

    /// <summary>
    /// Average Invoice Get the new Cumulated Amt Low Level.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>New cumulated amount of the lower level.</returns>
    public override decimal? GetNewAccumulatedAmountLowerLevel(MCostDetail cost)
    {
        var accumulatedAmountLowerLevel = decimal.Zero;
        if (OrZero(cost.Qty) >= decimal.Zero)
        {
            accumulatedAmountLowerLevel = OrZero(cost.CumulatedAmtLL) + OrZero(cost.CostAmtLL)
                                                                  + OrZero(cost.CostAdjustmentLL);
        }
        else if (OrZero(cost.Qty) < decimal.Zero)
        {
            accumulatedAmountLowerLevel = OrZero(cost.CumulatedAmtLL) - OrZero(cost.CostAmtLL)
                                                                  - OrZero(cost.CostAdjustmentLL);
        }
        else if (OrZero(cost.Qty) == decimal.Zero)
        {
            if (OrZero(GetNewAccumulatedQuantity(cost)) > decimal.Zero)
            {
                accumulatedAmountLowerLevel = OrZero(cost.CumulatedAmtLL) + OrZero(cost.CostAmtLL)
                                                                      + OrZero(cost.CostAdjustmentLL);
            }
            else if (OrZero(GetNewAccumulatedQuantity(cost)) < decimal.Zero)
            {
                accumulatedAmountLowerLevel = OrZero(cost.CumulatedAmtLL) - OrZero(cost.CostAmtLL)
                                                                      - OrZero(cost.CostAdjustmentLL);
            }
        }

        return accumulatedAmountLowerLevel;
    }

    /// <summary>
    /// Average Invoice Get the New Current Cost Price low level (deprecated rounding-mode overload).
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Java <c>RoundingMode</c> ordinal; mapped to
    /// <see cref="MidpointRounding.AwayFromZero"/>.</param>
    /// <returns>New current cost price of the lower level.</returns>
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale, int roundingMode)
        => GetNewCurrentCostPriceLowerLevel(cost, scale, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Average Invoice Get the New Current Cost Price low level.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>New current cost price of the lower level.</returns>
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale, MidpointRounding roundingMode)
    {
        if (OrZero(GetNewAccumulatedQuantity(cost)) != decimal.Zero
            && OrZero(GetNewAccumulatedAmountLowerLevel(cost)) != decimal.Zero)
        {
            return Divide(OrZero(GetNewAccumulatedAmountLowerLevel(cost)),
                OrZero(GetNewAccumulatedQuantity(cost)), scale);
        }

        return decimal.Zero;
    }

    /// <summary>
    /// Average Invoice Get the new Cumulated Qty.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>New accumulated quantity.</returns>
    public override decimal? GetNewAccumulatedQuantity(MCostDetail cost)
        => OrZero(cost.CumulatedQty) + OrZero(cost.Qty);

    /// <summary>
    /// Updates the cost amount of the current cost detail and saves it.
    /// </summary>
    /// <remarks>
    /// <c>CostEngine.getIDColumnName/getIDColumn</c> are inlined (<see cref="GetIDColumnName"/>,
    /// <see cref="GetIDColumn"/>); the <c>MInOutLine</c>/<c>MMatchPO</c>/<c>MLandedCostAllocation</c> instance tests and
    /// getters use <see cref="IsTable"/> and <see cref="GetModelColumn"/>; <c>costDetail.setProcessed(false)</c> is the
    /// "N" flag. Unlike the average-invoice method, the match-invoice block is absent in Java and therefore here too.
    /// </remarks>
    public override void UpdateAmountCost()
    {
        if (OrZero(movementQuantity) > decimal.Zero)
        {
            costDetail!.CostAmt = OrZero(costDetail!.Amt) - OrZero(costDetail!.CostAdjustment);
            costDetail!.CostAmtLL = OrZero(costDetail!.AmtLL) - OrZero(costDetail!.CostAdjustmentLL);
        }
        else if (OrZero(movementQuantity) < decimal.Zero)
        {
            costDetail!.CostAmt = OrZero(costDetail!.Amt) + OrZero(adjustCost);
            costDetail!.CostAmtLL = OrZero(costDetail!.AmtLL) + OrZero(adjustCostLowerLevel);
        }

        costDetail!.CumulatedQty = GetNewAccumulatedQuantity(lastCostDetail!);
        costDetail!.CumulatedAmt = GetNewAccumulatedAmount(lastCostDetail!);
        costDetail!.CumulatedAmtLL = GetNewAccumulatedAmountLowerLevel(lastCostDetail!);
        costDetail!.CurrentCostPrice = currentCostPrice;
        costDetail!.CurrentCostPriceLL = currentCostPriceLowerLevel;

        // set the id for model
        var idColumnName = GetIDColumnName(model!);
        costDetail!.Set_ValueOfColumn(idColumnName, GetIDColumn(model!));
        if (IsTable(model!, "M_InOutLine"))
        {
            costDetail!.C_OrderLine_ID = GetModelColumn(model!, "C_OrderLine_ID");
            // IMPORTANT : reset possible provision purchase cost processed
            costDetail!.C_InvoiceLine_ID = 0;
        }

        if (IsTable(model!, "M_MatchPO") && costDetail!.M_InOutLine_ID == 0)
        {
            costDetail!.M_InOutLine_ID = GetModelColumn(model!, "M_InOutLine_ID");
        }

        if (IsTable(model!, "C_LandedCostAllocation"))
        {
            costDetail!.M_InOutLine_ID = GetModelColumn(model!, "M_InOutLine_ID");
            costDetail!.C_InvoiceLine_ID = GetModelColumn(model!, "C_InvoiceLine_ID");
            costDetail!.C_LandedCostAllocation_ID = GetModelColumn(model!, "C_LandedCostAllocation_ID");
            costDetail!.Processed = "N";
        }

        costDetail!.SaveEx();
    }

    /// <summary>
    /// Updates the inventory value (current cost price, cumulated amount/quantity) of the cost dimension.
    /// </summary>
    /// <remarks>
    /// The generated <c>X_M_Cost</c> exposes the cumulated columns as getter-only, so they are written through
    /// <c>PO.Set_ValueOfColumn</c>; <see cref="MCost.CurrentCostPrice"/> and <see cref="MCost.CurrentQty"/> keep their
    /// generated setters. Java's reversal-line guard of the average-invoice method is absent here, as in Java.
    /// </remarks>
    public override void UpdateInventoryValue()
    {
        if (OrZero(accumulatedQuantity) != decimal.Zero)
        {
            dimension!.CurrentCostPrice = Divide(OrZero(accumulatedAmount), OrZero(accumulatedQuantity),
                accountSchema!.GetCostingPrecision());
            dimension!.CurrentCostPriceLL = Divide(OrZero(accumulatedAmountLowerLevel),
                OrZero(accumulatedQuantity), accountSchema!.GetCostingPrecision());
        }

        dimension!.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedAmt, accumulatedAmount ?? decimal.Zero);
        dimension!.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedAmtLL, accumulatedAmountLowerLevel ?? decimal.Zero);
        dimension!.Set_ValueOfColumn(MCost.COLUMNNAME_CumulatedQty, accumulatedQuantity ?? decimal.Zero);
        dimension!.CurrentQty = accumulatedQuantity;
        dimension!.SaveEx();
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

    /// <summary>
    /// Gets whether a document line belongs to a table.
    /// </summary>
    /// <remarks>Replacement for the Java <c>instanceof</c> tests against the unported document classes.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="tableName">Table name to compare.</param>
    /// <returns><see langword="true"/> when the table names match.</returns>
    private static bool IsTable(IDocumentLine model, string tableName)
        => string.Equals(model.Get_TableName(), tableName, StringComparison.Ordinal);

    /// <summary>
    /// Loads the unported document line row generically.
    /// </summary>
    /// <remarks>
    /// The document classes (<c>MMatchInv</c>, <c>MMatchPO</c>, <c>MLandedCostAllocation</c>, <c>MInOutLine</c>) are
    /// not ported; the row is loaded with <c>MTable.Get(ctx, "&lt;Table&gt;")?.GetPO(id, trx)</c> and its columns are
    /// read through <see cref="PO"/>'s generic accessors.
    /// </remarks>
    /// <param name="model">Document line.</param>
    /// <returns>The persistent row, or <see langword="null"/> when the table/row cannot be loaded.</returns>
    private static PO? LoadModel(IDocumentLine model)
    {
        var table = MTable.Get(model.GetCtx(), model.Get_TableName());
        return table?.GetPO(model.GetID(), model.Get_TrxName());
    }

    /// <summary>
    /// Reads an integer column of an unported document line.
    /// </summary>
    /// <remarks>Replacement for the class-specific getters of the unported document classes.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or 0 when the column/row is unavailable.</returns>
    private static int GetModelColumn(IDocumentLine model, string columnName)
    {
        var po = LoadModel(model);
        if (po is null)
        {
            return 0;
        }

        var index = po.GetColumnIndex(columnName);
        return index < 0 ? 0 : po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Reproduces <c>CostEngine.getIDColumnName(IDocumentLine)</c>, which is not ported.
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <returns>The id column name.</returns>
    private static string GetIDColumnName(IDocumentLine model)
    {
        var idColumnName = (model.Get_TableName() ?? "") + "_ID";
        if (IsTable(model, "M_MatchPO"))
        {
            idColumnName = X_M_CostDetail.COLUMNNAME_C_OrderLine_ID;
        }

        if (IsTable(model, "M_MatchInv"))
        {
            idColumnName = X_M_CostDetail.COLUMNNAME_C_InvoiceLine_ID;
        }

        return idColumnName;
    }

    /// <summary>
    /// Reproduces <c>CostEngine.getIDColumn(IDocumentLine)</c>, which is not ported.
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <returns>The id to store in the cost detail.</returns>
    private static int GetIDColumn(IDocumentLine model)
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

    /// <summary>
    /// Reproduces <c>CostEngine.getCostThisLevel(...)</c>, which is not ported (the <c>CostEngine</c> class does not
    /// exist yet): the unit cost of the last transaction of the cost dimension at or before the document date.
    /// </summary>
    /// <remarks>Same SQL and arithmetic as the Java method; <c>MTransaction</c> → <see cref="X_M_Transaction"/>.</remarks>
    /// <param name="accountSchema">Accounting schema (supplies the costing precision).</param>
    /// <param name="costType">Cost type.</param>
    /// <param name="costElement">Cost element.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line.</param>
    /// <param name="costingLevel">Costing level of the product.</param>
    /// <returns>The unit cost of this level, zero when no last cost detail exists.</returns>
    private static decimal? GetCostThisLevel(MAcctSchema accountSchema, MCostType costType, MCostElement costElement,
        X_M_Transaction transaction, IDocumentLine model, string? costingLevel)
    {
        decimal? costThisLevel = decimal.Zero;
        var lastCostDetail = MCostDetail.GetLastTransaction(model,
            transaction, accountSchema.C_AcctSchema_ID, costType.M_CostType_ID,
            costElement.M_CostElement_ID, model.GetDateAcct(), costingLevel);
        if (lastCostDetail != null)
        {
            // Return of unit cost from last transaction
            if (OrZero(lastCostDetail.Qty) != decimal.Zero)
            {
                costThisLevel = Math.Abs(Divide(
                    OrZero(lastCostDetail.CostAmt) + OrZero(lastCostDetail.CostAdjustment),
                    OrZero(lastCostDetail.Qty), accountSchema.GetCostingPrecision()));
            }
            else if (OrZero(lastCostDetail.CumulatedQty) + OrZero(lastCostDetail.Qty) != decimal.Zero)
            {
                costThisLevel = Math.Abs(Divide(
                    OrZero(lastCostDetail.CostAmt) + OrZero(lastCostDetail.CostAdjustment)
                                                    + OrZero(lastCostDetail.CumulatedAmt),
                    OrZero(lastCostDetail.CumulatedQty) + OrZero(lastCostDetail.Qty),
                    accountSchema.GetCostingPrecision()));

                return costThisLevel;
            }
            else if (OrZero(lastCostDetail.CumulatedQty) != decimal.Zero)
            {
                costThisLevel = Math.Abs(Divide(OrZero(lastCostDetail.CumulatedAmt),
                    OrZero(lastCostDetail.CumulatedQty), accountSchema.GetCostingPrecision()));

                return costThisLevel;
            }
        }

        return costThisLevel;
    }

    /// <summary>
    /// Gets the document type id of the document a material transaction belongs to.
    /// </summary>
    /// <remarks>
    /// Replacement for <c>transaction.getDocumentLine().get_C_DocType_ID()</c>, which needs the unported document line
    /// classes: the transaction's <c>*_Line_ID</c> is joined to its document header for the in-out, inventory,
    /// movement, production and PP cost collector cases. <c>C_ProjectIssue</c> has no document type column, so 0 is
    /// returned for it; failures are logged and treated as "no document type".
    /// </remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <returns>The document type id, or 0 when the transaction has no resolvable document.</returns>
    private int GetDocumentTypeId(X_M_Transaction transaction)
    {
        string? sql = null;
        object?[]? parameters = null;
        if (transaction.M_InOutLine_ID > 0)
        {
            sql = "SELECT i.C_DocType_ID FROM M_InOutLine il"
                  + " INNER JOIN M_InOut i ON (i.M_InOut_ID=il.M_InOut_ID)"
                  + " WHERE il.M_InOutLine_ID=?";
            parameters = [transaction.M_InOutLine_ID];
        }
        else if (transaction.M_InventoryLine_ID > 0)
        {
            sql = "SELECT i.C_DocType_ID FROM M_InventoryLine il"
                  + " INNER JOIN M_Inventory i ON (i.M_Inventory_ID=il.M_Inventory_ID)"
                  + " WHERE il.M_InventoryLine_ID=?";
            parameters = [transaction.M_InventoryLine_ID];
        }
        else if (transaction.M_MovementLine_ID > 0)
        {
            sql = "SELECT i.C_DocType_ID FROM M_MovementLine il"
                  + " INNER JOIN M_Movement i ON (i.M_Movement_ID=il.M_Movement_ID)"
                  + " WHERE il.M_MovementLine_ID=?";
            parameters = [transaction.M_MovementLine_ID];
        }
        else if (transaction.M_ProductionLine_ID > 0)
        {
            sql = "SELECT i.C_DocType_ID FROM M_ProductionLine il"
                  + " INNER JOIN M_Production i ON (i.M_Production_ID=il.M_Production_ID)"
                  + " WHERE il.M_ProductionLine_ID=?";
            parameters = [transaction.M_ProductionLine_ID];
        }
        else if (transaction.PP_Cost_Collector_ID > 0)
        {
            sql = "SELECT i.C_DocType_ID FROM PP_Cost_Collector i WHERE i.PP_Cost_Collector_ID=?";
            parameters = [transaction.PP_Cost_Collector_ID];
        }

        if (sql is null)
        {
            return 0;
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, transaction.Get_TrxName());
            using var reader = statement.ExecuteReader();
            if (!reader.Read() || reader.IsDBNull(0))
            {
                return 0;
            }

            return reader.GetInt32(0);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            return 0;
        }
    }

    /// <summary>Recalculates the cost detail (Java's <c>adjustCostDetail</c>).</summary>
    public override void AdjustCostDetail(MCostDetail cost) => AdjustVendorReceiptCostDetail(cost, false);
}
