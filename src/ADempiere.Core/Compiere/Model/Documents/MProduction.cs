using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

// The generated X_M_Production exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Production Model.
/// Port of <c>org.compiere.model.MProduction</c> (1,299 Java lines).
/// </summary>
/// <remarks>
/// <para>Java -> C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -> <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -> <see cref="DateTime"/>?;
/// <c>StringBuffer</c>/<c>StringBuilder</c> -> <see cref="StringBuilder"/>; <c>Env.ZERO</c>/<c>Env.ONE</c> ->
/// <c>0m</c>/<c>1m</c>; <c>Env.ONEHUNDRED</c> -> <c>100m</c>; <c>System.currentTimeMillis()</c> ->
/// <see cref="DateTime.Now"/>; <c>java.util.Arrays</c> pipelines -> plain loops; <c>AtomicInteger</c> -> local
/// <see cref="int"/>.</description></item>
/// <item><description>The Java generated <c>X_M_Production</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are not
/// emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used. <c>MDocType.DOCBASETYPE_MaterialProduction</c> and <c>MDocType.DOCBASETYPE_ManufacturingOrder</c> are not
/// declared by the ported <see cref="MDocType"/>; they are declared here with the Java values (<c>"MMP"</c> and
/// <c>"MOP"</c>).</description></item>
/// <item><description><c>MProductionLine</c>, <c>MProductionLineMA</c>, <c>MProductionBatch</c>,
/// <c>MProductionBatchLine</c> and the eEvolution <c>ProcessBuilder</c>/<c>ProcessInfo</c> execution are not ported. The
/// generated <see cref="X_M_ProductionLine"/>/<see cref="X_M_ProductionLineMA"/>/<see cref="X_M_ProductionBatch"/>/
/// <see cref="X_M_ProductionBatchLine"/> records plus <see cref="Query"/> are used instead, and the helper behaviour of
/// the absent line class is reproduced inline: product loads replace <c>getProduct()</c>, the
/// <c>IsEndProduct</c> flag is set by <see cref="SetEndProduct"/> exactly as <c>MProductionLine.beforeSave</c> does, and
/// the <c>M_ProductionBatch_ID</c>/<c>M_ProductionBatchLine</c> maintenance hooks of the absent class are not
/// replicated (documented GAP at the call sites). <c>MProductionBatch</c> is replaced by a
/// <see cref="X_M_ProductionBatch"/> loaded on demand; its <c>getProductionArray</c>/<c>getMovements</c> become
/// <see cref="Query"/> helpers. <c>parent.createComplementProduction()</c> (batch-side business logic of the absent
/// model) is omitted with a GAP note.</description></item>
/// <item><description><c>MProductionPlan</c> <em>is</em> ported (<see cref="MProductionPlan"/>), so the plan list and its
/// <c>Processed</c> flag are used directly.</description></item>
/// <item><description><c>Env.getContextAsDate(ctx, "#Date")</c> has no counterpart in the ported <see cref="Env"/>;
/// <see cref="GetContextAsDate"/> reproduces it (today when the context value is missing, as Java does). Java's
/// <c>Optional</c> wrapper becomes a plain nullable date.</description></item>
/// <item><description><c>MClient.get(getCtx()).getAcctSchema()</c> has no counterpart on the ported
/// <see cref="MClient"/>; the default accounting schema is read from <see cref="MClientInfo.GetMAcctSchema1"/>.
/// <c>MClient.getC_Currency_ID()</c> likewise resolves through <see cref="MClientInfo.GetC_Currency_ID"/>.
/// <c>java.math.RoundingMode</c>: <c>HALF_UP</c> -> <see cref="MidpointRounding.AwayFromZero"/>,
/// <c>UP</c> -> <see cref="RoundUp"/>; <c>BigDecimal.scale()</c> -> <see cref="DecimalScale"/>.</description></item>
/// <item><description><c>AdempiereUserError</c> is not ported as a separate type; the failure is thrown as
/// <see cref="AdempiereException"/> with the same message. <c>AdempiereException</c> lives in
/// <c>Adempiere.Exceptions</c>. <c>I_M_ProductionLine.Table_ID</c> is the generated
/// <see cref="X_M_ProductionLine.Table_ID"/>. <c>serialVersionUID</c> is omitted.</description></item>
/// </list>
/// <para>Gaps (unported dependencies): the batch-completion call <c>MProductionBatch.createComplementProduction()</c>;
/// the batch-line reservation hooks of <c>MProductionLine.afterSave/beforeDelete</c>; and the cost-update process
/// 53062 executed by <c>recalculate()</c> (the eEvolution <c>ProcessBuilder</c> DSL and that process are not ported, so
/// the guards are ported and the execution is replaced by a warning).</para>
/// </remarks>
public class MProduction : X_M_Production, DocActionInterface, DocumentReversalEnabled
{
    /// <summary>Document base type of a production (Java <c>MDocType.DOCBASETYPE_MaterialProduction</c>).</summary>
    private const string DOCBASETYPE_MaterialProduction = "MMP";

    /// <summary>Document base type of a manufacturing order (Java <c>MDocType.DOCBASETYPE_ManufacturingOrder</c>).</summary>
    private const string DOCBASETYPE_ManufacturingOrder = "MOP";

    /// <summary>Log (Java shadows the inherited logger).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProduction));

    /// <summary>Line number counter (Java <c>lineno</c>).</summary>
    private int lineno;

