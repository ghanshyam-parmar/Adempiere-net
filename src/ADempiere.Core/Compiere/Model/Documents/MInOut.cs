using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Util;
using DocActionInterface = Compiere.Process.DocAction;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using System.Globalization;
using Adempiere.Exceptions;

namespace Compiere.Model.Documents;

/// <summary>
/// Shipment/Receipt model.
/// Line-for-line port of <c>org.compiere.model.MInOut</c> (2,360 Java lines; this file plus
/// <c>MInOut.PartB.cs</c>).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>Properties</c> → <c>IDictionary&lt;string, object?&gt;</c>;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>set_ValueNoCheck</c> on another instance → the public <c>PO.Set_ValueOfColumn</c>;
/// <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c>; <c>System.currentTimeMillis()</c> → <see cref="DateTime.Now"/>.</para>
/// <para>The Java class implements <c>org.compiere.process.DocAction</c> and
/// <c>org.compiere.process.DocumentReversalEnabled</c>; both contracts exist in this port, so they are implemented.
/// The alias <c>DocActionInterface</c> is used because the generated <c>X_M_InOut</c> property <c>DocAction</c> shadows
/// the type name inside the class.</para>
/// <para>Classes referenced by the Java source that do not exist in this port are replaced by generic dictionary
/// loads (generated <c>X_*</c> persistent classes plus <c>Query</c>/<c>DB</c> on the same tables):</para>
/// <list type="bullet">
/// <item><c>MOrder</c>/<c>MOrderLine</c> → <see cref="X_C_Order"/>/<see cref="X_C_OrderLine"/>. Consequently
/// <c>createFrom(MOrder,...)</c> becomes <c>CreateFrom(X_C_Order,...)</c> and the order constructor takes
/// <see cref="X_C_Order"/>. <c>MOrder.isReturnOrder()</c> is reproduced from <c>C_DocTypeTarget_ID</c>'s
/// <c>DocSubTypeSO</c>; <c>MOrder.updateIsDelivered()</c> is not ported and its call sites are omitted.</item>
/// <item><c>MInvoice</c>/<c>MInvoiceLine</c> → <see cref="X_C_Invoice"/>/<see cref="X_C_InvoiceLine"/> (the invoice
/// constructor takes <see cref="X_C_Invoice"/>).</item>
/// <item><c>MRMA</c>/<c>MRMALine</c> → <see cref="X_M_RMA"/>/<see cref="X_M_RMALine"/>.</item>
/// <item><c>MBPartner</c> → <see cref="X_C_BPartner"/>; the credit-status logic of <c>MBPartner.getSOCreditStatus</c>
/// is reproduced from <c>SOCreditStatus</c>, <c>SO_CreditLimit</c>, <c>TotalOpenBalance</c> and
/// <c>MBPGroup.GetCreditWatchRatio()</c>. <c>MBPartner.setBPartner</c> (address/contact defaults) is not ported:
/// callers only copy <c>C_BPartner_ID</c>.</item>
/// <item><c>MInOutConfirm</c> → <see cref="X_M_InOutConfirm"/>: reading confirmations and their processed/type flags
/// is ported; <c>MInOutConfirm.create</c>, <c>MInOutConfirm.processIt</c> and the confirm-type name helper from the
/// Java class are replaced by <c>MRefList.getListName(..., 320, ...)</c>. Therefore <c>createConfirmation()</c> and
/// <c>voidConfirmations()</c> are omitted (see the <c>GAP</c> notes at their Java call sites).</item>
/// <item><c>MTransaction</c> → an <see cref="X_M_Transaction"/> record built through the public column API; the
/// Java class's <c>afterSave</c> cost-detail creation (<c>CostEngineFactory</c>) is not ported.</item>
/// <item><c>MMatchInv</c>/<c>MMatchPO</c> are ported, but the invoice-receipt and PO matching blocks of
/// <c>completeIt()</c> and the body of <c>reverseMatching()</c> are not wired (documented gaps).</item>
/// <item><c>DocumentEngine</c> (the posting engine) is not ported. <c>processIt()</c> re-implements only its action
/// dispatch and status-transition validation (see <see cref="ProcessIt"/>); role access, record locking, posting and
/// accounting are absent.</item>
/// <item><c>ModelValidationEngine</c> is ported, so every <c>fireDocValidate(...)</c> precondition is a real call and
/// can veto the step; the member keeps the Java name <c>processMsg</c>.</item>
/// <item><c>DB.getDocumentNo</c> is not ported: <c>setDefiniteDocumentNo()</c> overwrites the movement date but logs a
/// warning instead of renumbering the document.</item>
/// <item><c>ReportEngine</c> is not ported: <see cref="CreatePDF"/> returns <see langword="null"/> (the Java
/// null/failure path) and the <c>createPDF(File)</c> overload is omitted.</item>
/// <item><c>Env.getContextAsDate</c> is not ported: the reversal date context is parsed locally.</item>
/// </list>
/// <para>Generated-column deviations: <c>X_M_InOut</c> exposes <c>C_DocType_ID</c>, <c>C_Order_ID</c>,
/// <c>C_Invoice_ID</c>, <c>DocumentNo</c>, <c>MovementType</c>, <c>M_Warehouse_ID</c>, <c>DateOrdered</c> and
/// <c>AD_Org_ID</c> as getter-only properties, so the Java generated setters are provided here as the
/// <c>SetC_DocType_ID(int)</c>, <c>SetC_Order_ID</c>, <c>SetC_Invoice_ID</c>, <c>SetDocumentNo</c>,
/// <c>SetMovementType</c>, <c>SetM_Warehouse_ID</c>, <c>SetDateOrdered</c> and <c>SetAD_Org_ID</c> methods, which write
/// the same columns through <c>Set_ValueOfColumn</c>. The Java <c>setProcessed(boolean)</c> override is exposed as
/// <see cref="SetProcessed"/> for the same reason (the generated <c>Processed</c> property setter cannot be
/// overridden). Flag columns are "Y"/"N" strings as elsewhere in this port.</para>
/// <para>Omitted Java members: <c>getBPartner()</c>, <c>setBPartner(MBPartner)</c>, <c>createConfirmation()</c>,
/// <c>voidConfirmations()</c>, <c>createPDF(File)</c>, <c>addDocsPostProcess(PO)</c> (its Java callers are the
/// omitted matching blocks; the field and <see cref="GetDocsPostProcess"/> are kept because <c>reverseIt</c> moves
/// them).</para>
/// </remarks>
public partial class MInOut : X_M_InOut, DocActionInterface, DocumentReversalEnabled
{
    /// <summary>Movement type: customer shipment ("C-").</summary>
    public const string MOVEMENTTYPE_CustomerShipment = "C-";

    /// <summary>Movement type: customer return ("C+").</summary>
    public const string MOVEMENTTYPE_CustomerReturns = "C+";

    /// <summary>Movement type: vendor receipt ("V+").</summary>
    public const string MOVEMENTTYPE_VendorReceipts = "V+";

    /// <summary>Movement type: vendor return ("V-").</summary>
    public const string MOVEMENTTYPE_VendorReturns = "V-";

    /// <summary>Delivery rule: availability ("A").</summary>
    public const string DELIVERYRULE_Availability = "A";

    /// <summary>Delivery rule: complete line ("L").</summary>
    public const string DELIVERYRULE_CompleteLine = "L";

    /// <summary>Delivery via rule: pickup ("P").</summary>
    public const string DELIVERYVIARULE_Pickup = "P";

    /// <summary>Freight cost rule: freight included ("I").</summary>
    public const string FREIGHTCOSTRULE_FreightIncluded = "I";

    /// <summary>Priority rule: medium ("5").</summary>
    public const string PRIORITYRULE_Medium = "5";

    /// <summary>Confirm type: customer confirmation ("XC").</summary>
    public const string CONFIRMTYPE_CustomerConfirmation = "XC";

    /// <summary>AD_Reference_ID of the shipment confirmation type list (Java <c>MInOutConfirm.CONFIRMTYPE_AD_Reference_ID</c>).</summary>
    private const int CONFIRMTYPE_AD_Reference_ID = 320;

    /// <summary>Document sub type: prepay order ("PR"); <c>MDocType</c> does not declare this constant.</summary>
    private const string DOCSUBTYPESO_PrepayOrder = "PR";

    /// <summary>Document sub type: return material ("RM"); <c>MDocType</c> does not declare this constant.</summary>
    private const string DOCSUBTYPESO_ReturnMaterial = "RM";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger("org.compiere.model.MInOut");

    /// <summary>Lines (lazy).</summary>
    private MInOutLine[]? m_lines;

    /// <summary>Confirmations (lazy; Java's <c>MInOutConfirm[]</c> is replaced by the generated record).</summary>
    private X_M_InOutConfirm[]? m_confirms;

    /// <summary>Reversal flag (not a column).</summary>
    private bool isReversal;

    /// <summary>Process message.</summary>
    private string? processMsg;

    /// <summary>Just prepared flag.</summary>
    private bool justPrepared;

    /// <summary>Documents to post-process after this one (Java <c>docsPostProcess</c>).</summary>
    private List<PO> docsPostProcess = [];

    // ---------------------------------------------------------------- static factories

    /// <summary>
    /// Create Shipment From Order.
    /// </summary>
    /// <remarks>
    /// Java signature <c>createFrom(MOrder order, ...)</c>; the absent <c>MOrder</c> is replaced by the generated
    /// <see cref="X_C_Order"/> and its <c>MOrderLine[]</c> by a <c>C_OrderLine</c> query. The Java parameter
    /// <paramref name="allAttributeInstances"/> is unused in the Java body as well.
    /// </remarks>
    public static new MInOut? CreateFrom(X_C_Order order, DateTime? movementDate,
        bool forceDelivery, bool allAttributeInstances, DateTime? minGuaranteeDate,
        bool complete, string? trxName)
    {
        ArgumentNullException.ThrowIfNull(order);
        //
        if (!forceDelivery && DELIVERYRULE_CompleteLine == order.DeliveryRule)
        {
            return null;
        }

        //	Create Header
        var retValue = new MInOut(order, 0, movementDate);
        retValue.SetDocAction(complete ? DocActionInterface.ACTION_Complete : DocActionInterface.ACTION_Prepare);

        //	Check if we can create the lines
        var oLines = new Query(order.GetCtx(), X_C_OrderLine.Table_Name, "C_Order_ID=?", trxName)
            .SetParameters(order.C_Order_ID)
            .SetOrderBy("M_Product_ID")
            .List<X_C_OrderLine>();
        for (var i = 0; i < oLines.Count; i++)
        {
            var qty = (oLines[i].QtyOrdered ?? 0m) - (oLines[i].QtyDelivered ?? 0m);
            //	Nothing to deliver
            if (qty == 0m)
            {
                continue;
            }

            //	Stock Info
            MStorage[] storages;
            var product = MProduct.Get(order.GetCtx(), oLines[i].M_Product_ID, trxName);
            if (product is not null && product.GetID() != 0 && product.IsStocked == "Y")
            {
                var mmPolicy = GetMMPolicy(product);
                storages = MStorage.GetWarehouse(order.GetCtx(), order.M_Warehouse_ID,
                    oLines[i].M_Product_ID, oLines[i].M_AttributeSetInstance_ID,
                    minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == mmPolicy, true, 0, trxName);
            }
            else
            {
                continue;
            }

            if (!forceDelivery)
            {
                var maxQty = 0m;
                for (var ll = 0; ll < storages.Length; ll++)
                {
                    maxQty += storages[ll].QtyOnHand ?? 0m;
                }

                if (DELIVERYRULE_Availability == order.DeliveryRule)
                {
                    if (maxQty < qty)
                    {
                        qty = maxQty;
                    }
                }
                else if (DELIVERYRULE_CompleteLine == order.DeliveryRule)
                {
                    if (maxQty < qty)
                    {
                        continue;
                    }
                }
            }

            //	Create Line
            if (retValue.GetID() == 0) //	not saved yet
            {
                retValue.Save(trxName);
            }

            //	Create a line until qty is reached
            for (var ll = 0; ll < storages.Length; ll++)
            {
                var lineQty = storages[ll].QtyOnHand ?? 0m;
                if (lineQty > qty)
                {
                    lineQty = qty;
                }

                var inOutLine = new MInOutLine(retValue);
                inOutLine.SetOrderLine(oLines[i], storages[ll].M_Locator_ID,
                    order.IsSOTrx == "Y" ? lineQty : 0m);
                inOutLine.SetQty(lineQty); //	Correct UOM for QtyEntered
                if ((oLines[i].QtyEntered ?? 0m) != (oLines[i].QtyOrdered ?? 0m))
                {
                    inOutLine.SetQtyEntered(Math.Round(
                        lineQty * (oLines[i].QtyEntered ?? 0m) / (oLines[i].QtyOrdered ?? 0m),
                        12, MidpointRounding.AwayFromZero));
                }

                inOutLine.C_Project_ID = oLines[i].C_Project_ID;
                inOutLine.Save(trxName);
                //	Delivered everything ?
                qty -= lineQty;
                if (qty == 0m)
                {
                    break;
                }
            }
        }

        //	No Lines saved
        if (retValue.GetID() == 0)
        {
            return null;
        }

        return retValue;
    }

