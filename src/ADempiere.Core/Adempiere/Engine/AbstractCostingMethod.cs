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
/// Base class of the costing methods: it holds the costing state of one material transaction, creates the cost details
/// from the calculated cost components, builds the reversal cost detail and clears the accounting of a cost detail.
/// Port of <c>org.adempiere.engine.AbstractCostingMethod</c> (443 lines).
/// </summary>
/// <remarks>
/// <para>General Java → C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.math.BigDecimal</c> → <see cref="decimal"/>? (the generated columns are nullable);
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.lang.Boolean</c> → <see cref="bool"/>?;
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>.</description></item>
/// <item><description><c>Env.ZERO</c> is written as <c>0m</c> (the port's <see cref="Env"/> declares no
/// <c>ZERO</c>).</description></item>
/// <item><description>Java's instance logger <c>protected final CLogger log = CLogger.getCLogger(getClass())</c> is the
/// readonly <see cref="CLogger"/> created for this declaring type (<see cref="CLogger.GetCLogger(Type)"/>); a field
/// initializer cannot call <see cref="object.GetType"/>.</description></item>
/// <item><description><c>org.compiere.model.MTransaction</c> is not ported. Every signature and field that takes a
/// transaction uses the generated <see cref="X_M_Transaction"/> instead (as <c>MCostDetail</c> already does), and the
/// two Java transaction helpers that are used here are reproduced with SQL:
/// <c>MTransaction.getByDocumentLine(MTransaction)</c> by <see cref="GetOriginalTransaction"/>, and
/// <c>MTransaction.getDocumentLine().get_C_DocType_ID()</c> by <see cref="GetDocumentTypeId"/>.</description></item>
/// <item><description><c>MMatchPO</c>, <c>MMatchInv</c>, <c>MInventoryLine</c>, <c>MMovementLine</c>, <c>MOrderLine</c>
/// and <c>MInOutLine</c> are not ported. Their <c>instanceof</c> tests become table-name comparisons
/// (<see cref="IsTable"/>); their records are loaded with the generated <see cref="X_M_MatchInv"/> /
/// <see cref="X_M_MatchPO"/> / <see cref="X_PP_Cost_Collector"/> classes, which expose every column read here; and
/// <c>MInOutLine.getC_OrderLine().getC_OrderLine_ID()</c> becomes the SQL lookup
/// <see cref="GetInOutLineOrderLineId"/>.</description></item>
/// <item><description>Java's <c>MOrderLine.getParent().setPosted(false); getParent().saveEx();</c> (and the same for the
/// in-out, inventory and movement lines) is reproduced by <see cref="ResetDocumentPosted"/>, which resets
/// <c>Posted='N'</c> on the header row with SQL and returns the header id and table id. <c>MProductionLine</c> has an
/// empty body in Java and the same here.</description></item>
/// <item><description><c>PO.set_ValueNoCheck</c> is <see langword="protected"/> in this port and cannot be called from a
/// non-PO class, so the writes of the getter-only <c>MCostDetail</c> columns go through the public
/// <see cref="PO.Set_ValueOfColumn"/>, which has the same no-check semantics.
/// <c>PO.set_ValueOfColumnReturningBoolean</c> → <see cref="PO.Set_ValueOfColumnReturningBoolean"/>.</description></item>
/// <item><description>Java boolean flag setters of <c>MCostDetail</c> (<c>setIsSOTrx</c>, <c>setIsReversal</c>) are the
/// generated <c>"Y"</c>/<c>"N"</c> string columns here. <c>setQty</c>/<c>setAmt</c> are the hiding properties of
/// <c>MCostDetail</c> (null → zero on set).</description></item>
/// <item><description>The <c>BigDecimal</c> getters of <c>MCostDetail</c> remain nullable even though their setters
/// coerce null to zero, so <c>negate()</c> is written as unary minus of the value or <see cref="decimal.Zero"/>; Java
/// would throw a <c>NullPointerException</c> on a null column value instead.</description></item>
/// <item><description>Nullable <see cref="DateTime"/> values are compared with the null-propagating <c>!=</c> operator
/// instead of Java's <c>compareTo</c> (which would throw on a null date).</description></item>
/// <item><description><c>Util.isEmpty</c> → <see cref="Util.IsEmpty"/>; <c>saveEx</c> →
/// <see cref="PO.SaveEx()"/> / <see cref="PO.SaveEx(string)"/>; <c>PO.copyValues</c> →
/// <see cref="PO.CopyValues"/>.</description></item>
/// <item><description>The deprecated abstract overloads that take a raw <c>int</c> rounding mode are kept (without the
/// <c>[Obsolete]</c> attribute, so that their implementations do not raise CS0672) together with the
/// <see cref="MidpointRounding"/> overloads added by Java.</description></item>
/// <item><description>Java declares <c>updateInventoryValue()</c> <see langword="protected"/> but widens it to
/// <see langword="public"/> in several subclasses. C# forbids changing accessibility on an override, so the base member
/// is declared <see langword="public"/> <see langword="virtual"/> and the subclass that Java keeps protected must
/// widen it as well (documented deviation).</description></item>
/// <item><description>Java's duplicated <c>if (model.isSOTrx() != false) ... else ...</c> branches (lines 100-106 and
/// 131-134) are preserved although both branches are identical.</description></item>
/// <item><description>Omitted member: <c>public void adjustCostDetail(MCostDetail cost)</c> (Java lines 379-386). It
/// calls <c>CostEngineFactory.getCostEngine(clientId).createCostDetail(...)</c>, and neither <c>CostEngineFactory</c>
/// nor <c>CostEngine</c> is ported yet; the method cannot be expressed without them and is left for the engine port.</description></item>
/// <item><description>Port artifact: the two <see cref="ICostingMethod"/> members are re-declared
/// <see langword="public"/> <see langword="abstract"/> because C# requires an abstract class to map every interface
/// member (CS0535); Java defers them to the concrete subclasses. The concrete methods use
/// <see langword="override"/>.</description></item>
/// <item><description>The commented-out debug block of Java lines 259-260 (<c>Trx.get(...).commit()</c>) is not
/// repeated.</description></item>
/// </list>
/// </remarks>
public abstract class AbstractCostingMethod : ICostingMethod
{
    /// <summary>Logger of the costing method.</summary>
    protected readonly CLogger log = CLogger.GetCLogger(typeof(AbstractCostingMethod));