    /// <summary>Parent Batch (loaded on demand; the absent <c>MProductionBatch</c> is the generated record).</summary>
    private X_M_ProductionBatch? parent;

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Reversal Flag (not a column).</summary>
    private bool m_reversal;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductionId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MProduction(IDictionary<string, object?> ctx, int mProductionId, string? trxName)
        : base(ctx, mProductionId, trxName)
    {
        if (mProductionId == 0)
        {
            DocStatus = DocActionInterface.STATUS_Drafted;
            DocAction = DocActionInterface.ACTION_Prepare;
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MProduction(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create production from order line.</summary>
    /// <param name="line">Order line.</param>
    public MProduction(MOrderLine line)
        : base(line.GetCtx(), 0, line.Get_TrxName())
    {
        var product = MProduct.Get(GetCtx(), line.M_Product_ID)!;
        //	Java sets AD_Client_ID/AD_Org_ID through the generated setters; the ported generated properties are
        //	getter-only, so the same values are written with the public PO.SetClientOrg.
        SetClientOrg(line.AD_Client_ID, line.AD_Org_ID);
        MovementDate = line.DatePromised;
        M_Product_ID = line.M_Product_ID;
        ProductionQty = (line.QtyOrdered ?? 0m) - (line.QtyDelivered ?? 0m);
        DatePromised = line.DatePromised;
        var locator = product.M_Locator_ID;
        if (locator == 0)
        {
            locator = MWarehouse.Get(GetCtx(), line.M_Warehouse_ID)!.GetDefaultLocator().GetID();
        }

        //	Set Locator
        M_Locator_ID = locator;
        //	Reference to order
        C_OrderLine_ID = line.C_OrderLine_ID;
    }

    /// <summary>Create production from batch.</summary>
    /// <param name="batch">Batch.</param>
    public MProduction(X_M_ProductionBatch batch)
        : base(batch.GetCtx(), 0, batch.Get_TrxName())
    {
        SetFromBatch(batch);
    }

    /// <summary>Get Parent (reload).</summary>
    /// <param name="reload">Reload flag (Java keeps the cached instance, as here).</param>
    /// <returns>The parent batch or <see langword="null"/>.</returns>
    /// <remarks>Java's navigation getter <c>getM_ProductionBatch()</c> does not exist on the generated record; the
    /// header is loaded by <see cref="M_ProductionBatch_ID"/>.</remarks>
    public X_M_ProductionBatch? GetParent(bool reload)
    {
        //	Cache
        if (parent is null
            && M_ProductionBatch_ID != 0)
        {
            parent = GetM_ProductionBatch();
        }

        //	Return
        return parent;
    }

    /// <summary>Get Parent without reload.</summary>
    /// <returns>The parent batch or <see langword="null"/>.</returns>
    public X_M_ProductionBatch? GetParent()
    {
        return GetParent(false);
    }

    /// <summary>Process Document from Production Batch.</summary>
    private void ProcessFromBatch()
    {
        var batch = GetParent();
        if (batch is null)
        {
            throw new AdempiereException("@M_ProductionBatch_ID@ @NotFound@");
        }

        //
        if (batch.Processed == "Y")
        {
            if (batch.DocStatus == DocActionInterface.STATUS_Closed)
            {
                throw new AdempiereException("@M_ProductionBatch_ID@ @closed@");
            }

            if (batch.DocStatus == DocActionInterface.STATUS_Voided)
            {
                throw new AdempiereException("@M_ProductionBatch_ID@ @Voided@");
            }

            if (batch.DocStatus == DocActionInterface.STATUS_Completed
                && (batch.QtyCompleted ?? 0m) > (batch.TargetQty ?? 0m))
            {
                throw new AdempiereException("@QtyCompleted@ > @TargetQty@");
            }
        }
        else
        {
            throw new AdempiereException("@M_ProductionBatch_ID@ @Unprocessed@"); //	TODO: Missing message translation
        }

        var errors = new StringBuilder();
        var lines = GetLinesOrderedByIsEndProduct();

        foreach (var line in lines)
        {
            var product = MProduct.Get(GetCtx(), line.M_Product_ID)!;
            var as_ = product.GetAttributeSet();
            if (as_ is not null)
            {
                if ((as_.IsMandatoryAlways()
                     || (as_.IsSerNo == "Y" && as_.IsSerNoMandatory == "Y")
                     || (as_.IsLot == "Y" && as_.IsLotMandatory == "Y"))
                    && line.M_AttributeSetInstance_ID == 0)
                {
                    errors.Append("@M_AttributeSet_ID@ @IsMandatory@ (@Line@ #" + line.Line +
                                  ", @M_Product_ID@ = " + product.Value + ")").Append(Env.NL);
                }
            }

            // Check if Production only possible when sufficient quantity in stock
            if (MustBeStocked == "Y" && line.IsEndProduct != "Y" && !IsReversal()
                && product.IsStocked == "Y" && line.IsActive == "Y")
            {
                var mmPolicy = product.GetMMPolicy();
                var storages = MStorage.GetWarehouse(GetCtx(), 0,
                    product.M_Product_ID, line.M_AttributeSetInstance_ID,
                    null, MProductCategory.MMPOLICY_FiFo == mmPolicy, true, line.M_Locator_ID, Get_TrxName());

                //	Qty On Hand
                var qtyOnHand = 0m;
                foreach (var storage in storages)
                {
                    qtyOnHand += storage.QtyOnHand ?? 0m;
                }

                //	Validate
                Log.Config("qtyOnHand=" + qtyOnHand + " movementQty=" + line.MovementQty + " " + product);
                if (qtyOnHand + (line.MovementQty ?? 0m) < 0m)
                {
                    errors.Append(Msg.Translate(GetCtx(), "NotEnoughStocked") + " " + product.Name
                                  + ": " + Msg.Translate(GetCtx(), "QtyAvailable") + " " + qtyOnHand + ".\n");
                }
            }
        }

        //	Validate error lines
        if (errors.Length > 0)
        {
            throw new AdempiereException(errors.ToString());
        }

        //
        var moves = GetMovements(batch.M_ProductionBatch_ID);
        foreach (var move in moves)
        {
            if (move.Processed != "Y")
            {
                errors.Append("@M_Movement_ID@ =" + move.DocumentNo + " @Unprocessed@");
            }
        }

        //	Validate error lines
        if (errors.Length > 0)
        {
            throw new AdempiereException(errors.ToString());
        }

        //	Create Transaction
        foreach (var productionLine in lines)
        {
            CreateTransaction(productionLine);
        }

        //	Update Header
        UpdateQtyHeader(false);

        // GAP: Java calls parent.createComplementProduction(); the method belongs to the absent MProductionBatch and
        // creates the remaining production orders of a batch, so it is not ported.
        Log.Fine("MProductionBatch.createComplementProduction() is not ported - skipped");
    }

    /// <summary>Update Order Batch.</summary>
    /// <param name="isVoid">Void flag.</param>
    private void UpdateQtyHeader(bool isVoid)
    {
        //	For No Parent
        var batch = GetParent();
        if (batch is null)
        {
            return;
        }

        //
        var productionQty = ProductionQty ?? 0m;
        if (isVoid)
        {
            productionQty = -productionQty;
        }

        //	Set to Parent
        batch.QtyReserved = (batch.QtyReserved ?? 0m) - productionQty;
        batch.QtyCompleted = (batch.QtyCompleted ?? 0m) + productionQty;
        batch.SaveEx(Get_TrxName());
    }

    /// <summary>Process Document from Production Plan.</summary>
    /// <returns>Always <see langword="null"/> (as in Java).</returns>
    private string? ProcessFromPlan()
    {
        return null;
    }

    /// <summary>Create transaction for lines.</summary>
    /// <param name="productionLine">Production line.</param>
    /// <remarks>Java reads the movement date from <c>productionLine.getParent().getMovementDate()</c> and the locator
    /// from <c>MLocator.get(...)</c>; the line always belongs to this header, so <see cref="X_M_Production.MovementDate"/>
    /// is the same date, and the locator is loaded through the ported <see cref="MLocator"/>.</remarks>
    private void CreateTransaction(X_M_ProductionLine productionLine)
    {
        var product = MProduct.Get(GetCtx(), productionLine.M_Product_ID)!;
        var locator = MLocator.Get(GetCtx(), productionLine.M_Locator_ID)!;
        //	Qty & Type
        var movementType = productionLine.IsEndProduct == "Y"
            ? MTransaction.MOVEMENTTYPE_ProductionPlus
            : MTransaction.MOVEMENTTYPE_ProductionMinus;
        var quantity = productionLine.MovementQty ?? 0m;
        Log.Info("Line=" + productionLine.Line + " - Qty=" + productionLine.MovementQty);
        if (product.IsStocked == "Y")
        {
            //	Ignore the Material Policy when is Reverse Correction
            if (Reversal_ID == 0)
            {
                CheckMaterialPolicy(productionLine, movementType);
            }

            Log.Fine("Material Transaction");
            MTransaction? transaction = null;
            //	If AttributeSetInstance = Zero then create new  AttributeSetInstance use Inventory Line MA else use
            //	current AttributeSetInstance
            if (productionLine.M_AttributeSetInstance_ID == 0)
            {
                var list = GetProductionLineMA(productionLine.M_ProductionLine_ID);
                foreach (var ma in list)
                {
                    if (productionLine.M_AttributeSetInstance_ID != 0
                        && productionLine.M_AttributeSetInstance_ID != ma.M_AttributeSetInstance_ID)
                    {
                        continue;
                    }

                    var quantityMA = ma.MovementQty ?? 0m;
                    //Parameters: ctx,M_Warehouse_ID, M_Locator_ID, M_Product_ID,M_AttributeSetInstance_ID,
                    //reservationAttributeSetInstance_ID, diffQtyOnHand, diffQtyReserved, diffQtyOrdered, trxName
                    if (!MStorage.Add(GetCtx(), locator.M_Warehouse_ID,
                            productionLine.M_Locator_ID,
                            productionLine.M_Product_ID,
                            ma.M_AttributeSetInstance_ID, 0,
                            -quantityMA, 0m, 0m, Get_TrxName()))
                    {
                        throw new AdempiereException("@M_Transaction_ID@ @no@ @Created@");
                    }

                    //	Transaction
                    transaction = new MTransaction(GetCtx(), productionLine.AD_Org_ID, movementType,
                        productionLine.M_Locator_ID, productionLine.M_Product_ID, ma.M_AttributeSetInstance_ID,
                        -quantityMA, MovementDate, Get_TrxName());
                    transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_ProductionLine_ID,
                        productionLine.M_ProductionLine_ID);
                    var quantityReserved = productionLine.MovementQty ?? 0m;
                    var pbLine = GetProductionBatchLine(M_ProductionBatch_ID, productionLine.M_Product_ID)!;
                    pbLine.QtyReserved = (pbLine.QtyReserved ?? 0m) + quantityReserved;
                    pbLine.SaveEx();
                    transaction.SaveEx();
                }
            }

            if (transaction is null)
            {
                MAttributeSetInstance? asi = null;
                var reservationAttributeSetInstance_ID = productionLine.M_AttributeSetInstance_ID;
                var transactionAttributeSetInstance_ID = productionLine.M_AttributeSetInstance_ID;
                //always create asi so fifo/lifo work.
                if (productionLine.M_AttributeSetInstance_ID == 0)
                {
                    MAttributeSet.ValidateAttributeSetInstanceMandatory(product, X_M_ProductionLine.Table_ID, false,
                        productionLine.M_AttributeSetInstance_ID);
                    asi = MAttributeSetInstance.Create(GetCtx(), product, Get_TrxName());
                    productionLine.M_AttributeSetInstance_ID = asi.M_AttributeSetInstance_ID;
                    transactionAttributeSetInstance_ID = asi.M_AttributeSetInstance_ID;
                    Log.Config("New ASI=" + productionLine);
                }

                //	Fallback: Update Storage - see also VMatch.createMatchRecord
                if (!MStorage.Add(GetCtx(), locator.M_Warehouse_ID,
                        productionLine.M_Locator_ID,
                        productionLine.M_Product_ID,
                        transactionAttributeSetInstance_ID, reservationAttributeSetInstance_ID,
                        quantity, 0m, 0m, Get_TrxName()))
                {
                    throw new AdempiereException("@M_Transaction_ID@ @no@ @Created@");
                }

                //	FallBack: Create Transaction
                transaction = new MTransaction(GetCtx(), productionLine.AD_Org_ID,
                    movementType, productionLine.M_Locator_ID,
                    productionLine.M_Product_ID, productionLine.M_AttributeSetInstance_ID,
                    quantity, MovementDate, Get_TrxName());
                transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_ProductionLine_ID,
                    productionLine.M_ProductionLine_ID);
                transaction.SaveEx();
                var qtyreserved = productionLine.IsEndProduct == "Y"
                    ? productionLine.MovementQty ?? 0m
                    : -(productionLine.MovementQty ?? 0m);
                var pbLine = GetProductionBatchLine(M_ProductionBatch_ID, M_Product_ID)!;
                pbLine.QtyReserved = (pbLine.QtyReserved ?? 0m) - qtyreserved;
                pbLine.SaveEx();
            }
        } //	stock movement

        productionLine.QtyReserved = (productionLine.QtyReserved ?? 0m) + (productionLine.MovementQty ?? 0m);
        productionLine.Processed = "Y";
        productionLine.SaveEx(Get_TrxName());
    }

    /// <summary>Set Processed. Propagate to the production plan and lines.</summary>
    /// <param name="processed">Processed.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        //	Processed Plan
        foreach (var plan in GetProductionPlan())
        {
            plan.Processed = processed ? "Y" : "N";
            plan.SaveEx();
        }

        //	Processed Line
        foreach (var line in GetLines())
        {
            line.Processed = processed ? "Y" : "N";
            line.SaveEx();
        }
    }