    /// <summary>
    /// Create new Shipment by copying.
    /// </summary>
    public static MInOut CopyFrom(MInOut inOutfrom, DateTime? dateDoc, DateTime? dateAcct,
        int C_DocType_ID, bool isSOTrx, bool counter, bool isReversal, string? trxName, bool setOrder)
    {
        var inOutTo = new MInOut(inOutfrom.GetCtx(), 0, null);
        inOutTo.Set_TrxName(trxName);
        //	Java's PO.copyValues(from, to, AD_Client_ID, AD_Org_ID) also copies client/org; the port's CopyValues
        //	skips them and the generated getter-only columns are written by the setters below.
        PO.CopyValues(inOutfrom, inOutTo);
        inOutTo.SetClientOrg(inOutfrom);
        inOutTo.Set_ValueOfColumn(COLUMNNAME_M_InOut_ID, 0);
        inOutTo.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        //	For Reversal
        if (isReversal)
        {
            inOutTo.SetReversal(true);
            inOutTo.SetReversal_ID(inOutfrom.C_Invoice_ID);
            var docType = MDocType.Get(inOutfrom.GetCtx(), inOutfrom.C_DocType_ID);
            //	Set Document No from flag
            if (docType.IsCopyDocNoOnReversal == "Y")
            {
                inOutTo.SetDocumentNo(inOutfrom.DocumentNo + Msg.GetMsg(inOutfrom.GetCtx(), "^"));
            }
        }
        //
        inOutTo.SetDocStatus(DocActionInterface.STATUS_Drafted); //	Draft
        inOutTo.SetDocAction(DocActionInterface.ACTION_Complete);
        //
        inOutTo.SetC_DocType_ID(C_DocType_ID);
        inOutTo.IsSOTrx = isSOTrx ? "Y" : "N";
        if (counter)
        {
            var docType = MDocType.Get(inOutfrom.GetCtx(), C_DocType_ID);
            if (MDocType.DOCBASETYPE_MaterialDelivery == docType.DocBaseType)
            {
                inOutTo.SetMovementType(isSOTrx ? MOVEMENTTYPE_CustomerShipment : MOVEMENTTYPE_VendorReturns);
            }
            else if (MDocType.DOCBASETYPE_MaterialReceipt == docType.DocBaseType)
            {
                inOutTo.SetMovementType(isSOTrx ? MOVEMENTTYPE_CustomerReturns : MOVEMENTTYPE_VendorReceipts);
            }
        }

        //
        inOutTo.SetDateOrdered(dateDoc);
        inOutTo.DateAcct = dateAcct;
        inOutTo.MovementDate = dateDoc;
        inOutTo.DatePrinted = null;
        inOutTo.IsPrinted = "N";
        inOutTo.DateReceived = null;
        inOutTo.NoPackages = 0;
        inOutTo.ShipDate = null;
        inOutTo.PickDate = null;
        inOutTo.IsInTransit = "N";
        //
        inOutTo.IsApproved = "N";
        inOutTo.SetC_Invoice_ID(0);
        inOutTo.TrackingNo = null;
        inOutTo.IsInDispute = "N";
        //
        inOutTo.Posted = "N";
        inOutTo.SetProcessed(false);
        //[ 1633721 ] Reverse Documents- Processing=Y
        inOutTo.Processing = "N";
        inOutTo.SetC_Order_ID(0); //	Overwritten by setOrder
        inOutTo.M_RMA_ID = 0; //  Overwritten by setOrder
        if (counter)
        {
            inOutTo.SetC_Order_ID(0);
            inOutTo.Ref_InOut_ID = inOutfrom.GetM_InOut_ID();
            //	Try to find Order/Invoice link
            if (inOutfrom.C_Order_ID != 0)
            {
                var peer = new X_C_Order(inOutfrom.GetCtx(), inOutfrom.C_Order_ID, inOutfrom.Get_TrxName());
                if (peer.Ref_Order_ID != 0)
                {
                    inOutTo.SetC_Order_ID(peer.Ref_Order_ID);
                }
            }

            if (inOutfrom.C_Invoice_ID != 0)
            {
                var peer = new X_C_Invoice(inOutfrom.GetCtx(), inOutfrom.C_Invoice_ID, inOutfrom.Get_TrxName());
                if (peer.Ref_Invoice_ID != 0)
                {
                    inOutTo.SetC_Invoice_ID(peer.Ref_Invoice_ID);
                }
            }

            //find RMA link
            if (inOutfrom.M_RMA_ID != 0)
            {
                var peer = new X_M_RMA(inOutfrom.GetCtx(), inOutfrom.M_RMA_ID, inOutfrom.Get_TrxName());
                if (peer.Ref_RMA_ID > 0)
                {
                    inOutTo.M_RMA_ID = peer.Ref_RMA_ID;
                }
            }
        }
        else
        {
            inOutTo.Ref_InOut_ID = 0;
            if (setOrder)
            {
                inOutTo.SetC_Order_ID(inOutfrom.C_Order_ID);
                inOutTo.M_RMA_ID = inOutfrom.M_RMA_ID; // Copy also RMA
            }
        }
        //
        inOutTo.SaveEx(trxName);
        if (counter)
        {
            inOutfrom.Ref_InOut_ID = inOutTo.GetM_InOut_ID();
        }

        if (inOutTo.CopyLinesFrom(inOutfrom, counter, setOrder) <= 0)
        {
            throw new InvalidOperationException("Could not create Shipment Lines");
        }

        return inOutTo;
    }

    // ---------------------------------------------------------------- generated-setter surrogates

    /// <summary>Sets the document type id (Java <c>setC_DocType_ID(int)</c>; the property is getter-only).</summary>
    public void SetC_DocType_ID(int cDocTypeId)
        => Set_ValueOfColumn(COLUMNNAME_C_DocType_ID, cDocTypeId);

    /// <summary>Sets the order id (Java <c>setC_Order_ID</c>; the property is getter-only).</summary>
    public void SetC_Order_ID(int cOrderId)
        => Set_ValueOfColumn(COLUMNNAME_C_Order_ID, cOrderId);

    /// <summary>Sets the invoice id (Java <c>setC_Invoice_ID</c>; the property is getter-only).</summary>
    public void SetC_Invoice_ID(int cInvoiceId)
        => Set_ValueOfColumn(COLUMNNAME_C_Invoice_ID, cInvoiceId);

    /// <summary>Sets the document number (Java <c>setDocumentNo</c>; the property is getter-only).</summary>
    public void SetDocumentNo(string? documentNo)
        => Set_ValueOfColumn(COLUMNNAME_DocumentNo, documentNo);

    /// <summary>Sets the movement type (Java <c>setMovementType</c>; the property is getter-only).</summary>
    public void SetMovementType(string? movementType)
        => Set_ValueOfColumn(COLUMNNAME_MovementType, movementType);

    /// <summary>Sets the order date (Java <c>setDateOrdered</c>; the property is getter-only).</summary>
    public void SetDateOrdered(DateTime? dateOrdered)
        => Set_ValueOfColumn(COLUMNNAME_DateOrdered, dateOrdered);

