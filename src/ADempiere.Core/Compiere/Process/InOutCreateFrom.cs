using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;

namespace Compiere.Process;

/// <summary>
/// Generated Process for (In Out Create From).
/// Line-for-line port of <c>org.compiere.process.InOutCreateFrom</c> (287 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Absent *Abstract parent — folded here:</b> Java extends the generated
/// <c>InOutCreateFromAbstract</c> (67 lines: the <c>M_Locator_ID</c> parameter constant, the <c>locatorId</c> field,
/// the <c>prepare()</c> body that assigns it from the parameter, and its getter/setter plus the process identity
/// accessors). That parent is not on disk as a separate port, so its still-used members are folded into this class:
/// <see cref="M_LOCATOR_ID"/>, the <see cref="locatorId"/> field, <see cref="Prepare"/> (the parent's parameter read)
/// and <see cref="GetLocatorId"/>. The parent's unused <c>setLocatorId(int)</c> setter and its
/// <c>getProcessId()</c>/<c>getProcessValue()</c>/<c>getProcessName()</c> identity accessors are omitted (no unused
/// members).</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>;
/// <c>log.config</c>/<c>log.fine</c> → <see cref="CLogger.Config(string)"/>/<see cref="CLogger.Fine(string)"/>;
/// <c>java.math.BigDecimal</c> → <see cref="decimal"/>; <c>RoundingMode.HALF_DOWN</c> →
/// <see cref="RoundHalfDown(decimal,int)"/> (nearest, ties toward zero — the .NET
/// <see cref="MidpointRounding"/> enum has no exact equivalent) and <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/> through <see cref="Math.Round(decimal,int,MidpointRounding)"/>;
/// <c>AtomicInteger</c> → plain <see cref="int"/> locals (the Java body is single-threaded);
/// <c>list.stream().forEach(lambda)</c> → <c>foreach</c>; <c>AdempiereException</c> →
/// <see cref="AdempiereException"/>.</para>
/// <para><b>Java selection APIs</b>: <c>getSelectionKeys()</c> → <see cref="SvrProcess.GetSelectionKeys"/> (the ported
/// <c>List&lt;int&gt;</c> is nullable only before parameters are loaded, so it is unwrapped with <c>!</c> exactly where
/// Java assumes a non-null list); <c>getSelectionAsInt</c>/<c>getSelectionAsString</c>/
/// <c>getSelectionAsBigDecimal</c> keep their Java signatures.</para>
/// <para><b>Absent dependencies — documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>inout.getM_Warehouse()</c> is the generated <c>I_M_Warehouse</c> reference accessor in Java; the C#
/// generated row does not emit it, so the warehouse is resolved with <see cref="MWarehouse.Get"/> on
/// <c>inout.M_Warehouse_ID</c> (the same record the generated accessor returns).</item>
/// <item><c>MLocator.getDefault((MWarehouse) …)</c> → <see cref="MLocator.GetDefault(MWarehouse)"/>;
/// <c>MLocator.get(ctx, id)</c> → <see cref="MLocator.Get(IDictionary{string,object?},int)"/> (null when missing, like
/// Java) and the generated <c>getM_Warehouse_ID()</c>/<c>getM_Locator_ID()</c> are the <c>M_Warehouse_ID</c>/
/// <c>M_Locator_ID</c> properties.</item>
/// <item><c>MProduct.get(ctx, id)</c> → <see cref="MProduct.Get(IDictionary{string,object?},int)"/> (nullable) and
/// <c>getUOMPrecision()</c> → <see cref="MProduct.GetUOMPrecision"/>.</item>
/// <item>The generated model setters Java calls (<c>setM_AttributeSetInstance_ID</c>, <c>setDescription</c>,
/// <c>setC_Project_ID</c>, <c>setUser1_ID</c>, …) are the generated <c>PascalCase</c> properties of
/// <see cref="X_M_InOutLine"/> / <see cref="X_C_OrderLine"/> / <see cref="X_C_InvoiceLine"/> / <see cref="X_M_RMALine"/>;
/// the Java model methods that the port already provides keep their Java names (<c>setM_Product_ID</c>,
/// <c>setQty</c>, <c>setMovementQty</c>, <c>setC_UOM_ID</c>, <c>setC_OrderLine_ID</c>, <c>setM_Locator_ID</c>,
/// <c>getDescription</c>, <c>getC_Project_ID</c>, …).</item>
/// <item><c>MOrderLine.getM_AttributeSetInstance_ID()</c>/<c>MInvoiceLine.getC_OrderLine_ID()</c> and the other
/// generated getters are read through the generated properties with the same names.</item>
/// <item><c>MOrder.isDropShip()</c>/<c>MRMA.isSOTrx()</c> (generated boolean accessors) → the generated flag strings
/// compared to <c>"Y"</c>; the port owner keeps Y/N string flags, so the same "Y"/"N" value is written back.</item>
/// <item><c>AtomicInteger.getAndSet(...)</c> → plain assignment (the return value is unused in Java as well).</item>
/// </list>
/// <para><b>Null-handling deviation (documented):</b> Java dereferences the selected quantity
/// (<c>qtyEntered.setScale(...)</c>) and therefore raises a <c>NullPointerException</c> when a selection row carries no
/// quantity; the port reads the nullable selection value as <c>?? 0m</c> (no nullable <c>.Value</c> is used anywhere).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class InOutCreateFrom : SvrProcess
{
    /// <summary>Create From Type of RMA.</summary>
    private const string RMA = "A";

    /// <summary>Create From Type of Order.</summary>
    private const string ORDER = "O";

    /// <summary>Create From Type of Invoice.</summary>
    private const string INVOICE = "I";

    /// <summary>Parameter Name for Receipt all in inbound location (folded from <c>InOutCreateFromAbstract</c>).</summary>
    private const string M_LOCATOR_ID = "M_Locator_ID";

    /// <summary>Parameter Value for Receipt all in inbound location (folded from <c>InOutCreateFromAbstract</c>).</summary>
    private int locatorId;

    /// <inheritdoc />
    /// <remarks>Fold of the generated parent's <c>prepare()</c>: reads the <c>M_Locator_ID</c> parameter.</remarks>
    protected override void Prepare()
    {
        locatorId = GetParameterAsInt(M_LOCATOR_ID);
    }

    /// <summary>
    /// Getter Parameter Value for Receipt all in inbound location (folded from <c>InOutCreateFromAbstract</c>).
    /// </summary>
    /// <returns>The locator parameter value.</returns>
    protected int GetLocatorId() => locatorId;

    /// <summary>
    /// Get a valid locator.
    /// </summary>
    /// <param name="locatorId">locator id from the selection.</param>
    /// <param name="defaultLocator">default locator of the shipment warehouse, or null.</param>
    /// <returns>valid locator id.</returns>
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
            return "";
        }

        var referenceId = 0;
        var created = 0;
        //	Get Shipment
        var inout = new MInOut(GetCtx(), GetRecord_ID(), Get_TrxName());
        log.Config(inout + ", C_Locator_ID=" + GetLocatorId());
        //	Get Default Locator
        //	Java: MLocator.getDefault((MWarehouse) inout.getM_Warehouse()); the generated reference accessor is absent
        //	from the C# generated row, so the warehouse is loaded by its M_Warehouse_ID (see type remarks).
        var defaultLocator = MLocator.GetDefault(
            MWarehouse.Get(GetCtx(), inout.M_Warehouse_ID)!);
        var recordIds = GetSelectionKeys()!;
        var createFromType = recordIds.Count > 0
            ? GetSelectionAsString(recordIds[0], "CF_CreateFromType")
            : null;
        log.Fine("CreateFromType=" + createFromType);
        if (createFromType is null || createFromType.Length == 0)
        {
            throw new AdempiereException("@CreateFromType@ @NotFound@");
        }

        //	Loop
        foreach (var key in recordIds)
        {
            // variable values
            var productId = GetSelectionAsInt(key, "CF_M_Product_ID");
            var chargeId = GetSelectionAsInt(key, "CF_C_Charge_ID");
            var uomId = GetSelectionAsInt(key, "CF_C_UOM_ID");
            var locatorId = GetSelectionAsInt(key, "CF_M_Locator_ID");
            var qtyEntered = GetSelectionAsBigDecimal(key, "CF_QtyEntered") ?? 0m; // Qty
            // If a locator is specified on the product, choose that otherwise default locator
            locatorId = GetValidLocator(locatorId, defaultLocator);
            MInvoiceLine? invoiceLine = null;
            //	Precision of Qty UOM
            var precision = 2;
            if (productId != 0)
            {
                var product = MProduct.Get(GetCtx(), productId);
                precision = product!.GetUOMPrecision();
            }

            qtyEntered = RoundHalfDown(qtyEntered, precision);
            //
            log.Fine("Line QtyEntered=" + qtyEntered
                     + ", Product=" + productId
                     + ", Key=" + key);

            //	Create new InOut Line
            var inOutLine = new MInOutLine(inout);
            inOutLine.SetM_Product_ID(productId, uomId); //	Line UOM
            inOutLine.SetQty(qtyEntered); //	Movement/Entered
            //
            if (createFromType == ORDER)
            {
                var orderLine = new MOrderLine(GetCtx(), key, Get_TrxName());
                //	Set reference
                referenceId = orderLine.C_Order_ID;
                //
                inOutLine.SetC_OrderLine_ID(key);
                if (orderLine.QtyEntered != orderLine.QtyOrdered)
                {
                    inOutLine.SetMovementQty(Math.Round(qtyEntered
                            * orderLine.QtyOrdered.GetValueOrDefault()
                            / orderLine.QtyEntered.GetValueOrDefault(), 12, MidpointRounding.AwayFromZero));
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
            }
            else if (createFromType == INVOICE)
            {
                invoiceLine = new MInvoiceLine(GetCtx(), key, Get_TrxName());
                var invoice = invoiceLine.getParent();
                //	Set reference
                referenceId = invoice.C_Invoice_ID;
                //	Credit Memo - negative Qty
                if (invoice.isCreditMemo())
                {
                    qtyEntered = -qtyEntered;
                    inOutLine.SetQty(qtyEntered);
                }

                if (invoiceLine.QtyEntered != invoiceLine.QtyInvoiced)
                {
                    inOutLine.SetMovementQty(Math.Round(qtyEntered
                            * invoiceLine.QtyInvoiced.GetValueOrDefault()
                            / invoiceLine.QtyEntered.GetValueOrDefault(), 12, MidpointRounding.AwayFromZero));
                    inOutLine.SetC_UOM_ID(invoiceLine.C_UOM_ID);
                }

                inOutLine.SetC_OrderLine_ID(invoiceLine.C_OrderLine_ID);
                inOutLine.Description = invoiceLine.Description;
                inOutLine.C_Project_ID = invoiceLine.getC_Project_ID();
                inOutLine.C_ProjectPhase_ID = invoiceLine.C_ProjectPhase_ID;
                inOutLine.C_ProjectTask_ID = invoiceLine.C_ProjectTask_ID;
                inOutLine.C_Activity_ID = invoiceLine.getC_Activity_ID();
                inOutLine.C_Campaign_ID = invoiceLine.getC_Campaign_ID();
                inOutLine.AD_OrgTrx_ID = invoiceLine.getAD_OrgTrx_ID();
                inOutLine.User1_ID = invoiceLine.User1_ID;
                inOutLine.User2_ID = invoiceLine.User2_ID;
                inOutLine.User3_ID = invoiceLine.User3_ID;
                inOutLine.User4_ID = invoiceLine.User4_ID;
            }
            else if (createFromType == RMA)
            {
                var rmal = new MRMALine(GetCtx(), key, Get_TrxName());
                //	Set reference
                referenceId = rmal.M_RMA_ID;
                inOutLine.M_RMALine_ID = key;
                inOutLine.SetQtyEntered(qtyEntered);
                inOutLine.Description = rmal.Description;
                inOutLine.M_AttributeSetInstance_ID = rmal.GetM_AttributeSetInstance_ID();
                inOutLine.C_Project_ID = rmal.GetC_Project_ID();
                inOutLine.C_ProjectPhase_ID = rmal.GetC_ProjectPhase_ID();
                inOutLine.C_ProjectTask_ID = rmal.GetC_ProjectTask_ID();
                inOutLine.C_Activity_ID = rmal.GetC_Activity_ID();
                inOutLine.AD_OrgTrx_ID = rmal.GetAD_OrgTrx_ID();
                inOutLine.User1_ID = rmal.GetUser1_ID();
                inOutLine.User2_ID = rmal.GetUser2_ID();
                inOutLine.User3_ID = rmal.GetUser3_ID();
                inOutLine.User4_ID = rmal.GetUser4_ID();
            }

            //	Set Charge
            if (chargeId != 0)
            {
                inOutLine.C_Charge_ID = chargeId;
            }

            // Set locator
            inOutLine.SetM_Locator_ID(locatorId);
            inOutLine.SaveEx();
            //	Create Invoice Line Link
            if (invoiceLine is not null)
            {
                invoiceLine.setM_InOutLine_ID(inOutLine.GetM_InOutLine_ID());
                invoiceLine.SaveEx();
            }

            //	Add to created
            created++;
        }

        //	Add reference to Order / Invoice / RMA
        AddReference(inout, createFromType, referenceId);
        //
        return "@Created@ " + created;
    }

    /// <summary>
    /// Add Reference to Order / Invoice / RMA.
    /// </summary>
    /// <param name="inout">shipment/receipt.</param>
    /// <param name="createFromType">create-from type.</param>
    /// <param name="referenceId">reference record.</param>
    private void AddReference(MInOut inout, string createFromType, int referenceId)
    {
        //	Valid Reference
        if (referenceId == 0)
        {
            return;
        }

        if (createFromType == ORDER)
        {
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
        }
        else if (createFromType == INVOICE)
        {
            var invoice = new MInvoice(GetCtx(), referenceId, Get_TrxName());
            if (inout.C_Order_ID == 0)
            {
                inout.SetC_Order_ID(invoice.C_Order_ID);
            }

            inout.SetC_Invoice_ID(invoice.C_Invoice_ID);
            inout.AD_OrgTrx_ID = invoice.AD_OrgTrx_ID;
            inout.C_Project_ID = invoice.C_Project_ID;
            inout.C_Campaign_ID = invoice.C_Campaign_ID;
            inout.C_Activity_ID = invoice.C_Activity_ID;
            inout.User1_ID = invoice.User1_ID;
            inout.User2_ID = invoice.User2_ID;
            inout.User3_ID = invoice.User3_ID;
            inout.User4_ID = invoice.User4_ID;
        }
        else if (createFromType == RMA)
        {
            var rma = new MRMA(GetCtx(), referenceId, Get_TrxName());
            var originalIO = rma.GetShipment();
            inout.IsSOTrx = rma.IsSOTrx == "Y" ? "Y" : "N";
            inout.SetC_Order_ID(0);
            inout.SetC_Invoice_ID(0);
            inout.M_RMA_ID = rma.M_RMA_ID;
            inout.AD_OrgTrx_ID = originalIO!.AD_OrgTrx_ID;
            inout.C_Project_ID = originalIO.C_Project_ID;
            inout.C_Campaign_ID = originalIO.C_Campaign_ID;
            inout.C_Activity_ID = originalIO.C_Activity_ID;
            inout.User1_ID = originalIO.User1_ID;
            inout.User2_ID = originalIO.User2_ID;
            inout.User3_ID = originalIO.User3_ID;
            inout.User4_ID = originalIO.User4_ID;
        }

        //	Save
        inout.SaveEx();
    }

    /// <summary>
    /// Java <c>BigDecimal.setScale(precision, RoundingMode.HALF_DOWN)</c>: round to the nearest value, with exact ties
    /// rounded toward zero (the .NET <see cref="MidpointRounding"/> enum offers no exact equivalent).
    /// </summary>
    /// <param name="value">value.</param>
    /// <param name="precision">scale (fractional digits).</param>
    /// <returns>rounded value.</returns>
    private static decimal RoundHalfDown(decimal value, int precision)
    {
        var factor = 1m;
        for (var i = 0; i < precision; i++)
        {
            factor *= 10m;
        }

        var scaled = value * factor;
        var floor = Math.Floor(scaled);
        var difference = scaled - floor;
        if (difference > 0.5m)
        {
            return (floor + 1m) / factor;
        }

        if (difference < 0.5m)
        {
            return floor / factor;
        }

        //	Tie: round toward zero
        return (scaled < 0m ? Math.Ceiling(scaled) : floor) / factor;
    }
}