    /// <summary>Get Production Plan Lines.</summary>
    /// <returns>The plan lines.</returns>
    public List<MProductionPlan> GetProductionPlan()
    {
        const string whereClause = "M_Production_ID=? ";
        return new Query(GetCtx(), MProductionPlan.Table_Name, whereClause, Get_TrxName())
            .SetParameters(M_Production_ID)
            .SetOrderBy(MProductionPlan.COLUMNNAME_Line)
            .List<MProductionPlan>();
    }

    /// <summary>Get Lines.</summary>
    /// <returns>The production lines.</returns>
    /// <remarks>Java returns <c>MProductionLine[]</c>; the absent model class is replaced by the generated record.</remarks>
    public X_M_ProductionLine[] GetLines()
    {
        const string whereClause = "M_Production_ID=? ";
        return [.. new Query(GetCtx(), X_M_ProductionLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(M_Production_ID)
            .SetOrderBy(X_M_ProductionLine.COLUMNNAME_Line)
            .List<X_M_ProductionLine>()];
    }

    /// <summary>Get lines order by Is End Product.</summary>
    /// <returns>The production lines ordered by end-product flag, then line.</returns>
    public X_M_ProductionLine[] GetLinesOrderedByIsEndProduct()
    {
        const string whereClause = "M_Production_ID=? ";
        return [.. new Query(GetCtx(), X_M_ProductionLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(M_Production_ID)
            .SetOrderBy(X_M_ProductionLine.COLUMNNAME_IsEndProduct + "," + X_M_ProductionLine.COLUMNNAME_Line)
            .List<X_M_ProductionLine>()];
    }

    /// <summary>Delete lines of production.</summary>
    private void DeleteLines()
    {
        foreach (var line in GetLines())
        {
            line.DeleteEx(true, Get_TrxName());
        }
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        //
        if (Processed == "Y")
        {
            return false;
        }

        //
        DeleteLines();
        return true;
    }

    /// <inheritdoc />
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }

    /// <inheritdoc />
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        return true;
    }

    /// <inheritdoc />
    public bool InvalidateIt()
    {
        Log.Info(ToString());
        DocAction = DocActionInterface.ACTION_Prepare;
        return true;
    }