    /// <summary>Sets the organization (Java generated setter; the property is getter-only).</summary>
    public void SetAD_Org_ID(int adOrgId)
        => Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, adOrgId);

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

    /// <summary>Returns the reversal document id (DocumentReversalEnabled contract).</summary>
    public int GetReversal_ID() => Reversal_ID;

    /// <summary>Sets the reversal document id (DocumentReversalEnabled contract).</summary>
    public void SetReversal_ID(int reversalId) => Reversal_ID = reversalId;

    // ---------------------------------------------------------------- simple accessors

    /// <summary>Get Document Status (clear text).</summary>
    public string GetDocStatusName() => MRefList.GetListName(GetCtx(), 131, GetDocStatus());

    /// <summary>Add to Description.</summary>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <inheritdoc />
    public override string ToString()
        => "MInOut[" + GetID() + "-" + GetDocumentNo()
           + ",DocStatus=" + GetDocStatus()
           + "]";

    /// <summary>Get Document Info (untranslated).</summary>
    public string? GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + GetDocumentNo();
    }

    /// <summary>Create PDF.</summary>
    /// <remarks>Java's <c>ReportEngine</c> is not ported; the Java null/failure path is returned.</remarks>
    public string? CreatePDF()
    {
        Log.Severe("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    /// <summary>Get Lines of Shipment.</summary>
    public MInOutLine[] GetLines(bool requery)
    {
        var cachedLines = m_lines;
        if (cachedLines is not null && !requery)
        {
            foreach (var line in cachedLines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return cachedLines;
        }

        var inOutLines = new Query(GetCtx(), X_M_InOutLine.Table_Name, "M_InOut_ID=?", Get_TrxName())
            .SetParameters(GetM_InOut_ID())
            .SetOrderBy(X_M_InOutLine.COLUMNNAME_Line)
            .List<MInOutLine>();
        //
        m_lines = [.. inOutLines];
        return m_lines;
    }

    /// <summary>Get Lines of Shipment.</summary>
    public MInOutLine[] GetLines() => GetLines(false);

    /// <summary>Get Confirmations.</summary>
    /// <remarks>Java returns <c>MInOutConfirm[]</c>; the absent class is replaced by the generated record.</remarks>
    public X_M_InOutConfirm[] GetConfirmations(bool requery)
    {
        var cachedConfirmations = m_confirms;
        if (cachedConfirmations is not null && !requery)
        {
            foreach (var confirm in cachedConfirmations)
            {
                confirm.Set_TrxName(Get_TrxName());
            }

            return cachedConfirmations;
        }

        var list = new Query(GetCtx(), X_M_InOutConfirm.Table_Name, "M_InOut_ID=?", Get_TrxName())
            .SetParameters(GetM_InOut_ID())
            .List<X_M_InOutConfirm>();
        m_confirms = [.. list];
        return m_confirms;
    }

    /// <summary>Copy Lines From other Shipment.</summary>
    public int CopyLinesFrom(MInOut inOutFrom, bool counter, bool setOrder)
    {
        if (Processed == "Y" || Posted == "Y" || inOutFrom is null)
        {
            return 0;
        }

        var fromLines = inOutFrom.GetLines(true);
        var count = 0;
        for (var i = 0; i < fromLines.Length; i++)
        {
            var line = new MInOutLine(this);
            var fromLine = fromLines[i];
            line.Set_TrxName(Get_TrxName());
            //	Java calls PO.copyValues(fromLine, line, client, org) in both branches; the port's CopyValues
            //	does not take/overwrite client+org, which the new line already receives from its parent.
            PO.CopyValues(fromLine, line);
            line.SetM_InOut_ID(GetM_InOut_ID());
            line.Set_ValueOfColumn(X_M_InOutLine.COLUMNNAME_M_InOutLine_ID, 0); //	new
            //	Reset
            if (!setOrder)
            {
                line.SetC_OrderLine_ID(0);
                line.M_RMALine_ID = 0; // Reset RMA Line
            }

            // the copy should use the original ASI
            line.M_AttributeSetInstance_ID = fromLine.M_AttributeSetInstance_ID;
            line.Ref_InOutLine_ID = 0;
            line.IsInvoiced = "N";
            //
            line.ConfirmedQty = 0m;
            line.PickedQty = 0m;
            line.ScrappedQty = 0m;
            line.TargetQty = 0m;
            //	Set Locator based on header Warehouse
            if (M_Warehouse_ID != inOutFrom.M_Warehouse_ID)
            {
                line.SetM_Locator_ID(0);
                line.SetM_Locator_ID(0m);
            }

            //
            if (counter)
            {
                line.Ref_InOutLine_ID = fromLine.GetID();
                if (fromLine.C_OrderLine_ID != 0)
                {
                    var peer = new X_C_OrderLine(GetCtx(), fromLine.C_OrderLine_ID, Get_TrxName());
                    if (peer.Ref_OrderLine_ID != 0)
                    {
                        line.SetC_OrderLine_ID(peer.Ref_OrderLine_ID);
                    }
                }

                //RMALine link
                if (fromLine.GetM_RMALine_ID() != 0)
                {
                    var peer = new X_M_RMALine(GetCtx(), fromLine.GetM_RMALine_ID(), Get_TrxName());
                    if (peer.Ref_RMALine_ID > 0)
                    {
                        line.M_RMALine_ID = peer.Ref_RMALine_ID;
                    }
                }
            }

            //
            line.Processed = "N";
            if (line.Save(Get_TrxName()))
            {
                count++;
            }

            //	Cross Link
            if (counter)
            {
                fromLine.Ref_InOutLine_ID = line.GetID();
                fromLine.Save(Get_TrxName());
            }
        }

        if (fromLines.Length != count)
        {
            Log.Severe("Line difference - From=" + fromLines.Length + " <> Saved=" + count);
            count = -1; // caller must validate error in count and rollback accordingly - BF [3160928]
        }

        return count;
    }

    /// <summary>Set Reversal.</summary>
    public void SetReversal(bool reversal) => isReversal = reversal;

    /// <summary>Is Reversal.</summary>
    public bool IsReversal() => isReversal;

    /// <summary>Set Processed. Propagate to Lines/Taxes.</summary>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        if (GetID() == 0)
        {
            return;
        }

        var sql = "UPDATE M_InOutLine SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE M_InOut_ID=" + GetM_InOut_ID();
        var noLine = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        m_lines = null;
        Log.Fine(processed + " - Lines=" + noLine);
    }

    /// <summary>Set Document Type.</summary>
    public void SetC_DocType_ID(string? DocBaseType)
    {
        var sql = "SELECT C_DocType_ID FROM C_DocType "
                  + "WHERE AD_Client_ID=? AND DocBaseType=?"
                  + " AND IsActive='Y'"
                  + " AND IsSOTrx='" + (IsSOTrx == "Y" ? "Y" : "N") + "' "
                  + "ORDER BY IsDefault DESC";
        var cDocTypeId = DB.GetSQLValue(null, sql, GetAD_Client_ID(), DocBaseType);
        if (cDocTypeId <= 0)
        {
            Log.Severe("Not found for AC_Client_ID=" + GetAD_Client_ID() + " - " + DocBaseType);
        }
        else
        {
            Log.Fine("DocBaseType=" + DocBaseType + " - C_DocType_ID=" + cDocTypeId);
            SetC_DocType_ID(cDocTypeId);
            var isSoTrx = MDocType.DOCBASETYPE_MaterialDelivery == DocBaseType;
            IsSOTrx = isSoTrx ? "Y" : "N";
        }
    }

    /// <summary>Set Default C_DocType_ID. Based on SO flag.</summary>
    public void SetC_DocType_ID()
    {
        if (IsSOTrx == "Y")
        {
            SetC_DocType_ID(MDocType.DOCBASETYPE_MaterialDelivery);
        }
        else
        {
            SetC_DocType_ID(MDocType.DOCBASETYPE_MaterialReceipt);
        }
    }

    /// <summary>Set Warehouse and check/set Organization.</summary>
    public void SetM_Warehouse_ID(int M_Warehouse_ID)
    {
        if (M_Warehouse_ID == 0)
        {
            Log.Severe("Ignored - Cannot set AD_Warehouse_ID to 0");
            return;
        }

        Set_ValueOfColumn(COLUMNNAME_M_Warehouse_ID, M_Warehouse_ID);
        //
        var warehouse = MWarehouse.Get(GetCtx(), this.M_Warehouse_ID);
        if (warehouse is not null && warehouse.AD_Org_ID != AD_Org_ID)
        {
            Log.Warning("M_Warehouse_ID=" + M_Warehouse_ID
                        + ", Overwritten AD_Org_ID=" + AD_Org_ID + "->" + warehouse.AD_Org_ID);
            SetAD_Org_ID(warehouse.AD_Org_ID);
        }
    }

    // ---------------------------------------------------------------- persistence hooks

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        //	Warehouse Org
        if (newRecord)
        {
            var warehouse = MWarehouse.Get(GetCtx(), M_Warehouse_ID);
            if (warehouse is not null && warehouse.AD_Org_ID != AD_Org_ID)
            {
                Log.SaveError("WarehouseOrgConflict", "");
                return false;
            }
        }

        // Shipment/Receipt can have either Order/RMA (For Movement type)
        if (C_Order_ID != 0 && M_RMA_ID != 0)
        {
            Log.SaveError("OrderOrRMA", "");
            return false;
        }

        //	Shipment - Needs Order/RMA
        if (MovementType != MOVEMENTTYPE_CustomerReturns && IsSOTrx == "Y" && C_Order_ID == 0 && M_RMA_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.Translate(GetCtx(), "C_Order_ID"));
            return false;
        }

        if (IsSOTrx == "Y" && M_RMA_ID != 0)
        {
            // Set Document and Movement type for this Receipt
            var rma = new X_M_RMA(GetCtx(), M_RMA_ID, Get_TrxName());
            var docType = MDocType.Get(GetCtx(), rma.C_DocType_ID);
            SetC_DocType_ID(docType.C_DocTypeShipment_ID);
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        if (Processed == "Y")
        {
            return false;
        }

        foreach (var inOutLine in GetLines())
        {
            var invoiceLine = GetInvoiceLineOfInOutLine(inOutLine);
            if (invoiceLine is not null)
            {
                invoiceLine.Set_ValueOfColumn(X_C_InvoiceLine.COLUMNNAME_M_InOutLine_ID, -1);
                invoiceLine.SaveEx();
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success || newRecord)
        {
            return success;
        }

        if (Is_ValueChanged("AD_Org_ID"))
        {
            // Java quirk kept verbatim: the where clause uses C_Order_ID instead of M_InOut_ID.
            var sql = "UPDATE M_InOutLine ol"
                      + " SET AD_Org_ID ="
                      + "(SELECT AD_Org_ID"
                      + " FROM M_InOut o WHERE ol.M_InOut_ID=o.M_InOut_ID) "
                      + "WHERE M_InOut_ID=" + C_Order_ID;
            var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            Log.Fine("Lines -> #" + no);
        }

        return true;
    }

    // ---------------------------------------------------------------- document action: prepare/complete

    /// <summary>Prepare Document.</summary>
    /// <remarks>
    /// The two <c>ModelValidationEngine.fireDocValidate</c> hooks (before/after prepare) are wired, so a validator can
    /// veto the document as in Java. Everything else (order/RMA exclusivity, period, credit checks, line volume
    /// and weight) is ported; the confirmation creation of Java's <c>createConfirmation()</c> is not (see class
    /// remarks).
    /// </remarks>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var dt = MDocType.Get(GetCtx(), C_DocType_ID);

        //  Order OR RMA can be processed on a shipment/receipt
        if (C_Order_ID != 0 && M_RMA_ID != 0)
        {
            processMsg = "@OrderOrRMA@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), DateAcct, dt.DocBaseType, AD_Org_ID))
        {
            processMsg = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Credit Check
        if (IsSOTrx == "Y" && !IsReversal())
        {
            X_C_Order? order = C_Order_ID != 0
                ? new X_C_Order(GetCtx(), C_Order_ID, Get_TrxName())
                : null;
            if (order is not null
                && DOCSUBTYPESO_PrepayOrder == MDocType.Get(GetCtx(), order.C_DocType_ID).DocSubTypeSO
                && !MSysConfig.GetBooleanValue("CHECK_CREDIT_ON_PREPAY_ORDER", true, GetAD_Client_ID(), GetAD_Org_ID()))
            {
                // ignore -- don't validate Prepay Orders depending on sysconfig parameter
            }
            else
            {
                var bp = new X_C_BPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
                if (bp.SOCreditStatus == "S")
                {
                    processMsg = "@BPartnerCreditStop@ - @TotalOpenBalance@="
                                 + (bp.TotalOpenBalance ?? 0m)
                                 + ", @SO_CreditLimit@=" + (bp.SO_CreditLimit ?? 0m);
                    return DocActionInterface.STATUS_Invalid;
                }

                if (bp.SOCreditStatus == "H")
                {
                    processMsg = "@BPartnerCreditHold@ - @TotalOpenBalance@="
                                 + (bp.TotalOpenBalance ?? 0m)
                                 + ", @SO_CreditLimit@=" + (bp.SO_CreditLimit ?? 0m);
                    return DocActionInterface.STATUS_Invalid;
                }

                var notInvoicedAmt = GetNotInvoicedAmt(C_BPartner_ID);
                if (GetSOCreditStatus(bp, notInvoicedAmt) == "H")
                {
                    processMsg = "@BPartnerOverSCreditHold@ - @TotalOpenBalance@="
                                 + (bp.TotalOpenBalance ?? 0m) + ", @NotInvoicedAmt@=" + (notInvoicedAmt ?? 0m)
                                 + ", @SO_CreditLimit@=" + (bp.SO_CreditLimit ?? 0m);
                    return DocActionInterface.STATUS_Invalid;
                }
            }
        }

        //	Lines
        var lines = GetLines(true);
        if (lines is null || lines.Length == 0)
        {
            processMsg = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        var volume = 0m;
        var weight = 0m;

        //	Mandatory Attributes
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var product = line.GetProduct();
            if (product is not null)
            {
                volume += (product.Volume ?? 0m) * (line.MovementQty ?? 0m);
                weight += (product.Weight ?? 0m) * (line.MovementQty ?? 0m);
            }

            //
            if (line.M_AttributeSetInstance_ID != 0)
            {
                continue;
            }

            /*if (product != null && product.isASIMandatory(isSOTrx(),line.getAD_Org_ID()))
            {
                processMsg = "@M_AttributeSet_ID@ @IsMandatory@ (@Line@ #" + lines[i].getLine() +
                                ", @M_Product_ID@=" + product.getValue() + ")";
                return DocAction.STATUS_Invalid;
            }*/
        }

        Volume = volume;
        Weight = weight;

        if (!IsReversal()) //	don't change reversal
        {
            // GAP: createConfirmation() is omitted - MInOutConfirm.create() is not ported.
        }

        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        justPrepared = true;
        if (DocActionInterface.ACTION_Complete != GetDocAction())
        {
            SetDocAction(DocActionInterface.ACTION_Complete);
        }

        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    public bool ApproveIt()
    {
        Log.Info(ToString());
        IsApproved = "Y";
        return true;
    }

    /// <summary>Reject Approval.</summary>
    public bool RejectIt()
    {
        Log.Info(ToString());
        IsApproved = "N";
        return true;
    }

    /// <summary>Complete Document.</summary>
    /// <remarks>
    /// Ported: re-prepare when needed, open-confirmation check, implicit approval, line loop with quantity direction
    /// per movement type, storage updates, material transactions (built generically because <c>MTransaction</c> is not
    /// ported), order-line reservation/delivery updates, RMA-line quantities, counter documents and drop shipments.
    /// <para>Gaps: the invoice-receipt (<c>MMatchInv</c>) and PO
    /// (<c>MMatchPO</c>) matching blocks; the <c>MOrder.updateIsDelivered()</c> loop; the confirmation creation; and
    /// the cost-engine work that Java's <c>MTransaction.afterSave</c> performs. The <c>ModelValidationEngine</c>
    /// before/after hooks are wired.</para>
    /// </remarks>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!justPrepared)
        {
            var status = PrepareIt();
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return status;
            }
        }

        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Outstanding (not processed) Incoming Confirmations ?
        var confirmations = GetConfirmations(true);
        for (var i = 0; i < confirmations.Length; i++)
        {
            var confirm = confirmations[i];
            if (confirm.Processed != "Y")
            {
                if (CONFIRMTYPE_CustomerConfirmation == confirm.ConfirmType)
                {
                    continue;
                }

                //
                processMsg = "Open @M_InOutConfirm_ID@: " +
                             GetConfirmTypeName(confirm) + " - " + confirm.DocumentNo;
                return DocActionInterface.STATUS_InProgress;
            }
        }

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        Log.Info(ToString());
        var info = new StringBuilder();

        // Set of shipped orders
        var inOutOrders = new SortedSet<int>();

        //	For all lines
        var lines = GetLines(true);
        for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            var inOutLine = lines[lineIndex];
            var product = inOutLine.GetProduct();

            //	Qty & Type
            var movementType = MovementType;
            var quantity = inOutLine.MovementQty ?? 0m;
            if (GetMovementSign(movementType) == '-') //	C- Customer Shipment - V- Vendor Return
            {
                quantity = -quantity;
            }

            var qtySO = 0m;
            var qtyPO = 0m;

            // Load RMA Line
            X_M_RMALine? rmaLine = null;

            if (inOutLine.M_RMALine_ID > 0)
            {
                rmaLine = new X_M_RMALine(GetCtx(), inOutLine.M_RMALine_ID, Get_TrxName());
                if (rmaLine.M_InOutLine_ID > 0)
                {
                    var ioLine = new X_M_InOutLine(GetCtx(), rmaLine.M_InOutLine_ID, Get_TrxName());
                    if (ioLine.C_OrderLine_ID > 0)
                    {
                        inOutLine.SetC_OrderLine_ID(ioLine.C_OrderLine_ID);
                        inOutLine.SaveEx();
                    }
                }
            }

            //	Update Order Line
            X_C_OrderLine? orderLine = null;
            if (inOutLine.C_OrderLine_ID != 0)
            {
                orderLine = new X_C_OrderLine(GetCtx(), inOutLine.C_OrderLine_ID, Get_TrxName());
                // Add order id to set of orders
                inOutOrders.Add(orderLine.C_Order_ID);
                Log.Fine("OrderLine - Reserved=" + orderLine.QtyReserved
                         + ", Delivered=" + orderLine.QtyDelivered);

                var lineQty = inOutLine.MovementQty ?? 0m;
                if ((IsSOTrx == "Y" && MOVEMENTTYPE_CustomerShipment == movementType && lineQty > 0m) // Shipment
                    || (IsSOTrx == "Y" && MOVEMENTTYPE_CustomerReturns == movementType && lineQty < 0m)) // Revert Customer Return
                {
                    qtySO = -Math.Abs(lineQty);
                }
                else if ((IsSOTrx == "Y" && MOVEMENTTYPE_CustomerShipment == movementType && lineQty < 0m) // Revert Shipment
                         || (IsSOTrx == "Y" && MOVEMENTTYPE_CustomerReturns == movementType && lineQty > 0m)) // Customer Return
                {
                    qtySO = Math.Abs(lineQty);
                }
                else if ((IsSOTrx != "Y" && MOVEMENTTYPE_VendorReceipts == movementType && lineQty > 0m) // Vendor Receipt
                         || (IsSOTrx != "Y" && MOVEMENTTYPE_VendorReturns == movementType && lineQty < 0m)) // Revert Return Vendor
                {
                    qtyPO = -Math.Abs(lineQty);
                }
                else if ((IsSOTrx != "Y" && MOVEMENTTYPE_VendorReceipts == movementType && lineQty < 0m) // Revert Vendor Receipt
                         || (IsSOTrx != "Y" && MOVEMENTTYPE_VendorReturns == movementType && lineQty > 0m)) // Return Vendor
                {
                    qtyPO = Math.Abs(lineQty);
                }
            }

            Log.Info("Line=" + inOutLine.Line + " - Qty=" + inOutLine.MovementQty);

            //	Stock Movement - Counterpart MOrder.reserveStock
            if (product is not null
                && product.IsStocked == "Y")
            {
                //Ignore the Material Policy when is Reverse Correction
                if (!IsReversal())
                {
                    CheckMaterialPolicy(inOutLine);
                }

                Log.Fine("Material Transaction");
                X_M_Transaction? materialTransaction = null;
                //same warehouse in order and receipt?
                var sameWarehouse = true;
                //	Reservation ASI - assume none
                var reservationAttributeSetInstance_ID = 0;
                if (orderLine is not null)
                {
                    reservationAttributeSetInstance_ID = orderLine.M_AttributeSetInstance_ID;
                    sameWarehouse = orderLine.M_Warehouse_ID == M_Warehouse_ID;
                }

                //
                if (inOutLine.M_AttributeSetInstance_ID == 0)
                {
                    var mas = MInOutLineMA.Get(GetCtx(),
                        inOutLine.GetM_InOutLine_ID(), Get_TrxName());
                    foreach (var ma in mas)
                    {
                        var qtyMA = ma.MovementQty ?? 0m;
                        if (GetMovementSign(movementType) == '-') //	C- Customer Shipment - V- Vendor Return
                        {
                            qtyMA = -qtyMA;
                        }

                        var reservedDiff = 0m;
                        var orderedDiff = 0m;

                        if (inOutLine.C_OrderLine_ID != 0)
                        {
                            var maQty = ma.MovementQty ?? 0m;
                            if ((IsSOTrx == "Y" && MOVEMENTTYPE_CustomerShipment == movementType && maQty > 0m) // Shipment
                                || (IsSOTrx == "Y" && MOVEMENTTYPE_CustomerReturns == movementType && maQty < 0m)) // Revert Customer Return
                            {
                                reservedDiff = -Math.Abs(maQty);
                            }
                            else if ((IsSOTrx == "Y" && MOVEMENTTYPE_CustomerShipment == movementType && maQty < 0m) // Revert Shipment
                                     || (IsSOTrx == "Y" && MOVEMENTTYPE_CustomerReturns == movementType && maQty > 0m)) // Customer Return
                            {
                                reservedDiff = Math.Abs(maQty);
                            }
                            else if ((IsSOTrx != "Y" && MOVEMENTTYPE_VendorReceipts == movementType && maQty > 0m) // Vendor Receipt
                                     || (IsSOTrx != "Y" && MOVEMENTTYPE_VendorReturns == movementType && maQty < 0m)) // Revert Return Vendor
                            {
                                orderedDiff = -Math.Abs(maQty);
                            }
                            else if ((IsSOTrx != "Y" && MOVEMENTTYPE_VendorReceipts == movementType && maQty < 0m) // Revert Vendor Receipt
                                     || (IsSOTrx != "Y" && MOVEMENTTYPE_VendorReturns == movementType && maQty > 0m)) // Return Vendor
                            {
                                orderedDiff = Math.Abs(maQty);
                            }
                        }

                        //	Update Storage - see also VMatch.createMatchRecord
                        if (!MStorage.Add(GetCtx(), M_Warehouse_ID,
                                inOutLine.M_Locator_ID,
                                inOutLine.M_Product_ID,
                                ma.M_AttributeSetInstance_ID, reservationAttributeSetInstance_ID,
                                qtyMA,
                                sameWarehouse ? reservedDiff : 0m,
                                sameWarehouse ? orderedDiff : 0m,
                                Get_TrxName()))
                        {
                            processMsg = "Cannot correct Inventory (MA)";
                            return DocActionInterface.STATUS_Invalid;
                        }

                        if (!sameWarehouse)
                        {
                            //correct qtyOrdered in warehouse of order
                            var orderWarehouseId = orderLine!.M_Warehouse_ID;
                            var warehouse = MWarehouse.Get(GetCtx(), orderWarehouseId);
                            if (!MStorage.Add(GetCtx(), orderWarehouseId,
                                    warehouse!.GetDefaultLocator().M_Locator_ID,
                                    inOutLine.M_Product_ID,
                                    ma.M_AttributeSetInstance_ID, reservationAttributeSetInstance_ID,
                                    0m, reservedDiff, orderedDiff, Get_TrxName()))
                            {
                                processMsg = "Cannot correct Inventory (MA) in order warehouse";
                                return DocActionInterface.STATUS_Invalid;
                            }
                        }

                        //	Create Transaction
                        materialTransaction = CreateTransaction(inOutLine.AD_Org_ID,
                            movementType, inOutLine.M_Locator_ID,
                            inOutLine.M_Product_ID, ma.M_AttributeSetInstance_ID,
                            qtyMA, MovementDate);
                        materialTransaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_InOutLine_ID,
                            inOutLine.M_InOutLine_ID);
                        if (!materialTransaction.Save())
                        {
                            processMsg = "Could not create Material Transaction (MA)";
                            return DocActionInterface.STATUS_Invalid;
                        }
                    }
                }

                //	sLine.getM_AttributeSetInstance_ID() != 0
                if (materialTransaction is null)
                {
                    var reservedDiff = 0m;
                    var orderedDiff = 0m;
                    if (orderLine is not null && inOutLine.C_OrderLine_ID != 0 && sameWarehouse
                                                        && !IsReturnOrder(orderLine.C_Order_ID))
                    {
                        if (IsSOTrx == "Y")
                        {
                            reservedDiff = qtySO;
                        }
                        else
                        {
                            orderedDiff = qtyPO;
                        }
                    }

                    //	Fallback: Update Storage - see also VMatch.createMatchRecord
                    if (!MStorage.Add(GetCtx(), M_Warehouse_ID,
                            inOutLine.M_Locator_ID,
                            inOutLine.M_Product_ID,
                            inOutLine.M_AttributeSetInstance_ID, reservationAttributeSetInstance_ID,
                            quantity, reservedDiff, orderedDiff, Get_TrxName()))
                    {
                        processMsg = "Cannot correct Inventory";
                        return DocActionInterface.STATUS_Invalid;
                    }

                    if (!sameWarehouse)
                    {
                        //correct qtyOrdered in warehouse of order
                        var orderWarehouseId = orderLine!.M_Warehouse_ID;
                        var warehouse = MWarehouse.Get(GetCtx(), orderWarehouseId);
                        if (!MStorage.Add(GetCtx(), orderWarehouseId,
                                warehouse!.GetDefaultLocator().M_Locator_ID,
                                inOutLine.M_Product_ID,
                                inOutLine.M_AttributeSetInstance_ID, reservationAttributeSetInstance_ID,
                                0m, -qtySO, -qtyPO, Get_TrxName()))
                        {
                            processMsg = "Cannot correct Inventory";
                            return DocActionInterface.STATUS_Invalid;
                        }
                    }

                    //	FallBack: Create Transaction
                    materialTransaction = CreateTransaction(inOutLine.AD_Org_ID,
                        movementType, inOutLine.M_Locator_ID,
                        inOutLine.M_Product_ID, inOutLine.M_AttributeSetInstance_ID,
                        quantity, MovementDate);
                    materialTransaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_InOutLine_ID,
                        inOutLine.M_InOutLine_ID);
                    if (!materialTransaction.Save())
                    {
                        processMsg = CLogger.RetrieveErrorString("Could not create Material Transaction");
                        return DocActionInterface.STATUS_Invalid;
                    }
                }
            } //	stock movement

            //	Correct Order Line
            if (product is not null && product.IsStocked == "Y" && orderLine is not null && IsSOTrx == "Y"
                && !IsReturnOrder(orderLine.C_Order_ID)) //	other in VMatch.createMatchRecord
            {
                orderLine.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_QtyReserved,
                    (orderLine.QtyReserved ?? 0m) + qtySO);
            }
            else if (product is not null && product.IsStocked == "Y" && orderLine is not null && IsSOTrx != "Y"
                     && !IsReturnOrder(orderLine.C_Order_ID))
            {
                orderLine.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_QtyReserved,
                    (orderLine.QtyReserved ?? 0m) + qtyPO);
            }

            //	Update Sales Order Line
            if (orderLine is not null)
            {
                if (IsReturnOrder(orderLine.C_Order_ID))
                {
                    quantity = -quantity;
                }

                if (IsSOTrx == "Y" //	PO is done by Matching
                    || inOutLine.M_Product_ID == 0) //	PO Charges, empty lines
                {
                    if (IsSOTrx == "Y")
                    {
                        orderLine.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_QtyDelivered,
                            (orderLine.QtyDelivered ?? 0m) - quantity);
                    }
                    else
                    {
                        orderLine.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_QtyDelivered,
                            (orderLine.QtyDelivered ?? 0m) + quantity);
                    }
                }

                //Update by PO Match created Auto
                //else
                //	oLine.setQtyDelivered(oLine.getQtyDelivered().add(Qty));

                orderLine.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_DateDelivered, MovementDate); //	overwrite=last
                orderLine.SaveEx();
                //	End Yamel Senih
                Log.Fine("OrderLine -> Reserved=" + orderLine.QtyReserved
                         + ", Delivered=" + orderLine.QtyDelivered);
            }
            //  Update RMA Line Qty Delivered
            else if (rmaLine is not null)
            {
                if (IsSOTrx == "Y")
                {
                    rmaLine.QtyDelivered = (rmaLine.QtyDelivered ?? 0m) + quantity;
                }
                else
                {
                    rmaLine.QtyDelivered = (rmaLine.QtyDelivered ?? 0m) - quantity;
                }

                if (!rmaLine.Save())
                {
                    processMsg = "Could not update RMA Line";
                    return DocActionInterface.STATUS_Invalid;
                }
            }

            // GAP: PO Matching (MMatchInv/MMatchPO) is not ported - the corresponding Java block is omitted.
        } //	for all lines

        //	Counter Documents
        var counter = CreateCounterDoc();
        if (counter is not null)
        {
            info.Append(" - @CounterDoc@: @M_InOut_ID@=").Append(counter.GetDocumentNo());
        }

        //  Drop Shipments
        var dropShipment = CreateDropShipment();
        if (dropShipment is not null)
        {
            info.Append(" - @DropShipment@: @M_InOut_ID@=").Append(dropShipment.GetDocumentNo());
        }

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        // Set the definite document number after completed (if needed)
        SetDefiniteDocumentNo();

        // GAP: MOrder.updateIsDelivered() is not ported - the Java loop over inOutOrders is omitted.

        processMsg = info.ToString();
        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_Close);
        return DocActionInterface.STATUS_Completed;
    }

    // ---------------------------------------------------------------- document action accessors

    /// <summary>Get Summary.</summary>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(GetDocumentNo());
        //	: Total Lines = 123.00 (#1)
        sb.Append(":")
            //	.append(Msg.translate(getCtx(),"TotalLines")).append("=").append(getTotalLines())
            .Append(" (#").Append(GetLines(false).Length).Append(")");
        //	 - Description
        var description = Description;
        if (description is not null && description.Length > 0)
        {
            sb.Append(" - ").Append(description);
        }

        return sb.ToString();
    }

    /// <summary>Get Process Message.</summary>
    public string? GetProcessMsg() => processMsg;

    /// <summary>Get Document Owner (Responsible).</summary>
    public int GetDoc_User_ID() => SalesRep_ID;

    /// <summary>Get Document Approval Amount.</summary>
    public decimal? GetApprovalAmt() => 0m;

    /// <summary>Get C_Currency_ID (Accounting Currency).</summary>
    public int GetC_Currency_ID() => Env.GetContextAsInt(GetCtx(), "$C_Currency_ID");

    /// <summary>Document Status is Complete or Closed.</summary>
    public bool IsComplete()
    {
        var ds = GetDocStatus();
        return DocActionInterface.STATUS_Completed == ds
               || DocActionInterface.STATUS_Closed == ds
               || DocActionInterface.STATUS_Reversed == ds;
    }

}

