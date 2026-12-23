using System.Text;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Create Order From Return Order, used for the (SBP_C_Order_Return_CreateOrder) Smart Browse process.
/// Port of <c>org.spin.process.CreateOrderFromReturnOrder</c> (172 lines) plus its generated parent
/// <c>org.spin.process.CreateOrderFromReturnOrderAbstract</c> (98 lines, ported in
/// <see cref="CreateOrderFromReturnOrderAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>RoundingMode.HALF_DOWN</c> → <see cref="Math.Round(decimal,int,MidpointRounding)"/> with
/// <see cref="MidpointRounding.ToZero"/> (the CLR midpoint rule closest to HALF_DOWN); <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>Hashtable&lt;Integer, MOrder&gt;</c> → <see cref="Dictionary{TKey,TValue}"/>;
/// <c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>, <c>0m</c> is used; <c>getSelectionKeys()</c> →
/// <see cref="Compiere.Process.SvrProcess.GetSelectionKeys"/>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>MOrder.ACTION_Complete</c> → <see cref="DocAction.ACTION_Complete"/>: the generated <c>DOCACTION_*</c>
/// constants are not emitted by the C# generator (same substitution as the ported <c>PaymentIdentify</c>).</item>
/// <item><c>order.setDateOrdered/setDatePromised/setIsSOTrx/setDocStatus</c> are generated column setters; the port
/// assigns the generated <c>DateOrdered</c>/<c>DatePromised</c>/<c>IsSOTrx</c>/<c>DocStatus</c> properties (flag columns
/// hold <c>"Y"</c>/<c>"N"</c>). <c>order.setProcessed(false)</c> and <c>order.setDocAction(...)</c> are the ported
/// <see cref="MOrder"/> methods.</item>
/// <item><c>order.setDocumentNo(null)</c> and <c>order.setC_DocType_ID(...)</c>: those generated setters are not emitted
/// (the columns are getter-only), so the public <see cref="PO.Set_ValueOfColumn"/> is used — the cross-instance equivalent
/// of the Java generated setter, never the protected <c>Set_ValueNoCheck</c> of another instance.</item>
/// <item><c>returnOrder.getC_BPartner()</c> (generated navigation getter) is not emitted; the port loads the partner from
/// <c>C_BPartner_ID</c> with the <see cref="MBPartner"/> constructor, the same record the Java getter resolves.</item>
/// <item><c>order.processIt(getDocAction())</c> is not reproduced: the ported <see cref="MOrder"/> does not implement
/// <see cref="DocAction"/>, so <see cref="Compiere.Process.Batch.DocumentEngine"/> cannot drive it (the same gap the ported
/// <c>ImportOrder</c> documents). <c>setDocAction</c> stores the requested action in the <c>DocAction</c> column, and the
/// order is saved, but no document-status workflow is executed; the Java <c>processIt</c> failure branch
/// (<c>@ProcessFailed@</c> log) is therefore unreachable.</item>
/// </list>
/// </remarks>
public class CreateOrderFromReturnOrder : CreateOrderFromReturnOrderAbstract
{
    /// <summary>Created orders by return-order id.</summary>
    private Dictionary<int, MOrder> orders = null!;

    /// <summary>Created counter.</summary>
    private int created;

    /// <summary>Generated documents.</summary>
    private readonly StringBuilder generatedDocuments = new();

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (global::Compiere.Util.Util.IsEmpty(GetDocAction()))
        {
            SetDocAction(DocAction.ACTION_Complete);
        }

        orders = new Dictionary<int, MOrder>();
        var recordIds = GetSelectionKeys();
        //	Loop
        foreach (var key in recordIds!)
        {
            // variable values
            var returnOrderLine = new MOrderLine(GetCtx(), key, Get_TrxName());
            var uomId = GetSelectionAsInt(key, "CO_C_UOM_ID");
            var qtyEntered = GetSelectionAsBigDecimal(key, "CO_QtyEntered") ?? 0m; // Qty
            // If a locator is specified on the product, choose that otherwise default locator
            log.Fine("Line QtyEntered=" + qtyEntered
                     + ", Product=" + returnOrderLine.M_Product_ID
                     + ", Key=" + key);
            CreateOrder(returnOrderLine, qtyEntered, uomId);
        }