    /// <inheritdoc />
    public string? CompleteIt()
    {
        // Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return status;
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Validate
        m_processMsg = ValidateHeader();
        //	For production created from Batch
        if (M_ProductionBatch_ID != 0)
        {
            ProcessFromBatch();
        }
        else
        {
            m_processMsg = ProcessFromPlan();
        }

        //	Validate process message
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        // User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }

    /// <inheritdoc />
    public string? PrepareIt()
    {
        Log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        // Std Period open? @see https://github.com/adempiere/adempiere/issues/1782
        // and https://github.com/adempiere/adempiere/pull/1826#issuecomment-412618464
        MPeriod.TestPeriodOpen(GetCtx(), MovementDate, DOCBASETYPE_ManufacturingOrder, AD_Org_ID);

        //
        m_processMsg = ValidateEndProduct(M_Product_ID);
        if (!global::Compiere.Util.Util.IsEmpty(m_processMsg))
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Validate Header
        m_processMsg = ValidateHeader();
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Create Lines
        if (!IsReversal())
        {
            CreateLines();
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        if (DocActionInterface.ACTION_Complete != GetDocAction())
        {
            DocAction = DocActionInterface.ACTION_Complete;
        }

        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Validate Production Header.</summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    private string? ValidateHeader()
    {
        if (M_Product_ID != 0)
        {
            if ((ProductionQty ?? 0m) == 0m
                && !IsReversal())
            {
                return "@ProductionQty@ = 0";
            }

            if (M_Locator_ID == 0)
            {
                return "@M_Locator_ID@ @NotFound@";
            }
        }

        //	Default Return
        return null;
    }

    /// <summary>Validate End Product.</summary>
    /// <param name="mProductId">Product.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    private string? ValidateEndProduct(int mProductId)
    {
        var msg = IsBOM(mProductId);
        if (!global::Compiere.Util.Util.IsEmpty(msg))
        {
            return msg;
        }

        //
        return null;
    }

    /// <summary>Verify if is BOM.</summary>
    /// <param name="mProductId">Product.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    private string? IsBOM(int mProductId)
    {
        var product = MProduct.Get(GetCtx(), mProductId)!;
        //	Verify if is BOM
        if (product.IsBOM != "Y")
        {
            return "@NotBOM@ [" + product.Value + "-" + product.Name + "]"; //	TODO: Translation for message
        }

        //
        if (GetDefaultProductBom(product, Get_TrxName()) is null)
        {
            return "@NotBOMProducts@"; //	TODO: Translation for message
        }

        //
        return null;
    }

    /// <inheritdoc />
    public bool ApproveIt()
    {
        return true;
    }

    /// <inheritdoc />
    public bool RejectIt()
    {
        return true;
    }

    /// <inheritdoc />
    public bool VoidIt()
    {
        Log.Info(ToString());
        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        if (DocActionInterface.STATUS_Closed == GetDocStatus()
            || DocActionInterface.STATUS_Reversed == GetDocStatus()
            || DocActionInterface.STATUS_Voided == GetDocStatus())
        {
            m_processMsg = "Document Closed: " + GetDocStatus();
            DocAction = DocActionInterface.ACTION_None;
            return false;
        }

        // Not Processed
        if (Processed != "Y")
        {
            IsCreated = "N";
            DeleteLines();
            ProductionQty = 0m;
        }
        else
        {
            var accrual = false;
            try
            {
                MPeriod.TestPeriodOpen(GetCtx(), MovementDate, DOCBASETYPE_ManufacturingOrder, AD_Org_ID);
            }
            catch (AdempiereException)
            {
                // Java catches PeriodClosedException; the ported MPeriod.TestPeriodOpen throws AdempiereException.
                accrual = true;
            }

            if (accrual)
            {
                return ReverseAccrualIt();
            }

            return ReverseCorrectIt();
        }

        // After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }

    /// <inheritdoc />
    public bool CloseIt()
    {
        Log.Info(ToString());
        // Before Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_None;

        // After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Reverse it.</summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>The reversal production, or <see langword="null"/> on failure.</returns>
    public MProduction? ReverseIt(bool isAccrual)
    {
        var loginDate = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDate : MovementDate;
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, C_DocType_ID, AD_Org_ID, Get_TrxName());
        var reversal = CopyFrom(reversalDate);
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        if (docType.IsCopyDocNoOnReversal == "Y")
        {
            reversal.Set_ValueOfColumn(X_M_Production.COLUMNNAME_DocumentNo,
                GetDocumentNo() + Msg.GetMsg(GetCtx(), "^"));
        }

        var msgadd = new StringBuilder("{->").Append(GetDocumentNo()).Append(")");
        reversal.AddDescription(msgadd.ToString());
        reversal.Reversal_ID = M_Production_ID;
        reversal.SaveEx(Get_TrxName());

        if (!reversal.ProcessIt(DocActionInterface.ACTION_Complete))
        {
            m_processMsg = "@Reversal@ @Error@ " + reversal.GetProcessMsg();
            return null;
        }

        reversal.CloseIt();
        reversal.DocStatus = DocActionInterface.STATUS_Reversed;
        reversal.DocAction = DocActionInterface.ACTION_None;
        reversal.SaveEx(Get_TrxName());

        msgadd = new StringBuilder("(").Append(reversal.GetDocumentNo()).Append("<-)");
        AddDescription(msgadd.ToString());

        SetProcessed(true);
        Reversal_ID = reversal.M_Production_ID;
        DocStatus = DocActionInterface.STATUS_Reversed; // may come from void
        DocAction = DocActionInterface.ACTION_None;
        return reversal;
    }

    /// <summary>Copy from this production.</summary>
    /// <param name="reversalDate">Reversal date.</param>
    /// <returns>The copy.</returns>
    private MProduction CopyFrom(DateTime? reversalDate)
    {
        var to = new MProduction(GetCtx(), 0, Get_TrxName());
        PO.CopyValues(this, to);
        to.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
        to.Set_ValueOfColumn(X_M_Production.COLUMNNAME_DocumentNo, null);
        //
        to.DocStatus = DocActionInterface.STATUS_Drafted; // Draft
        to.DocAction = DocActionInterface.ACTION_Complete;
        to.MovementDate = reversalDate;
        to.IsCreated = "Y";
        to.Posted = "N";
        to.SetProcessed(false);
        to.SetReversal(true);
        to.ProductionQty = -(ProductionQty ?? 0m);
        to.SaveEx();
        foreach (var fline in GetLines())
        {
            var tline = new X_M_ProductionLine(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(fline, tline);
            tline.SetClientOrg(fline.AD_Client_ID, fline.AD_Org_ID);
            tline.Set_ValueOfColumn(X_M_ProductionLine.COLUMNNAME_M_Production_ID, to.M_Production_ID);
            tline.MovementQty = -(fline.MovementQty ?? 0m);
            tline.PlannedQty = -(fline.PlannedQty ?? 0m);
            tline.QtyUsed = -(fline.QtyUsed ?? 0m);
            tline.ReversalLine_ID = fline.M_ProductionLine_ID;
            tline.SaveEx();
            //We need to copy MA
            if (tline.M_AttributeSetInstance_ID == 0)
            {
                var mas = GetProductionLineMA(fline.M_ProductionLine_ID);
                foreach (var ma in mas)
                {
                    var lineMA = CreateProductionLineMA(tline,
                        ma.M_AttributeSetInstance_ID,
                        -(ma.MovementQty ?? 0m));
                    lineMA.SaveEx();
                }
            }
        }

        return to;
    }

    /// <inheritdoc />
    public bool ReverseCorrectIt()
    {
        Log.Info(ToString());
        // Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(false);
        if (reversal is null)
        {
            return false;
        }

        // After reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        m_processMsg = reversal.GetDocumentNo();

        return true;
    }

    /// <inheritdoc />
    public bool ReverseAccrualIt()
    {
        Log.Info(ToString());
        // Before reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(true);
        if (reversal is null)
        {
            return false;
        }

        // After reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        m_processMsg = reversal.GetDocumentNo();

        return true;
    }

    /// <summary>Create Movement.</summary>
    /// <returns>The movement, or <see langword="null"/> when there is nothing to move.</returns>
    /// <remarks>Java declares <c>throws Exception</c>; C# has no checked exceptions.
    /// <c>M_Movement.M_Warehouse_ID</c>/<c>M_Warehouse_To_ID</c> do not exist in this dictionary snapshot, so Java's
    /// dynamic <c>set_Value(...)</c> calls for them are omitted (GAP noted at the call site).</remarks>
    public MMovement? CreateMovement()
    {
        var lines = GetLines();
        if (lines.Length == 0)
        {
            //nothing to create;
            return null;
        }

        var batch = GetParent()!;
        var move = new MMovement(GetCtx(), 0, Get_TrxName());
        var locator = MLocator.Get(GetCtx(), M_Locator_ID)!;
        var wh = MWarehouse.Get(GetCtx(), locator.M_Warehouse_ID)!;
        var allowSameLocator = wh.Get_ValueAsBoolean("IsAllowSameLocatorMove");
        move.SetClientOrg(this);
        move.Description = Msg.ParseTranslation(GetCtx(),
            "@Created@ @from@ @M_ProductionBatch_ID@ " + batch.DocumentNo);
        //
        // GAP: Java sets M_Warehouse_ID and M_Warehouse_To_ID dynamically; neither column exists on X_M_Movement
        // in this dictionary snapshot.
        //set fields
        move.M_ProductionBatch_ID = batch.M_ProductionBatch_ID;
        //	Save Movement
        move.SaveEx();
        //
        Log.Fine("Movement Documentno=" + move.DocumentNo + " created for Production Batch=" + batch.DocumentNo);

        foreach (var line in lines)
        {
            var product = MProduct.Get(GetCtx(), line.M_Product_ID)!;
            if (line.IsEndProduct == "Y" || product.IsBOM == "Y" || product.IsStocked != "Y")
            {
                Log.Fine("End Product. No need to move." + product.Value);
                continue;
            }

            if (line.MovementQty == 0m)
            {
                Log.Fine("No quantity to to move." + product.Value);
                continue;
            }

            if (M_Locator_ID == product.M_Locator_ID && !allowSameLocator)
            {
                // Java throws AdempiereUserError("CannotUseSameLocator").
                throw new AdempiereException("CannotUseSameLocator");
            }

            var moveLine = new X_M_MovementLine(GetCtx(), 0, Get_TrxName());
            moveLine.SetClientOrg(move);
            moveLine.Set_ValueOfColumn(X_M_MovementLine.COLUMNNAME_M_Movement_ID, move.M_Movement_ID);
            moveLine.M_LocatorTo_ID = M_Locator_ID;
            moveLine.M_Locator_ID = product.M_Locator_ID;
            moveLine.M_Product_ID = line.M_Product_ID;
            moveLine.M_AttributeSetInstance_ID = line.M_AttributeSetInstance_ID;
            moveLine.Set_ValueOfColumn(X_M_MovementLine.COLUMNNAME_M_AttributeSetInstanceTo_ID,
                line.M_AttributeSetInstance_ID);
            moveLine.MovementQty = -(line.MovementQty ?? 0m); //skip UOM check
            moveLine.SaveEx();
        }

        return move;
    }

    /// <summary>Add to Description.</summary>
    /// <param name="description">Text.</param>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            var msgd = new StringBuilder(desc).Append(" | ").Append(description);
            Description = msgd.ToString();
        }
    }

    /// <inheritdoc />
    public bool ReActivateIt()
    {
        return false;
    }

    /// <inheritdoc />
    public string? GetSummary()
    {
        return GetDocumentNo();
    }

    /// <inheritdoc />
    public string? GetDocumentInfo()
    {
        return GetDocumentNo();
    }

    /// <inheritdoc />
    public string? CreatePDF()
    {
        return null;
    }

    /// <inheritdoc />
    public string? GetProcessMsg()
    {
        return m_processMsg;
    }

    /// <inheritdoc />
    public int GetDoc_User_ID()
    {
        return CreatedBy;
    }

    /// <inheritdoc />
    public int GetC_Currency_ID()
    {
        //	Java: MClient.get(getCtx()).getC_Currency_ID(); the ported MClient has no currency column, so the currency
        //	is read from the client info's accounting schema (the same source Java's method resolves to).
        return MClientInfo.Get(GetCtx(), GetAD_Client_ID()).GetC_Currency_ID();
    }

    /// <inheritdoc />
    public decimal? GetApprovalAmt()
    {
        return 0m;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // For reversals, do not change anything
        if (Reversal_ID != 0)
        {
            return true;
        }

        //	For Document Type
        if (C_DocType_ID == 0)
        {
            var cDocTypeId = MDocType.GetDocType(DOCBASETYPE_MaterialProduction, AD_Org_ID);
            if (cDocTypeId == 0)
            {
                cDocTypeId = MDocType.GetDocType(DOCBASETYPE_MaterialProduction);
            }

            if (cDocTypeId == 0)
            {
                throw new AdempiereException("@C_DocType_ID@ @NotFound@");
            }

            C_DocType_ID = cDocTypeId;
        }

        //	For Production Batch
        if (Is_ValueChanged(COLUMNNAME_M_ProductionBatch_ID))
        {
            if (Processed != "Y"
                && !IsReversal())
            {
                SetFromBatch(GetParent(true)!);
            }
        }

        //	For quantity
        if (Is_ValueChanged(COLUMNNAME_ProductionQty))
        {
            if (Processed != "Y"
                && IsCreated == "Y"
                && !IsReversal())
            {
                IsCreated = "N";
            }
        }

        //
        return true;
    }

    /// <summary>Set values from parent.</summary>
    /// <param name="batch">Batch.</param>
    private void SetFromBatch(X_M_ProductionBatch batch)
    {
        if (batch.PP_Product_BOM_ID != 0)
        {
            //	Java's generated setter for this getter-only column writes the same column.
            Set_ValueNoCheck(COLUMNNAME_PP_Product_BOM_ID, batch.PP_Product_BOM_ID);
        }

        M_ProductionBatch_ID = batch.M_ProductionBatch_ID;
        SetClientOrg(batch);
        M_Product_ID = batch.M_Product_ID;
        DatePromised = batch.MovementDate;
        MovementDate = batch.MovementDate;
        M_Locator_ID = batch.M_Locator_ID;
        ProductionQty = (batch.TargetQty ?? 0m) - (batch.QtyCompleted ?? 0m);
        //	Add Reference
        C_Activity_ID = batch.C_Activity_ID;
        C_Project_ID = batch.C_Project_ID;
        C_Campaign_ID = batch.C_Campaign_ID;
        User1_ID = batch.User1_ID;
        User2_ID = batch.User2_ID;
        //	Set Description
        if (Description is null)
        {
            Description = Msg.ParseTranslation(GetCtx(),
                "@Created@ @from@ @M_ProductionBatch_ID@ " + batch.DocumentNo);
        }

        Log.Info("M_Production_ID=" + M_Production_ID + " created");
    }

    /// <summary>Set Reversal.</summary>
    /// <param name="reversal">Reversal.</param>
    public void SetReversal(bool reversal)
    {
        m_reversal = reversal;
    }

    /// <summary>Is Reversal.</summary>
    /// <returns>Reversal.</returns>
    public bool IsReversal()
    {
        return m_reversal;
    }

    /// <summary>Check Material Policy.</summary>
    /// <param name="pLine">Production line.</param>
    /// <param name="movementType">Movement type (unused by the Java body as well).</param>
    public void CheckMaterialPolicy(X_M_ProductionLine pLine, string movementType)
    {
        var no = DeleteProductionLineMA(pLine.M_ProductionLine_ID, Get_TrxName());
        if (no > 0)
        {
            Log.Config("Delete old #" + no);
        }

        //	Incoming Trx
        var needSave = false;
        var product = MProduct.Get(GetCtx(), pLine.M_Product_ID)!;

        var mmPolicy = product.GetMMPolicy();
        var minGuaranteeDate = MovementDate;
        var locator = MLocator.Get(GetCtx(), pLine.M_Locator_ID)!;
        var storages = MStorage.GetWarehouse(GetCtx(), locator.M_Warehouse_ID, pLine.M_Product_ID,
            pLine.M_AttributeSetInstance_ID, minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == mmPolicy, true,
            pLine.M_Locator_ID, Get_TrxName());
        var qtyToDeliver = -(pLine.MovementQty ?? 0m);
        foreach (var storage in storages)
        {
            if ((storage.QtyOnHand ?? 0m) >= qtyToDeliver)
            {
                var ma = CreateProductionLineMA(pLine,
                    storage.M_AttributeSetInstance_ID,
                    qtyToDeliver);
                ma.SaveEx();
                qtyToDeliver = 0m;
            }
            else
            {
                var ma = CreateProductionLineMA(pLine,
                    storage.M_AttributeSetInstance_ID,
                    storage.QtyOnHand ?? 0m);
                ma.SaveEx();
                qtyToDeliver -= storage.QtyOnHand ?? 0m;
                Log.Fine(ma + ", QtyToDeliver=" + qtyToDeliver);
            }

            if (qtyToDeliver == 0m)
            {
                break;
            }
        }

        if (qtyToDeliver != 0m)
        {
            MAttributeSet.ValidateAttributeSetInstanceMandatory(product, X_M_ProductionLine.Table_ID, false,
                pLine.M_AttributeSetInstance_ID);
            //deliver using new asi
            var asi = MAttributeSetInstance.Create(GetCtx(), product, Get_TrxName());
            var ma = CreateProductionLineMA(pLine, asi.M_AttributeSetInstance_ID, qtyToDeliver);
            ma.SaveEx();
            Log.Fine("##: " + ma);
        }

        if (needSave)
        {
            pLine.SaveEx();
        }
    }

    /// <summary>Create Lines from batch.</summary>
    private void CreateLines()
    {
        //	If it already created then ignore
        if (IsCreated == "Y")
        {
            return;
        }

        _ = IsBOM(M_Product_ID);
        //	Recalculate

        Recalculate();
        // Check batch having production planned Qty.
        if (M_ProductionBatch_ID > 0)
        {
            var cntQty = 0m;
            var pBatch = GetM_ProductionBatch()!;
            foreach (var p in GetProductionArray(pBatch.M_ProductionBatch_ID))
            {
                if (p.M_Production_ID != M_Production_ID)
                {
                    cntQty += p.ProductionQty ?? 0m;
                }
            }

            var maxPlanQty = (pBatch.TargetQty ?? 0m) - cntQty;
            if ((ProductionQty ?? 0m) > maxPlanQty)
            {
                var format = DisplayType.GetNumberFormat(DisplayType.Quantity);
                throw new AdempiereException("@Total@ @ProductionQty@ > @TargetQty@ [@TargetQty@ = "
                                              + format.Format(pBatch.TargetQty ?? 0m)
                                              + " @Total@ @ProductionQty@ = " + format.Format(cntQty)
                                              + " @Max@ = " + format.Format(maxPlanQty));
            }
        }

        //	Delete before process
        DeleteLines();
        CreateLines(MustBeStocked == "Y");
        //	Set flag created
        IsCreated = "Y";
        SaveEx();
        //jobrian - update Production Batch
        var batch = GetParent();
        if (batch is not null)
        {
            batch.QtyOrdered = ProductionQty;
            batch.SaveEx();
        }
    }

    /// <summary>Create Lines.</summary>
    /// <param name="mustBeStocked">Must be stocked.</param>
    /// <returns>Error.</returns>
    public string CreateLines(bool mustBeStocked)
    {
        lineno = 100;
        var error = "";
        // product to be produced
        var finishedProduct = new MProduct(GetCtx(), M_Product_ID, Get_TrxName());

        var as_ = finishedProduct.GetAttributeSet();
        if (as_ is not null && as_.IsSerNo == "Y")
        {
            for (var i = 0; i < (int)(ProductionQty ?? 0m); i++)
            {
                if (i > 0)
                {
                    lineno += 10;
                }

                var line = NewProductionLine();
                line.Line = lineno;
                line.M_Product_ID = finishedProduct.GetID();
                line.M_Locator_ID = M_Locator_ID;
                line.MovementQty = 1m;
                line.PlannedQty = 1m;
                SetEndProduct(line);
                line.SaveEx();
            }
        }
        else
        {
            var line = NewProductionLine();
            line.Line = lineno;
            line.M_Product_ID = finishedProduct.M_Product_ID;
            line.M_Locator_ID = M_Locator_ID;
            line.MovementQty = ProductionQty;
            line.PlannedQty = ProductionQty;
            SetEndProduct(line);
            line.SaveEx();
        }

        //
        error = CreateBOM(mustBeStocked, finishedProduct, ProductionQty ?? 0m);
        //
        return error;
    }

    /// <summary>Get BOM Lines for Product BOM.</summary>
    /// <param name="productBomId">Product BOM.</param>
    /// <returns>BOM line ids.</returns>
    private List<int> GetProductBomLines(int productBomId)
    {
        return new Query(GetCtx(), X_PP_Product_BOMLine.Table_Name,
                X_PP_Product_BOMLine.COLUMNNAME_PP_Product_BOM_ID + "=?", Get_TrxName())
            .SetParameters(productBomId)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_PP_Product_BOMLine.COLUMNNAME_Line)
            .GetIDsAsList();
    }

    /// <summary>Get BOM with Default Logic (Product = BOM Product and BOM Value = Product Value).</summary>
    /// <param name="product">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Product BOM or <see langword="null"/>.</returns>
    private X_PP_Product_BOM? GetDefaultProductBom(MProduct product, string? trxName)
    {
        return new Query(product.GetCtx(), X_PP_Product_BOM.Table_Name, "M_Product_ID=? AND Value=?", trxName)
            .SetParameters(new object?[] { product.M_Product_ID, product.Value })
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .First<X_PP_Product_BOM>();
    }

    /// <summary>Create Lines from finished product.</summary>
    /// <param name="mustBeStocked">Must be stocked.</param>
    /// <param name="finishedProduct">Finished product.</param>
    /// <param name="requiredQty">Required quantity.</param>
    /// <returns>Error.</returns>
    private string CreateBOM(bool mustBeStocked, MProduct finishedProduct, decimal requiredQty)
    {
        var defaultLocator = 0;
        X_PP_Product_BOM? bom;
        if (PP_Product_BOM_ID != 0)
        {
            bom = new X_PP_Product_BOM(GetCtx(), PP_Product_BOM_ID, Get_TrxName());
        }
        else
        {
            bom = GetDefaultProductBom(finishedProduct, Get_TrxName());
        }

        foreach (var productBomLineId in GetProductBomLines(bom!.PP_Product_BOM_ID))
        {
            var bomLine = new X_PP_Product_BOMLine(GetCtx(), productBomLineId, Get_TrxName());
            var bomMovementQty = GetQty(bomLine, true) * requiredQty;
            var precision = MUOM.GetPrecision(GetCtx(), bomLine.C_UOM_ID);
            if (DecimalScale(bomMovementQty) > precision)
            {
                bomMovementQty = Math.Round(bomMovementQty, precision, MidpointRounding.AwayFromZero);
            }

            var bomproduct = new MProduct(GetCtx(), bomLine.M_Product_ID, Get_TrxName());
            if (bomproduct.IsBOM == "Y" && bomproduct.IsPhantom == "Y")
            {
                CreateBOM(mustBeStocked, bomproduct, bomMovementQty);
            }
            else
            {
                defaultLocator = bomproduct.M_Locator_ID;
                if (defaultLocator == 0)
                {
                    defaultLocator = M_Locator_ID;
                }

                if (bomproduct.IsStocked != "Y")
                {
                    var bomLineRecord = NewProductionLine();
                    bomLineRecord.Line = lineno;
                    bomLineRecord.M_Product_ID = bomproduct.M_Product_ID;
                    bomLineRecord.M_Locator_ID = defaultLocator;
                    bomLineRecord.QtyUsed = bomMovementQty;
                    bomLineRecord.PlannedQty = bomMovementQty;
                    bomLineRecord.MovementQty = -bomMovementQty;
                    SetEndProduct(bomLineRecord);
                    bomLineRecord.SaveEx(Get_TrxName());

                    lineno += 10;
                }
                else if (bomMovementQty == 0m)
                {
                    var bomLineRecord = NewProductionLine();
                    bomLineRecord.Line = lineno;
                    bomLineRecord.M_Product_ID = bomproduct.M_Product_ID;
                    bomLineRecord.M_Locator_ID = defaultLocator;
                    bomLineRecord.QtyUsed = bomMovementQty;
                    bomLineRecord.PlannedQty = bomMovementQty;
                    SetEndProduct(bomLineRecord);
                    bomLineRecord.SaveEx(Get_TrxName());

                    lineno += 10;
                }
                else
                {
                    var bomLineRecord = NewProductionLine();
                    bomLineRecord.Line = lineno;
                    bomLineRecord.M_Product_ID = bomproduct.M_Product_ID;
                    bomLineRecord.M_Locator_ID = defaultLocator;
                    bomLineRecord.PlannedQty = bomMovementQty;
                    bomLineRecord.QtyReserved = bomMovementQty;
                    bomLineRecord.MovementQty = -bomMovementQty;
                    SetEndProduct(bomLineRecord);
                    bomLineRecord.SaveEx(Get_TrxName());
                    lineno += 10;
                } // for available storages
            }
        }

        return "";
    }

    /// <summary>Recalculate quantity will be produced.</summary>
    /// <returns>Error (always an empty string, as in Java).</returns>
    /// <remarks>Gap: Java then builds and executes the eEvolution process 53062 (cost update) with
    /// <c>ProcessBuilder</c>/<c>ProcessInfo</c>; neither that DSL nor the process is ported, so only the guards of the
    /// Java method are kept and the execution is replaced by a warning.</remarks>
    private string Recalculate()
    {
        var product = MProduct.Get(GetCtx(), M_Product_ID)!;
        //	Java: MClient.get(getCtx()).getAcctSchema(); the ported MClient has no accounting schema accessor.
        var as_ = MClientInfo.Get(GetCtx(), GetAD_Client_ID()).GetMAcctSchema1();
        if (as_ is null)
        {
            return "";
        }

        var ct = MCostType.Get(GetCtx(), as_.M_CostType_ID);
        var costingLevel = product.GetCostingLevel(as_);
        if (ct is null || !MCostType.COSTINGMETHOD_StandardCosting.Equals(ct.CostingMethod))
        {
            return "";
        }

        var adOrgId = MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel) ? AD_Org_ID : 0;
        var mWarehouseId = MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel)
            ? MLocator.Get(GetCtx(), M_Locator_ID)!.M_Warehouse_ID
            : 0;
        // GAP: ProcessBuilder.create(...).process(53062)...execute(get_TrxName()) is not ported.
        Log.Warning("Cost update process 53062 is not ported - AD_Org_ID=" + adOrgId
                    + ", M_Warehouse_ID=" + mWarehouseId);
        return "";
    }