/// <summary>
/// Shipment/Receipt model - document workflow, reversal, counter documents and generic-data helpers.
/// Part B of the port of <c>org.compiere.model.MInOut</c>.
/// </summary>
/// <remarks>
/// <para>This half contains the Java methods after <c>completeIt()</c>: the <c>DocumentEngine</c> dispatch that
/// <c>MInOut.processIt</c> delegates to, <c>voidIt</c>/<c>closeIt</c>/<c>reverseIt</c> and the reversal helpers,
/// <c>createCounterDoc</c>, <c>createDropShipment</c>, <c>checkMaterialPolicy</c>, <c>setDefiniteDocumentNo</c>, and
/// the replacements for the absent <c>MBPartner</c>/<c>MTransaction</c>/<c>MInvoiceLine</c> helpers.</para>
/// <para>Posting engine gap: Java's <c>processIt()</c> creates <c>org.compiere.process.DocumentEngine</c>. That class is
/// not ported, so <see cref="ProcessIt"/> reproduces only the action dispatch and the status-transition table of
/// <c>DocumentEngine</c> (lines 262-700 of the Java source). Document locking, role/document-action access checks,
/// <c>postImmediate</c>/accounting and the <c>docsPostProcess</c> posting loop are absent, and
/// <c>ACTION_Post</c> returns <see langword="false"/>.</para>
/// <para>Additional gaps in this half: <c>voidConfirmations()</c> (needs <c>MInOutConfirm.processIt</c>) is not
/// ported; <c>reverseMatching()</c> logs and returns <see langword="true"/> because the <c>MMatchInv</c>/<c>MMatchPO</c>
/// reversal is not wired; the <c>MOrder.updateIsDelivered()</c> loops after reversal are omitted; <c>DB.getDocumentNo</c>
/// is not ported so <c>setDefiniteDocumentNo()</c> cannot renumber; and <c>MBPartner.setBPartner()</c> defaults
/// (address/contact) are not ported. The <c>ModelValidationEngine</c> hooks are wired.</para>
/// </remarks>
public partial class MInOut
{
    /// <summary>Returns the record id (Java <c>getM_InOut_ID</c>; the generated property is getter-only).</summary>
    public int GetM_InOut_ID() => M_InOut_ID;

