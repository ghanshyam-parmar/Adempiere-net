using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;

namespace Adempiere.Spin.Process;

/// <summary>
/// Material Return Create From Return Order, used for the (SBP_InOutCreateFromRMA) Smart Browse process.
/// Port of <c>org.spin.process.InOutRMACreateFrom</c> (184 lines) plus its generated parent
/// <c>org.spin.process.InOutRMACreateFromAbstract</c> (67 lines, ported in
/// <see cref="InOutRMACreateFromAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>AtomicInteger</c> → <see cref="int"/> (the loop is synchronous, so the two counters stay plain locals);
/// <c>List&lt;Integer&gt;</c> selection → <see cref="Compiere.Process.SvrProcess.GetSelectionKeys"/>.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>inout.isProcessed()</c> is not exposed by the ported <see cref="MInOut"/>; the generated
/// <c>Processed</c> column flag is compared with <c>"Y"</c> (<c>"Y".equals(getProcessed())</c> in Java).</item>
/// <item><c>inout.getM_Warehouse()</c> is not exposed by the ported <see cref="MInOut"/>; the equivalent
/// <see cref="MWarehouse"/> is loaded from <c>inout.M_Warehouse_ID</c>. Java would dereference the missing warehouse
/// inside <c>MLocator.getDefault</c>, so the port passes the value through the null-forgiving operator there.</item>
/// <item><c>MLocator.get(ctx, id)</c>/<c>MLocator.getDefault(warehouse)</c> → the ported null-returning
/// <see cref="MLocator.Get(IDictionary{string,object?},int)"/>/<see cref="MLocator.GetDefault(MWarehouse)"/>; the
/// <c>null</c> checks are Java's.</item>
/// <item><c>qtyEntered.setScale(precision, RoundingMode.HALF_DOWN)</c> → <see cref="Math.Round(decimal,int,MidpointRounding)"/>
/// with <see cref="MidpointRounding.ToZero"/> (the CLR midpoint rule closest to HALF_DOWN); an unset selection value
/// would NPE in Java and reads <c>?? 0m</c> here. <c>divide(..., 12, RoundingMode.HALF_UP)</c> →
/// <see cref="MidpointRounding.AwayFromZero"/> with scale 12.</item>
/// <item><c>product.getUOMPrecision()</c>: <c>MProduct.get</c> returns <see langword="null"/> when the product is
/// missing and Java dereferences it, so the port uses the null-forgiving operator (same failure point).</item>
/// <item>The generated boolean columns are <c>string?</c> holding <c>"Y"</c>/<c>"N"</c>, so
/// <c>order.isDropShip()</c> becomes <c>order.IsDropShip == "Y"</c> and the flag assignment stores <c>"Y"</c>.</item>
/// <item><c>inOutLine.setM_Product_ID(productId, uomId)</c>/<c>setQty</c>/<c>setMovementQty</c>/<c>setC_UOM_ID</c>/
/// <c>setM_Locator_ID</c>/<c>setC_OrderLine_ID</c> are the ported <see cref="MInOutLine"/> methods; the remaining
/// <c>set*</c> calls are generated column properties (public <c>Set_Value</c>), never the protected
/// <c>Set_ValueNoCheck</c> of another instance.</item>
/// </list>
/// </remarks>
public class InOutRMACreateFrom : InOutRMACreateFromAbstract
{
    /// <summary>
    /// Get a valid locator.
    /// </summary>
    /// <param name="locatorId">Locator id.</param>
    /// <param name="defaultLocator">Default locator.</param>
    /// <returns>The valid locator id.</returns>
    private int GetValidLocator(int locatorId, MLocator? defaultLocator)
    {
        // If a locator is specified on the product, choose that otherwise default locator
        if (GetLocatorId() != 0)
        {
            locatorId = GetLocatorId();
        }

        //	Validate Locator
        if (locatorId != 0)
        {
            var locator = MLocator.Get(GetCtx(), locatorId);
            //	Set from default if it is distinct
            if (locator is null)
            {
                locatorId = 0;
            }
            else if (defaultLocator is not null
                     && locator.M_Warehouse_ID != defaultLocator.M_Warehouse_ID)
            {
                locatorId = 0;
            }
        }

        //	Valid locator
        if (locatorId == 0)
        {
            if (defaultLocator is not null)
            {
                locatorId = defaultLocator.M_Locator_ID;
            }
            else
            {
                throw new AdempiereException("@M_Locator_ID@ @NotFound@");
            }
        }

        //	Return
        return locatorId;
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        // Valid Record Identifier
        if (GetRecord_ID() == 0)
        {
            return "@M_InOut_ID@ @NotFound@";
        }

        //	Get Shipment
        var inout = new MInOut(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (inout.Processed == "Y")
        {
            return "@M_InOut_ID@ @Processed@";
        }

        var referenceId = 0;
        var created = 0;
        log.Config(inout + ", C_Locator_ID=" + GetLocatorId());
        //	Get Default Locator
        var defaultLocator = MLocator.GetDefault(MWarehouse.Get(GetCtx(), inout.M_Warehouse_ID)!);
        var recordIds = GetSelectionKeys();
        //	Loop
        foreach (var key in recordIds!)
        {
            // variable values
            var productId = GetSelectionAsInt(key, "CF_M_Product_ID");
            var chargeId = GetSelectionAsInt(key, "CF_C_Charge_ID");
            var uomId = GetSelectionAsInt(key, "CF_C_UOM_ID");
            var locatorId = GetSelectionAsInt(key, "CF_M_Locator_ID");
            var qtyEntered = GetSelectionAsBigDecimal(key, "CF_QtyEntered"); // Qty
            // If a locator is specified on the product, choose that otherwise default locator
            locatorId = GetValidLocator(locatorId, defaultLocator);
            //	Precision of Qty UOM
            var precision = 2;
            if (productId != 0)
            {
                var product = MProduct.Get(GetCtx(), productId);
                precision = product!.GetUOMPrecision();
            }

            qtyEntered = Math.Round(qtyEntered ?? 0m, precision, MidpointRounding.ToZero);
            //
            log.Fine("Line QtyEntered=" + qtyEntered
                     + ", Product=" + productId
                     + ", Key=" + key);

            //	Create new InOut Line
            var inOutLine = new MInOutLine(inout);
            inOutLine.SetM_Product_ID(productId, uomId); //	Line UOM
            inOutLine.SetQty(qtyEntered); //	Movement/Entered
            //
            var orderLine = new MOrderLine(GetCtx(), key, Get_TrxName());
            //	Set reference
            referenceId = orderLine.C_Order_ID;
            //
            inOutLine.SetC_OrderLine_ID(key);
            if ((orderLine.QtyEntered ?? 0m) != (orderLine.QtyOrdered ?? 0m))
            {
                inOutLine.SetMovementQty(Math.Round(
                    (qtyEntered ?? 0m)
                    * (orderLine.QtyOrdered ?? 0m)
                    / (orderLine.QtyEntered ?? 0m), 12, MidpointRounding.AwayFromZero));
                inOutLine.SetC_UOM_ID(orderLine.C_UOM_ID);
            }

            inOutLine.M_AttributeSetInstance_ID = orderLine.M_AttributeSetInstance_ID;
            inOutLine.Description = orderLine.GetDescription();
            //
            inOutLine.C_Project_ID = orderLine.C_Project_ID;
            inOutLine.C_ProjectPhase_ID = orderLine.C_ProjectPhase_ID;
            inOutLine.C_ProjectTask_ID = orderLine.C_ProjectTask_ID;
            inOutLine.C_Activity_ID = orderLine.C_Activity_ID;
            inOutLine.C_Campaign_ID = orderLine.C_Campaign_ID;
            inOutLine.AD_OrgTrx_ID = orderLine.AD_OrgTrx_ID;
            inOutLine.User1_ID = orderLine.User1_ID;
            inOutLine.User2_ID = orderLine.User2_ID;
            inOutLine.User3_ID = orderLine.User3_ID;
            inOutLine.User4_ID = orderLine.User4_ID;
            //	Set Charge
            if (chargeId != 0)
            {
                inOutLine.C_Charge_ID = chargeId;
            }

            // Set locator
            inOutLine.SetM_Locator_ID(locatorId);
            inOutLine.SaveEx();
            //	Add to created
            created = created + 1;
        }

        //	Add reference to Order / Invoice / RMA
        AddReference(inout, referenceId);
        //
        return "@Created@ " + created;
    }

    /// <summary>
    /// Add Reference to Order.
    /// </summary>
    /// <param name="inout">Shipment/receipt.</param>
    /// <param name="referenceId">Order id.</param>
    private void AddReference(MInOut inout, int referenceId)
    {
        //	Valid Reference
        if (referenceId == 0)
        {
            return;
        }

        var order = new MOrder(GetCtx(), referenceId, Get_TrxName());
        inout.SetC_Order_ID(order.C_Order_ID);
        inout.AD_OrgTrx_ID = order.AD_OrgTrx_ID;
        inout.C_Project_ID = order.C_Project_ID;
        inout.C_Campaign_ID = order.C_Campaign_ID;
        inout.C_Activity_ID = order.C_Activity_ID;
        inout.User1_ID = order.User1_ID;
        inout.User2_ID = order.User2_ID;
        inout.User3_ID = order.User3_ID;
        inout.User4_ID = order.User4_ID;
        //	For Drop Ship
        if (order.IsDropShip == "Y")
        {
            inout.SetM_Warehouse_ID(order.M_Warehouse_ID);
            inout.IsDropShip = "Y";
            inout.DropShip_BPartner_ID = order.DropShip_BPartner_ID;
            inout.DropShip_Location_ID = order.DropShip_Location_ID;
            inout.DropShip_User_ID = order.DropShip_User_ID;
        }

        //	Save
        inout.SaveEx();
    }
}