    /// <summary>Accounting schema of the costed document.</summary>
    protected MAcctSchema? accountSchema;

    /// <summary>Accounting date of the transaction.</summary>
    protected DateTime? dateAccounting;

    /// <summary>Whether the accounting period is open (a <c>Boolean</c> cache in Java).</summary>
    protected bool? isOpenPeriod = null;

    /// <summary>Movement quantity of the costed document line.</summary>
    protected decimal? movementQuantity = 0m;

    /// <summary>Document line being costed.</summary>
    protected IDocumentLine? model;

    /// <summary>Material transaction being costed (Java's <c>MTransaction</c>, which is not ported).</summary>
    protected X_M_Transaction? transaction;

    /// <summary>Cost dimension (cost record) being costed.</summary>
    protected MCost? dimension;

    /// <summary>Whether the document line is a sales transaction.</summary>
    protected bool? isSalesTransaction;

    /// <summary>Cost price of this level.</summary>
    protected decimal? costThisLevel;

    /// <summary>Cost price of the lower level.</summary>
    protected decimal? costLowLevel;

    /// <summary>Cost detail being created/updated.</summary>
    protected MCostDetail? costDetail = null;

    /// <summary>Accumulated amount of this level.</summary>
    protected decimal? accumulatedAmount = 0m;

    /// <summary>Accumulated amount of the lower level.</summary>
    protected decimal? accumulatedAmountLowerLevel = 0m;

    /// <summary>Accumulated quantity.</summary>
    protected decimal? accumulatedQuantity = 0m;

    /// <summary>Current cost price of this level.</summary>
    protected decimal? currentCostPrice = 0m;

    /// <summary>Current cost price of the lower level.</summary>
    protected decimal? currentCostPriceLowerLevel = 0m;

    /// <summary>Amount of this level.</summary>
    protected decimal? amount = 0m;

    /// <summary>Amount of the lower level.</summary>
    protected decimal? amountLowerLevel = 0m;

    /// <summary>Cost adjustment of this level.</summary>
    protected decimal? adjustCost = 0m;

    /// <summary>Cost adjustment of the lower level.</summary>
    protected decimal? adjustCostLowerLevel = 0m;

    /// <summary>Last cost detail of the same cost dimension (loaded before a reversal is written).</summary>
    protected MCostDetail? lastCostDetail = null;

    /// <summary>Costing level of the product.</summary>
    protected string? costingLevel;

    /// <summary>Movement type: inventory in.</summary>
    /// <remarks>The generated <see cref="X_M_Transaction"/> does not declare the <c>MOVEMENTTYPE_*</c> reference-list
    /// constants, so the two used by the Java reversal lookup are declared here with their Java values.</remarks>
    private const string MOVEMENTTYPE_InventoryIn = "I+";

    /// <summary>Movement type: inventory out.</summary>
    /// <remarks>See <see cref="MOVEMENTTYPE_InventoryIn"/>.</remarks>
    private const string MOVEMENTTYPE_InventoryOut = "I-";

    /// <summary>Document base type: project issue.</summary>
    /// <remarks>The generated <c>DOCBASETYPE_ProjectIssue</c> constant of <c>X_C_DocType</c> is not emitted in this
    /// port; the Java value is declared here for the project-issue document type lookup.</remarks>
    private const string DOCBASETYPE_ProjectIssue = "PJI";

    /// <summary>
    /// Configures the costing method with the accounting schema, the material transaction, the document line, the cost
    /// dimension and the cost prices of this level and of the lower level.
    /// </summary>
    /// <remarks>
    /// Port artifact: Java's <c>AbstractCostingMethod</c> leaves the two <see cref="ICostingMethod"/> members to the
    /// concrete subclasses, but C# requires an abstract class to re-declare every unimplemented interface member as
    /// <see langword="public"/> <see langword="abstract"/> (CS0535 otherwise). The concrete costing methods therefore
    /// <see langword="override"/> these two declarations.
    /// </remarks>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line being costed.</param>
    /// <param name="dimension">Cost dimension (cost record of the product dimension).</param>
    /// <param name="costThisLevel">Cost price of this level.</param>
    /// <param name="costLowLevel">Cost price of the lower level.</param>
    /// <param name="isSalesTransaction">Whether the document line is a sales transaction.</param>
    public abstract void SetCostingMethod(MAcctSchema accountSchema, X_M_Transaction transaction,
        IDocumentLine model, MCost dimension, decimal? costThisLevel, decimal? costLowLevel,
        bool? isSalesTransaction);

    /// <summary>Processes the configured transaction and returns the resulting cost detail.</summary>
    /// <remarks>Port artifact, see <see cref="SetCostingMethod"/>.</remarks>
    /// <returns>The created cost detail, or <see langword="null"/> when the implementation produced none.</returns>
    public abstract MCostDetail? Process();

