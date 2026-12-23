using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Last-purchase-order-price costing method: after a receipt/order match the current cost price becomes the price of
/// the last purchase order of the product.
/// Port of <c>org.adempiere.engine.LastPOPriceCostingMethod</c> (203 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the Java members, statements and comments are kept in the original order; only the
/// language/API mappings below change the text.</para>
/// <para>Base contract: this class derives from <see cref="AbstractCostingMethod"/> (ported in the same folder), which
/// re-declares the <c>ICostingMethod</c> members <see cref="SetCostingMethod"/> and <see cref="Process"/> abstract
/// (unlike Java, C# requires an abstract class to repeat interface members it does not implement), so both are
/// <c>override</c>s here while the Java class implements the interface directly (hence no <c>@Override</c> there).
/// Java's <c>process()</c> returns a non-null <c>MCostDetail</c>; the port's <c>ICostingMethod.Process</c> declares
/// <c>MCostDetail?</c> (its lookup members are nullable), so the nullable return is kept here to match the interface.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see langword="decimal"/>?; <c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the port's
/// <see cref="Env"/> declares no <c>ZERO</c>); <c>signum()</c> comparisons → comparisons against
/// <see cref="decimal.Zero"/>; <c>BigDecimal.divide(divisor, scale, RoundingMode.HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>;
/// <c>RoundingMode</c> → <see cref="MidpointRounding"/>; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>Boolean</c> → <see langword="bool"/>?.</item>
/// <item><c>MTransaction</c> is not ported; the generated <see cref="X_M_Transaction"/> is used instead, as in
/// <see cref="MCostDetail"/>.</item>
/// <item><c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>logger.finer(msg)</c> →
/// <see cref="CLogger.Finer"/> with the same messages.</item>
/// <item><c>dimension.add(amt, qty)</c> → <see cref="MCost.Add"/>; <c>dimension.setCurrentCostPrice(price)</c> →
/// <see cref="MCost.SetCurrentCostPrice"/> (the port's null-to-zero replacement for Java's overridden setter);
/// <c>dimension.setCurrentQty(...)</c> keeps the generated setter.</item>
/// <item>The port's nullable decimal columns/fields are read as zero where Java's <c>BigDecimal</c> would be non-null
/// (<c>?? decimal.Zero</c>), following the convention of <see cref="MCostDetail"/>; Java would throw a
/// <c>NullPointerException</c> on a null amount/quantity.</item>
/// <item>Java's <c>getNewCurrentCostPrice(..., int roundingMode)</c>/<c>getNewCurrentCostPriceLowerLevel(...,
/// int roundingMode)</c> deprecated overloads used <c>RoundingMode.valueOf(int)</c>; the port converts the legacy
/// ordinal with a cast to <see cref="MidpointRounding"/>. They are kept although unused (as in Java) and are not
/// marked obsolete.</item>
/// <item>Java's empty <c>updateAmountCost()</c> override is kept; the base class declares it abstract.</item>
/// <item>No behaviour is omitted: every Java member of the class is ported, and the class-level
/// <c>getCalculatedCosts()</c> keeps Java's <see langword="null"/> result.</item>
/// </list>
/// </remarks>
public class LastPOPriceCostingMethod : AbstractCostingMethod
{
    /// <summary>
    /// Initializes the costing method with the accounting schema, material transaction, document line, cost dimension
    /// and prices the engine computed for the transaction.
    /// </summary>
    /// <remarks>Port of Java <c>setCostingMethod</c> (lines 34-50); <c>MTransaction</c> →
    /// <see cref="X_M_Transaction"/>.</remarks>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line that produced the transaction.</param>
    /// <param name="dimension">Cost dimension (<c>M_Cost</c> record) of the product.</param>
    /// <param name="costThisLevel">Cost of this level, zero when Java's <c>null</c> was passed.</param>
    /// <param name="costLowLevel">Cost of the lower level, zero when Java's <c>null</c> was passed.</param>
    /// <param name="isSalesTransaction">Whether the transaction is a sales transaction; may be <see langword="null"/>.</param>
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
        this.costingLevel = MProduct.Get(transaction.GetCtx(), transaction.M_Product_ID)!
            .GetCostingLevel(accountSchema, transaction.AD_Org_ID);
        //	find if this transaction exist into cost detail
        this.costDetail = MCostDetail.GetByTransaction(model, transaction, accountSchema.C_AcctSchema_ID,
            dimension.M_CostType_ID, dimension.M_CostElement_ID);
    }

    /// <summary>
    /// Applies the last-purchase-order price of the cost detail to the cost dimension.
    /// </summary>
    /// <remarks>Port of Java <c>process</c> (lines 52-85). The cost detail is assumed to be present (Java would throw a
    /// <c>NullPointerException</c> otherwise), so it is dereferenced once into a local; quantities/amounts are read
    /// through the nullable <see cref="MCostDetail"/> columns normalized to zero.</remarks>
    /// <returns>The cost detail of the transaction.</returns>
    public override MCostDetail? Process()
    {
        var logger = CLogger.GetCLogger(typeof(LastPOPriceCostingMethod));
        var costDetail = this.costDetail!;
        var dimension = this.dimension!;
        var isReturnTrx = (costDetail.Qty ?? decimal.Zero) < decimal.Zero;
        var precision = accountSchema!.GetCostingPrecision();
        decimal? price = costDetail.Amt;

        if ((costDetail.Qty ?? decimal.Zero) != decimal.Zero)
        {
            price = Math.Round((costDetail.Amt ?? decimal.Zero) / (costDetail.Qty ?? decimal.Zero), precision,
                MidpointRounding.AwayFromZero);
        }

        if (costDetail.C_OrderLine_ID != 0)
        {
            if (!isReturnTrx)
            {
                if ((costDetail.Qty ?? decimal.Zero) != decimal.Zero)
                {
                    dimension.SetCurrentCostPrice(price);
                }
                else
                {
                    var currentCost = (dimension.CurrentCostPrice ?? decimal.Zero) + (costDetail.Amt ?? decimal.Zero);
                    dimension.SetCurrentCostPrice(currentCost);
                }
            }

            dimension.Add(costDetail.Amt, costDetail.Qty);
            logger.Finer("PO - LastPO - " + dimension);
        }
        else if (costDetail.M_InOutLine_ID != 0 //	AR Shipment Detail Record
                 || costDetail.M_MovementLine_ID != 0
                 || costDetail.M_InventoryLine_ID != 0
                 || costDetail.M_ProductionLine_ID != 0
                 || costDetail.C_ProjectIssue_ID != 0
                 || costDetail.PP_Cost_Collector_ID != 0)
        {
            dimension.CurrentQty = (dimension.CurrentQty ?? decimal.Zero) + (costDetail.Qty ?? decimal.Zero);
            logger.Finer("QtyAdjust - LastPO - " + dimension);
            dimension.SaveEx();
        }

        return costDetail;
    }

    /// <summary>
    /// Gets the cost components this costing method calculates; Java returns <see langword="null"/>.
    /// </summary>
    /// <returns>Always <see langword="null"/> (as in Java).</returns>
    protected override List<CostComponent>? GetCalculatedCosts()
    {
        //	TODO Auto-generated method stub
        return null;
    }

    /// <summary>
    /// Updates the cost amount of the cost detail; a no-op in Java and here.
    /// </summary>
    public override void UpdateAmountCost()
    {
    }

    /// <summary>
    /// Gets the new current cost price of this level from the accumulated amount and quantity of a cost detail.
    /// </summary>
    /// <remarks>Deprecated in Java; <c>RoundingMode.valueOf(int)</c> is reproduced with a cast to
    /// <see cref="MidpointRounding"/>.</remarks>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Number of decimals of the price.</param>
    /// <param name="roundingMode">Legacy rounding-mode ordinal.</param>
    /// <returns>The new current cost price, or zero.</returns>
    public override decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, int roundingMode)
        => GetNewCurrentCostPrice(cost, scale, (MidpointRounding)roundingMode);

    /// <summary>
    /// Gets the new current cost price of this level from the accumulated amount and quantity of a cost detail.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Number of decimals of the price.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>The new current cost price, or zero.</returns>
    public override decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, MidpointRounding roundingMode)
    {
        if ((GetNewAccumulatedQuantity(cost) ?? decimal.Zero) != decimal.Zero
            && (GetNewAccumulatedAmount(cost) ?? decimal.Zero) != decimal.Zero)
        {
            return Math.Round((GetNewAccumulatedAmount(cost) ?? decimal.Zero)
                              / (GetNewAccumulatedQuantity(cost) ?? decimal.Zero), scale, roundingMode);
        }

        return decimal.Zero;
    }

    /// <summary>
    /// Gets the new cumulated amount of this level of a cost detail.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>The new cumulated amount.</returns>
    public override decimal? GetNewAccumulatedAmount(MCostDetail cost)
    {
        decimal? accumulatedAmount = decimal.Zero;
        if ((cost.Qty ?? decimal.Zero) > decimal.Zero)
        {
            accumulatedAmount = (cost.CumulatedAmt ?? decimal.Zero) + (cost.CostAmt ?? decimal.Zero)
                + (cost.CostAdjustment ?? decimal.Zero);
        }
        else if ((cost.Qty ?? decimal.Zero) < decimal.Zero)
        {
            accumulatedAmount = (cost.CumulatedAmt ?? decimal.Zero) + -(cost.CostAmt ?? decimal.Zero)
                + -(cost.CostAdjustment ?? decimal.Zero);
        }
        else if ((cost.Qty ?? decimal.Zero) == decimal.Zero)
        {
            if ((GetNewAccumulatedQuantity(cost) ?? decimal.Zero) > decimal.Zero)
            {
                accumulatedAmount = (cost.CumulatedAmt ?? decimal.Zero) + (cost.CostAmt ?? decimal.Zero)
                    + (cost.CostAdjustment ?? decimal.Zero);
            }
            else if ((GetNewAccumulatedQuantity(cost) ?? decimal.Zero) < decimal.Zero)
            {
                accumulatedAmount = (cost.CumulatedAmt ?? decimal.Zero) + -(cost.CostAmt ?? decimal.Zero)
                    + -(cost.CostAdjustment ?? decimal.Zero);
            }
        }

        return accumulatedAmount;
    }

    /// <summary>
    /// Gets the new cumulated amount of the lower level of a cost detail.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>The new cumulated amount of the lower level.</returns>
    public override decimal? GetNewAccumulatedAmountLowerLevel(MCostDetail cost)
    {
        decimal? accumulatedAmountLowerLevel = decimal.Zero;
        if ((cost.Qty ?? decimal.Zero) >= decimal.Zero)
        {
            accumulatedAmountLowerLevel = (cost.CumulatedAmtLL ?? decimal.Zero) + (cost.CostAmtLL ?? decimal.Zero)
                + (cost.CostAdjustmentLL ?? decimal.Zero);
        }
        else if ((cost.Qty ?? decimal.Zero) < decimal.Zero)
        {
            accumulatedAmountLowerLevel = (cost.CumulatedAmtLL ?? decimal.Zero) + -(cost.CostAmtLL ?? decimal.Zero)
                + -(cost.CostAdjustmentLL ?? decimal.Zero);
        }
        else if ((cost.Qty ?? decimal.Zero) == decimal.Zero)
        {
            if ((GetNewAccumulatedQuantity(cost) ?? decimal.Zero) > decimal.Zero)
            {
                accumulatedAmountLowerLevel = (cost.CumulatedAmtLL ?? decimal.Zero)
                    + (cost.CostAmtLL ?? decimal.Zero) + (cost.CostAdjustmentLL ?? decimal.Zero);
            }
            else if ((GetNewAccumulatedQuantity(cost) ?? decimal.Zero) < decimal.Zero)
            {
                accumulatedAmountLowerLevel = (cost.CumulatedAmtLL ?? decimal.Zero)
                    + -(cost.CostAmtLL ?? decimal.Zero) + -(cost.CostAdjustmentLL ?? decimal.Zero);
            }
        }

        return accumulatedAmountLowerLevel;
    }

    /// <summary>
    /// Gets the new current cost price of the lower level from the accumulated amount and quantity of a cost detail.
    /// </summary>
    /// <remarks>Deprecated in Java; <c>RoundingMode.valueOf(int)</c> is reproduced with a cast to
    /// <see cref="MidpointRounding"/>.</remarks>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Number of decimals of the price.</param>
    /// <param name="roundingMode">Legacy rounding-mode ordinal.</param>
    /// <returns>The new current cost price of the lower level, or zero.</returns>
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale, int roundingMode)
        => GetNewCurrentCostPriceLowerLevel(cost, scale, (MidpointRounding)roundingMode);

    /// <summary>
    /// Gets the new current cost price of the lower level from the accumulated amount and quantity of a cost detail.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Number of decimals of the price.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>The new current cost price of the lower level, or zero.</returns>
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale,
        MidpointRounding roundingMode)
    {
        if ((GetNewAccumulatedQuantity(cost) ?? decimal.Zero) != decimal.Zero
            && (GetNewAccumulatedAmountLowerLevel(cost) ?? decimal.Zero) != decimal.Zero)
        {
            return Math.Round((GetNewAccumulatedAmountLowerLevel(cost) ?? decimal.Zero)
                              / (GetNewAccumulatedQuantity(cost) ?? decimal.Zero), scale, roundingMode);
        }

        return decimal.Zero;
    }

    /// <summary>
    /// Gets the new cumulated quantity of a cost detail.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>The cumulated quantity plus the quantity of the cost detail.</returns>
    public override decimal? GetNewAccumulatedQuantity(MCostDetail cost)
        => (cost.CumulatedQty ?? decimal.Zero) + (cost.Qty ?? decimal.Zero);
}