        //
        ProcessingOrders();
        //
        return "@Created@ " + created + (generatedDocuments.Length > 0 ? " [" + generatedDocuments + "]" : "");
    }

    /// <summary>
    /// Create Order from Return Order.
    /// </summary>
    /// <param name="returnOrderLine">Return order line.</param>
    /// <param name="qtyEntered">Quantity entered.</param>
    /// <param name="uomId">UOM id.</param>
    private void CreateOrder(MOrderLine returnOrderLine, decimal qtyEntered, int uomId)
    {
        var order = GetOrder(returnOrderLine);
        var orderLine = new MOrderLine(order);
        orderLine.setC_UOM_ID(uomId);
        //
        decimal? qtyOrdered = null;
        //	Precision of Qty UOM
        var precision = 2;
        if (returnOrderLine.M_Product_ID > 0)
        {
            var product = MProduct.Get(Env.GetCtx(), returnOrderLine.M_Product_ID);
            if (product is not null)
            {
                orderLine.setM_Product_ID(product.M_Product_ID, uomId);
                precision = product.GetUOMPrecision();
                if (product.C_UOM_ID != uomId)
                {
                    qtyEntered = Math.Round(qtyEntered, precision, MidpointRounding.ToZero);
                    qtyOrdered = MUOMConversion.ConvertProductFrom(Env.GetCtx(), returnOrderLine.M_Product_ID, uomId,
                        qtyEntered);
                }
            }
        }
        else if (returnOrderLine.C_Charge_ID != 0)
        {
            orderLine.setC_Charge_ID(returnOrderLine.C_Charge_ID);
        }

        //
        qtyEntered = Math.Round(qtyEntered, precision, MidpointRounding.ToZero);
        if (qtyOrdered is null)
        {
            qtyOrdered = qtyEntered;
        }

        orderLine.setQtyEntered(qtyEntered);
        orderLine.setQtyOrdered(qtyOrdered);
        orderLine.Ref_OrderLine_ID = returnOrderLine.C_OrderLine_ID;
        orderLine.SaveEx();
    }

    /// <summary>
    /// Create Order header.
    /// </summary>
    /// <param name="orderLine">Sales Order Line.</param>
    /// <returns>The order header.</returns>
    private MOrder GetOrder(MOrderLine orderLine)
    {
        if (orders.TryGetValue(orderLine.C_Order_ID, out var currentOrder))
        {
            return currentOrder;
        }

        var returnOrder = orderLine.getParent();
        var order = new MOrder(GetCtx(), 0, Get_TrxName());
        PO.CopyValues(returnOrder, order);
        order.DateOrdered = GetDateOrdered();
        order.DatePromised = GetDateOrdered();
        order.addDescription(Msg.ParseTranslation(GetCtx(), "@Created@ @From@ " + returnOrder.DocumentNo));
        order.Set_ValueOfColumn(MOrder.COLUMNNAME_DocumentNo, null);
        if (GetDocTypeTargetId() > 0)
        {
            order.Set_ValueOfColumn(MOrder.COLUMNNAME_C_DocType_ID, GetDocTypeTargetId());
        }
        else
        {
            order.setC_DocTypeTarget_ID();
        }

        order.setBPartner(new MBPartner(GetCtx(), returnOrder.C_BPartner_ID, Get_TrxName()));
        order.Ref_Order_ID = returnOrder.C_Order_ID;
        order.setDocAction(GetDocAction());
        order.DocStatus = DocAction.STATUS_Drafted;
        order.setProcessed(false);
        order.IsSOTrx = returnOrder.isSOTrx() ? "Y" : "N";
        order.SaveEx();
        orders[returnOrder.C_Order_ID] = order;
        return order;
    }

    /// <summary>
    /// Add Document Info for message to return.
    /// </summary>
    /// <param name="documentInfo">Document info.</param>
    private void AddToMessage(string? documentInfo)
    {
        if (generatedDocuments.Length > 0)
        {
            generatedDocuments.Append(", ");
        }

        //
        generatedDocuments.Append(documentInfo);
    }

    /// <summary>
    /// Process Orders.
    /// </summary>
    private void ProcessingOrders()
    {
        if (orders is null)
        {
            return;
        }

        foreach (var entry in orders)
        {
            var order = entry.Value;
            order.setDocAction(GetDocAction());
            //	Gap: Java calls order.processIt(getDocAction()); the ported MOrder does not implement DocAction, so
            //	DocumentEngine cannot drive it (see the type remarks). The action is already stored in the DocAction
            //	column by setDocAction and persisted by saveEx, but no document workflow runs.
            order.SaveEx();
            created++;
            AddToMessage(order.DocumentNo);
        }
    }
}