    /// <summary>
    /// Creates the cost details of the costed document line: one per calculated cost component for sales, inventory and
    /// movement lines, otherwise a single detail built from the document line's movement quantity.
    /// </summary>
    /// <remarks>
    /// <para>Substitutions (see the class remarks): the <c>MMatchPO</c>/<c>MMatchInv</c>/<c>MInventoryLine</c>/
    /// <c>MMovementLine</c> instance tests are table-name comparisons; <c>MInOutLine.getC_OrderLine()</c> is the SQL
    /// lookup <see cref="GetInOutLineOrderLineId"/>; <c>Env.ZERO</c> is <c>0m</c>; <c>setIsSOTrx(boolean)</c> writes the
    /// <c>"Y"</c>/<c>"N"</c> flag column.</para>
    /// <para>Java iterates the list returned by <c>getCalculatedCosts()</c> without a null check, so the
    /// null-forgiving operator is applied to the result to preserve the resulting
    /// <c>NullPointerException</c>.</para>
    /// </remarks>
    /// <returns>The created (and saved) cost details.</returns>
    protected List<MCostDetail> CreateCostDetails()
    {
        var docLine = model!;
        var trans = transaction!;
        var accountSchemaLocal = accountSchema!;
        var dimensionLocal = dimension!;

        string idColumnName;
        if (IsTable(docLine, "M_MatchPO"))
        {
            idColumnName = I_C_OrderLine.COLUMNNAME_C_OrderLine_ID;
        }
        else if (IsTable(docLine, "M_MatchInv"))
        {
            idColumnName = I_C_InvoiceLine.COLUMNNAME_C_InvoiceLine_ID;
        }
        else
        {
            idColumnName = docLine.Get_TableName() + "_ID";
        }

        var list = new List<MCostDetail>();
        if (docLine.IsSOTrx()
            || IsTable(docLine, "M_InventoryLine")
            || IsTable(docLine, "M_MovementLine"))
        {
            var costComponents = GetCalculatedCosts()!;
            foreach (var costComponent in costComponents)
            {
                var cost = new MCostDetail(trans, accountSchemaLocal.C_AcctSchema_ID,
                    dimensionLocal.M_CostType_ID, dimensionLocal.M_CostElement_ID, costComponent.GetAmount(),
                    0m, costComponent.GetQty(), docLine.Get_TrxName());
                if (!cost.Set_ValueOfColumnReturningBoolean(idColumnName, docLine.GetID()))
                {
                    throw new AdempiereException("Cannot set " + idColumnName);
                }

                var description = new StringBuilder();
                if (!global::Compiere.Util.Util.IsEmpty(docLine.GetDescription(), true))
                {
                    description.Append(docLine.GetDescription());
                }

                if (docLine.IsSOTrx())
                {
                    description.Append(docLine.IsSOTrx() ? "(|->)" : "(|<-)");
                }

                // Java has two identical branches here; preserved for line-for-line fidelity.
                if (docLine.IsSOTrx())
                {
                    cost.IsSOTrx = docLine.IsSOTrx() ? "Y" : "N";
                }
                else
                {
                    cost.IsSOTrx = docLine.IsSOTrx() ? "Y" : "N";
                }

                cost.M_Transaction_ID = trans.GetID();
                cost.Description = description.ToString();
                cost.SaveEx();
                list.Add(cost);
            }
        }
        else // qty and amt is take from documentline
        {
            var cost = new MCostDetail(trans, accountSchemaLocal.C_AcctSchema_ID,
                dimensionLocal.M_CostType_ID, dimensionLocal.M_CostElement_ID,
                costThisLevel * docLine.GetMovementQty(), 0m, docLine.GetMovementQty(), docLine.Get_TrxName());
            int id;
            if (IsTable(docLine, "M_MatchPO"))
            {
                id = GetInOutLineOrderLineId(trans.M_InOutLine_ID, trans.Get_TrxName());
            }
            else
            {
                id = docLine.GetID();
            }

            if (!cost.Set_ValueOfColumnReturningBoolean(idColumnName, id))
            {
                throw new AdempiereException("Cannot set " + idColumnName);
            }

            if (docLine.IsSOTrx())
            {
                cost.IsSOTrx = docLine.IsSOTrx() ? "Y" : "N";
            }
            else
            {
                cost.IsSOTrx = docLine.IsSOTrx() ? "Y" : "N";
            }

            cost.M_Transaction_ID = trans.GetID();
            cost.SaveEx();
            list.Add(cost);
        }

        return list;
    }

    /// <summary>Returns the calculated cost components of the costed document line.</summary>
    /// <remarks>Java returns <see langword="null"/> in several implementations (<c>StandardCostingMethod</c>), hence the
    /// nullable return type.</remarks>
    /// <returns>The cost components, or <see langword="null"/> when the method calculates none.</returns>
    protected abstract List<CostComponent>? GetCalculatedCosts();

    /// <summary>Updates the inventory value based on the last transaction.</summary>
    /// <remarks>
    /// Empty in Java as well. Java declares it <see langword="protected"/> and some subclasses widen it to
    /// <see langword="public"/>; C# requires a single accessibility for an override, so it is declared
    /// <see langword="public"/> <see langword="virtual"/> here.
    /// </remarks>
    public virtual void UpdateInventoryValue()
    {
    }