    /// <summary>Returns the documents to post-process after this one.</summary>
    public List<PO> GetDocsPostProcess() => docsPostProcess;

    // ---------------------------------------------------------------- partial document engine

    /// <summary>Process the document (Java <c>processIt</c>).</summary>
    /// <remarks>
    /// Java delegates to <c>DocumentEngine(this, getDocStatus()).processIt(processAction, getDocAction())</c>, which is
    /// not ported. This method reproduces the engine's action parsing (first valid of process action / document
    /// action, then the <c>ACTION_None</c> no-op and the invalid-action exception) and its dispatch; the status
    /// transitions are applied here exactly as the engine applies them.
    /// </remarks>
    public bool ProcessIt(string processAction)
    {
        processMsg = null;
        string? action = null;
        if (IsValidAction(processAction)) //	WF Selection first
        {
            action = processAction;
        }
        else if (IsValidAction(GetDocAction() ?? "")) //	User Selection second
        {
            action = GetDocAction();
        }

        //	Nothing to do
        if (action is null)
        {
            if (DocActionInterface.ACTION_None == processAction
                || DocActionInterface.ACTION_None == GetDocAction())
            {
                GetLogger().Info("**** No Action (Prc=" + processAction + "/Doc=" + GetDocAction() + ") " + this);
                return true;
            }

            throw new InvalidOperationException("Status=" + GetDocStatus()
                                                + " - Invalid Actions: Process=" + processAction
                                                + ", Doc=" + GetDocAction());
        }

        GetLogger().Info("**** Action=" + action + " (Prc=" + processAction + "/Doc=" + GetDocAction() + ") " + this);
        var success = ProcessAction(action);
        GetLogger().Fine("**** Action=" + action + " - Success=" + success);
        return success;
    }

    /// <summary>Dispatches one validated document action.</summary>
    private bool ProcessAction(string action)
    {
        switch (action)
        {
            case DocActionInterface.ACTION_Unlock:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!UnlockIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Drafted);
                return true;

            case DocActionInterface.ACTION_Invalidate:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!InvalidateIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Invalid);
                return true;

            case DocActionInterface.ACTION_Prepare:
                if (!IsValidAction(action))
                {
                    return false;
                }

                var preparedStatus = PrepareIt();
                SetDocStatus(preparedStatus);
                return DocActionInterface.STATUS_InProgress == preparedStatus;

