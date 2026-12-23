using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Order (RMA) Create From, used for the (SBP_OrderCreateFromRMA) Smart Browse process.
/// Port of <c>org.spin.process.OrderRMACreateFrom</c> (134 lines) plus its generated parent
/// <c>org.spin.process.OrderRMACreateFromAbstract</c> (52 lines, ported in
/// <see cref="OrderRMACreateFromAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>RoundingMode.HALF_DOWN</c> → <see cref="Math.Round(decimal,int,MidpointRounding)"/> with
/// <see cref="MidpointRounding.ToZero"/> (the CLR midpoint rule closest to HALF_DOWN); <c>AtomicInteger</c> →
/// <see cref="int"/> and <c>AtomicBoolean.compareAndSet(false, true)</c> → a plain <see cref="bool"/> (the loop is
/// synchronous); <c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>, <c>0m</c> is used.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>order.isProcessed()</c> is private in the ported <see cref="MOrder"/>; the generated <c>Processed</c> flag is
/// compared with <c>"Y"</c> (the same substitution the ported <c>InOutRMACreateFrom</c> uses for
/// <c>inout.isProcessed()</c>).</item>
/// <item><c>inOutLine.getC_OrderLine()</c> and <c>invoiceLine.getC_OrderLine()</c> are generated navigation getters that
/// the C# generator does not emit; the source order line is loaded from <c>C_OrderLine_ID</c> with the
/// <see cref="MOrderLine"/> constructor — the same record the Java getter resolves. A zero id yields <see langword="null"/>
/// in Java and would NPE on <c>getParent()</c>; the port keeps that failure mode with the null-forgiving operator.</item>
/// <item><c>orderLine.setRef_InOutLine(inOutLine)</c>/<c>orderLine.setRef_InvoiceLine(invoiceLine)</c> are documented as
/// omitted in the ported <see cref="MOrderLine"/> (they were gated on the shipment/invoice line models). The port writes
/// the reference id column through the public <see cref="Compiere.Model.PO.Set_ValueOfColumn"/> — the cross-instance
/// equivalent of Java's generated setter, never the protected <c>Set_ValueNoCheck</c> of another instance. The rest of the
/// Java method (copying charge/product/ASI/UOM/accounting dimensions and the price list/entered/actual/tax values from the
/// referenced line) is not reproduced; it is reported as an omission of this port.</item>
/// <item><c>order.setAD_OrgTrx_ID/setC_Project_ID/setC_Campaign_ID/setC_Activity_ID/setUser1..4_ID</c> are generated column
/// setters; the port assigns the generated properties. <c>order.setM_PriceList_ID</c> is the ported
/// <see cref="MOrder.setM_PriceList_ID"/>.</item>
/// <item><c>orderLine.setM_Product_ID(id, uom)</c>, <c>setC_Charge_ID</c>, <c>setQty</c>, <c>setQtyOrdered</c>,
/// <c>setC_UOM_ID</c> are the ported <see cref="MOrderLine"/> members (Java-named because they override/set generated
/// columns).</item>
/// </list>
/// </remarks>
public class OrderRMACreateFrom : OrderRMACreateFromAbstract
{
    /// <inheritdoc />
    protected override string? DoIt()
    {
        // Valid Record Identifier
        if (GetRecord_ID() == 0)
        {
            return "@C_Order_ID@ @NotFound@";
        }

        //	Get Shipment
        var order = new MOrder(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (order.Processed == "Y")
        {
            return "@C_Order_ID@ @Processed@";
        }

        var created = 0;
        var isHeaderUpdated = false;
        var recordIds = GetSelectionKeys();
        //	Loop
        foreach (var key in recordIds!)
        {
            // variable values
            var productId = GetSelectionAsInt(key, "CF_M_Product_ID");
            var chargeId = GetSelectionAsInt(key, "CF_C_Charge_ID");
            var uomId = GetSelectionAsInt(key, "CF_C_UOM_ID");
            var qtyEntered = GetSelectionAsBigDecimal(key, "CF_QtyEntered") ?? 0m; // Qty
            // If a locator is specified on the product, choose that otherwise default locator
            log.Fine("Line QtyEntered=" + qtyEntered
                     + ", Product=" + productId
                     + ", Key=" + key);

            //	Create new Invoice Line
            var orderLine = new MOrderLine(order);
            decimal? qtyOrdered = null;
            //	Precision of Qty UOM
            var precision = 2;
            if (productId > 0)
            {
                var product = MProduct.Get(Env.GetCtx(), productId);
                if (product is not null)
                {
                    orderLine.setM_Product_ID(product.M_Product_ID, uomId);
                    precision = product.GetUOMPrecision();
                    if (product.C_UOM_ID != uomId)
                    {
                        qtyEntered = Math.Round(qtyEntered, precision, MidpointRounding.ToZero);
                        qtyOrdered = MUOMConversion.ConvertProductFrom(Env.GetCtx(), productId, uomId, qtyEntered);
                    }
                }
            }
            else if (chargeId != 0)
            {
                orderLine.setC_Charge_ID(chargeId);
            }

            //
            qtyEntered = Math.Round(qtyEntered, precision, MidpointRounding.ToZero);
            if (qtyOrdered is null)
            {
                qtyOrdered = qtyEntered;
            }

            var inOutLine = new MInOutLine(GetCtx(), key, Get_TrxName());
            //	Get source Order
            var sourceOrderLineId = inOutLine.C_OrderLine_ID;
            var sourceOrderLine = sourceOrderLineId == 0
                ? null
                : new MOrderLine(GetCtx(), sourceOrderLineId, Get_TrxName());
            //	Change header
            if (!isHeaderUpdated)
            {
                isHeaderUpdated = true;
                var sourceOrder = sourceOrderLine!.getParent();
                if (sourceOrder.AD_OrgTrx_ID != 0)
                {
                    order.AD_OrgTrx_ID = sourceOrder.AD_OrgTrx_ID;
                }

                if (sourceOrder.C_Project_ID != 0)
                {
                    order.C_Project_ID = sourceOrder.C_Project_ID;
                }

                if (sourceOrder.C_Campaign_ID != 0)
                {
                    order.C_Campaign_ID = sourceOrder.C_Campaign_ID;
                }

                if (sourceOrder.C_Activity_ID != 0)
                {
                    order.C_Activity_ID = sourceOrder.C_Activity_ID;
                }

                if (sourceOrder.User1_ID != 0)
                {
                    order.User1_ID = sourceOrder.User1_ID;
                }

                if (sourceOrder.User2_ID != 0)
                {
                    order.User2_ID = sourceOrder.User2_ID;
                }

                if (sourceOrder.User3_ID != 0)
                {
                    order.User3_ID = sourceOrder.User3_ID;
                }

                if (sourceOrder.User4_ID != 0)
                {
                    order.User4_ID = sourceOrder.User4_ID;
                }

                order.setM_PriceList_ID(sourceOrder.M_PriceList_ID);
                order.SaveEx();
            }

            //	Set Reference
            orderLine.Set_ValueOfColumn(MOrderLine.COLUMNNAME_Ref_InOutLine_ID, inOutLine.M_InOutLine_ID);
            //	Set quantity
            orderLine.setQty(qtyEntered);							//	Movement/Entered
            orderLine.setQtyOrdered(qtyOrdered);
            orderLine.setC_UOM_ID(uomId);
            //	Save
            orderLine.SaveEx();
            //	Add to created
            created = created + 1;
        }

        return "@Created@ " + created;
    }
}
