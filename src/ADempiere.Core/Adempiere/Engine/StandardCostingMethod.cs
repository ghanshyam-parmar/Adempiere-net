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
/// Standard costing method: values every material transaction at the current standard cost of its cost dimension and
/// keeps the dimension's cumulated amount/quantity in step with the cost ledger.
/// Port of <c>org.adempiere.engine.StandardCostingMethod</c> (390 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the Java members, statements and comments are kept in the original order; only the
/// language/API mappings below change the text.</para>
/// <para>Base contract: this class derives from <see cref="AbstractCostingMethod"/> (ported in the same folder), which
/// re-declares the <c>ICostingMethod</c> members <see cref="SetCostingMethod"/> and <see cref="Process"/> abstract
/// (unlike Java, C# requires an abstract class to repeat interface members it does not implement), so both are
/// <c>override</c>s here while the Java class implements the interface directly (hence no <c>@Override</c> there).
/// Java's <c>process()</c> returns a non-null <c>MCostDetail</c>; the port's <c>ICostingMethod.Process</c> declares
/// <c>MCostDetail?</c> (its factory members are nullable), so the nullable return is kept here to match the interface.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see langword="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>Boolean</c> → <see langword="bool"/>?; <c>Env.ZERO</c> → <see cref="decimal.Zero"/> (the port's
/// <see cref="Env"/> declares no <c>ZERO</c>); <c>signum()</c> comparisons → comparisons against
/// <see cref="decimal.Zero"/>; <c>RoundingMode</c> → <see cref="MidpointRounding"/> (HALF_UP →
/// <see cref="MidpointRounding.AwayFromZero"/>).</item>
/// <item><c>MTransaction</c> is not ported; the generated <see cref="X_M_Transaction"/> is used instead, as in
/// <see cref="MCostDetail"/>.</item>
/// <item><c>MTransaction.getDocumentLine()</c> (Java line 42) has no ported equivalent: the generated document line
/// classes do not implement <see cref="IDocumentLine"/>, so the abstract line is built by the caller. The
/// <c>model</c> parameter is used instead of <c>transaction.getDocumentLine()</c>; in the only production call path
/// (<c>CostEngine.createCostDetail(transaction, model)</c>, itself called from
/// <c>MTransaction.createCostDetail(this, getDocumentLine())</c>) the two are the same object, so behaviour is
/// unchanged. The <c>get_C_DocType_ID()</c> read of Java line 50 is therefore taken from the same model.</item>
/// <item><c>MLandedCostAllocation</c>, <c>MMatchInv</c>, <c>MMatchPO</c> and <c>MInOutLine</c> are not ported: their
/// <c>instanceof</c> tests become <see cref="IDocumentLine.Get_TableName"/> comparisons and their class-specific
/// getters (<c>getC_InvoiceLine().getC_Invoice().getDateAcct()</c>, <c>getC_OrderLine_ID()</c>,
/// <c>getM_InOutLine_ID()</c>, <c>getC_InvoiceLine_ID()</c>, <c>getC_LandedCostAllocation_ID()</c>) are read
/// generically from the matching columns through <see cref="PO"/>; see <see cref="GetModelColumn"/>.</item>
/// <item><c>CostEngine</c> is not part of this change: <c>CostEngine.getIDColumnName(IDocumentLine)</c> and
/// <c>CostEngine.getIDColumn(IDocumentLine)</c> are inlined as <see cref="GetIDColumnName"/> and
/// <see cref="GetIDColumn"/>, using the same table-name dispatch for the match-PO/match-invoice cases.</item>
/// <item>The closed-period invoice date of Java lines 56-59
/// (<c>getC_InvoiceLine().getC_Invoice().getDateAcct()</c>) is read with the SQL join of
/// <see cref="GetInvoiceDateAcct"/>, because the navigation properties need unported classes.</item>
/// <item>The port's <see cref="decimal"/> columns/fields are nullable, while Java's <c>BigDecimal</c> accumulators are
/// initialized with <c>Env.ZERO</c> and never null; <see cref="N"/> normalizes them to zero (instead of the Java
/// <c>NullPointerException</c>), following the convention of <see cref="MCostDetail"/>.</item>
/// <item><see cref="MCost"/> exposes <c>CumulatedAmt</c>/<c>CumulatedAmtLL</c>/<c>CumulatedQty</c> as read-only
/// generated properties, so Java's generated setters (<c>setCumulatedAmt</c>, ...) are reproduced with the public
/// <see cref="PO.Set_ValueOfColumn"/> and the generated <see cref="X_M_Cost"/> column-name constants; like the Java
/// generated setters these writes bypass the updateable check. <c>setCurrentQty</c> keeps its generated setter.</item>
/// <item>Java widens <c>updateInventoryValue()</c> from <c>protected</c> (base) to <c>public</c> (here); C# forbids
/// changing the access modifier when overriding, so the port's base declares it <c>public virtual</c> and this class
/// keeps the Java <c>public</c> signature.</item>
/// <item>Java's <c>getNewCurrentCostPrice(..., int roundingMode)</c>/<c>getNewCurrentCostPriceLowerLevel(...,
/// int roundingMode)</c> deprecated overloads used <c>RoundingMode.valueOf(int)</c>; the port converts the legacy
/// ordinal with a cast to <see cref="MidpointRounding"/>. They are kept although unused (as in Java) and are not
/// marked obsolete.</item>
/// <item>Two Java defects are reproduced verbatim, because a line-for-line port must keep the behaviour: (1)
/// <c>adjustCost</c> is assigned a second time in <see cref="Calculate"/> (Java line 104 overwrites the this-level
/// adjustment with the lower-level formula instead of setting <c>adjustCostLowerLevel</c>); (2) the zero-quantity
/// branch of <see cref="GetNewAccumulatedAmountLowerLevel"/> reads <c>CumulatedAmt</c> instead of
/// <c>CumulatedAmtLL</c> (Java lines 268/270), unlike the other two costing methods.</item>
/// <item>Java's empty <c>createCostAdjustment()</c> is kept as <see cref="CreateCostAdjustment"/>; it is public in
/// Java and is not part of the base class.</item>
/// <item>The commented-out <c>processCostDetail(MCostDetail)</c> block (Java lines 311-319) is not ported: it is dead
/// code in Java and the <c>MClient.isCostImmediate()</c> member it would need is not part of this change.</item>
/// <item>Local variables are named as in Java except where C# would reject the reuse of a name
/// (<c>description</c> is used both for the adjustment string and for the later <see cref="StringBuilder"/> in Java;
/// the first one is <c>adjustDescription</c> here).</item>
/// </list>
/// </remarks>
public class StandardCostingMethod : AbstractCostingMethod
{
    /// <summary>
    /// Initializes the costing method with the accounting schema, material transaction, document line, cost dimension
    /// and prices the engine computed for the transaction.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>setCostingMethod</c> (lines 33-62). <c>MTransaction</c> → <see cref="X_M_Transaction"/>,
    /// <c>transaction.getDocumentLine()</c> → the <paramref name="model"/> parameter (see the class remarks), the
    /// landed-cost/match-invoice instances are table-name tests and their invoice accounting date is queried by
    /// <see cref="GetInvoiceDateAcct"/>.
    /// </remarks>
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
        //	MTransaction.getDocumentLine() is not ported; the caller's document line is the transaction's line.
        this.model = model;
        this.costingLevel = MProduct.Get(transaction.GetCtx(), transaction.M_Product_ID)!
            .GetCostingLevel(accountSchema, transaction.AD_Org_ID);
        this.costDetail = MCostDetail.GetByTransaction(model, transaction, accountSchema.C_AcctSchema_ID,
            dimension.M_CostType_ID, dimension.M_CostElement_ID);
        this.movementQuantity = transaction.MovementQty;
        //	Setting Accounting period status
        var documentType = new MDocType(transaction.GetCtx(), model.C_DocType_ID, transaction.Get_TrxName());
        this.isOpenPeriod = MPeriod.IsOpen(transaction.GetCtx(), model.GetDateAcct(), documentType.DocBaseType,
            transaction.AD_Org_ID);