    /// <summary>Quantity of a BOM line.</summary>
    /// <param name="bLine">BOM line.</param>
    /// <param name="includeScrapQty">Include scrap quantity.</param>
    /// <returns>Quantity.</returns>
    public decimal GetQty(X_PP_Product_BOMLine bLine, bool includeScrapQty)
    {
        var precision = MUOM.GetPrecision(GetCtx(), bLine.C_UOM_ID);
        decimal qty;
        if (bLine.IsQtyPercentage == "Y")
        {
            precision += 2;
            qty = Math.Round((bLine.QtyBatch ?? 0m) / 100m, precision, MidpointRounding.AwayFromZero);
        }
        else
        {
            qty = bLine.QtyBOM ?? 0m;
        }

        //
        if (includeScrapQty)
        {
            var scrapDec = RoundUp((bLine.Scrap ?? 0m) / 100m, 12);
            qty = Math.Round(qty / (1m - scrapDec), precision, MidpointRounding.AwayFromZero);
        }

        return qty;
    }

    // ---------------------------------------------------------------- generated record surrogates

    /// <summary>Loads the parent batch by its id.</summary>
    /// <returns>The batch or <see langword="null"/> when no batch is set.</returns>
    /// <remarks>Java navigation getter <c>getM_ProductionBatch()</c>.</remarks>
    private X_M_ProductionBatch? GetM_ProductionBatch()
        => M_ProductionBatch_ID == 0
            ? null
            : new X_M_ProductionBatch(GetCtx(), M_ProductionBatch_ID, Get_TrxName());