    /// <summary>Creates the reversal cost detail of the costed document line.</summary>
    /// <remarks>
    /// <para>Substitutions (see the class remarks): the match-invoice/match-PO branches use the generated
    /// <see cref="X_M_MatchInv"/> / <see cref="X_M_MatchPO"/> records loaded with the reversal id; the else branch
    /// reproduces <c>MTransaction.getByDocumentLine(MTransaction)</c> with <see cref="GetOriginalTransaction"/> and the
    /// missing document line with the reversal document line of the model.</para>
    /// <para>Java's <c>((MMatchInv) model).getReversal_ID()</c> cast inside the <c>MMatchPO</c> branch is an upstream bug
    /// (a <c>ClassCastException</c> for a match-PO model); it is preserved.</para>
    /// </remarks>
    public void CreateReversalCostDetail()
    {
        var docLine = model!;
        var trans = transaction!;
        var accountSchemaLocal = accountSchema!;
        var dimensionLocal = dimension!;
        var description = "";
        if (IsTable(docLine, "M_MatchInv"))
        {
            var original = new X_M_MatchInv(docLine.GetCtx(), ((X_M_MatchInv)docLine).Reversal_ID,
                docLine.Get_TrxName());
            if (original.M_MatchInv_ID <= 0)
            {
                return;
            }

            var whereClause = new StringBuilder();
            whereClause.Append(" M_CostType_ID=" + dimensionLocal.M_CostType_ID);
            whereClause.Append(" AND M_CostElement_ID=" + dimensionLocal.M_CostElement_ID);
            whereClause.Append(" AND M_MatchInv_ID=?");
            lastCostDetail = MCostDetail.Get(original.GetCtx(), whereClause.ToString(), original.M_MatchInv_ID,
                original.M_AttributeSetInstance_ID, dimensionLocal.C_AcctSchema_ID, original.Get_TrxName());
            if (lastCostDetail is null)
            {
                whereClause = new StringBuilder();
                whereClause.Append(" M_CostType_ID=" + dimensionLocal.M_CostType_ID);
                whereClause.Append(" AND M_CostElement_ID=" + dimensionLocal.M_CostElement_ID);
                whereClause.Append(" AND C_Invoiceline_ID=" + original.C_InvoiceLine_ID);
                whereClause.Append(" AND M_InoutLine_ID=?");
                lastCostDetail = MCostDetail.Get(original.GetCtx(), whereClause.ToString(), original.M_InOutLine_ID,
                    original.M_AttributeSetInstance_ID, dimensionLocal.C_AcctSchema_ID, original.Get_TrxName());
                if (lastCostDetail is null)
                {
                    return;
                }
            }

            description = "Reversal MatchInv " + original.DocumentNo;
        }
        else if (IsTable(docLine, "M_MatchPO"))
        {
            var original = new X_M_MatchPO(docLine.GetCtx(), ((X_M_MatchInv)docLine).Reversal_ID,
                docLine.Get_TrxName());
            var whereClause = new StringBuilder();
            whereClause.Append(" M_CostType_ID=" + dimensionLocal.M_CostType_ID);
            whereClause.Append(" AND M_CostElement_ID=" + dimensionLocal.M_CostElement_ID);
            whereClause.Append(" AND M_MatchPO_ID=?");
            lastCostDetail = MCostDetail.Get(original.GetCtx(), whereClause.ToString(), original.M_MatchPO_ID,
                original.M_AttributeSetInstance_ID, dimensionLocal.C_AcctSchema_ID, original.Get_TrxName());
            if (lastCostDetail is null)
            {
                return;
            }

            description = "Reversal MatchPO " + original.DocumentNo;
        }
        else
        {
            var (originalTransaction, originalDocumentLine) = GetOriginalTransaction();
            if (originalTransaction is null || originalDocumentLine is null)
            {
                // throw new AdempiereException("Can not found the original transaction");
                log.Info("Transaction not found :" + trans);
                return;
            }

            lastCostDetail = MCostDetail.GetByTransaction(originalDocumentLine, originalTransaction,
                accountSchemaLocal.C_AcctSchema_ID, dimensionLocal.M_CostType_ID, dimensionLocal.M_CostElement_ID);
            if (lastCostDetail is null)
            {
                // throw new AdempiereException("Can not found the original cost detail");
                log.Info("Detail Cost not found :" + originalTransaction);
                return;
            }

            description = "Reversal " + originalTransaction.M_Transaction_ID;
        }

        var previousCostDetail = lastCostDetail!;
        var reversal = new MCostDetail(docLine.GetCtx(), 0, trans.Get_TrxName());
        costDetail = reversal;
        // Qty Transaction

        PO.CopyValues(previousCostDetail, reversal, true);
        reversal.Set_ValueOfColumn(X_M_CostDetail.COLUMNNAME_AD_Org_ID, previousCostDetail.AD_Org_ID);
        reversal.Set_ValueOfColumn(X_M_CostDetail.COLUMNNAME_M_Warehouse_ID, previousCostDetail.M_Warehouse_ID);
        SetReversalCostDetail();
        reversal.Set_ValueOfColumn(X_M_CostDetail.COLUMNNAME_M_AttributeSetInstance_ID,
            trans.M_AttributeSetInstance_ID);
        reversal.DateAcct = docLine.GetDateAcct();
        //costDetail.setProcessing(false); not should change so that be costing re processing by early transaction
        //costDetail.setM_Transaction_ID(transaction.getM_Transaction_ID());
        reversal.Description = description;
        reversal.IsReversal = "Y";
        reversal.SaveEx();
        // Update the original cost detail
        previousCostDetail.Description = previousCostDetail.Description
                                          ?? "" + "|Reversal " + reversal.M_Transaction_ID;
        previousCostDetail.IsReversal = "Y";
        previousCostDetail.SaveEx(trans.Get_TrxName());
        if (docLine.GetDateAcct() != previousCostDetail.DateAcct)
        {
            lastCostDetail = MCostDetail.GetLastTransaction(docLine, trans, accountSchemaLocal.C_AcctSchema_ID,
                dimensionLocal.M_CostType_ID, dimensionLocal.M_CostElement_ID, dateAccounting, costingLevel);
            var updatedLastCostDetail = lastCostDetail!;
            reversal.SeqNo = updatedLastCostDetail.SeqNo + 10;
            reversal.CumulatedQty = GetNewAccumulatedQuantity(updatedLastCostDetail);
            reversal.CumulatedAmt = GetNewAccumulatedAmount(updatedLastCostDetail);
            reversal.CumulatedAmtLL = GetNewAccumulatedAmountLowerLevel(updatedLastCostDetail);

            UpdateAmountCost();
            UpdateInventoryValue();
        }

        // Only uncomment to debug Trx.get(costDetail.get_TrxName(), false).commit();
    }