            case DocActionInterface.ACTION_Approve:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ApproveIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Approved);
                return true;

            case DocActionInterface.ACTION_Reject:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!RejectIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_NotApproved);
                return true;

            case DocActionInterface.ACTION_Complete:
            case DocActionInterface.ACTION_WaitComplete:
                return PrepareThenCompleteIt();

            case DocActionInterface.ACTION_ReActivate:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReActivateIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_InProgress);
                return true;

            case DocActionInterface.ACTION_Reverse_Accrual:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReverseAccrualIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Reversed);
                return true;

            case DocActionInterface.ACTION_Reverse_Correct:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReverseCorrectIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Reversed);
                return true;

            case DocActionInterface.ACTION_Close:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!CloseIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Closed);
                return true;

            case DocActionInterface.ACTION_Void:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!VoidIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Voided);
                return true;

            case DocActionInterface.ACTION_Post:
                // GAP: DocumentEngine.postIt / postImmediate (Posting engine) is not ported.
                Log.Warning("Posting engine is not ported - ACTION_Post returns false for " + this);
                return false;

            default:
                return false;
        }
    }

    /// <summary>Prepare if the document is drafted/invalid, then complete it (Java <c>prepareThenCompleteIt</c>).</summary>
    private bool PrepareThenCompleteIt()
    {
        if (GetDocStatus() == DocActionInterface.STATUS_Drafted
            || GetDocStatus() == DocActionInterface.STATUS_Invalid) //	prepare if not prepared yet
        {
            var status = PrepareIt();
            SetDocStatus(status);
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return false;
            }
        }

        var completedStatus = CompleteIt();
        SetDocStatus(completedStatus);
        var ok = DocActionInterface.STATUS_Completed == completedStatus
                 || DocActionInterface.STATUS_InProgress == completedStatus
                 || DocActionInterface.STATUS_WaitingPayment == completedStatus
                 || DocActionInterface.STATUS_WaitingConfirmation == completedStatus;
        if (ok)
        {
            // Java's postProcessDocument()/postTheDocAndAnyPostProcessDocs() posts the document and its follow-up
            // documents; the posting engine is not ported, so only the collected documents are reported.
            var postProcessingDocs = GetDocsPostProcess();
            if (postProcessingDocs.Count > 0)
            {
                Log.Fine("Post-process documents not posted (engine not ported): " + postProcessingDocs.Count);
            }
        }

        return ok;
    }

    /// <summary>The actions valid for the current document status (Java <c>DocumentEngine.getActionOptions</c>).</summary>
    private string[] GetActionOptions()
    {
        var status = GetDocStatus();
        if (DocActionInterface.STATUS_Invalid == status)
        {
            return
            [
                DocActionInterface.ACTION_Prepare, DocActionInterface.ACTION_Invalidate,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_Drafted == status)
        {
            return
            [
                DocActionInterface.ACTION_Prepare, DocActionInterface.ACTION_Invalidate,
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_InProgress == status || DocActionInterface.STATUS_Approved == status)
        {
            return
            [
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_WaitComplete,
                DocActionInterface.ACTION_Approve, DocActionInterface.ACTION_Reject,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void,
                DocActionInterface.ACTION_Prepare
            ];
        }

        if (DocActionInterface.STATUS_NotApproved == status)
        {
            return
            [
                DocActionInterface.ACTION_Reject, DocActionInterface.ACTION_Prepare,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_WaitingPayment == status
            || DocActionInterface.STATUS_WaitingConfirmation == status)
        {
            return
            [
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_WaitComplete,
                DocActionInterface.ACTION_ReActivate, DocActionInterface.ACTION_Void,
                DocActionInterface.ACTION_Close
            ];
        }

        if (DocActionInterface.STATUS_Completed == status)
        {
            return
            [
                DocActionInterface.ACTION_Close, DocActionInterface.ACTION_ReActivate,
                DocActionInterface.ACTION_Reverse_Accrual, DocActionInterface.ACTION_Reverse_Correct,
                DocActionInterface.ACTION_Post, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_Closed == status)
        {
            return [DocActionInterface.ACTION_Post, DocActionInterface.ACTION_ReOpen];
        }

        if (DocActionInterface.STATUS_Reversed == status || DocActionInterface.STATUS_Voided == status)
        {
            return [DocActionInterface.ACTION_Post];
        }

        return [];
    }

    /// <summary>Whether the action is valid for the current status (Java <c>DocumentEngine.isValidAction</c>).</summary>
    private bool IsValidAction(string action)
    {
        var options = GetActionOptions();
        foreach (var option in options)
        {
            if (option == action)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Unlock Document.</summary>
    public bool UnlockIt()
    {
        Log.Info(ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    public bool InvalidateIt()
    {
        Log.Info(ToString());
        SetDocAction(DocActionInterface.ACTION_Prepare);
        return true;
    }

    // ---------------------------------------------------------------- void / close / reverse

    /// <summary>Void Document.</summary>
    /// <remarks>
    /// Ported: closed/reversed/voided rejection, the drafted/invalid/in-progress/approved/not-approved branch that
    /// zeroes the lines (with its <c>ModelValidationEngine</c> before/after hooks, wired where Java has them), and the
    /// period check that chooses the reversal variant. Gap: <c>voidConfirmations()</c> (needs
    /// <c>MInOutConfirm.processIt</c>).
    /// </remarks>
    public bool VoidIt()
    {
        Log.Info(ToString());
        if (DocActionInterface.STATUS_Closed == GetDocStatus()
            || DocActionInterface.STATUS_Reversed == GetDocStatus()
            || DocActionInterface.STATUS_Voided == GetDocStatus())
        {
            processMsg = "Document Closed: " + GetDocStatus();
            return false;
        }

        //	Not Processed
        if (DocActionInterface.STATUS_Drafted == GetDocStatus()
            || DocActionInterface.STATUS_Invalid == GetDocStatus()
            || DocActionInterface.STATUS_InProgress == GetDocStatus()
            || DocActionInterface.STATUS_Approved == GetDocStatus()
            || DocActionInterface.STATUS_NotApproved == GetDocStatus())
        {
            // Before Void
            processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
            if (processMsg is not null)
            {
                return false;
            }

            //
            //	Set lines to 0
            var lines = GetLines(false);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var old = line.MovementQty ?? 0m;
                if (old != 0m)
                {
                    line.SetQty(0m);
                    line.AddDescription("Void (" + old.ToString(CultureInfo.InvariantCulture) + ")");
                    line.Save(Get_TrxName());
                }
            }

            //
            // Void Confirmations
            SetDocStatus(DocActionInterface.STATUS_Voided); // need to set & save docstatus to be able to check it in MInOutConfirm.voidIt()
            SaveEx();
            // GAP: voidConfirmations() - MInOutConfirm.processIt is not ported.
        }
        else
        {
            var isAccrual = false;
            try
            {
                MPeriod.TestPeriodOpen(GetCtx(), DateAcct, C_DocType_ID, AD_Org_ID);
            }
            catch (PeriodClosedException)
            {
                isAccrual = true;
            }

            if (isAccrual)
            {
                return ReverseAccrualIt();
            }

            return ReverseCorrectIt();
        }

        // After Void
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_None);
        return true;
    }

    /// <summary>Close Document.</summary>
    public bool CloseIt()
    {
        Log.Info(ToString());
        // Before Close
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_None);

        // After Close
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (processMsg is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Reverse the document.</summary>
    /// <remarks>
    /// Ported: period validation, deep copy, line/quantity/ASI/reversal-line reversal and MA copy, matching reversal
    /// call (stubbed), reversal completion through the partial engine, and the reversal document status updates.
    /// Gaps: <c>voidConfirmations()</c>, <c>MMatchInv</c>/<c>MMatchPO</c> reversal, <c>MOrder.updateIsDelivered()</c>
    /// and the <c>Env.getContextAsDate</c> call (replaced by a local context parse; a missing <c>#Date</c> context is
    /// treated as absent instead of throwing as Java's <c>Optional.of</c> would).
    /// </remarks>
    public MInOut? ReverseIt(bool isAccrual)
    {
        var documentType = MDocType.Get(GetCtx(), C_DocType_ID);
        var currentDate = DateTime.Now;
        var loginDateOptional = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDateOptional ?? currentDate : DateAcct;
        var reversalMovementDate = isAccrual ? reversalDate : MovementDate;
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, documentType.DocBaseType, AD_Org_ID);
        //	Deep Copy
        var reversal = CopyFrom(this, reversalMovementDate, reversalDate,
            C_DocType_ID, IsSOTrx == "Y", false, true, Get_TrxName(), true);

        //	Reverse Line Qty
        var inOutLines = GetLines(true);
        var reversalLines = reversal.GetLines(true);
        for (var i = 0; i < reversalLines.Length; i++)
        {
            var reversalLine = reversalLines[i];
            reversalLine.SetQtyEntered(-(reversalLine.QtyEntered ?? 0m));
            reversalLine.SetMovementQty(-(reversalLine.MovementQty ?? 0m));
            reversalLine.M_AttributeSetInstance_ID = inOutLines[i].M_AttributeSetInstance_ID;
            // Goodwill: store original (voided/reversed) document line
            reversalLine.SetReversalLine_ID(inOutLines[i].M_InOutLine_ID);
            reversalLine.SaveEx();

            inOutLines[i].SetReversalLine_ID(reversalLine.GetID());
            inOutLines[i].SaveEx();

            //	We need to copy MA
            var mas = MInOutLineMA.Get(GetCtx(), inOutLines[i].M_InOutLine_ID, Get_TrxName());
            foreach (var lineMA in mas)
            {
                var reverseLine = new MInOutLineMA(reversalLine, lineMA.M_AttributeSetInstance_ID,
                    -(lineMA.MovementQty ?? 0m));
                reverseLine.SaveEx();
            }
            //	De-Activate Asset
            //Move code to model asset validator to solve build dependence
            /*MAsset asset = MAsset.getFromShipment(getCtx(), sLines[i].getM_InOutLine_ID(), get_TrxName()); ...*/
        }

        //	Reverse/Delete Matching
        if (IsSOTrx != "Y")
        {
            if (!ReverseMatching(reversalDate))
            {
                return null;
            }
        }

        reversal.SetC_Order_ID(C_Order_ID);
        // Set M_RMA_ID
        reversal.M_RMA_ID = M_RMA_ID;
        reversal.AddDescription("{->" + GetDocumentNo() + ")");
        //FR1948157
        reversal.SetReversal_ID(GetM_InOut_ID());
        reversal.SaveEx(Get_TrxName());

        reversal.docsPostProcess = docsPostProcess;
        docsPostProcess = [];
        //
        if (!reversal.ProcessIt(DocActionInterface.ACTION_Complete)
            || reversal.GetDocStatus() != DocActionInterface.STATUS_Completed)
        {
            processMsg = "Reversal ERROR: " + reversal.GetProcessMsg();
            return null;
        }

        reversal.CloseIt();
        reversal.Processing = "N";
        reversal.SetDocStatus(DocActionInterface.STATUS_Reversed);
        reversal.SetDocAction(DocActionInterface.ACTION_None);
        reversal.SaveEx(Get_TrxName());
        //
        AddDescription("(" + reversal.GetDocumentNo() + "<-)");

        //
        // Void Confirmations
        SetDocStatus(DocActionInterface.STATUS_Reversed); // need to set & save docstatus to be able to check it in MInOutConfirm.voidIt()
        SaveEx();
        // GAP: voidConfirmations() - MInOutConfirm.processIt is not ported.

        // GAP: MOrder.updateIsDelivered() is not ported - the Java loop over the orders of the lines is omitted.

        return reversal;
    }

    /// <summary>Reverse Matching.</summary>
    /// <remarks>
    /// Java reverses the <c>MMatchInv</c> and <c>MMatchPO</c> records of this receipt. Neither class is ported, so this
    /// logs and returns <see langword="true"/>; matching records are left untouched (documented gap).
    /// </remarks>
    protected bool ReverseMatching(DateTime? reversalDate)
    {
        Log.Warning("MMatchInv/MMatchPO are not ported - matching reversal skipped for "
                    + GetDocumentNo() + " on " + reversalDate);
        return true;
    }

    /// <summary>Reverse Correction - same date.</summary>
    public bool ReverseCorrectIt()
    {
        Log.Info(ToString());
        // Before reverseCorrect
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(false);
        if (reversal is null)
        {
            return false;
        }

        // After reverseCorrect
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (processMsg is not null)
        {
            return false;
        }

        processMsg = reversal.GetDocumentNo();
        this.SetReversal_ID(reversal.GetM_InOut_ID());
        SetProcessed(true);
        SetDocStatus(DocActionInterface.STATUS_Reversed); //	 may come from void
        SetDocAction(DocActionInterface.ACTION_None);
        return true;
    }

    /// <summary>Reverse Accrual - none.</summary>
    public bool ReverseAccrualIt()
    {
        Log.Info(ToString());
        // Before reverseAccrual
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(true);
        if (reversal is null)
        {
            return false;
        }

        // After reverseAccrual
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (processMsg is not null)
        {
            return false;
        }

        processMsg = reversal.GetDocumentNo();
        SetProcessed(true);
        SetDocStatus(DocActionInterface.STATUS_Reversed); //	 may come from void
        SetDocAction(DocActionInterface.ACTION_None);

        return true;
    }

    /// <summary>Re-activate.</summary>
    public bool ReActivateIt()
    {
        Log.Info(ToString());
        // Before reActivate
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (processMsg is not null)
        {
            return false;
        }

        // After reActivate
        processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (processMsg is not null)
        {
            return false;
        }

        return false;
    }

    /// <inheritdoc />
    PO? DocumentReversalEnabled.ReverseIt(bool isAccrual) => ReverseIt(isAccrual);

    // ---------------------------------------------------------------- counter / drop-ship documents

    /// <summary>Creates a customer shipment for any drop shipment material receipt.</summary>
    private MInOut? CreateDropShipment()
    {
        if (IsSOTrx == "Y" || IsDropShip != "Y" || C_Order_ID == 0)
        {
            return null;
        }

        //	Document Type
        var cDocTypeTargetId = 0;
        var shipmentTypes = MDocType.GetOfDocBaseType(GetCtx(), MDocType.DOCBASETYPE_MaterialDelivery);

        for (var i = 0; i < shipmentTypes.Length; i++)
        {
            if (shipmentTypes[i].IsSOTrx == "Y" && (cDocTypeTargetId == 0 || shipmentTypes[i].IsDefault == "Y"))
            {
                cDocTypeTargetId = shipmentTypes[i].C_DocType_ID;
            }
        }

        //	Deep Copy
        var dropShipment = CopyFrom(this, MovementDate, DateAcct,
            cDocTypeTargetId, IsSOTrx != "Y", false, false, Get_TrxName(), true);

        var linkedOrderId = new X_C_Order(GetCtx(), C_Order_ID, Get_TrxName()).Link_Order_ID;
        if (linkedOrderId != 0)
        {
            dropShipment.SetC_Order_ID(linkedOrderId);

            // get invoice id from linked order
            var invId = new X_C_Order(GetCtx(), linkedOrderId, Get_TrxName()).Get_ValueAsInt(new X_C_Order(GetCtx(), linkedOrderId, Get_TrxName()).GetColumnIndex("C_Invoice_ID"));
            if (invId != 0)
            {
                dropShipment.SetC_Invoice_ID(invId);
            }
        }
        else
        {
            return null;
        }

        dropShipment.C_BPartner_ID = DropShip_BPartner_ID;
        dropShipment.C_BPartner_Location_ID = DropShip_Location_ID;
        dropShipment.AD_User_ID = DropShip_User_ID;
        dropShipment.IsDropShip = "N";
        dropShipment.DropShip_BPartner_ID = 0;
        dropShipment.DropShip_Location_ID = 0;
        dropShipment.DropShip_User_ID = 0;
        dropShipment.SetMovementType(MOVEMENTTYPE_CustomerShipment);

        //	References (Should not be required
        dropShipment.SalesRep_ID = SalesRep_ID;
        dropShipment.Save(Get_TrxName());

        //		Update line order references to linked sales order lines
        var lines = dropShipment.GetLines(true);
        for (var i = 0; i < lines.Length; i++)
        {
            var dropLine = lines[i];
            var ol = new X_C_OrderLine(GetCtx(), dropLine.C_OrderLine_ID, null);
            if (ol.C_OrderLine_ID != 0)
            {
                dropLine.SetC_OrderLine_ID(ol.Link_OrderLine_ID);
                dropLine.SaveEx();
            }
        }

        Log.Fine(dropShipment.ToString());

        dropShipment.SetDocAction(DocActionInterface.ACTION_Complete);
        dropShipment.ProcessIt(DocActionInterface.ACTION_Complete);
        dropShipment.SaveEx();

        return dropShipment;
    }

    /// <summary>Create Counter Document.</summary>
    private MInOut? CreateCounterDoc()
    {
        //	Is this a counter doc ?
        if (Ref_InOut_ID != 0)
        {
            return null;
        }

        //	Org Must be linked to BPartner
        var org = MOrg.Get(GetCtx(), AD_Org_ID);
        var counterC_BPartner_ID = org.GetLinkedC_BPartner_ID(Get_TrxName());
        if (counterC_BPartner_ID == 0)
        {
            return null;
        }

        //	Business Partner needs to be linked to Org
        var bp = new X_C_BPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
        var counterAD_Org_ID = GetAD_OrgBP_ID_Int(bp);
        if (counterAD_Org_ID == 0)
        {
            return null;
        }

        var counterBP = new X_C_BPartner(GetCtx(), counterC_BPartner_ID, Get_TrxName());
        var counterOrgInfo = MOrgInfo.Get(GetCtx(), counterAD_Org_ID, Get_TrxName());
        Log.Info("Counter BP=" + counterBP.Name);

        //	Document Type
        var cDocTypeTargetId = 0;
        var counterDT = MDocTypeCounter.GetCounterDocType(GetCtx(), C_DocType_ID);
        if (counterDT is not null)
        {
            Log.Fine(counterDT.ToString());
            if (counterDT.IsCreateCounter != "Y" || counterDT.IsValid != "Y")
            {
                return null;
            }

            cDocTypeTargetId = counterDT.Counter_C_DocType_ID;
        }
        else //	indirect
        {
            cDocTypeTargetId = MDocTypeCounter.GetCounterDocType_ID(GetCtx(), C_DocType_ID);
            Log.Fine("Indirect C_DocTypeTarget_ID=" + cDocTypeTargetId);
            if (cDocTypeTargetId <= 0)
            {
                return null;
            }
        }

        //	Deep Copy
        var counter = CopyFrom(this, MovementDate, DateAcct,
            cDocTypeTargetId, IsSOTrx != "Y", true, false, Get_TrxName(), true);

        //
        counter.SetAD_Org_ID(counterAD_Org_ID);
        counter.SetM_Warehouse_ID(counterOrgInfo?.M_Warehouse_ID ?? 0);
        //
        // Java calls counter.setBPartner(counterBP), which also copies the ship-to address and contact.
        // MBPartner.setBPartner is not ported; only the business partner itself is copied.
        counter.C_BPartner_ID = counterBP.C_BPartner_ID;

        if (IsDropShip == "Y")
        {
            counter.IsDropShip = "Y";
            counter.DropShip_BPartner_ID = DropShip_BPartner_ID;
            counter.DropShip_Location_ID = DropShip_Location_ID;
            counter.DropShip_User_ID = DropShip_User_ID;
        }

        //	Refernces (Should not be required
        counter.SalesRep_ID = SalesRep_ID;
        counter.Save(Get_TrxName());

        var movementType = counter.MovementType;
        var inTrx = GetMovementSign(movementType) == '+'; //	V+ Vendor Receipt

        //	Update copied lines
        var counterLines = counter.GetLines(true);
        for (var i = 0; i < counterLines.Length; i++)
        {
            var counterLine = counterLines[i];
            counterLine.SetClientOrg(counter);
            counterLine.SetM_Warehouse_ID(counter.M_Warehouse_ID);
            counterLine.SetM_Locator_ID(0);
            counterLine.SetM_Locator_ID(inTrx ? 0m : counterLine.MovementQty ?? 0m);
            //
            counterLine.Save(Get_TrxName());
        }

        Log.Fine(counter.ToString());

        //	Document Action
        if (counterDT is not null)
        {
            if (counterDT.DocAction is not null)
            {
                counter.SetDocAction(counterDT.DocAction);
                counter.ProcessIt(counterDT.DocAction);
                counter.Save(Get_TrxName());
            }
        }

        return counter;
    }

    // ---------------------------------------------------------------- material policy / definite number

    /// <summary>Check Material Policy. Sets line ASI.</summary>
    private void CheckMaterialPolicy(MInOutLine line)
    {
        var no = MInOutLineMA.DeleteInOutLineMA(line.M_InOutLine_ID, Get_TrxName());
        if (no > 0)
        {
            Log.Config("Delete old #" + no);
        }

        //	Incoming Trx
        var movementType = MovementType;
        var inTrx = GetMovementSign(movementType) == '+'; //	V+ Vendor Receipt

        var needSave = false;

        var product = line.GetProduct();

        //	Need to have Location
        if (product is not null
            && line.M_Locator_ID == 0)
        {
            //MWarehouse w = MWarehouse.get(getCtx(), getM_Warehouse_ID());
            line.SetM_Warehouse_ID(M_Warehouse_ID);
            line.SetM_Locator_ID(inTrx ? 0m : line.MovementQty ?? 0m); //	default Locator
            needSave = true;
        }

        //	Attribute Set Instance
        //  Create an  Attribute Set Instance to any receipt FIFO/LIFO
        if (product is not null)
        {
            //Validate Transaction
            if (movementType == MOVEMENTTYPE_CustomerReturns
                || movementType == MOVEMENTTYPE_VendorReceipts)
            {
                MAttributeSetInstance? asi = null;
                //auto balance negative on hand
                var storages = MStorage.GetWarehouse(GetCtx(), M_Warehouse_ID, line.M_Product_ID, 0,
                    null, MProductCategory.MMPOLICY_FiFo == GetMMPolicy(product), false, line.M_Locator_ID,
                    Get_TrxName());
                foreach (var storage in storages)
                {
                    if ((storage.QtyOnHand ?? 0m) < 0m)
                    {
                        asi = new MAttributeSetInstance(GetCtx(), storage.M_AttributeSetInstance_ID, Get_TrxName());
                        break;
                    }
                }

                //always create asi so fifo/lifo work.
                if (asi is null && line.M_AttributeSetInstance_ID == 0)
                {
                    MAttributeSet.ValidateAttributeSetInstanceMandatory(product, X_M_InOutLine.Table_ID, IsSOTrx == "Y",
                        line.M_AttributeSetInstance_ID);
                    asi = MAttributeSetInstance.Create(GetCtx(), product, Get_TrxName());
                    line.M_AttributeSetInstance_ID = asi.M_AttributeSetInstance_ID;
                    Log.Config("New ASI=" + line);
                    needSave = true;
                }
            }
            // Create consume the Attribute Set Instance using policy FIFO/LIFO
            else if (movementType == MOVEMENTTYPE_VendorReturns
                     || movementType == MOVEMENTTYPE_CustomerShipment)
            {
                var mmPolicy = GetMMPolicy(product);
                var minGuaranteeDate = MovementDate;
                var storages = MStorage.GetWarehouse(GetCtx(), M_Warehouse_ID, line.M_Product_ID,
                    line.M_AttributeSetInstance_ID,
                    minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == mmPolicy, true, line.M_Locator_ID,
                    Get_TrxName());
                var qtyToDeliver = line.MovementQty ?? 0m;
                foreach (var storage in storages)
                {
                    if ((storage.QtyOnHand ?? 0m) >= qtyToDeliver)
                    {
                        var ma = new MInOutLineMA(line,
                            storage.M_AttributeSetInstance_ID,
                            qtyToDeliver);
                        ma.SaveEx();
                        qtyToDeliver = 0m;
                    }
                    else
                    {
                        var ma = new MInOutLineMA(line,
                            storage.M_AttributeSetInstance_ID,
                            storage.QtyOnHand);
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
                    //deliver using new asi
                    MAttributeSet.ValidateAttributeSetInstanceMandatory(product, X_M_InOutLine.Table_ID, IsSOTrx == "Y",
                        line.M_AttributeSetInstance_ID);
                    var asi = MAttributeSetInstance.Create(GetCtx(), product, Get_TrxName());
                    var attributeSetInstanceId = asi.M_AttributeSetInstance_ID;
                    var ma = new MInOutLineMA(line, attributeSetInstanceId, qtyToDeliver);
                    ma.SaveEx();
                    Log.Fine("##: " + ma);
                }
            } //	outgoing Trx
        } //	attributeSetInstance

        if (needSave)
        {
            line.SaveEx();
        }
    }

    /// <summary>Set the definite document number after completed.</summary>
    /// <remarks>
    /// The date overwrite is ported. The sequence overwrite cannot be ported because <c>DB.getDocumentNo(...)</c> does
    /// not exist in this port; a warning is logged instead of silently keeping the number.
    /// </remarks>
    private void SetDefiniteDocumentNo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        if (dt.IsOverwriteDateOnComplete == "Y")
        {
            MovementDate = DateTime.Now;
        }

        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            var isOverwrite = !IsReversal() || (IsReversal() && dt.IsCopyDocNoOnReversal != "Y");
            if (isOverwrite)
            {
                // GAP: Java's DB.getDocumentNo(getC_DocType_ID(), get_TrxName(), true, this) is not ported.
                Log.Warning("DB.getDocumentNo is not ported - document number of " + GetDocumentNo() + " is kept");
            }
        }
    }

    // ---------------------------------------------------------------- helpers replacing absent classes

    /// <summary>
    /// Java <c>MProduct.getMMPolicy()</c> (the ported <c>MProduct</c> has no such method): product-category policy,
    /// falling back to the client policy.
    /// </summary>
    private static string? GetMMPolicy(MProduct product)
    {
        var pc = MProductCategory.Get(product.GetCtx(), product.M_Product_Category_ID, product.Get_TrxName());
        var mmPolicy = pc.MMPolicy;
        if (global::Compiere.Util.Util.IsEmpty(mmPolicy))
        {
            mmPolicy = MClient.Get(product.GetCtx()).MMPolicy;
        }

        return mmPolicy;
    }

    /// <summary>
    /// The second character of a movement type (Java <c>getMovementType().charAt(1)</c>; NPE/index behavior kept).
    /// </summary>
    private static char GetMovementSign(string? movementType) => movementType![1];

    /// <summary>Java <c>MInOutConfirm.getConfirmTypeName()</c> through the reference list.</summary>
    private string GetConfirmTypeName(X_M_InOutConfirm confirm)
        => MRefList.GetListName(GetCtx(), CONFIRMTYPE_AD_Reference_ID, confirm.ConfirmType);

    /// <summary>Java <c>MInvoiceLine.getOfInOutLine(MInOutLine)</c> through a generic query.</summary>
    private X_C_InvoiceLine? GetInvoiceLineOfInOutLine(MInOutLine sLine)
    {
        var list = new Query(sLine.GetCtx(), X_C_InvoiceLine.Table_Name, "M_InOutLine_ID=?", sLine.Get_TrxName())
            .SetParameters(sLine.M_InOutLine_ID)
            .List<X_C_InvoiceLine>();

        if (list.Count == 0)
        {
            return null;
        }

        if (list.Count > 1)
        {
            Log.Warning("More than one C_InvoiceLine of " + sLine);
        }

        return list[0];
    }

    /// <summary>Java <c>MOrder.isReturnOrder()</c>: the order's target document type has sub type "RM".</summary>
    private bool IsReturnOrder(int cOrderId)
    {
        if (cOrderId == 0)
        {
            return false;
        }

        var order = new X_C_Order(GetCtx(), cOrderId, Get_TrxName());
        if (order.C_DocTypeTarget_ID == 0)
        {
            return false;
        }

        return DOCSUBTYPESO_ReturnMaterial == MDocType.Get(GetCtx(), order.C_DocTypeTarget_ID).DocSubTypeSO;
    }

    /// <summary>
    /// Java <c>MBPartner.getAD_OrgBP_ID_Int()</c>: the linked organization id of a business partner.
    /// </summary>
    private static int GetAD_OrgBP_ID_Int(X_C_BPartner bp)
        => int.TryParse(bp.AD_OrgBP_ID, NumberStyles.Integer, CultureInfo.InvariantCulture, out var orgId) ? orgId : 0;

    /// <summary>
    /// Java <c>MBPartner.getNotInvoicedAmt(C_BPartner_ID)</c>: the same SQL (including the database
    /// <c>currencyBase</c> function), logged and null on error as in the Java helper.
    /// </summary>
    private static decimal? GetNotInvoicedAmt(int cBPartnerId)
    {
        const string Sql = "SELECT COALESCE(SUM(COALESCE("
                           + "currencyBase((ol.QtyDelivered-ol.QtyInvoiced)*ol.PriceActual,o.C_Currency_ID,o.DateOrdered, o.AD_Client_ID,o.AD_Org_ID) ,0)),0) "
                           + "FROM C_OrderLine ol"
                           + " INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) "
                           + "WHERE o.IsSOTrx='Y' AND Bill_BPartner_ID=?";
        try
        {
            return DB.GetSQLValueBDEx(null, Sql, cBPartnerId);
        }
        catch (Exception ex)
        {
            Log.Severe("getNotInvoicedAmt: " + ex.Message);
            return null;
        }
    }

    /// <summary>
    /// Java <c>MBPartner.getSOCreditStatus(BigDecimal)</c> on a generically loaded business partner: the simulated
    /// credit status when <paramref name="additionalAmt"/> is added.
    /// </summary>
    private string? GetSOCreditStatus(X_C_BPartner bp, decimal? additionalAmt)
    {
        if (additionalAmt is null || additionalAmt == 0m)
        {
            return bp.SOCreditStatus;
        }

        var creditLimit = bp.SO_CreditLimit ?? 0m;
        //	Nothing to do
        if (bp.SOCreditStatus is "X" or "S"
            || creditLimit == 0m)
        {
            return bp.SOCreditStatus;
        }

        //	Above (reduced) Credit Limit
        creditLimit -= additionalAmt ?? 0m;
        var totalOpenBalance = bp.TotalOpenBalance ?? 0m;
        if (creditLimit < totalOpenBalance)
        {
            return "H";
        }

        //	Above Watch Limit
        var watchAmt = creditLimit * MBPGroup.Get(GetCtx(), bp.C_BP_Group_ID).GetCreditWatchRatio();
        if (watchAmt < totalOpenBalance)
        {
            return "W";
        }

        //	is OK
        return "O";
    }

    /// <summary>
    /// Creates the material transaction Java's absent <c>MTransaction(ctx, AD_Org_ID, MovementType, ...)</c> constructor
    /// would create. The columns are the same; the Java class's <c>afterSave</c> cost-detail creation is not ported.
    /// </summary>
    private X_M_Transaction CreateTransaction(int adOrgId, string? movementType, int mLocatorId,
        int mProductId, int mAttributeSetInstanceId, decimal? movementQty, DateTime? movementDate)
    {
        if (mLocatorId == 0)
        {
            throw new ArgumentException("No Locator");
        }

        if (mProductId == 0)
        {
            throw new ArgumentException("No Product");
        }

        var transaction = new X_M_Transaction(GetCtx(), 0, Get_TrxName());
        transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_AD_Org_ID, adOrgId);
        transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_MovementType, movementType);
        transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_Locator_ID, mLocatorId);
        transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_Product_ID, mProductId);
        transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
        //	Can be 0
        if (movementQty is not null)
        {
            transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_MovementQty, movementQty);
        }

        transaction.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_MovementDate, movementDate ?? DateTime.Now);
        return transaction;
    }

    /// <summary>
    /// Java <c>Env.getContextAsDate(ctx, context)</c>, which is not ported: parses the context value with the
    /// invariant culture and returns <see langword="null"/> when it is missing or unparsable.
    /// </summary>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        var value = Env.GetContext(ctx, context);
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    // ---------------------------------------------------------------- constructors

    /// <summary>Standard constructor.</summary>
    public MInOut(IDictionary<string, object?> ctx, int inOutId, string? trxName)
        : base(ctx, inOutId, trxName)
    {
        if (inOutId == 0)
        {
            IsSOTrx = "N";
            MovementDate = DateTime.Now;
            DateAcct = MovementDate;
            DeliveryRule = DELIVERYRULE_Availability;
            DeliveryViaRule = DELIVERYVIARULE_Pickup;
            FreightCostRule = FREIGHTCOSTRULE_FreightIncluded;
            SetDocStatus(DocActionInterface.STATUS_Drafted);
            SetDocAction(DocActionInterface.ACTION_Complete);
            PriorityRule = PRIORITYRULE_Medium;
            NoPackages = 0;
            IsInTransit = "N";
            IsPrinted = "N";
            SendEMail = "N";
            IsInDispute = "N";
            //
            IsApproved = "N";
            SetProcessed(false);
            Processing = "N";
            Posted = "N";
        }
    }

    /// <summary>Load constructor.</summary>
    public MInOut(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Order constructor - create header only.
    /// </summary>
    /// <remarks>Java takes <c>MOrder</c>; the absent class is replaced by <see cref="X_C_Order"/>.</remarks>
    public MInOut(X_C_Order order, int docTypeShipmentId, DateTime? movementDate)
        : this(order.GetCtx(), 0, order.Get_TrxName())
    {
        SetClientOrg(order);
        C_BPartner_ID = order.C_BPartner_ID;
        C_BPartner_Location_ID = order.C_BPartner_Location_ID; //	shipment address
        AD_User_ID = order.AD_User_ID;
        //
        SetM_Warehouse_ID(order.M_Warehouse_ID);
        IsSOTrx = order.IsSOTrx == "Y" ? "Y" : "N";
        if (docTypeShipmentId == 0)
        {
            docTypeShipmentId = DB.GetSQLValue(null,
                "SELECT C_DocTypeShipment_ID FROM C_DocType WHERE C_DocType_ID=?",
                order.C_DocType_ID);
        }

        SetC_DocType_ID(docTypeShipmentId);

        // patch suggested by Armen
        string? movementTypeShipment = null;
        var dtShipment = new MDocType(order.GetCtx(), docTypeShipmentId, order.Get_TrxName());
        if (dtShipment.DocBaseType == MDocType.DOCBASETYPE_MaterialDelivery)
        {
            movementTypeShipment = dtShipment.IsSOTrx == "Y" ? MOVEMENTTYPE_CustomerShipment : MOVEMENTTYPE_VendorReturns;
        }
        else if (dtShipment.DocBaseType == MDocType.DOCBASETYPE_MaterialReceipt)
        {
            movementTypeShipment = dtShipment.IsSOTrx == "Y" ? MOVEMENTTYPE_CustomerReturns : MOVEMENTTYPE_VendorReceipts;
        }

        SetMovementType(movementTypeShipment);

        //	Default - Today
        if (movementDate != null)
        {
            MovementDate = movementDate;
        }

        DateAcct = MovementDate;

        //	Copy from Order
        SetC_Order_ID(order.C_Order_ID);
        DeliveryRule = order.DeliveryRule;
        DeliveryViaRule = order.DeliveryViaRule;
        M_Shipper_ID = order.M_Shipper_ID;
        FreightCostRule = order.FreightCostRule;
        FreightAmt = order.FreightAmt;
        M_FreightCategory_ID = order.M_FreightCategory_ID;
        SalesRep_ID = order.SalesRep_ID;
        //
        C_Activity_ID = order.C_Activity_ID;
        C_Campaign_ID = order.C_Campaign_ID;
        C_Charge_ID = order.C_Charge_ID;
        ChargeAmt = order.ChargeAmt;
        //
        C_Project_ID = order.C_Project_ID;
        SetDateOrdered(order.DateOrdered);
        Description = order.Description;
        POReference = order.POReference;
        SalesRep_ID = order.SalesRep_ID;
        AD_OrgTrx_ID = order.AD_OrgTrx_ID;
        User1_ID = order.User1_ID;
        User2_ID = order.User2_ID;
        User3_ID = order.User3_ID;
        User4_ID = order.User4_ID;
        PriorityRule = order.PriorityRule;
        // Drop shipment
        IsDropShip = order.IsDropShip;
        DropShip_BPartner_ID = order.DropShip_BPartner_ID;
        DropShip_Location_ID = order.DropShip_Location_ID;
        DropShip_User_ID = order.DropShip_User_ID;
    }

    /// <summary>
    /// Invoice constructor - create header only.
    /// </summary>
    /// <remarks>Java takes <c>MInvoice</c>; the absent class is replaced by <see cref="X_C_Invoice"/>.</remarks>
    public MInOut(X_C_Invoice invoice, int C_DocTypeShipment_ID, DateTime? movementDate, int M_Warehouse_ID)
        : this(invoice.GetCtx(), 0, invoice.Get_TrxName())
    {
        SetClientOrg(invoice);
        C_BPartner_ID = invoice.C_BPartner_ID;
        C_BPartner_Location_ID = invoice.C_BPartner_Location_ID; //	shipment address
        AD_User_ID = invoice.AD_User_ID;
        //
        SetM_Warehouse_ID(M_Warehouse_ID);
        IsSOTrx = invoice.IsSOTrx == "Y" ? "Y" : "N";
        SetMovementType(invoice.IsSOTrx == "Y" ? MOVEMENTTYPE_CustomerShipment : MOVEMENTTYPE_VendorReceipts);
        X_C_Order? order = null;
        if (invoice.C_Order_ID != 0)
        {
            order = new X_C_Order(invoice.GetCtx(), invoice.C_Order_ID, invoice.Get_TrxName());
        }

        if (C_DocTypeShipment_ID == 0 && order is not null)
        {
            C_DocTypeShipment_ID = DB.GetSQLValue(null,
                "SELECT C_DocTypeShipment_ID FROM C_DocType WHERE C_DocType_ID=?",
                order.C_DocType_ID);
        }

        if (C_DocTypeShipment_ID != 0)
        {
            SetC_DocType_ID(C_DocTypeShipment_ID);
        }
        else
        {
            SetC_DocType_ID();
        }

        //	Default - Today
        if (movementDate != null)
        {
            MovementDate = movementDate;
        }

        DateAcct = MovementDate;

        //	Copy from Invoice
        SetC_Order_ID(invoice.C_Order_ID);
        SalesRep_ID = invoice.SalesRep_ID;
        //
        C_Activity_ID = invoice.C_Activity_ID;
        C_Campaign_ID = invoice.C_Campaign_ID;
        C_Charge_ID = invoice.C_Charge_ID;
        ChargeAmt = invoice.ChargeAmt;
        //
        C_Project_ID = invoice.C_Project_ID;
        SetDateOrdered(invoice.DateOrdered);
        Description = invoice.Description;
        POReference = invoice.POReference;
        AD_OrgTrx_ID = invoice.AD_OrgTrx_ID;
        User1_ID = invoice.User1_ID;
        User2_ID = invoice.User2_ID;
        User3_ID = invoice.User3_ID;
        User4_ID = invoice.User4_ID;

        if (order is not null)
        {
            DeliveryRule = order.DeliveryRule;
            DeliveryViaRule = order.DeliveryViaRule;
            M_Shipper_ID = order.M_Shipper_ID;
            FreightCostRule = order.FreightCostRule;
            FreightAmt = order.FreightAmt;

            // Drop Shipment
            IsDropShip = order.IsDropShip;
            DropShip_BPartner_ID = order.DropShip_BPartner_ID;
            DropShip_Location_ID = order.DropShip_Location_ID;
            DropShip_User_ID = order.DropShip_User_ID;
        }
    }

    /// <summary>Copy constructor - create header only.</summary>
    public MInOut(MInOut original, int C_DocTypeShipment_ID, DateTime? movementDate)
        : this(original.GetCtx(), 0, original.Get_TrxName())
    {
        SetClientOrg(original);
        C_BPartner_ID = original.C_BPartner_ID;
        C_BPartner_Location_ID = original.C_BPartner_Location_ID; //	shipment address
        AD_User_ID = original.AD_User_ID;
        //
        SetM_Warehouse_ID(original.M_Warehouse_ID);
        IsSOTrx = original.IsSOTrx;
        SetMovementType(original.MovementType);
        if (C_DocTypeShipment_ID == 0)
        {
            SetC_DocType_ID(original.C_DocType_ID);
        }
        else
        {
            SetC_DocType_ID(C_DocTypeShipment_ID);
        }

        //	Default - Today
        if (movementDate != null)
        {
            MovementDate = movementDate;
        }

        DateAcct = MovementDate;

        //	Copy from Order
        SetC_Order_ID(original.C_Order_ID);
        DeliveryRule = original.DeliveryRule;
        DeliveryViaRule = original.DeliveryViaRule;
        M_Shipper_ID = original.M_Shipper_ID;
        FreightCostRule = original.FreightCostRule;
        FreightAmt = original.FreightAmt;
        SalesRep_ID = original.SalesRep_ID;
        //
        C_Activity_ID = original.C_Activity_ID;
        C_Campaign_ID = original.C_Campaign_ID;
        C_Charge_ID = original.C_Charge_ID;
        ChargeAmt = original.ChargeAmt;
        //
        C_Project_ID = original.C_Project_ID;
        SetDateOrdered(original.DateOrdered);
        Description = original.Description;
        POReference = original.POReference;
        SalesRep_ID = original.SalesRep_ID;
        AD_OrgTrx_ID = original.AD_OrgTrx_ID;
        User1_ID = original.User1_ID;
        User2_ID = original.User2_ID;
        User3_ID = original.User3_ID;
        User4_ID = original.User4_ID;

        // DropShipment
        IsDropShip = original.IsDropShip;
        DropShip_BPartner_ID = original.DropShip_BPartner_ID;
        DropShip_Location_ID = original.DropShip_Location_ID;
        DropShip_User_ID = original.DropShip_User_ID;
    }

}
