using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

// The generated X_M_ProductionBatch exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Production Batch Model.
/// Port of <c>org.compiere.model.MProductionBatch</c> (591 Java lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para>Java → C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>BigDecimal.signum()</c> → <see cref="Math.Sign(decimal)"/>.</description></item>
/// <item><description><b>Generated constants</b>: the Java generated <c>X_M_ProductionBatch</c>/<c>X_M_Production</c>
/// <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> constants are not emitted by the C# generator (same gap the ported
/// <see cref="MProduction"/> documents), so <see cref="DocActionInterface.ACTION_*"/>/
/// <see cref="DocActionInterface.STATUS_*"/> are used. <c>MDocType.DOCBASETYPE_ManufacturingOrder</c> is not declared by
/// the ported <see cref="MDocType"/>; it is redeclared privately with the Java value (<c>"MOP"</c>), exactly as
/// <see cref="MProduction"/> does. <c>serialVersionUID</c> is omitted.</description></item>
/// <item><description><b>Absent model classes</b>: <c>MProductionLine</c> and <c>MProductionBatchLine</c> are not ported.
/// The <c>MProductionLine</c> query of <see cref="ReserveStock"/> and the batch-line list of
/// <see cref="GetProductionBatchLines"/> therefore use the generated <see cref="X_M_ProductionLine"/>/
/// <see cref="X_M_ProductionBatchLine"/> rows (as <see cref="MProduction"/> already does), the product of a line is
/// loaded through <c>MProduct.Get</c> instead of <c>pLine.getProduct()</c>, the missing
/// <c>getM_Locator()</c> navigation is replaced by <c>MLocator.Get(ctx, line.M_Locator_ID)</c>, and the
/// <c>isEndProduct()</c> PO-level accessor by <c>IsEndProduct == "Y"</c>.</description></item>
/// <item><description><b>PO accessors</b>: Java's <c>setProcessed(boolean)</c>/<c>setProcessing(boolean)</c> are the
/// generated PO value setters; the port's generated <c>Processed</c>/<c>Processing</c> columns are <see cref="string"/>?
/// properties, so they are written as <c>Processed = "Y"</c>/<c>Processing = "N"</c>.
/// <c>isProcessed()</c>/<c>isCreated()</c>/<c>isAutoProduction()</c>/<c>isStocked()</c> become
/// <c>== "Y"</c> comparisons on the generated flag columns. Java's <c>get_ID()</c> is <c>GetID()</c> and
/// <c>set_TrxName(PO[], trxName)</c> (a static helper of the Java <c>PO</c>) is reproduced by
/// <see cref="Set_TrxName"/>.</description></item>
/// <item><description><b>MClient</b>: <c>MClient.get(getCtx()).getC_Currency_ID()</c> has no counterpart on the ported
/// <see cref="MClient"/>; as in <see cref="MProduction.GetC_Currency_ID"/>, the currency is read from the client info's
/// accounting schema, which is the same source Java's accessor resolves to.</description></item>
/// <item><description><b>DocAction contract</b>: the Java class inherits <c>setDocStatus</c>/<c>getDocStatus</c>/
/// <c>setDocAction</c>/<c>getDocAction</c>/<c>getDocumentNo</c>/<c>get_Table_ID</c>/<c>get_Logger</c>/<c>get_TrxName</c>
/// from <c>PO</c>/<c>X_M_ProductionBatch</c>; the ported <see cref="DocActionInterface"/> declares them as
/// <c>Get*</c> methods, so the adapters at the end of the class forward to the generated properties (the same adaptation
/// <see cref="MProduction"/> performs). <c>createPDF()</c> returns a <c>java.io.File</c> in Java; the ported contract
/// returns the PDF path (<see langword="null"/> here, as in Java).</description></item>
/// <item><description><b>Null/BigDecimal handling</b>: Java <c>compareTo</c>/<c>signum</c> on a mandatory column becomes a
/// comparison against <c>(value ?? 0m)</c>, so no <c>.Value</c> is taken on a nullable value type. Java's
/// <c>getMovementDate().before(now)</c> becomes a lifted <c>&lt;</c> comparison (the Java code would throw an NPE on a
/// null date; the port treats null as "not in the past", which only skips the same period test).</description></item>
/// <item><description><b>Unused Java member</b>: <c>reserveStock</c>'s first parameter <c>fProduct</c> is never read in the
/// Java body either; it is kept for signature parity (declared nullable because the generated
/// <c>getM_Product()</c> navigation it stands in for returns null when <c>M_Product_ID</c> is 0).</description></item>
/// </list>
/// </remarks>
public class MProductionBatch : X_M_ProductionBatch, DocActionInterface
{
    /// <summary>Document base type of a manufacturing order (Java <c>MDocType.DOCBASETYPE_ManufacturingOrder</c>).</summary>
    private const string DOCBASETYPE_ManufacturingOrder = "MOP";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProductionBatch));

    /// <summary>Lines (Java <c>m_productions</c>).</summary>
    private MProduction[]? m_productions;

    /// <summary>Movements (Java <c>m_moves</c>).</summary>
    private MMovement[]? m_moves;

    /// <summary>Process Message (Java <c>m_processMsg</c>).</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag (Java <c>m_justPrepared</c>).</summary>
    private bool m_justPrepared;

    /// <summary>Batch lines (Java <c>productionBatchLines</c>; the absent <c>MProductionBatchLine</c> is the generated
    /// row).</summary>
    private X_M_ProductionBatchLine[]? productionBatchLines;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductionBatchId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductionBatch(IDictionary<string, object?> ctx, int mProductionBatchId, string? trxName)
        : base(ctx, mProductionBatchId, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductionBatch(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Whether there is an open order.</summary>
    /// <returns>Always <see langword="false"/> (the Java body only contains a comment).</returns>
    public bool HasOpenOrder()
    {
        //	Query.
        return false;
    }

    /// <summary>Get Production like a Array.</summary>
    /// <param name="requery">Re-query flag.</param>
    /// <returns>The production orders of this batch.</returns>
    public MProduction[] GetProductionArray(bool requery)
    {
        if (m_productions is not null && !requery)
        {
            Set_TrxName(m_productions, Get_TrxName());
            return m_productions;
        }

        MProduction[] array =
        [
            .. new Query(GetCtx(), I_M_Production.Table_Name, "M_ProductionBatch_ID = ?", Get_TrxName())
                .SetParameters(M_ProductionBatch_ID)
                .SetOrderBy(MProduction.COLUMNNAME_M_Production_ID)
                .List<MProduction>()
        ];
        //
        m_productions = array;
        return array;
    } //	getHeaders

    /// <summary>Get Movements.</summary>
    /// <param name="requery">Re-query flag.</param>
    /// <returns>The movements of this batch.</returns>
    public MMovement[] GetMovements(bool requery)
    {
        if (m_moves is not null && !requery)
        {
            Set_TrxName(m_moves, Get_TrxName());
            return m_moves;
        }

        MMovement[] array =
        [
            .. new Query(GetCtx(), I_M_Movement.Table_Name, "M_ProductionBatch_ID=?", Get_TrxName())
                .SetParameters(M_ProductionBatch_ID)
                .SetOrderBy(MMovement.COLUMNNAME_M_Movement_ID)
                .List<MMovement>()
        ];
        //
        m_moves = array;
        return array;
    } //	getHeaders

    /// <summary>Get Open orders.</summary>
    /// <returns>The first unprocessed production order, or <see langword="null"/>.</returns>
    public MProduction? GetOpenOrder()
    {
        var productions = GetProductionArray(true);
        foreach (var production in productions)
        {
            if (production.Processed != "Y")
            {
                return production;
            }
        }

        return null;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        return base.BeforeSave(newRecord);
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (Is_ValueChanged(COLUMNNAME_QtyReserved))
        {
            //setReservationOnBatchLine(this.getQtyReserved());
        }

        return base.AfterSave(newRecord, success);
    }

    /// <inheritdoc />
    public bool ProcessIt(string action)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(action, GetDocAction());
    }

    /// <inheritdoc />
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        Processing = "N";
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
    public bool ReverseCorrectIt()
    {
        return false;
    }

    /// <inheritdoc />
    public bool ReverseAccrualIt()
    {
        return false;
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
    public string? PrepareIt()
    {
        Log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        // Std Period open? // homebeaver: check only if MovementDate is in the past
        // @see https://github.com/adempiere/adempiere/issues/1782
        if (MovementDate < DateTime.Now)
        {
            MPeriod.TestPeriodOpen(GetCtx(), MovementDate, DOCBASETYPE_ManufacturingOrder, AD_Org_ID);
        }

        if ((TargetQty ?? 0m) == 0m)
        {
            m_processMsg = "@TargetQty@ = 0";
            return DocActionInterface.STATUS_Invalid;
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

        //	Create Production
        m_processMsg = CreateAutomaticProduction();
        //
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

        //
        Processed = "Y"; // Java: setProcessed(true)
        DocAction = DocActionInterface.ACTION_Close;
        DocStatus = DocActionInterface.STATUS_Completed;
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Create Production.</summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    public string? CreateAutomaticProduction()
    {
        //	Validate if is allow create automatic production
        if (IsAutoProduction != "Y")
        {
            return null;
        }

        // Production Order Processes
        var headers = GetProductionArray(true);
        MProduction header;
        if (headers.Length == 0)
        {
            header = new MProduction(this);
            header.DocAction = DocActionInterface.ACTION_Prepare;
            header.SaveEx();
            header.ProcessIt(DocActionInterface.ACTION_Prepare);
        }
        else if (headers.Length == 1)
        {
            header = headers[0];
            if ((TargetQty ?? 0m) == (header.ProductionQty ?? 0m))
            {
                if (header.IsCreated != "Y")
                {
                    header.DocAction = DocActionInterface.ACTION_Prepare;
                    header.ProcessIt(DocActionInterface.ACTION_Prepare);
                }
            }
            else
            {
                //
                header.ProductionQty = TargetQty;
                header.DocAction = DocActionInterface.ACTION_Prepare;
                header.ProcessIt(DocActionInterface.ACTION_Prepare);
            }
        }
        else
        {
            return "ProductionBatchNotOne";
        }

        //
        header.SaveEx(Get_TrxName());
        //	Return Error
        return null;
    }

    /// <summary>Create Production Header from it.</summary>
    /// <returns>The new production order, or <see langword="null"/>.</returns>
    public MProduction? CreateComplementProduction()
    {
        //	Validate if is allow create automatic production
        if (IsAutoProduction != "Y")
        {
            return null;
        }

        var productions = GetProductionArray(true);
        var qtyOrder = TargetQty ?? 0m;
        var qtyCompleted = 0m;
        var orderCount = 1;
        MProduction? newProdOrder = null;

        foreach (var production in productions)
        {
            qtyOrder = qtyOrder - (production.ProductionQty ?? 0m);
            qtyCompleted = qtyCompleted + (production.ProductionQty ?? 0m);
            orderCount++;
        }

        QtyOrdered = qtyOrder;
        QtyCompleted = qtyCompleted;
        if (qtyOrder > 0m)
        {
            CountOrder = orderCount;
            newProdOrder = new MProduction(this);
            newProdOrder.DocStatus = DocActionInterface.STATUS_Drafted;
            newProdOrder.SaveEx();
            newProdOrder.ProcessIt(DocActionInterface.ACTION_Prepare);
        }

        //
        return newProdOrder;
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

        // Stock Reserve or Release
        if ((QtyReserved ?? 0m) != 0m)
        {
            FreeStock();
            //orderedStock(getM_Product(), getQtyReserved().negate());
            QtyReserved = 0m;
        }

        Processed = "Y"; // Java: setProcessed(true)
        DocAction = DocActionInterface.ACTION_None;

        // After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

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

        var errorMessage = new StringBuilder();
        foreach (var production in GetProductionArray(true))
        {
            //	Java stream filter: not Reversed and not Voided
            if (production.DocStatus != DocActionInterface.STATUS_Reversed
                && production.DocStatus != DocActionInterface.STATUS_Voided)
            {
                errorMessage.Append(Env.NL).Append(production.GetDocumentInfo());
            }
        }

        //	Verify validation
        if (errorMessage.Length > 0)
        {
            m_processMsg = "@SQLErrorReferenced@: " + errorMessage;
            return false;
        }

        var pBatch = new MProductionBatch(GetCtx(), GetID(), Get_TrxName());

        if (pBatch.QtyReserved is { } qtyReserved && qtyReserved > 0m)
        {
            if (!ReserveStock(MProduct.Get(GetCtx(), M_Product_ID), -qtyReserved, 0))
            {
                m_processMsg = "Issue while releasing reserved stock";
                return false;
            }

            QtyReserved = 0m;

            // After Void
            m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
            if (m_processMsg is not null)
            {
                return false;
            }
        }

        Processed = "Y"; // Java: setProcessed(true)
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }

    /// <summary>(un)Reserving stock of components.</summary>
    /// <param name="fProduct">Product (unused by the Java body as well).</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="mProductionId">Production order restriction (Java parameter <c>M_Production_ID</c>, which shadows the
    /// column of the same name).</param>
    /// <returns>Whether the reservation succeeded.</returns>
    private bool ReserveStock(MProduct? fProduct, decimal qty, int mProductionId)
    {
        var whereClause = "EXISTS(SELECT 1 FROM M_Production "
                          + "WHERE M_Production_ID = M_ProductionLine.M_Production_ID "
                          + "AND M_ProductionBatch_ID =?)";
        if (mProductionId != 0)
        {
            whereClause = whereClause + " AND M_Production_ID = " + mProductionId;
        }

        var list = new Query(GetCtx(), X_M_ProductionLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(M_ProductionBatch_ID)
            .List<X_M_ProductionLine>();
        foreach (var pLine in list)
        {
            //	Check/set WH/Org
            //	Binding
            if (pLine.IsEndProduct == "Y")
            {
                continue;
            }

            var target = pLine.MovementQty ?? 0m;
            var difference = (Math.Sign(qty) == -1
                              && GetDocAction() == DocActionInterface.ACTION_Close)
                             || GetDocAction() == DocActionInterface.ACTION_Void
                ? target
                : -target;
            if (difference == 0m)
            {
                continue;
            }

            //	Check Product - Stocked and Item
            var product = MProduct.Get(GetCtx(), pLine.M_Product_ID);
            if (product is not null)
            {
                if (product.IsStocked == "Y")
                {
                    var reserved = difference;
                    var mLocatorId = 0;
                    //	The absent MProductionLine.getM_Locator() navigation is the generated M_Locator_ID column.
                    var lineLocator = MLocator.Get(GetCtx(), pLine.M_Locator_ID)!;
                    //	Get Locator to reserve
                    if (pLine.M_AttributeSetInstance_ID != 0) //	Get existing Location
                    {
                        mLocatorId = MStorage.GetM_Locator_ID(lineLocator.M_Warehouse_ID,
                            pLine.M_Product_ID, pLine.M_AttributeSetInstance_ID,
                            pLine.MovementQty, Get_TrxName());
                    }

                    //	Get default Location
                    if (mLocatorId == 0)
                    {
                        // try to take default locator for product first
                        // if it is from the selected warehouse
                        var wh = MWarehouse.Get(GetCtx(), lineLocator.M_Warehouse_ID)!;
                        mLocatorId = product.M_Locator_ID;
                        if (mLocatorId != 0)
                        {
                            var locator = new MLocator(GetCtx(), product.M_Locator_ID, Get_TrxName());
                            //product has default locator defined but is not from the order warehouse
                            if (locator.M_Warehouse_ID != wh.GetID())
                            {
                                mLocatorId = wh.GetDefaultLocator().M_Locator_ID;
                            }
                        }
                        else
                        {
                            mLocatorId = wh.GetDefaultLocator().M_Locator_ID;
                        }
                    }

                    //	Update Storage
                    if (!MStorage.Add(GetCtx(), lineLocator.M_Warehouse_ID, mLocatorId,
                            pLine.M_Product_ID,
                            0, pLine.M_AttributeSetInstance_ID,
                            0m, reserved, 0m, Get_TrxName()))
                    {
                        return false;
                    }
                } //	stockec

                //	update line
                if (!pLine.Save(Get_TrxName()))
                {
                    return false;
                }
                //
            } //	product
        } //	reserve inventory

        return true;
    }

    /// <summary>Get Batch Line.</summary>
    /// <param name="requery">Re-query flag.</param>
    /// <returns>The batch lines (the absent <c>MProductionBatchLine</c> is the generated row).</returns>
    public X_M_ProductionBatchLine[] GetProductionBatchLines(bool requery)
    {
        if (productionBatchLines is not null && !requery)
        {
            Set_TrxName(productionBatchLines, Get_TrxName());
            return productionBatchLines;
        }

        //
        X_M_ProductionBatchLine[] array =
        [
            .. new Query(GetCtx(), X_M_ProductionBatchLine.Table_Name, "M_ProductionBatch_ID=?", Get_TrxName())
                .SetParameters(GetID())
                .List<X_M_ProductionBatchLine>()
        ];
        productionBatchLines = array;
        return array;
    } //	getLines} // getProductionBatchLines

    /// <summary>Free Stock.</summary>
    private void FreeStock()
    {
        const int reservationAttributeSetInstanceId = 0;
        var reservationQty = 0m;
        var locator = MLocator.Get(GetCtx(), M_Locator_ID)!;
        foreach (var pBatchLine in GetProductionBatchLines(true))
        {
            if ((pBatchLine.QtyReserved ?? 0m) == 0m)
            {
                continue;
            }

            if (pBatchLine.IsEndProduct == "Y")
            {
                continue;
            }

            reservationQty = -(pBatchLine.QtyReserved ?? 0m);
            if (!MStorage.Add(GetCtx(), locator.M_Warehouse_ID,
                    M_Locator_ID, pBatchLine.M_Product_ID, 0, reservationAttributeSetInstanceId,
                    0m, reservationQty, 0m, Get_TrxName()))
            {
                return;
            }
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        var sb = new StringBuilder("MProductionBatch[");
        sb.Append(GetID())
            .Append("-").Append(docType.Name)
            .Append(" ").Append(DocumentNo)
            .Append("]");
        return sb.ToString();
    }

    // ---------------------------------------------------------------- generated-record surrogates

    /// <summary>Reproduction of Java's <c>PO.set_TrxName(PO[], String)</c> helper (not part of the ported PO).</summary>
    /// <param name="lines">Persistent objects.</param>
    /// <param name="trxName">Transaction.</param>
    private static void Set_TrxName(IEnumerable<PO> lines, string? trxName)
    {
        foreach (var line in lines)
        {
            line.Set_TrxName(trxName);
        }
    }

    // ---------------------------------------------------------------- DocAction contract

    /// <summary>Sets the document status (DocAction contract).</summary>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    public string? GetDocStatus() => DocStatus;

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
}
