using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate Shipments from the order lines selected in a Smart Browser. Manual or Automatic.
/// Port of <c>org.adempiere.process.SB_InOutGenerateFromOrderLine</c> (585 lines).
/// </summary>
/// <remarks>
/// The Java class extends the generated <c>SB_InOutGenerateFromOrderLineAbstract</c>. That abstract class is not on disk
/// as a separate type: its parameter constants, fields, getters/setters and <c>prepare()</c> body are folded into this
/// class, and <see cref="Prepare"/> reads the same parameters with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/> - the convention the sibling port <c>Compiere.Process.InOutGenerate</c> established.
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>HashMap</c> → <see cref="Dictionary{TKey,TValue}"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>.</item>
/// <item><c>BigDecimal.signum()</c> → comparison with <c>0m</c>; <c>BigDecimal.subtract/add</c> → <c>-</c>/<c>+</c>;
/// <c>Env.ZERO</c> → <c>0m</c>. <c>BigDecimal.divide(..., 12, RoundingMode.HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/> and 12
/// digits (the substitution the ported <see cref="MInOut"/> and the sibling <c>InOutGenerate</c> use).</item>
/// <item><c>IllegalStateException</c> → <see cref="InvalidOperationException"/>.</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c>: the ported <see cref="Env"/> exposes no date accessor, so
/// <see cref="GetContextAsDate"/> reads the raw context entry (Java's <c>Timestamp</c> branch) and otherwise parses
/// <see cref="Env.GetContext(IDictionary{string, object}, string)"/> with the invariant culture.</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</item>
/// <item><c>shipment.processIt(getDocAction())</c> → <see cref="MInOut.ProcessIt(string)"/>.</item>
/// <item><c>storage.setQtyOnHand(...)</c>: the ported generated <c>QtyOnHand</c> property is read-only, so the temporary
/// adjustment is written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (the substitution the sibling
/// <c>InOutGenerate</c> documents).</item>
/// <item>Java's <c>MOrder.DELIVERYRULE_*</c> constants are private in the ported <see cref="MOrder"/>, so the values are
/// declared as constants of this class. <c>MClient.MMPOLICY_FiFo</c> is not declared by the ported
/// <see cref="MClient"/>; <see cref="MProductCategory.MMPOLICY_FiFo"/> holds the same <c>"F"</c> value and is what the
/// sibling ported code uses. Java's <c>MProduct.isStocked()</c> is <see cref="MProduct.IsStockedProduct"/>.</item>
/// <item>The inner <c>SParameter</c> class keeps Java's <c>equals</c>/<c>hashCode</c> contract; <c>hashCode</c> →
/// <see cref="object.GetHashCode"/> override and <c>minGuaranteeDate.hashCode()</c> →
/// <see cref="DateTime.GetHashCode"/>.</item>
/// <item><c>getSelectionKeys()</c> → <see cref="SvrProcess.GetSelectionKeys"/> (a list, so Java's
/// <c>contains</c> is <see cref="List{T}.Contains(T)"/>; a null list, which Java would fail to iterate, becomes an empty
/// list); <c>getQtyToDeliver</c> reads <see cref="SvrProcess.GetSelectionAsBigDecimal"/> and maps a missing selection
/// value to <c>0m</c>, because the ported getter returns <see cref="decimal"/>? (Java's <c>BigDecimal</c> would be null
/// and fail at the first <c>compareTo</c>).</item>
/// <item>Java casts <c>orderLine.getM_Product()</c> to <c>MProduct</c> in the inventory branch; the ported
/// <see cref="MOrderLine.getProduct"/> already returns <see cref="MProduct"/>? (null for a charge line), which is the
/// same value in the branch where the line's product must be stocked.</item>
/// <item>Java's <c>log.log(Level.SEVERE, m_sql, e)</c> passes the (never assigned, always null) <c>m_sql</c> field; the
/// ported <see cref="CLogger"/> requires a non-null message, so the same value is passed as the empty string.</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item><c>resultMsg</c>: Java declares the <c>StringBuffer</c> but never reads or writes it.</item>
/// <item>The generated setters of <c>SB_InOutGenerateFromOrderLineAbstract</c> that the Java class never calls
/// (<c>setConsolidateDocument</c>, <c>setDocTypeId</c>) are not reproduced; the two setters the class uses
/// (<c>setMovementDate</c> and <c>setDocAction</c>) are.</item>
/// <item>The generated <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c> helpers: nothing calls them.</item>
/// </list>
/// </remarks>
public class SB_InOutGenerateFromOrderLine : SvrProcess
{
    /// <summary>Delivery rule "Availability" (Java <c>MOrder.DELIVERYRULE_Availability</c>).</summary>
    private const string DELIVERYRULE_Availability = "A";