    /// <summary>Fills the reversal cost detail from the last cost detail of the same dimension.</summary>
    /// <remarks>
    /// Java negates the nullable <c>BigDecimal</c> columns directly; the port's columns are nullable, so a null value is
    /// treated as zero instead of throwing (documented deviation). The <c>MCostDetail</c> flag setters are the
    /// <c>"Y"</c>/<c>"N"</c> string columns.
    /// </remarks>
    protected void SetReversalCostDetail()
    {
        var reversal = costDetail!;
        var last = lastCostDetail!;
        var accountSchemaLocal = accountSchema!;

        reversal.CurrentCostPrice = GetNewCurrentCostPrice(last, accountSchemaLocal.GetCostingPrecision(),
            MidpointRounding.AwayFromZero);
        reversal.CurrentCostPriceLL = GetNewCurrentCostPriceLowerLevel(last, accountSchemaLocal.GetCostingPrecision(),
            MidpointRounding.AwayFromZero);
        reversal.CurrentQty = 0m;
        reversal.Qty = 0m;
        reversal.Amt = 0m;
        reversal.CostAmt = 0m;
        reversal.CostAdjustment = 0m;
        reversal.AmtLL = 0m;
        reversal.CostAmtLL = 0m;
        reversal.CostAdjustmentLL = 0m;
        reversal.CumulatedAmt = 0m;
        reversal.CumulatedAmtLL = 0m;
        reversal.CumulatedQty = 0m;
        reversal.M_Transaction_ID = transaction!.M_Transaction_ID;
        reversal.SeqNo = last.SeqNo + 10;
        reversal.Qty = -(last.Qty ?? decimal.Zero);
        reversal.Amt = last.Amt;
        reversal.CostAmt = last.CostAmt;
        reversal.CostAdjustment = last.CostAdjustment;
        reversal.AmtLL = last.AmtLL;
        reversal.CostAmtLL = last.CostAmtLL;
        reversal.CostAdjustmentLL = last.CostAdjustmentLL;
        reversal.CostAdjustmentDate = last.CostAdjustmentDate;
        currentCostPrice = last.CurrentCostPrice;
        currentCostPriceLowerLevel = last.CurrentCostPriceLL;
        if (IsTable(model!, "M_MatchInv"))
        {
            reversal.Amt = -(last.Amt ?? decimal.Zero);
            reversal.CostAmt = -(last.CostAmt ?? decimal.Zero);
            reversal.CostAdjustment = -(last.CostAdjustment ?? decimal.Zero);
            reversal.AmtLL = -(last.AmtLL ?? decimal.Zero);
            reversal.CostAmtLL = -(last.CostAmtLL ?? decimal.Zero);
            reversal.CostAdjustmentLL = -(last.CostAdjustmentLL ?? decimal.Zero);
            reversal.CostAdjustmentDate = last.CostAdjustmentDate;
            currentCostPrice = -(last.CurrentCostPrice ?? decimal.Zero);
            currentCostPriceLowerLevel = -(last.CurrentCostPriceLL ?? decimal.Zero);
        }

        UpdateAmountCost();

        // Update the new cost detail
        accumulatedQuantity = GetNewAccumulatedQuantity(reversal);
        accumulatedAmount = GetNewAccumulatedAmount(reversal);
        accumulatedAmountLowerLevel = GetNewAccumulatedAmountLowerLevel(reversal);
        currentCostPrice = GetNewCurrentCostPrice(reversal, accountSchemaLocal.GetCostingPrecision(),
            MidpointRounding.AwayFromZero);
    }

    /// <summary>Updates the cost amount and the cumulative values of the cost detail.</summary>
    public abstract void UpdateAmountCost();