        //	Setting Date Accounting based on Open Period
        if (this.isOpenPeriod == true)
        {
            this.dateAccounting = model.GetDateAcct();
        }
        else if (IsTable(model, "C_LandedCostAllocation"))
        {
            //	MLandedCostAllocation is not ported: getC_InvoiceLine().getC_Invoice().getDateAcct() is queried.
            this.dateAccounting = GetInvoiceDateAcct(GetModelColumn(model, "C_InvoiceLine_ID"), model.Get_TrxName());
        }
        else if (IsTable(model, "M_MatchInv"))
        {
            //	MMatchInv is not ported: getC_InvoiceLine().getC_Invoice().getDateAcct() is queried.
            this.dateAccounting = GetInvoiceDateAcct(GetModelColumn(model, "C_InvoiceLine_ID"), model.Get_TrxName());
        }
        else
        {
            //	Is Necessary define that happen in this case when period is close
            this.dateAccounting = null;
        }
    }

    /// <summary>
    /// Calculates the amounts, quantities and prices of the transaction from the last cost detail and the cost
    /// dimension, leaving them in the base-class fields.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>calculate</c> (lines 64-115). Reproduces the duplicate <c>adjustCost</c> assignment of Java
    /// line 104 verbatim (see the class remarks).
    /// </remarks>
    private void Calculate()
    {
        var model = this.model!;
        var dimension = this.dimension!;

        if (model.GetReversalLine_ID() > 0 && !model.IsReversalParent())
        {
            return;
        }

        //	try find the last cost detail transaction
        lastCostDetail = MCostDetail.GetLastTransaction(model, transaction!, accountSchema!.C_AcctSchema_ID,
            dimension.M_CostType_ID, dimension.M_CostElement_ID, dateAccounting, costingLevel);

        //	created a new instance cost detail to process calculated cost
        if (lastCostDetail == null)
        {
            lastCostDetail = new MCostDetail(transaction!, accountSchema!.C_AcctSchema_ID, dimension.M_CostType_ID,
                dimension.M_CostElement_ID, decimal.Zero, decimal.Zero, decimal.Zero, transaction!.Get_TrxName());
            lastCostDetail.DateAcct = dateAccounting;
        }

        if (N(movementQuantity) < decimal.Zero)
        {
            currentCostPrice = dimension.CurrentCostPrice;
            currentCostPriceLowerLevel = dimension.CurrentCostPriceLL;
            amount = N(movementQuantity * currentCostPrice);
            amountLowerLevel = N(movementQuantity * currentCostPriceLowerLevel);
            accumulatedQuantity = N(dimension.CumulatedQty + movementQuantity);
            accumulatedAmount = N(dimension.CumulatedAmt + amount);
            accumulatedAmountLowerLevel = N(dimension.CumulatedAmtLL + amountLowerLevel);
            return;
        }

        if (costDetail != null)
        {
            amount = N(movementQuantity * costDetail.CurrentCostPrice);
            amountLowerLevel = N(movementQuantity * costDetail.CurrentCostPriceLL);
            accumulatedQuantity = N(costDetail.CumulatedQty + movementQuantity);
            accumulatedAmount = N(costDetail.CumulatedAmt + amount);
            accumulatedAmountLowerLevel = N(costDetail.CumulatedAmtLL + amountLowerLevel);
            currentCostPrice = dimension.CurrentCostPrice;
            currentCostPriceLowerLevel = dimension.CurrentCostPriceLL;
            adjustCost = N(currentCostPrice * dimension.CumulatedQty - dimension.CumulatedAmt);
            adjustCost = N(currentCostPriceLowerLevel * dimension.CumulatedQty - dimension.CumulatedAmtLL);
            return;
        }

        amount = N(movementQuantity * dimension.CurrentCostPrice);
        amountLowerLevel = N(movementQuantity * dimension.CurrentCostPriceLL);
        accumulatedAmount = N(dimension.CumulatedAmt + amount + adjustCost);
        accumulatedAmountLowerLevel = N(dimension.CumulatedAmtLL + amountLowerLevel + adjustCostLowerLevel);
        accumulatedQuantity = N(dimension.CumulatedQty + movementQuantity);
        currentCostPrice = dimension.CurrentCostPrice;
        currentCostPriceLowerLevel = dimension.CurrentCostPriceLL;
    }

    /// <summary>
    /// Creates or updates the cost detail of the transaction, including its cost adjustments, and saves it.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>createCostDetail</c> (lines 118-193). <c>CostEngine.getIDColumnName</c> is inlined as
    /// <see cref="GetIDColumnName"/>; the <c>MInOutLine</c>/<c>MMatchInv</c>/<c>MMatchPO</c>/
    /// <c>MLandedCostAllocation</c> casts are table-name tests plus generic column reads.
    /// </remarks>
    private void CreateCostDetail()
    {
        var model = this.model!;
        var dimension = this.dimension!;

        var idColumnName = GetIDColumnName(model);
        if (model.GetReversalLine_ID() > 0 && !model.IsReversalParent())
        {
            CreateReversalCostDetail();
            return;
        }

        //	Java assumes the field was set by calculate(); it is null only when neither method ran.
        var seqNo = lastCostDetail!.SeqNo + 10;

        if (costDetail == null)
        {
            costDetail = new MCostDetail(transaction!, accountSchema!.C_AcctSchema_ID, dimension.M_CostType_ID,
                dimension.M_CostElement_ID, Math.Abs(N(currentCostPrice * movementQuantity)),
                Math.Abs(N(currentCostPriceLowerLevel * movementQuantity)), movementQuantity,
                transaction!.Get_TrxName());
            costDetail.DateAcct = dateAccounting;
            costDetail.SeqNo = seqNo;
        }

        if (N(adjustCost) != decimal.Zero || N(adjustCostLowerLevel) != decimal.Zero)
        {
            var adjustDescription = costDetail.Description ?? "";
            //	update adjustment cost this level
            if (N(adjustCost) != decimal.Zero)
            {
                costDetail.CostAdjustmentDate = model.GetDateAcct();
                costDetail.CostAdjustment = adjustCost;
                costDetail.Amt = (costDetail.Amt ?? decimal.Zero) + (costDetail.CostAdjustment ?? decimal.Zero);
                costDetail.Description = adjustDescription + " Adjust Cost:" + N(adjustCost);
            }

            //	update adjustment cost lower level
            if (N(adjustCostLowerLevel) != decimal.Zero)
            {
                adjustDescription = costDetail.Description ?? "";
                costDetail.CostAdjustmentDateLL = model.GetDateAcct();
                costDetail.CostAdjustmentLL = adjustCostLowerLevel;
                costDetail.AmtLL = (costDetail.CostAmtLL ?? decimal.Zero) + (costDetail.CostAdjustmentLL ?? decimal.Zero);
                costDetail.Description = adjustDescription + " Adjust Cost LL:" + N(adjustCost);
            }
        }

        if (!costDetail.Set_ValueOfColumnReturningBoolean(idColumnName, model.GetID()))
        {
            throw new AdempiereException("Cannot set " + idColumnName);
        }

        //	set if transaction is sales order type or not
        if (isSalesTransaction is not null)
        {
            costDetail.IsSOTrx = isSalesTransaction == true ? "Y" : "N";
        }
        else
        {
            costDetail.IsSOTrx = model.IsSOTrx() ? "Y" : "N";
        }

        //	set transaction id
        if (transaction != null)
        {
            costDetail.M_Transaction_ID = transaction.M_Transaction_ID;
        }

        costDetail.CumulatedQty = dimension.CumulatedQty;
        costDetail.CumulatedAmt = dimension.CumulatedAmt;
        costDetail.CumulatedAmtLL = dimension.CumulatedAmtLL;
        costDetail.CurrentCostPrice = dimension.CurrentCostPrice;
        costDetail.CurrentCostPriceLL = dimension.CurrentCostPriceLL;
        var description = new StringBuilder();
        if (!global::Compiere.Util.Util.IsEmpty(model.GetDescription(), true))
        {
            description.Append(model.GetDescription());
        }

        if (isSalesTransaction is not null)
        {
            description.Append(isSalesTransaction == true ? "(|->)" : "(|<-)");
        }

        if (transaction != null)
        {
            costDetail.M_Transaction_ID = transaction.M_Transaction_ID;
        }

        costDetail.Description = description.ToString();
        UpdateAmountCost();
        costDetail.SaveEx();
        //	CostAms
    }

    /// <summary>
    /// Creates the cost adjustments of the transaction; a no-op in Java and here.
    /// </summary>
    public void CreateCostAdjustment()
    {
    }

    /// <summary>
    /// Runs the standard-costing calculation and persistence sequence for the initialized transaction.
    /// </summary>
    /// <remarks>Port of Java <c>process</c> (lines 198-204): calculate, create the cost detail, update the inventory
    /// value and create the cost adjustment, then return the cost detail.</remarks>
    /// <returns>The cost detail of the transaction.</returns>
    public override MCostDetail? Process()
    {
        Calculate();
        CreateCostDetail();
        UpdateInventoryValue();
        CreateCostAdjustment();
        return costDetail;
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
        if (N(GetNewAccumulatedQuantity(cost)) != decimal.Zero && N(GetNewAccumulatedAmount(cost)) != decimal.Zero)
        {
            return Math.Round(N(GetNewAccumulatedAmount(cost)) / N(GetNewAccumulatedQuantity(cost)), scale,
                roundingMode);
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
            if (N(GetNewAccumulatedQuantity(cost)) > decimal.Zero)
            {
                accumulatedAmount = (cost.CumulatedAmt ?? decimal.Zero) + (cost.CostAmt ?? decimal.Zero)
                    + (cost.CostAdjustment ?? decimal.Zero);
            }
            else if (N(GetNewAccumulatedQuantity(cost)) < decimal.Zero)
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
    /// <remarks>The zero-quantity branch reads <c>CumulatedAmt</c> instead of <c>CumulatedAmtLL</c> (Java lines
    /// 268/270); the defect is reproduced verbatim.</remarks>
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
            if (N(GetNewAccumulatedQuantity(cost)) > decimal.Zero)
            {
                accumulatedAmountLowerLevel = (cost.CumulatedAmt ?? decimal.Zero) + (cost.CostAmtLL ?? decimal.Zero)
                    + (cost.CostAdjustmentLL ?? decimal.Zero);
            }
            else if (N(GetNewAccumulatedQuantity(cost)) < decimal.Zero)
            {
                accumulatedAmountLowerLevel = (cost.CumulatedAmt ?? decimal.Zero) + -(cost.CostAmtLL ?? decimal.Zero)
                    + -(cost.CostAdjustmentLL ?? decimal.Zero);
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
        if (N(GetNewAccumulatedQuantity(cost)) != decimal.Zero
            && N(GetNewAccumulatedAmountLowerLevel(cost)) != decimal.Zero)
        {
            return Math.Round(N(GetNewAccumulatedAmountLowerLevel(cost)) / N(GetNewAccumulatedQuantity(cost)),
                scale, roundingMode);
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
    /// Updates the cost amount of the cost detail from its amount and adjustments.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>updateAmountCost</c> (lines 330-378). <c>CostEngine.getIDColumnName/getIDColumn</c> are inlined;
    /// the <c>MInOutLine</c>/<c>MMatchInv</c>/<c>MMatchPO</c>/<c>MLandedCostAllocation</c> casts are table-name tests
    /// with generic column reads; <c>setProcessed(false)</c> is <c>Processed = "N"</c> in this port.
    /// </remarks>
    public override void UpdateAmountCost()
    {
        var costDetail = this.costDetail!;
        var dimension = this.dimension!;
        var model = this.model!;

        if (N(movementQuantity) > decimal.Zero)
        {
            costDetail.CostAmt = (costDetail.Amt ?? decimal.Zero) - (costDetail.CostAdjustment ?? decimal.Zero);
            costDetail.CostAmtLL = (costDetail.AmtLL ?? decimal.Zero) - (costDetail.CostAdjustmentLL ?? decimal.Zero);
        }
        else if (N(movementQuantity) < decimal.Zero)
        {
            costDetail.CostAmt = (costDetail.Amt ?? decimal.Zero) + N(adjustCost);
            costDetail.CostAmtLL = (costDetail.AmtLL ?? decimal.Zero) + N(adjustCostLowerLevel);
        }

        costDetail.CumulatedQty = GetNewAccumulatedQuantity(lastCostDetail!);
        costDetail.CumulatedAmt = GetNewAccumulatedAmount(lastCostDetail!);
        costDetail.CumulatedAmtLL = GetNewAccumulatedAmountLowerLevel(lastCostDetail!);
        costDetail.CurrentCostPrice = currentCostPrice;
        costDetail.CurrentCostPriceLL = currentCostPriceLowerLevel;

        //	set the id for model
        var idColumnName = GetIDColumnName(model);
        costDetail.Set_ValueOfColumn(idColumnName, GetIDColumn(model));

        if (IsTable(model, "M_InOutLine"))
        {
            //	MInOutLine is not ported: getC_OrderLine_ID() is read from the document line's column.
            costDetail.C_OrderLine_ID = GetModelColumn(model, "C_OrderLine_ID");
            //	IMPORTANT : reset possible provision purchase cost processed
            costDetail.C_InvoiceLine_ID = 0;
        }

        if (IsTable(model, "M_MatchInv") && costDetail.M_InOutLine_ID == 0)
        {
            //	MMatchInv is not ported: getM_InOutLine_ID() is read from the document line's column.
            costDetail.M_InOutLine_ID = GetModelColumn(model, "M_InOutLine_ID");
        }

        if (IsTable(model, "M_MatchPO") && costDetail.M_InOutLine_ID == 0)
        {
            //	MMatchPO is not ported: getM_InOutLine_ID() is read from the document line's column.
            costDetail.M_InOutLine_ID = GetModelColumn(model, "M_InOutLine_ID");
        }

        if (IsTable(model, "C_LandedCostAllocation"))
        {
            //	MLandedCostAllocation is not ported: its getters are read from the document line's columns.
            costDetail.M_InOutLine_ID = GetModelColumn(model, "M_InOutLine_ID");
            costDetail.C_InvoiceLine_ID = GetModelColumn(model, "C_InvoiceLine_ID");
            costDetail.C_LandedCostAllocation_ID = GetModelColumn(model, "C_LandedCostAllocation_ID");
            costDetail.Processed = "N";
        }

        costDetail.SaveEx();
    }

    /// <summary>
    /// Updates the inventory value of the cost dimension from the last transaction.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>updateInventoryValue</c> (lines 383-389). <see cref="MCost"/> exposes the cumulated columns as
    /// read-only generated properties, so the Java generated setters are reproduced with the public
    /// <see cref="PO.Set_ValueOfColumn"/> and the generated column-name constants.
    /// </remarks>
    public override void UpdateInventoryValue()
    {
        var dimension = this.dimension!;
        dimension.Set_ValueOfColumn(X_M_Cost.COLUMNNAME_CumulatedAmt, N(accumulatedAmount));
        dimension.Set_ValueOfColumn(X_M_Cost.COLUMNNAME_CumulatedAmtLL, N(accumulatedAmountLowerLevel));
        dimension.Set_ValueOfColumn(X_M_Cost.COLUMNNAME_CumulatedQty, N(accumulatedQuantity));
        dimension.CurrentQty = accumulatedQuantity;
        dimension.SaveEx();
    }

    /// <summary>
    /// Normalizes a nullable decimal to the Java <c>BigDecimal</c> semantics: a missing value counts as zero.
    /// </summary>
    /// <remarks>Java's accumulators are <c>BigDecimal</c>s initialized with <c>Env.ZERO</c> and never assigned
    /// <see langword="null"/>; the port's nullable fields and columns can be null, so they are read as zero instead of
    /// throwing (the convention of <see cref="MCostDetail"/>).</remarks>
    /// <param name="value">Value, possibly <see langword="null"/>.</param>
    /// <returns>The value, or zero when it is <see langword="null"/>.</returns>
    private static decimal N(decimal? value) => value ?? decimal.Zero;

    /// <summary>
    /// Reproduces <c>CostEngine.getIDColumnName(IDocumentLine)</c>, which is not ported in this change: the column is
    /// <c>&lt;table name&gt;_ID</c>, except for the match-PO/match-invoice document lines, whose cost details point at
    /// the order line / invoice line.
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <returns>The id column name.</returns>
    private static string GetIDColumnName(IDocumentLine model)
    {
        var idColumnName = (model.Get_TableName() ?? "") + "_ID";
        if (IsTable(model, "M_MatchPO"))
        {
            idColumnName = "C_OrderLine_ID";
        }

        if (IsTable(model, "M_MatchInv"))
        {
            idColumnName = "C_InvoiceLine_ID";
        }

        return idColumnName;
    }

    /// <summary>
    /// Reproduces <c>CostEngine.getIDColumn(IDocumentLine)</c>, which is not ported in this change: the record id,
    /// except for the match-PO/match-invoice document lines, which cost their order line / invoice line.
    /// </summary>
    /// <param name="model">Document line.</param>
    /// <returns>The id stored in the id column.</returns>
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
    /// Gets whether a document line belongs to a table.
    /// </summary>
    /// <remarks>Replacement for the Java <c>instanceof</c> tests against the unported document classes.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="tableName">Table name to compare.</param>
    /// <returns><see langword="true"/> when the table names match.</returns>
    private static bool IsTable(IDocumentLine model, string tableName)
        => string.Equals(model.Get_TableName(), tableName, StringComparison.Ordinal);

    /// <summary>
    /// Reads a column of a document line through the generic <see cref="PO"/> value accessors.
    /// </summary>
    /// <remarks>
    /// Replacement for the class-specific getters of the unported <c>MMatchPO</c>/<c>MMatchInv</c>/
    /// <c>MInOutLine</c>/<c>MLandedCostAllocation</c>; returns 0 when the document line is not a <see cref="PO"/>
    /// (Java would not compile in that case, so the branch is unreachable for the intended models).
    /// </remarks>
    /// <param name="model">Document line.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or 0 when the model is not a persistent object.</returns>
    private static int GetModelColumn(IDocumentLine model, string columnName)
        => model is PO po ? po.Get_ValueAsInt(po.GetColumnIndex(columnName)) : 0;

    /// <summary>
    /// Reads the accounting date of a line's invoice.
    /// </summary>
    /// <remarks>
    /// Replacement for Java's <c>getC_InvoiceLine().getC_Invoice().getDateAcct()</c> navigation, which needs the
    /// unported invoice line/invoice model classes; the same join is executed with the provider-neutral
    /// <c>DB.GetSQLValueTS</c>. A missing line yields <see langword="null"/>, as the Java navigation would throw.
    /// </remarks>
    /// <param name="cInvoiceLineId">Invoice line of the landed-cost allocation or match invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The invoice accounting date, or <see langword="null"/>.</returns>
    private static DateTime? GetInvoiceDateAcct(int cInvoiceLineId, string? trxName)
    {
        const string sql = "SELECT i.DateAcct FROM C_InvoiceLine il"
                           + " INNER JOIN C_Invoice i ON (i.C_Invoice_ID=il.C_Invoice_ID)"
                           + " WHERE il.C_InvoiceLine_ID=?";
        return DB.GetSQLValueTS(trxName, sql, [cInvoiceLineId]);
    }
}