    /// <summary>Delivery rule "Complete Line" (Java <c>MOrder.DELIVERYRULE_CompleteLine</c>).</summary>
    private const string DELIVERYRULE_CompleteLine = "L";

    /// <summary>Delivery rule "Complete Order" (Java <c>MOrder.DELIVERYRULE_CompleteOrder</c>).</summary>
    private const string DELIVERYRULE_CompleteOrder = "O";

    /// <summary>Delivery rule "Force" (Java <c>MOrder.DELIVERYRULE_Force</c>).</summary>
    private const string DELIVERYRULE_Force = "F";

    /// <summary>Delivery rule "Manual" (Java <c>MOrder.DELIVERYRULE_Manual</c>).</summary>
    private const string DELIVERYRULE_Manual = "M";

    /// <summary>Parameter name for Shipment Date.</summary>
    private const string MOVEMENTDATE = "MovementDate";

    /// <summary>Parameter name for Document Action.</summary>
    private const string DOCACTION = "DocAction";

    /// <summary>Parameter name for Consolidate to one Document.</summary>
    private const string CONSOLIDATEDOCUMENT = "ConsolidateDocument";

    /// <summary>Parameter name for Document Type.</summary>
    private const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>The current Shipment.</summary>
    private MInOut? m_shipment;

    /// <summary>Number of Shipments being created.</summary>
    private int m_created;

    /// <summary>Line Number.</summary>
    private int m_line;

    /// <summary>Last BP Location.</summary>
    private int m_lastC_BPartner_Location_ID = -1;

    /// <summary>
    /// The Query sql.
    /// </summary>
    /// <remarks>Java initializes the field to <see langword="null"/> and never assigns it; it is only used as the log
    /// message of the <c>generate</c> failure path, which the port keeps.</remarks>
    private string? m_sql = null;

    /// <summary>Storages temp space.</summary>
    private Dictionary<SParameter, MStorage[]> m_map = [];

    /// <summary>Last Parameter.</summary>
    private SParameter? m_lastPP;

    /// <summary>Last Storage.</summary>
    private MStorage[]? m_lastStorages;

    /// <summary>Orders to ship.</summary>
    private List<MOrder> ordersToShip = null!;

    /// <summary>Parameter Value for Shipment Date.</summary>
    private DateTime? movementDate;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool isConsolidateDocument;

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <summary>Getter Parameter Value for Shipment Date.</summary>
    private DateTime? GetMovementDate() => movementDate;

    /// <summary>Setter Parameter Value for Shipment Date.</summary>
    /// <param name="movementDate">Shipment date.</param>
    private void SetMovementDate(DateTime? movementDate) => this.movementDate = movementDate;

    /// <summary>Getter Parameter Value for Document Action.</summary>
    private string? GetDocAction() => docAction;

    /// <summary>Setter Parameter Value for Document Action.</summary>
    /// <param name="docAction">Document action.</param>
    private void SetDocAction(string? docAction) => this.docAction = docAction;

    /// <summary>Getter Parameter Value for Consolidate to one Document.</summary>
    private bool IsConsolidateDocument() => isConsolidateDocument;