    /// <summary>Returns the production orders of a batch.</summary>
    /// <param name="mProductionBatchId">Batch.</param>
    /// <returns>The production orders.</returns>
    /// <remarks>Java <c>MProductionBatch.getProductionArray(boolean)</c>.</remarks>
    private X_M_Production[] GetProductionArray(int mProductionBatchId)
    {
        return [.. new Query(GetCtx(), X_M_Production.Table_Name, "M_ProductionBatch_ID = ?", Get_TrxName())
            .SetParameters(mProductionBatchId)
            .SetOrderBy(X_M_Production.COLUMNNAME_M_Production_ID)
            .List<X_M_Production>()];
    }

    /// <summary>Returns the movements of a batch.</summary>
    /// <param name="mProductionBatchId">Batch.</param>
    /// <returns>The movements.</returns>
    /// <remarks>Java <c>MProductionBatch.getMovements(boolean)</c>.</remarks>
    private X_M_Movement[] GetMovements(int mProductionBatchId)
    {
        return [.. new Query(GetCtx(), X_M_Movement.Table_Name, "M_ProductionBatch_ID=?", Get_TrxName())
            .SetParameters(mProductionBatchId)
            .SetOrderBy(X_M_Movement.COLUMNNAME_M_Movement_ID)
            .List<X_M_Movement>()];
    }