    /// <summary>
    /// Returns the new current cost price of this level.
    /// </summary>
    /// <remarks>Deprecated in Java (raw <c>int</c> rounding mode) and kept for line-for-line fidelity.</remarks>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode (Java <c>BigDecimal.ROUND_*</c> constant).</param>
    /// <returns>The new current cost price of this level.</returns>
    public abstract decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, int roundingMode);

    /// <summary>Returns the new current cost price of this level.</summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>The new current cost price of this level.</returns>
    public abstract decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, MidpointRounding roundingMode);

    /// <summary>Returns the new cumulated amount of this level.</summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>The new cumulated amount of this level.</returns>
    public abstract decimal? GetNewAccumulatedAmount(MCostDetail cost);

    /// <summary>
    /// Returns the new current cost price of the lower level.
    /// </summary>
    /// <remarks>Deprecated in Java (raw <c>int</c> rounding mode) and kept for line-for-line fidelity.</remarks>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode (Java <c>BigDecimal.ROUND_*</c> constant).</param>
    /// <returns>The new current cost price of the lower level.</returns>
    public abstract decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale, int roundingMode);

    /// <summary>Returns the new current cost price of the lower level.</summary>
    /// <param name="cost">Cost detail.</param>
    /// <param name="scale">Scale.</param>
    /// <param name="roundingMode">Rounding mode.</param>
    /// <returns>The new current cost price of the lower level.</returns>
    public abstract decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale,
        MidpointRounding roundingMode);

    /// <summary>Returns the new cumulated amount of the lower level.</summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>The new cumulated amount of the lower level.</returns>
    public abstract decimal? GetNewAccumulatedAmountLowerLevel(MCostDetail cost);

    /// <summary>Returns the new cumulated quantity.</summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>The new cumulated quantity.</returns>
    public abstract decimal? GetNewAccumulatedQuantity(MCostDetail cost);

    /// <summary>
    /// Clears the accounting of a cost detail: when the period is open, the posting state of the source document is
    /// reset and the <c>Fact_Acct</c> records of the document are deleted.
    /// </summary>
    /// <remarks>
    /// <para>Substitutions (see the class remarks): the material transaction is the generated
    /// <see cref="X_M_Transaction"/>; the document type of its document line is resolved by
    /// <see cref="GetDocumentTypeId"/> because <c>MTransaction.getDocumentLine()</c> and the document line classes are
    /// not ported; the <c>MOrderLine</c>/<c>MInOutLine</c>/<c>MInventoryLine</c>/<c>MMovementLine</c> parent resets are
    /// reproduced by <see cref="ResetDocumentPosted"/>; the <c>PP_Cost_Collector</c> branch uses the generated
    /// <see cref="X_PP_Cost_Collector"/>.</para>
    /// <para><c>MProductionLine</c> has an empty branch in Java and the same here.</para>
    /// </remarks>
    /// <param name="cost">Cost detail whose accounting is cleared.</param>
    public void ClearAccounting(MCostDetail cost)
    {
        // Only can delete if period is open
        var trx = new X_M_Transaction(cost.GetCtx(), cost.M_Transaction_ID, cost.Get_TrxName());
        var docType = MDocType.Get(cost.GetCtx(), GetDocumentTypeId(trx));
        var openPeriod = MPeriod.IsOpen(cost.GetCtx(), cost.DateAcct, docType.DocBaseType, cost.AD_Org_ID);

        if (!openPeriod)
        {
            return;
        }

        const string sqldelete = "DELETE FROM Fact_Acct WHERE Record_ID =? AND AD_Table_ID=?";
        var tableId = 0;
        var recordId = 0;
        if (cost.C_OrderLine_ID != 0)
        {
            (recordId, tableId) = ResetDocumentPosted("C_Order", "C_OrderLine", "C_OrderLine_ID", "C_Order_ID",
                cost.C_OrderLine_ID, X_C_Order.Table_ID, cost.Get_TrxName());
        }

        if (cost.M_InOutLine_ID != 0)
        {
            (recordId, tableId) = ResetDocumentPosted("M_InOut", "M_InOutLine", "M_InOutLine_ID", "M_InOut_ID",
                cost.M_InOutLine_ID, X_M_InOut.Table_ID, cost.Get_TrxName());
        }

        if (cost.M_InventoryLine_ID != 0)
        {
            (recordId, tableId) = ResetDocumentPosted("M_Inventory", "M_InventoryLine", "M_InventoryLine_ID",
                "M_Inventory_ID", cost.M_InventoryLine_ID, X_M_Inventory.Table_ID, cost.Get_TrxName());
        }

        if (cost.M_MovementLine_ID != 0)
        {
            (recordId, tableId) = ResetDocumentPosted("M_Movement", "M_MovementLine", "M_MovementLine_ID",
                "M_Movement_ID", cost.M_MovementLine_ID, X_M_Movement.Table_ID, cost.Get_TrxName());
        }

        if (cost.M_ProductionLine_ID != 0)
        {
            // no operation (as in Java)
        }

        if (cost.PP_Cost_Collector_ID != 0)
        {
            var costCollector = new X_PP_Cost_Collector(cost.GetCtx(), cost.PP_Cost_Collector_ID,
                cost.Get_TrxName());
            costCollector.Posted = "N";
            costCollector.SaveEx();
            recordId = costCollector.GetID();
            tableId = costCollector.Get_Table_ID();
        }

        DB.ExecuteUpdateEx(sqldelete, new object?[] { recordId, tableId }, cost.Get_TrxName());
    }

    /// <summary>
    /// Reproduces <c>MTransaction.getByDocumentLine(MTransaction)</c> for the reversed document line of the costed
    /// transaction.
    /// </summary>
    /// <remarks>
    /// <para><c>MTransaction.getDocumentLine()</c> is not ported; the port's <see cref="IDocumentLine"/> field
    /// <c>model</c> is the document line of the transaction being costed, and its reversal document line is read
    /// through <see cref="IDocumentLine.GetReversalDocumentLine"/>. A missing reversal document line yields
    /// <see langword="null"/>, which Java would report as a <c>NullPointerException</c> and the caller treats as
    /// "transaction not found".</para>
    /// <para>The movement type of an inventory transaction is inverted, exactly as in Java; the transaction being
    /// searched must have another <c>M_Transaction_ID</c>.</para>
    /// </remarks>
    /// <returns>The original material transaction and its document line, or <see langword="null"/> values when it cannot
    /// be found.</returns>
    private (X_M_Transaction? Transaction, IDocumentLine? DocumentLine) GetOriginalTransaction()
    {
        var docLine = model!;
        var trans = transaction!;
        var reversal = docLine.GetReversalDocumentLine();
        if (reversal is null)
        {
            return (null, null);
        }

        var parameters = new List<object?> { reversal.M_Product_ID, reversal.GetID() };
        var whereClause = new StringBuilder(X_M_Transaction.COLUMNNAME_M_Product_ID + "=? AND ");
        whereClause.Append(reversal.Get_TableName()).Append("_ID=? AND ");
        if (trans.M_AttributeSetInstance_ID > 0)
        {
            whereClause.Append(X_M_Transaction.COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ");
            parameters.Add(trans.M_AttributeSetInstance_ID);
        }

        whereClause.Append(X_M_Transaction.COLUMNNAME_MovementType).Append("=? AND ");
        if (MOVEMENTTYPE_InventoryIn.Equals(trans.MovementType))
        {
            parameters.Add(MOVEMENTTYPE_InventoryOut);
        }
        else if (MOVEMENTTYPE_InventoryOut.Equals(trans.MovementType))
        {
            parameters.Add(MOVEMENTTYPE_InventoryIn);
        }
        else
        {
            parameters.Add(trans.MovementType);
        }

        whereClause.Append(X_M_Transaction.COLUMNNAME_M_Transaction_ID).Append("<>?");
        parameters.Add(trans.M_Transaction_ID);
        var original = new Query(trans.GetCtx(), X_M_Transaction.Table_Name, whereClause.ToString(),
                trans.Get_TrxName())
            .SetClient_ID()
            .SetParameters([.. parameters])
            .First<X_M_Transaction>();
        return (original, reversal);
    }

    /// <summary>
    /// Reads the order line of an in-out line, reproducing
    /// <c>MInOutLine.getC_OrderLine().getC_OrderLine_ID()</c>.
    /// </summary>
    /// <remarks>
    /// <c>MInOutLine</c>/<c>MOrderLine</c> are not ported; the in-out line's <c>C_OrderLine_ID</c> column is the order
    /// line the Java navigation returns, and a missing line yields 0 where Java would throw a
    /// <c>NullPointerException</c>.
    /// </remarks>
    /// <param name="mInOutLineId">In-out line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The order line id, or 0.</returns>
    private static int GetInOutLineOrderLineId(int mInOutLineId, string? trxName)
        => DB.GetSQLValue(trxName, "SELECT C_OrderLine_ID FROM M_InOutLine WHERE M_InOutLine_ID=?", mInOutLineId);

    /// <summary>
    /// Reproduces <c>MTransaction.getDocumentLine().get_C_DocType_ID()</c> with the document type of the line's header.
    /// </summary>
    /// <remarks>
    /// The document line classes are not ported, so the document type is read by joining the transaction's
    /// single line pointer to its header (<c>M_InOut</c>, <c>M_Inventory</c>, <c>M_Movement</c>,
    /// <c>M_Production</c>) or from <c>PP_Cost_Collector</c> itself. <c>MProjectIssue.getC_DocType_ID()</c> resolves the
    /// document type of the <c>PJI</c> base type; the same lookup is made here. Any other transaction returns 0, and
    /// failures are logged and treated as "no document type", where Java would propagate an
    /// <c>SQLException</c>.
    /// </remarks>
    /// <param name="transaction">Material transaction.</param>
    /// <returns>The document type id, or 0 when the transaction has no document type.</returns>
    private int GetDocumentTypeId(X_M_Transaction transaction)
    {
        if (transaction.C_ProjectIssue_ID > 0)
        {
            // MProjectIssue.getC_DocType_ID(): C_ProjectIssue has no document type column.
            return MDocType.GetDocType(DOCBASETYPE_ProjectIssue, transaction.AD_Org_ID);
        }

        string sql;
        object?[] parameters;
        if (transaction.M_InOutLine_ID > 0)
        {
            sql = "SELECT i.C_DocType_ID FROM M_InOutLine il INNER JOIN M_InOut i ON (i.M_InOut_ID=il.M_InOut_ID)"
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
            sql = "SELECT C_DocType_ID FROM PP_Cost_Collector WHERE PP_Cost_Collector_ID=?";
            parameters = [transaction.PP_Cost_Collector_ID];
        }
        else
        {
            return 0;
        }

        try
        {
            return DB.GetSQLValue(transaction.Get_TrxName(), sql, parameters);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            return 0;
        }
    }

    /// <summary>
    /// Reproduces the <c>line.getParent().setPosted(false); line.getParent().saveEx()</c> sequence of the document line
    /// classes: resets <c>Posted='N'</c> on the line's header.
    /// </summary>
    /// <remarks>
    /// The document line classes are not ported; the header is located through the line's foreign key with SQL instead of
    /// loading the PO. Java's <c>saveEx()</c> side effects of the header (validators) are not reproduced.
    /// </remarks>
    /// <param name="parentTable">Header table.</param>
    /// <param name="lineTable">Line table.</param>
    /// <param name="lineKeyColumn">Primary key column of the line table.</param>
    /// <param name="parentKeyColumn">Foreign key column in the line table pointing to the header.</param>
    /// <param name="lineId">Line record id.</param>
    /// <param name="parentTableId">The generated <c>Table_ID</c> constant of the header table.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The header record id and its table id.</returns>
    private static (int RecordId, int TableId) ResetDocumentPosted(string parentTable, string lineTable,
        string lineKeyColumn, string parentKeyColumn, int lineId, int parentTableId, string? trxName)
    {
        var parentId = DB.GetSQLValue(trxName,
            "SELECT " + parentKeyColumn + " FROM " + lineTable + " WHERE " + lineKeyColumn + "=?", lineId);
        DB.ExecuteUpdateEx("UPDATE " + parentTable + " SET Posted='N' WHERE " + parentKeyColumn + "=?",
            new object?[] { parentId }, trxName);
        return (parentId, parentTableId);
    }

    /// <summary>
    /// Returns whether a document line belongs to a table.
    /// </summary>
    /// <remarks>Replacement for the Java <c>instanceof</c> tests against the document classes that are not ported.</remarks>
    /// <param name="model">Document line.</param>
    /// <param name="tableName">Table name to compare.</param>
    /// <returns><see langword="true"/> when the table names match.</returns>
    private static bool IsTable(IDocumentLine model, string tableName)
        => string.Equals(model.Get_TableName(), tableName, StringComparison.Ordinal);

    /// <summary>
    /// Recalculates the cost detail (Java's <c>adjustCostDetail</c>).
    /// </summary>
    /// <remarks>
    /// Documented substitution: <c>MTransaction</c> is not ported, so the transaction is loaded as
    /// <see cref="X_M_Transaction"/> and its document line is wrapped in <see cref="Compiere.Model.GenericDocumentLine"/>.
    /// </remarks>
    public virtual void AdjustCostDetail(MCostDetail cost)
    {
        var costType = cost.GetM_CostType();
        var costElement = MCostElement.Get(cost.GetCtx(), cost.M_CostElement_ID);
        var transaction = new X_M_Transaction(cost.GetCtx(), cost.M_Transaction_ID, cost.Get_TrxName());
        var docLine = GetDocumentLine(transaction);
        var accountSchema = MAcctSchema.Get(cost.GetCtx(), cost.C_AcctSchema_ID, cost.Get_TrxName());
        if (accountSchema is null || costType is null || docLine is null)
        {
            return;
        }

        CostEngineFactory.GetCostEngine(cost.AD_Client_ID)
            .CreateCostDetail(accountSchema, costType, costElement, transaction, docLine, true);
    }

    /// <summary>The document line of a transaction, or <see langword="null"/>.</summary>
    protected static Compiere.Model.IDocumentLine? GetDocumentLine(X_M_Transaction transaction)
    {
        var tableId = transaction.Get_ValueAsInt(transaction.GetColumnIndex("AD_Table_ID"));
        var recordId = transaction.Get_ValueAsInt(transaction.GetColumnIndex("Record_ID"));
        if (tableId == 0 || recordId == 0)
        {
            return null;
        }

        var table = Compiere.Model.MTable.Get(transaction.GetCtx(), tableId);
        var po = table?.GetPO(recordId, transaction.Get_TrxName());
        return po is null ? null : new Compiere.Model.GenericDocumentLine(po);
    }

    /// <summary>
    /// Shared body of the average-cost <c>adjustCostDetail</c> overrides: clears the accounting, then recreates the cost
    /// detail for the transaction's document line, order/invoice matches and landed-cost allocation.
    /// </summary>
    /// <param name="cost">The cost detail being recalculated.</param>
    /// <param name="invoiceMatches">Whether the zero-quantity branch uses invoice matches (default) or PO matches.</param>
    protected void AdjustVendorReceiptCostDetail(MCostDetail cost, bool invoiceMatches)
    {
        var ctx = cost.GetCtx();
        var trxName = cost.Get_TrxName();
        var clientId = cost.AD_Client_ID;

        var transaction = new X_M_Transaction(ctx, cost.M_Transaction_ID, trxName);
        var costType = cost.GetM_CostType();
        var costElement = MCostElement.Get(ctx, cost.M_CostElement_ID);
        var accountSchema = MAcctSchema.Get(ctx, cost.C_AcctSchema_ID, trxName);
        if (accountSchema is null || costType is null)
        {
            return;
        }

        var engine = CostEngineFactory.GetCostEngine(clientId);
        engine.ClearAccounting(accountSchema, transaction);

        var movementType = transaction.Get_ValueAsString(transaction.GetColumnIndex("MovementType"));
        if ("V+".Equals(movementType))
        {
            var line = GetDocumentLine(transaction);
            var inOutLineId = cost.M_InOutLine_ID;
            var qty = cost.Qty ?? 0m;
            if (line is not null && MCostElement.COSTELEMENTTYPE_Material.Equals(costElement.CostElementType))
            {
                if (inOutLineId > 0 && qty != 0m)
                {
                    engine.CreateCostDetail(accountSchema, costType, costElement, transaction, line, true);
                }
                else if (inOutLineId > 0 && qty != 0m && cost.C_OrderLine_ID > 0)
                {
                    foreach (var match in LoadMatches("M_MatchPO", inOutLineId, transaction))
                    {
                        engine.CreateCostDetail(accountSchema, costType, costElement, transaction, match, true);
                    }
                }
                else if (inOutLineId > 0 && qty == 0m && cost.C_LandedCostAllocation_ID == 0
                         && (invoiceMatches ? cost.C_InvoiceLine_ID > 0 : cost.C_OrderLine_ID > 0))
                {
                    var table = invoiceMatches ? "M_MatchInv" : "M_MatchPO";
                    foreach (var match in LoadMatches(table, inOutLineId, transaction))
                    {
                        engine.CreateCostDetail(accountSchema, costType, costElement, transaction, match, true);
                    }
                }
            }

            // Only own allocation.
            if (cost.C_LandedCostAllocation_ID != 0)
            {
                var table = Compiere.Model.MTable.Get(ctx, "C_LandedCostAllocation");
                var allocation = table?.GetPO(cost.C_LandedCostAllocation_ID, trxName);
                if (allocation is not null)
                {
                    engine.CreateCostDetail(accountSchema, costType, costElement, transaction,
                        new Compiere.Model.GenericDocumentLine(allocation), true);
                }
            }
        }
        else
        {
            var docLine = GetDocumentLine(transaction);
            if (docLine is not null)
            {
                engine.CreateCostDetail(accountSchema, costType, costElement, transaction, docLine, true);
            }
        }
    }

    private static List<Compiere.Model.IDocumentLine> LoadMatches(string tableName, int inOutLineId,
        X_M_Transaction transaction)
    {
        var result = new List<Compiere.Model.IDocumentLine>();
        foreach (var po in new Compiere.Model.Query(transaction.GetCtx(), tableName, "M_InOutLine_ID=?",
                     transaction.Get_TrxName()).SetParameters(inOutLineId).List<Compiere.Model.PO>())
        {
            result.Add(new Compiere.Model.GenericDocumentLine(po));
        }

        return result;
    }
}