    /// <summary>Getter Parameter Value for Document Type.</summary>
    private int GetDocTypeId() => docTypeId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        movementDate = GetParameterAsTimestamp(MOVEMENTDATE);
        docAction = GetParameterAsString(DOCACTION);
        isConsolidateDocument = GetParameterAsBoolean(CONSOLIDATEDOCUMENT);
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);

        //  juddm - added ability to specify a shipment date from Generate Shipments
        if (GetMovementDate() is null)
        {
            SetMovementDate(GetContextAsDate(GetCtx(), "#Date"));
            if (GetMovementDate() is null)
            {
                SetMovementDate(DateTime.Now);
            }
        }

        //	DocAction check
        if (GetDocAction() is null)
        {
            SetDocAction(DocAction.ACTION_Complete);
        }
        else if (DocAction.ACTION_Complete != GetDocAction())
        {
            SetDocAction(DocAction.ACTION_Prepare);
        }
    } //	prepare

    /// <summary>
    /// Generate Shipments.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        ordersToShip = [];
        foreach (var key in GetSelectionKeys() ?? [])
        {
            var orderLine = new MOrderLine(GetCtx(), key, Get_TrxName());
            var isadded = false;
            foreach (var order in ordersToShip)
            {
                if (order.C_Order_ID == orderLine.C_Order_ID)
                {
                    isadded = true;
                    break;
                }
            }

            if (!isadded)
            {
                ordersToShip.Add(orderLine.getParent());
            }
        }

        var msg = new StringBuilder();
        //setColumnsValues();
        foreach (var order in ordersToShip)
        {
            if (msg.Length > 0)
            {
                msg.Append(", ");
            }

            //
            msg.Append(Generate(order));
        }

        return msg.ToString();
    } //	doIt

    /// <summary>
    /// Generate Shipments.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <returns>info.</returns>
    private string Generate(MOrder order)
    {
        try
        {
            if (!IsConsolidateDocument()
                || (m_shipment is not null
                    && (m_shipment.C_BPartner_Location_ID != order.C_BPartner_Location_ID
                        || m_shipment.M_Shipper_ID != order.M_Shipper_ID)))
            {
                CompleteShipment();
            }

            log.Fine("check: " + order + " - DeliveryRule=" + order.DeliveryRule);
            //
            var minGuaranteeDate = GetMovementDate();
            var completeOrder = DELIVERYRULE_CompleteOrder == order.DeliveryRule;
            //	OrderLine WHERE
            var where = "";
            //	Exclude Auto Delivery if not Force
            if (DELIVERYRULE_Force != order.DeliveryRule)
            {
                where += " AND (C_OrderLine.M_Product_ID IS NULL"
                         + " OR EXISTS (SELECT * FROM M_Product p "
                         + "WHERE C_OrderLine.M_Product_ID=p.M_Product_ID"
                         + " AND IsExcludeAutoDelivery='N'))";
            }

            //	Deadlock Prevention - Order by M_Product_ID
            var lines = order.getLines(where, "C_BPartner_Location_ID, M_Product_ID");
            foreach (var oLine in lines)
            {
                if (!(GetSelectionKeys() ?? []).Contains(oLine.C_OrderLine_ID))
                {
                    continue;
                }

                log.Fine("check: " + oLine);
                var onHand = 0m;
                var toDeliver = GetQtyToDeliver(oLine);

                if (toDeliver == 0m)
                {
                    continue;
                }

                var product = oLine.getProduct();
                //	Nothing to Deliver
                if (product is not null && toDeliver == 0m)
                {
                    continue;
                }

                // or it's a charge - Bug#: 1603966
                if (oLine.C_Charge_ID != 0 && toDeliver == 0m)
                {
                    continue;
                }

                //	Check / adjust for confirmations
                var unconfirmedShippedQty = 0m;

                //	Comments & lines w/o product & services
                if ((product is null || !product.IsStockedProduct())
                    && ((oLine.QtyOrdered ?? 0m) == 0m              //	comments
                        || toDeliver != 0m))                        //	lines w/o product
                {
                    if (DELIVERYRULE_CompleteOrder != order.DeliveryRule) //	printed later
                    {
                        CreateLine(order, oLine, toDeliver, null, false);
                    }

                    continue;
                }

                //	Stored Product
                //  Java dereferences getMMPolicy() on the product, which is non-null here (a null product was
                //  consumed by the branch above, and toDeliver is non-zero at this point).
                var MMPolicy = product!.GetMMPolicy();

                var storages = GetStorages(oLine.M_Warehouse_ID,
                    oLine.M_Product_ID, oLine.M_AttributeSetInstance_ID,
                    minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == MMPolicy);

                for (var j = 0; j < storages.Length; j++)
                {
                    var storage = storages[j];
                    onHand += storage.QtyOnHand ?? 0m;
                }

                var fullLine = onHand >= toDeliver
                               || toDeliver < 0m;

                //	Complete Order
                if (completeOrder && !fullLine)
                {
                    log.Fine("Failed CompleteOrder - OnHand=" + onHand
                                                         + " (Unconfirmed=" + unconfirmedShippedQty
                                                         + "), ToDeliver=" + toDeliver + " - " + oLine);
                    completeOrder = false;
                    break;
                }
                //	Complete Line
                else if (fullLine && DELIVERYRULE_CompleteLine == order.DeliveryRule)
                {
                    log.Fine("CompleteLine - OnHand=" + onHand
                                                      + " (Unconfirmed=" + unconfirmedShippedQty
                                                      + ", ToDeliver=" + toDeliver + " - " + oLine);
                    //
                    CreateLine(order, oLine, toDeliver, storages, false);
                }
                //	Availability
                else if (DELIVERYRULE_Availability == order.DeliveryRule
                         && (onHand > 0m
                             || toDeliver < 0m))
                {
                    var deliver = toDeliver;
                    if (deliver > onHand)
                    {
                        deliver = onHand;
                    }

                    log.Fine("Available - OnHand=" + onHand
                                                   + " (Unconfirmed=" + unconfirmedShippedQty
                                                   + "), ToDeliver=" + toDeliver
                                                   + ", Delivering=" + deliver + " - " + oLine);
                    //
                    CreateLine(order, oLine, deliver, storages, false);
                }
                //	Force
                else if (DELIVERYRULE_Force == order.DeliveryRule)
                {
                    var deliver = toDeliver;
                    log.Fine("Force - OnHand=" + onHand
                                               + " (Unconfirmed=" + unconfirmedShippedQty
                                               + "), ToDeliver=" + toDeliver
                                               + ", Delivering=" + deliver + " - " + oLine);
                    //
                    CreateLine(order, oLine, deliver, storages, true);
                }
                //	Manual
                else if (DELIVERYRULE_Manual == order.DeliveryRule)
                {
                    log.Fine("Manual - OnHand=" + onHand
                                                + " (Unconfirmed=" + unconfirmedShippedQty
                                                + ") - " + oLine);
                }
                else
                {
                    log.Fine("Failed: " + order.DeliveryRule + " - OnHand=" + onHand
                                                                  + " (Unconfirmed=" + unconfirmedShippedQty
                                                                  + "), ToDeliver=" + toDeliver + " - " + oLine);
                }
            } //	for all order lines

            //	Complete Order successful
            if (completeOrder && DELIVERYRULE_CompleteOrder == order.DeliveryRule)
            {
                foreach (var oLine in lines)
                {
                    var product = oLine.getProduct();
                    var toDeliver = (oLine.QtyOrdered ?? 0m) - (oLine.QtyDelivered ?? 0m);
                    //
                    MStorage[]? storages = null;
                    if (product is not null && product.IsStockedProduct())
                    {
                        var MMPolicy = product.GetMMPolicy();
                        storages = GetStorages(oLine.M_Warehouse_ID,
                            oLine.M_Product_ID, oLine.M_AttributeSetInstance_ID,
                            minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == MMPolicy);
                    }

                    //
                    CreateLine(order, oLine, toDeliver, storages, false);
                }
            }

            m_line += 1000;
        }
        catch (Exception e)
        {
            //  Java passes the always-null m_sql as the log message; see the type remarks.
            log.Log(LogLevel.Severe, m_sql ?? "", e);
        }

        CompleteShipment();
        return "@C_Order_ID@: " + order.DocumentNo + "[@M_InOut_ID@ @Created@: " + m_created + "]";
    } //	generate

    /**************************************************************************
     * 	Create Line
     *	@param order order
     *	@param orderLine line
     *	@param qty qty
     *	@param storages storage info
     *	@param force force delivery
     */
    /// <summary>
    /// Create Line.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <param name="orderLine">Order line.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="storages">Storage info.</param>
    /// <param name="force">Force delivery.</param>
    private void CreateLine(MOrder order, MOrderLine orderLine, decimal qty,
        MStorage[]? storages, bool force)
    {
        //	Complete last Shipment - can have multiple shipments
        if (m_lastC_BPartner_Location_ID != orderLine.C_BPartner_Location_ID)
        {
            CompleteShipment();
        }

        m_lastC_BPartner_Location_ID = orderLine.C_BPartner_Location_ID;
        //	Create New Shipment
        if (m_shipment is null)
        {
            var newShipment = new MInOut(order, 0, GetMovementDate());
            if (GetDocTypeId() != 0)
            {
                newShipment.SetC_DocType_ID(GetDocTypeId());
            }

            newShipment.SetM_Warehouse_ID(orderLine.M_Warehouse_ID); //	sets Org too
            if (order.C_BPartner_ID != orderLine.C_BPartner_ID)
            {
                newShipment.C_BPartner_ID = orderLine.C_BPartner_ID;
            }

            if (order.C_BPartner_Location_ID != orderLine.C_BPartner_Location_ID)
            {
                newShipment.C_BPartner_Location_ID = orderLine.C_BPartner_Location_ID;
            }

            if (!newShipment.Save())
            {
                throw new InvalidOperationException("Could not create Shipment");
            }

            m_shipment = newShipment;
        }

        //  The Java code uses the field directly; the local keeps the nullable analysis quiet without changing
        //  behaviour (the field is non-null after the block above).
        var currentShipment = m_shipment!;
        //	Non Inventory Lines
        if (storages is null)
        {
            var line = new MInOutLine(currentShipment);
            line.SetOrderLine(orderLine, 0, 0m);
            line.SetQty(qty); //	Correct UOM
            if ((orderLine.QtyEntered ?? 0m) != (orderLine.QtyOrdered ?? 0m))
            {
                line.SetQtyEntered(Math.Round(qty
                                              * (orderLine.QtyEntered ?? 0m)
                                              / (orderLine.QtyOrdered ?? 0m), 12, MidpointRounding.AwayFromZero));
            }

            line.Line = m_line + orderLine.Line;
            line.SaveEx();
            log.Fine(line.ToString());
            return;
        }

        //	Inventory Lines
        var list = new List<MInOutLine>();
        var product = orderLine.getProduct();
        var toDeliver = qty;
        for (var i = 0; i < storages.Length; i++)
        {
            var storage = storages[i];
            var deliver = toDeliver;
            //skip negative storage record
            if ((storage.QtyOnHand ?? 0m) < 0m)
            {
                continue;
            }

            //	Not enough On Hand
            if (deliver > (storage.QtyOnHand ?? 0m)
                && (storage.QtyOnHand ?? 0m) >= 0m) //	positive storage
            {
                if (!force //	Adjust to OnHand Qty
                    || i + 1 != storages.Length) //	if force not on last location
                {
                    deliver = storage.QtyOnHand ?? 0m;
                }
            }

            if (deliver == 0m) //	zero deliver
            {
                continue;
            }

            var M_Locator_ID = storage.M_Locator_ID;
            //
            MInOutLine? line = null;
            if (orderLine.M_AttributeSetInstance_ID == 0) //      find line with Locator
            {
                for (var ll = 0; ll < list.Count; ll++)
                {
                    var test = list[ll];
                    if (test.M_Locator_ID == M_Locator_ID && test.M_AttributeSetInstance_ID == 0)
                    {
                        line = test;
                        break;
                    }
                }
            }

            if (line is null) //	new line
            {
                line = new MInOutLine(currentShipment);
                line.SetOrderLine(orderLine, M_Locator_ID, order.isSOTrx() ? deliver : 0m);
                line.SetQty(deliver);
                MAttributeSet.ValidateAttributeSetInstanceMandatory(product!, MInOutLine.Table_ID,
                    line.IsSOTrx(), line.M_AttributeSetInstance_ID);
                //if (product != null && product.isASIMandatory(order.isSOTrx(),line.getAD_Org_ID()))
                //	line.setM_AttributeSetInstance_ID(storage.getM_AttributeSetInstance_ID());
                list.Add(line);
            }
            else //	existing line
            {
                line.SetQty((line.GetMovementQty() ?? 0m) + deliver);
            }

            if ((orderLine.QtyEntered ?? 0m) != (orderLine.QtyOrdered ?? 0m))
            {
                line.SetQtyEntered(Math.Round((line.GetMovementQty() ?? 0m)
                                              * (orderLine.QtyEntered ?? 0m)
                                              / (orderLine.QtyOrdered ?? 0m), 12, MidpointRounding.AwayFromZero));
            }

            line.Line = m_line + orderLine.Line;
            line.SaveEx();
            log.Fine("ToDeliver=" + qty + "/" + deliver + " - " + line);
            toDeliver -= deliver;
            //      Temp adjustment, actual update happen in MInOut.completeIt
            storage.Set_ValueOfColumn(X_M_Storage.COLUMNNAME_QtyOnHand, (storage.QtyOnHand ?? 0m) - deliver);
            //
            if (toDeliver == 0m)
            {
                break;
            }
        }

        if (toDeliver != 0m)
        {
            if (!force)
            {
                throw new InvalidOperationException("Not All Delivered - Remainder=" + toDeliver);
            }
            else
            {
                var line = new MInOutLine(currentShipment);
                line.SetOrderLine(orderLine, 0, order.isSOTrx() ? toDeliver : 0m);
                line.SetQty(toDeliver);
                line.SaveEx();
            }
        }
    } //	createLine

    /// <summary>
    /// Get Storages.
    /// </summary>
    /// <param name="M_Warehouse_ID">Warehouse.</param>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="M_AttributeSetInstance_ID">Attribute set instance.</param>
    /// <param name="minGuaranteeDate">Minimum guarantee date.</param>
    /// <param name="FiFo">First in-first out.</param>
    /// <returns>storages.</returns>
    private MStorage[] GetStorages(int M_Warehouse_ID,
        int M_Product_ID, int M_AttributeSetInstance_ID,
        DateTime? minGuaranteeDate, bool FiFo)
    {
        m_lastPP = new SParameter(M_Warehouse_ID,
            M_Product_ID, M_AttributeSetInstance_ID,
            minGuaranteeDate, FiFo);
        //
        //  The Java code reads the field back as the map key.
        var parameter = m_lastPP!;

        MStorage[] storagesResult;
        if (m_map.TryGetValue(parameter, out var storages))
        {
            storagesResult = storages;
        }
        else
        {
            storagesResult = MStorage.GetWarehouse(GetCtx(),
                M_Warehouse_ID, M_Product_ID, M_AttributeSetInstance_ID,
                minGuaranteeDate, FiFo, false, 0, Get_TrxName());
            m_map.Add(parameter, storagesResult);
        }

        m_lastStorages = storagesResult;
        //  Java returns the (just assigned) field; the fallback keeps the same value without a nullable dereference.
        return m_lastStorages ?? storagesResult;
    } //	getStorages

    /// <summary>
    /// Complete Shipment.
    /// </summary>
    private void CompleteShipment()
    {
        var currentShipment = m_shipment;
        if (currentShipment is not null)
        {
            //	Fails if there is a confirmation
            //  Java passes getDocAction() directly; prepare() guarantees a non-null action.
            if (!currentShipment.ProcessIt(GetDocAction()!))
            {
                log.Warning("Failed: " + currentShipment);
            }

            currentShipment.SaveEx();
            //
            AddLog(currentShipment.M_InOut_ID, currentShipment.MovementDate, null,
                currentShipment.GetDocumentNo());
            m_created++;

            //reset storage cache as MInOut.completeIt will update m_storage
            m_map = [];
            m_lastPP = null;
            m_lastStorages = null;
        }

        m_shipment = null;
        m_line = 0;
    } //	completeOrder

    /// <summary>
    /// Get Qty to Deliver.
    /// </summary>
    /// <param name="oLine">Order line.</param>
    /// <returns>The quantity to deliver from the Smart Browser selection.</returns>
    /// <remarks>The ported <see cref="SvrProcess.GetSelectionAsBigDecimal"/> returns a nullable value; a missing
    /// selection value is mapped to <c>0m</c> (Java's <c>BigDecimal</c> would be null and fail at the first
    /// <c>compareTo</c>).</remarks>
    private decimal GetQtyToDeliver(MOrderLine oLine)
    {
        var toDeliver = GetSelectionAsBigDecimal(oLine.C_OrderLine_ID, "IO_QtyToDeliver") ?? 0m;
        return toDeliver;
    }

    /// <summary>
    /// Java's <c>Env.getContextAsDate(ctx, context)</c>: the ported <see cref="Env"/> has no date accessor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, or <see langword="null"/>.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        if (ctx.TryGetValue(context, out var value) && value is DateTime contextDate)
        {
            return contextDate;
        }

        var stringValue = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(stringValue))
        {
            return null;
        }

        return DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    /// <summary>
    /// InOutGenerate Parameter.
    /// </summary>
    private sealed class SParameter
    {
        /// <summary>
        /// Parameter.
        /// </summary>
        /// <param name="p_Warehouse_ID">Warehouse.</param>
        /// <param name="p_Product_ID">Product.</param>
        /// <param name="p_AttributeSetInstance_ID">Attribute set instance.</param>
        /// <param name="p_minGuaranteeDate">Minimum guarantee date.</param>
        /// <param name="p_FiFo">First in-first out.</param>
        public SParameter(int p_Warehouse_ID,
            int p_Product_ID, int p_AttributeSetInstance_ID,
            DateTime? p_minGuaranteeDate, bool p_FiFo)
        {
            M_Warehouse_ID = p_Warehouse_ID;
            M_Product_ID = p_Product_ID;
            M_AttributeSetInstance_ID = p_AttributeSetInstance_ID;
            minGuaranteeDate = p_minGuaranteeDate;
            FiFo = p_FiFo;
            //  Java leaves these two fields at their default values; they only take part in equals/hashCode.
            M_AttributeSet_ID = 0;
            allAttributeInstances = false;
        }

        /// <summary>Warehouse.</summary>
        public int M_Warehouse_ID;

        /// <summary>Product.</summary>
        public int M_Product_ID;

        /// <summary>ASI.</summary>
        public int M_AttributeSetInstance_ID;

        /// <summary>AS.</summary>
        public int M_AttributeSet_ID;

        /// <summary>All instances.</summary>
        public bool allAttributeInstances;

        /// <summary>Min Guarantee Date.</summary>
        public DateTime? minGuaranteeDate;

        /// <summary>FiFo.</summary>
        public bool FiFo;

        /// <summary>
        /// Equals.
        /// </summary>
        /// <param name="obj">Other object.</param>
        /// <returns><see langword="true"/> if equal.</returns>
        public override bool Equals(object? obj)
        {
            if (obj is SParameter cmp)
            {
                var eq = cmp.M_Warehouse_ID == M_Warehouse_ID
                         && cmp.M_Product_ID == M_Product_ID
                         && cmp.M_AttributeSetInstance_ID == M_AttributeSetInstance_ID
                         && cmp.M_AttributeSet_ID == M_AttributeSet_ID
                         && cmp.allAttributeInstances == allAttributeInstances
                         && cmp.FiFo == FiFo;
                if (eq)
                {
                    if (cmp.minGuaranteeDate is null && minGuaranteeDate is null)
                    {
                        //  equal - Java has an empty statement here.
                    }
                    else if (cmp.minGuaranteeDate is not null && minGuaranteeDate is not null
                                                             && cmp.minGuaranteeDate == minGuaranteeDate)
                    {
                        //  equal - Java has an empty statement here.
                    }
                    else
                    {
                        eq = false;
                    }
                }

                return eq;
            }

            return false;
        }

        /// <summary>
        /// Hash code.
        /// </summary>
        /// <returns>hash code.</returns>
        public override int GetHashCode()
        {
            var hash = (long)M_Warehouse_ID
                       + (M_Product_ID * 2L)
                       + (M_AttributeSetInstance_ID * 3L)
                       + (M_AttributeSet_ID * 4L);

            if (allAttributeInstances)
            {
                hash *= -1;
            }

            if (FiFo)
            {
                hash *= -2;
            }

            if (hash < 0)
            {
                hash = -hash + 7;
            }

            while (hash > int.MaxValue)
            {
                hash -= int.MaxValue;
            }

            //
            if (minGuaranteeDate is { } guaranteeDate)
            {
                hash += guaranteeDate.GetHashCode();
                while (hash > int.MaxValue)
                {
                    hash -= int.MaxValue;
                }
            }

            return (int)hash;
        }
    } //	Parameter
} //	InOutGenerate
