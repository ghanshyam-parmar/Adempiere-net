using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Process;

/// <summary>
/// Creates an Order from an RMA document.
/// Port of <c>org.adempiere.process.RMACreateOrder</c> (117 Java lines); Java package
/// <c>org.adempiere.process</c> → C# namespace <see cref="Adempiere.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port, including the process contract: <c>prepare()</c> → <see cref="SvrProcess.Prepare"/>,
/// <c>doIt()</c> → <see cref="SvrProcess.DoIt"/> (only those two overrides, as in Java).</para>
/// <para>Language mappings (house rules): <c>java.sql.Timestamp</c>/<c>BigDecimal</c> are not used by this class;
/// <c>IllegalStateException</c> → <see cref="InvalidOperationException"/>; the Java generated/int setters are the
/// ported generated columns for the getter-only pairs, while the members the ported <see cref="MOrder"/>/
/// <see cref="MOrderLine"/> keep as Java-named methods (<c>setC_BPartner_ID</c>, <c>setC_BPartner_Location_ID</c>,
/// <c>setAD_User_ID</c>, <c>setM_PriceList_ID</c>, <c>setM_AttributeSetInstance_ID</c>, <c>setC_UOM_ID</c>,
/// <c>setM_Warehouse_ID</c>, <c>setC_Currency_ID</c>, <c>setQty</c>, <c>setPrice</c>) are called with those same
/// names.</para>
/// <para><b>Y/N flag</b>: Java's <c>setIsSOTrx(originalOrder.isSOTrx())</c> is the generated Y/N string column, so it is
/// written as <c>originalOrder.isSOTrx() ? "Y" : "N"</c> — the same substitution the ported <see cref="MOrder"/> uses
/// internally.</para>
/// <para>Generated-row properties (<c>AD_Org_ID</c>, <c>Bill_BPartner_ID</c>, <c>Bill_Location_ID</c>,
/// <c>Bill_User_ID</c>, <c>SalesRep_ID</c>, <c>M_Warehouse_ID</c>, <c>C_DocTypeTarget_ID</c>,
/// <c>C_PaymentTerm_ID</c>, <c>DeliveryRule</c>, <c>M_Product_ID</c>, <c>C_Tax_ID</c>, <c>C_Project_ID</c>,
/// <c>C_Activity_ID</c>, <c>C_Campaign_ID</c>, <c>Qty</c>, <c>Amt</c>, <c>C_Order_ID</c>) stand for the Java generated
/// getters/setters of the same columns.</para>
/// </remarks>
public class RMACreateOrder : SvrProcess
{
    /// <summary>RMA id.</summary>
    private int rmaId = 0;

    /// <inheritdoc />
    protected override void Prepare()
    {
        rmaId = GetRecord_ID();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        // Load RMA
        var rma = new MRMA(GetCtx(), rmaId, Get_TrxName());

        // Load Original Order
        MOrder? originalOrder = rma.GetOriginalOrder();

        if (rma.GetID() == 0)
        {
            throw new Exception("No RMA defined");
        }

        if (originalOrder is null)
        {
            throw new Exception("Could not load the original order");
        }

        // Create new order and set the different values based on original order/RMA doc
        var order = new MOrder(GetCtx(), 0, Get_TrxName());
        order.AD_Org_ID = rma.GetAD_Org_ID();
        order.setC_BPartner_ID(originalOrder.C_BPartner_ID);
        order.setC_BPartner_Location_ID(originalOrder.C_BPartner_Location_ID);
        order.setAD_User_ID(originalOrder.AD_User_ID);
        order.Bill_BPartner_ID = originalOrder.Bill_BPartner_ID;
        order.Bill_Location_ID = originalOrder.Bill_Location_ID;
        order.Bill_User_ID = originalOrder.Bill_User_ID;
        order.SalesRep_ID = rma.SalesRep_ID;
        order.setM_PriceList_ID(originalOrder.M_PriceList_ID);
        order.IsSOTrx = originalOrder.isSOTrx() ? "Y" : "N";
        order.M_Warehouse_ID = originalOrder.M_Warehouse_ID;
        order.C_DocTypeTarget_ID = originalOrder.C_DocTypeTarget_ID;
        order.C_PaymentTerm_ID = originalOrder.C_PaymentTerm_ID;
        order.DeliveryRule = originalOrder.DeliveryRule;

        if (!order.Save())
        {
            throw new InvalidOperationException("Could not create order");
        }

        MRMALine[] lines = rma.GetLines(true);

        foreach (var line in lines)
        {
            if (line.GetShipLine() is not null && line.GetShipLine()!.C_OrderLine_ID != 0)
            {
                // Create order lines if the RMA Doc line has a shipment line 
                var orderLine = new MOrderLine(order);
                var originalOLine = new MOrderLine(GetCtx(), line.GetShipLine()!.C_OrderLine_ID, null);
                orderLine.AD_Org_ID = line.GetAD_Org_ID();
                orderLine.M_Product_ID = originalOLine.M_Product_ID;
                orderLine.setM_AttributeSetInstance_ID(originalOLine.M_AttributeSetInstance_ID);
                orderLine.setC_UOM_ID(originalOLine.C_UOM_ID);
                orderLine.C_Tax_ID = originalOLine.C_Tax_ID;
                orderLine.setM_Warehouse_ID(originalOLine.M_Warehouse_ID);
                orderLine.setC_Currency_ID(originalOLine.C_Currency_ID);
                orderLine.setQty(line.Qty);
                orderLine.C_Project_ID = originalOLine.C_Project_ID;
                orderLine.C_Activity_ID = originalOLine.C_Activity_ID;
                orderLine.C_Campaign_ID = originalOLine.C_Campaign_ID;
                orderLine.setPrice();
                orderLine.setPrice(line.Amt);

                if (!orderLine.Save())
                {
                    throw new InvalidOperationException("Could not create Order Line");
                }
            }
        }

        rma.SetC_Order_ID(order.C_Order_ID);
        if (!rma.Save())
        {
            throw new InvalidOperationException("Could not update RMA document");
        }

        return "Order Created: " + order.GetDocumentNo();
    }
}