    /// <summary>Returns the batch line of a product.</summary>
    /// <param name="mProductionBatchId">Batch.</param>
    /// <param name="mProductId">Product.</param>
    /// <returns>The batch line or <see langword="null"/>.</returns>
    /// <remarks>Java <c>MProductionBatchLine.getbyProduct(...)</c>.</remarks>
    private X_M_ProductionBatchLine? GetProductionBatchLine(int mProductionBatchId, int mProductId)
    {
        const string whereClause = "M_ProductionBatch_ID=? and M_Product_ID =?";
        return new Query(GetCtx(), X_M_ProductionBatchLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(mProductionBatchId, mProductId)
            .First<X_M_ProductionBatchLine>();
    }

    /// <summary>Returns the material allocations of a production line.</summary>
    /// <param name="mProductionLineId">Production line.</param>
    /// <returns>The allocation rows.</returns>
    /// <remarks>Java <c>MProductionLineMA.get(ctx, M_ProductionLine_ID, trxName)</c>.</remarks>
    private X_M_ProductionLineMA[] GetProductionLineMA(int mProductionLineId)
    {
        return [.. new Query(GetCtx(), X_M_ProductionLineMA.Table_Name, "M_ProductionLine_ID=?", Get_TrxName())
            .SetParameters(mProductionLineId)
            .List<X_M_ProductionLineMA>()];
    }

    /// <summary>Deletes the material allocations of a production line.</summary>
    /// <param name="mProductionLineId">Production line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Number of rows deleted or -1 for error.</returns>
    /// <remarks>Java <c>MProductionLine.deleteMA()</c>.</remarks>
    private static int DeleteProductionLineMA(int mProductionLineId, string? trxName)
    {
        const string sql = "DELETE FROM M_ProductionLineMA WHERE M_ProductionLine_ID = ?";
        return DB.ExecuteUpdateEx(sql, new object?[] { mProductionLineId }, trxName);
    }

    /// <summary>Creates a material allocation for a production line.</summary>
    /// <param name="parentLine">Production line.</param>
    /// <param name="asi">Attribute set instance.</param>
    /// <param name="qty">Quantity.</param>
    /// <returns>The allocation row (not yet saved).</returns>
    /// <remarks>Java <c>new MProductionLineMA(parent, asi, qty)</c>; the generated record writes its getter-only
    /// columns through <c>Set_ValueOfColumn</c>.</remarks>
    private X_M_ProductionLineMA CreateProductionLineMA(X_M_ProductionLine parentLine, int asi, decimal qty)
    {
        var ma = new X_M_ProductionLineMA(GetCtx(), 0, Get_TrxName());
        ma.Set_ValueOfColumn(X_M_ProductionLineMA.COLUMNNAME_M_AttributeSetInstance_ID, asi);
        ma.Set_ValueOfColumn(X_M_ProductionLineMA.COLUMNNAME_M_ProductionLine_ID, parentLine.GetID());
        ma.MovementQty = qty;
        ma.Set_ValueOfColumn(X_M_ProductionLineMA.COLUMNNAME_AD_Org_ID, parentLine.AD_Org_ID);
        return ma;
    }

    /// <summary>Creates an empty production line of this header.</summary>
    /// <returns>The new line.</returns>
    /// <remarks>Java <c>new MProductionLine(this)</c>: parent constructor sets the header and client/org. The
    /// generated <c>M_Production_ID</c> column is getter-only, so it is written through
    /// <c>Set_ValueOfColumn</c>.</remarks>
    private X_M_ProductionLine NewProductionLine()
    {
        var line = new X_M_ProductionLine(GetCtx(), 0, Get_TrxName());
        line.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
        line.Set_ValueOfColumn(X_M_ProductionLine.COLUMNNAME_M_Production_ID, M_Production_ID);
        return line;
    }

    /// <summary>Sets the end-product flag of a line like the absent <c>MProductionLine.beforeSave</c> does.</summary>
    /// <param name="line">Production line.</param>
    /// <remarks>Java: <c>getParent().getM_Product_ID() == getM_Product_ID() &amp;&amp;
    /// getParent().getProductionQty().signum() == getMovementQty().signum()</c>. The flag has to be materialized here
    /// because the generated line has no persistence hook.</remarks>
    private void SetEndProduct(X_M_ProductionLine line)
    {
        var parentQty = ProductionQty ?? 0m;
        var lineQty = line.MovementQty ?? 0m;
        var isEnd = line.M_Product_ID == M_Product_ID && Math.Sign(parentQty) == Math.Sign(lineQty);
        line.IsEndProduct = isEnd ? "Y" : "N";
    }

    /// <summary>Returns the scale (digits after the decimal point) of a <see cref="decimal"/>.</summary>
    /// <param name="value">Value.</param>
    /// <returns>Scale.</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>Rounds away from zero to the given scale (Java <c>RoundingMode.UP</c>).</summary>
    /// <param name="value">Value.</param>
    /// <param name="scale">Digits after the decimal point.</param>
    /// <returns>The rounded value.</returns>
    private static decimal RoundUp(decimal value, int scale)
    {
        var factor = (decimal)Math.Pow(10, scale);
        return value >= 0m
            ? Math.Ceiling(value * factor) / factor
            : Math.Floor(value * factor) / factor;
    }

    /// <summary>Java's <c>Env.getContextAsDate(ctx, context)</c>: the context value parsed as a date, or today when the
    /// value is empty.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, never <see langword="null"/>.</returns>
    private static DateTime GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        var text = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(text))
        {
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : DateTime.Now;
    }

    // ---------------------------------------------------------------- DocAction contract

    /// <summary>Sets the document status (DocAction contract).</summary>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (DocAction contract).</summary>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <summary>Returns the document action (DocAction contract).</summary>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract; Java <c>get_TrxName</c>).</summary>
    public string? GetTrxName() => Get_TrxName();

    /// <summary>Java <c>reverseIt(boolean)</c>; the <see cref="DocumentReversalEnabled"/> contract returns
    /// <see cref="PO"/> because the reversal models are unrelated classes.</summary>
    PO? DocumentReversalEnabled.ReverseIt(bool isAccrual) => ReverseIt(isAccrual);

    /// <summary>Returns the reversal document id (DocumentReversalEnabled contract).</summary>
    public int GetReversal_ID() => Reversal_ID;

    /// <summary>Sets the reversal document id (DocumentReversalEnabled contract).</summary>
    public void SetReversal_ID(int reversalId) => Reversal_ID = reversalId;
}
