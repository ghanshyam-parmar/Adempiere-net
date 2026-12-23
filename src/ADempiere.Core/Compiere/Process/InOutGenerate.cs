using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Generate Shipments. Manual or Automatic.
/// Port of <c>org.compiere.process.InOutGenerate</c> (609 lines).
/// </summary>
/// <remarks>
/// The Java class extends the generated <c>InOutGenerateAbstract</c>. That abstract class is not on disk as a separate
/// type: its parameter fields, getters/setters and <c>prepare()</c> are folded into this class, and
/// <see cref="Prepare"/> reads the same parameters with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/>.
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>List&lt;MOrder&gt;</c> →
/// <see cref="List{T}"/> of <see cref="MOrder"/>; <c>List&lt;Object&gt;</c> → <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>ArrayList</c> → <see cref="List{T}"/>; <c>HashMap</c> →
/// <see cref="Dictionary{TKey,TValue}"/>.</item>
/// <item><c>BigDecimal.signum()</c> → comparison with <c>0m</c>; <c>BigDecimal.subtract/add</c> → <c>-</c>/<c>+</c>;
/// <c>Env.ZERO</c> → <c>0m</c>. <c>BigDecimal.divide(..., 12, RoundingMode.HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/> and 12
/// digits (the same substitution the ported <see cref="MInOut"/> uses).</item>
/// <item><c>IllegalStateException</c> → <see cref="InvalidOperationException"/>. <c>AdempiereUserError</c> is not ported
/// as a separate type; the port's base <see cref="AdempiereException"/> is thrown with the same message (Java's
/// <c>AdempiereUserError</c> extends <c>AdempiereException</c>).</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c>: the ported <see cref="Env"/> exposes no date accessor, so
/// <see cref="GetContextAsDate"/> reads the raw context entry (Java's <c>Timestamp</c> branch) and otherwise parses
/// <see cref="Env.GetContext(IDictionary{string, object}, string)"/>; Java's <c>Timestamp.valueOf</c> is
/// <see cref="DateTime.TryParse(string, IFormatProvider, DateTimeStyles, out DateTime)"/> with the invariant culture.
/// </item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</item>
/// <item><c>Query.firstId</c>-style <c>getSelectionKeys().toString().replace('[','(').replace(']',')'</c> →
/// <c>"(" + string.Join(", ", keys) + ")"</c>, which is the same text Java produces.</item>
/// <item><c>shipment.processIt(getDocAction())</c> → <see cref="MInOut.ProcessIt(string)"/>; Java's
/// <c>MInOut.processIt</c> delegates to <c>DocumentEngine</c>, and the ported <see cref="MInOut"/> reproduces the same
/// engine dispatch and status transitions.</item>
/// <item><c>storage.setQtyOnHand(...)</c> is a generated <c>set_ValueNoCheck</c> setter in Java; the ported
/// <c>QtyOnHand</c> property is read-only, so the temporary adjustment is written with
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.</item>
/// <item>Java's <c>MOrder.DELIVERYRULE_*</c> constants are private in the ported <see cref="MOrder"/>, so the same
/// values are declared as constants of this class (<see cref="DELIVERYRULE_Availability"/>,
/// <see cref="DELIVERYRULE_CompleteLine"/>, <see cref="DELIVERYRULE_CompleteOrder"/>, <see cref="DELIVERYRULE_Force"/>,
/// <see cref="DELIVERYRULE_Manual"/>). <c>MClient.MMPOLICY_FiFo</c> is not declared by the ported
/// <see cref="MClient"/>; <see cref="MProductCategory.MMPOLICY_FiFo"/> holds the same <c>"F"</c> value and is what the
/// sibling ported models use.</item>
/// <item>Java's <c>MProduct.isStocked()</c> is <see cref="MProduct.IsStockedProduct"/> (the generated
/// <c>IsStocked</c> column plus <c>isItem()</c>).</item>
/// <item>The inner <c>SParameter</c> class keeps Java's <c>equals</c>/<c>hashCode</c> contract; <c>hashCode</c> →
/// <see cref="object.GetHashCode"/> override and <c>minGuaranteeDate.hashCode()</c> →
/// <see cref="DateTime.GetHashCode"/> (the same substitution applies to the map key of the ported code).</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item>The generated setters of <c>InOutGenerateAbstract</c> that the Java class never calls
/// (<c>setWarehouseId</c>, <c>setBPartnerId</c>, <c>setDatePromised</c>, <c>setIsUnconfirmedInOut</c>,
/// <c>setConsolidateDocument</c>) are not reproduced; the two setters the class uses (<c>setDocAction</c> and
/// <c>setMovementDate</c>) are.</item>
/// </list>
/// </remarks>
public class InOutGenerate : SvrProcess
{
    /// <summary>Delivery rule "Availability" (Java's <c>MOrder.DELIVERYRULE_Availability</c>).</summary>
    private const string DELIVERYRULE_Availability = "A";

    /// <summary>Delivery rule "Complete Line" (Java's <c>MOrder.DELIVERYRULE_CompleteLine</c>).</summary>
    private const string DELIVERYRULE_CompleteLine = "L";

    /// <summary>Delivery rule "Complete Order" (Java's <c>MOrder.DELIVERYRULE_CompleteOrder</c>).</summary>
    private const string DELIVERYRULE_CompleteOrder = "O";

    /// <summary>Delivery rule "Force" (Java's <c>MOrder.DELIVERYRULE_Force</c>).</summary>
    private const string DELIVERYRULE_Force = "F";

    /// <summary>Delivery rule "Manual" (Java's <c>MOrder.DELIVERYRULE_Manual</c>).</summary>
    private const string DELIVERYRULE_Manual = "M";

    /// <summary>The current Shipment.</summary>
    private MInOut? shipment;

    /// <summary>Number of Shipments being created.</summary>
    private int m_created;

    /// <summary>Line Number.</summary>
    private int m_line;

    /// <summary>Last BP Location.</summary>
    private int m_lastC_BPartner_Location_ID = -1;

    /// <summary>Storages temp space.</summary>
    private Dictionary<SParameter, MStorage[]> m_map = [];

    /// <summary>Last Parameter.</summary>
    private SParameter? m_lastPP;

    /// <summary>Last Storage.</summary>
    private MStorage[]? m_lastStorages;

    /// <summary>Parameter Value for Warehouse.</summary>
    private int warehouseId;

    /// <summary>Parameter Value for Shipment Date.</summary>
    private DateTime? movementDate;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Date Promised.</summary>
    private DateTime? datePromised;

    /// <summary>Parameter Value for Orders with unconfirmed Shipments.</summary>
    private bool isUnconfirmedInOut;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool isConsolidateDocument;

    /// <summary>Parameter Value for Warehouse.</summary>
    private int GetWarehouseId() => warehouseId;

    /// <summary>Parameter Value for Shipment Date.</summary>
    private DateTime? GetMovementDate() => movementDate;

    /// <summary>Set Parameter Value for Shipment Date.</summary>
    /// <param name="movementDate">Shipment date.</param>
    private void SetMovementDate(DateTime? movementDate) => this.movementDate = movementDate;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int GetBPartnerId() => bPartnerId;

    /// <summary>Parameter Value for Date Promised.</summary>
    private DateTime? GetDatePromised() => datePromised;

    /// <summary>Parameter Value for Orders with unconfirmed Shipments.</summary>
    private bool IsUnconfirmedInOut() => isUnconfirmedInOut;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? GetDocAction() => docAction;

    /// <summary>Set Parameter Value for Document Action.</summary>
    /// <param name="docAction">Document action.</param>
    private void SetDocAction(string? docAction) => this.docAction = docAction;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool IsConsolidateDocument() => isConsolidateDocument;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        warehouseId = GetParameterAsInt("M_Warehouse_ID");
        movementDate = GetParameterAsTimestamp("MovementDate");
        bPartnerId = GetParameterAsInt("C_BPartner_ID");
        datePromised = GetParameterAsTimestamp("DatePromised");
        isUnconfirmedInOut = GetParameterAsBoolean("IsUnconfirmedInOut");
        docAction = GetParameterAsString("DocAction");
        isConsolidateDocument = GetParameterAsBoolean("ConsolidateDocument");

        if (GetDocAction() is null)
        {
            SetDocAction(DocAction.ACTION_Complete);
        }

        //  juddm - added ability to specify a shipment date from Generate Shipments
        if (GetMovementDate() is null)
        {
            SetMovementDate(GetContextAsDate(GetCtx(), "#Date"));
            if (GetMovementDate() is null)
            {
                SetMovementDate(DateTime.Now);
            }
        }

        //  DocAction check
        if (DocAction.ACTION_Complete != GetDocAction())
        {
            SetDocAction(DocAction.ACTION_Prepare);
        }
    }

    /// <summary>
    /// Generate Shipments.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        log.Info("Selection=" + IsSelection()
                              + ", M_Warehouse_ID=" + GetWarehouseId()
                              + ", C_BPartner_ID=" + GetBPartnerId()
                              + ", Consolidate=" + IsConsolidateDocument()
                              + ", IsUnconfirmed=" + IsUnconfirmedInOut()
                              + ", Movement=" + GetMovementDate());

        if (GetWarehouseId() == 0)
        {
            throw new AdempiereException("@NotFound@ @M_Warehouse_ID@");
        }

        string message;
        if (IsSelection())
        {
            //  VInOutGen
            var selectionKeys = GetSelectionKeys() ?? [];
            message = Generate(new Query(GetCtx(), I_C_Order.Table_Name,
                    "DocStatus='CO' "
                    + "AND IsSOTrx='Y' "
                    + "AND C_Order_ID IN" + "(" + string.Join(", ", selectionKeys) + ")", Get_TrxName())
                .SetClient_ID()
                .SetOrderBy("M_Warehouse_ID, PriorityRule, M_Shipper_ID, C_BPartner_ID, C_BPartner_Location_ID, C_Order_ID")
                .List<MOrder>());
        }
        else
        {
            var parameters = new List<object?> { GetWarehouseId() };
            var whereAdded = new StringBuilder("AND EXISTS(SELECT 1 FROM C_OrderLine ol WHERE ol.M_Warehouse_ID=?");
            if (GetDatePromised() is not null)
            {
                parameters.Add(GetDatePromised());
                whereAdded.Append(" AND TRUNC(ol.DatePromised, 'DD') <= ?");
            }

            whereAdded.Append(" AND C_Order.C_Order_ID= ol.C_Order_ID AND ol.QtyOrdered <> ol.QtyDelivered)");
            if (GetBPartnerId() != 0)
            {
                parameters.Add(GetBPartnerId());
                whereAdded.Append(" AND o.C_BPartner_ID = ?");
            }

            message = Generate(new Query(GetCtx(), I_C_Order.Table_Name,
                    "DocStatus='CO' "
                    + "AND IsSOTrx='Y' "
                    + "AND EXISTS(SELECT 1 FROM C_DocType dt WHERE dt.C_DocType_ID = C_Order.C_DocType_ID AND DocBaseType='SOO' AND DocSubTypeSO NOT IN ('ON','OB','WR')) "
                    + "AND IsDropShip='N' "
                    //  No Manual
                    + "AND DeliveryRule<>'M' "
                    //  Open Order Lines with Warehouse
                    + whereAdded, Get_TrxName())
                .SetParameters(parameters.ToArray())
                .SetOrderBy("M_Warehouse_ID, PriorityRule, M_Shipper_ID, C_BPartner_ID, C_BPartner_Location_ID, C_Order_ID")
                .SetClient_ID()
                .List<MOrder>());
        }

        return message;
    }

    /// <summary>
    /// Generate Shipments.
    /// </summary>
    /// <param name="orderList">Order list.</param>
    /// <returns>info.</returns>
    private string Generate(List<MOrder> orderList)
    {
        var counter = 0;
        foreach (var order in orderList)
        {
            counter++;
            //  New Header different Shipper, Shipment Location
            if (!IsConsolidateDocument()
                || (shipment is not null
                    && (shipment.C_BPartner_Location_ID != order.C_BPartner_Location_ID
                        || shipment.M_Shipper_ID != order.M_Shipper_ID)))
            {
                CompleteShipment();
            }

            log.Fine("check: " + order + " - DeliveryRule=" + order.DeliveryRule);
            //
            var minGuaranteeDate = GetMovementDate();
            var completeOrder = DELIVERYRULE_CompleteOrder == order.DeliveryRule;
            //  OrderLine WHERE
            var where = " AND M_Warehouse_ID=" + GetWarehouseId();
            if (GetDatePromised() is { } promisedDate)
            {
                where += " AND (TRUNC(DatePromised)<=" + DB.To_Date(promisedDate, true)
                         + " OR DatePromised IS NULL)";
            }

            //  Exclude Auto Delivery if not Force
            if (DELIVERYRULE_Force != order.DeliveryRule)
            {
                where += " AND (C_OrderLine.M_Product_ID IS NULL"
                         + " OR EXISTS (SELECT * FROM M_Product p "
                         + "WHERE C_OrderLine.M_Product_ID=p.M_Product_ID"
                         + " AND IsExcludeAutoDelivery='N'))";
            }

            //  Exclude Unconfirmed
            if (!IsUnconfirmedInOut())
            {
                where += " AND NOT EXISTS (SELECT * FROM M_InOutLine iol"
                         + " INNER JOIN M_InOut io ON (iol.M_InOut_ID=io.M_InOut_ID) "
                         + "WHERE iol.C_OrderLine_ID=C_OrderLine.C_OrderLine_ID AND io.DocStatus IN ('IP','WC'))";
            }

            //  Deadlock Prevention - Order by M_Product_ID
            var lines = order.getLines(where, "C_BPartner_Location_ID, M_Product_ID");
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.M_Warehouse_ID != GetWarehouseId())
                {
                    continue;
                }

                log.Fine("check: " + line);
                var onHand = 0m;
                var toDeliver = (line.QtyOrdered ?? 0m)
                                - (line.QtyDelivered ?? 0m);
                var product = line.getProduct();
                //  Nothing to Deliver
                if (product is not null && toDeliver == 0m)
                {
                    continue;
                }

                // or it's a charge - Bug#: 1603966
                if (line.C_Charge_ID != 0 && toDeliver == 0m)
                {
                    continue;
                }

                //  Check / adjust for confirmations
                var unconfirmedShippedQty = 0m;
                if (IsUnconfirmedInOut() && product is not null && toDeliver != 0m)
                {
                    const string where2 =
                        "EXISTS (SELECT * FROM M_InOut io WHERE io.M_InOut_ID=M_InOutLine.M_InOut_ID AND io.DocStatus IN ('IP','WC'))";
                    var iols = MInOutLine.GetOfOrderLine(GetCtx(),
                        line.C_OrderLine_ID, where2, null);
                    for (var j = 0; j < iols.Length; j++)
                    {
                        unconfirmedShippedQty += iols[j].GetMovementQty() ?? 0m;
                    }

                    var logInfo = "Unconfirmed Qty=" + unconfirmedShippedQty
                                                     + " - ToDeliver=" + toDeliver + "->";
                    toDeliver -= unconfirmedShippedQty;
                    logInfo += toDeliver;
                    if (toDeliver < 0m)
                    {
                        toDeliver = 0m;
                        logInfo += " (set to 0)";
                    }

                    //  Adjust On Hand
                    onHand -= unconfirmedShippedQty;
                    log.Fine(logInfo);
                }

                //  Comments & lines w/o product & services
                if ((product is null || !product.IsStockedProduct())
                    && ((line.QtyOrdered ?? 0m) == 0m //   comments
                        || toDeliver != 0m)) //  lines w/o product
                {
                    if (DELIVERYRULE_CompleteOrder != order.DeliveryRule) //  printed later
                    {
                        CreateLine(order, line, toDeliver, null, false);
                    }

                    continue;
                }

                //  Stored Product
                //  Java dereferences the product here without a null check; the same NullReferenceException applies.
                var MMPolicy = product!.GetMMPolicy();

                var storages = GetStorages(line.M_Warehouse_ID,
                    line.M_Product_ID, line.M_AttributeSetInstance_ID,
                    minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == MMPolicy);

                for (var j = 0; j < storages.Length; j++)
                {
                    var storage = storages[j];
                    onHand += storage.QtyOnHand ?? 0m;
                }

                var fullLine = onHand >= toDeliver
                               || toDeliver < 0m;

                //  Complete Order
                if (completeOrder && !fullLine)
                {
                    log.Fine("Failed CompleteOrder - OnHand=" + onHand
                                                          + " (Unconfirmed=" + unconfirmedShippedQty
                                                          + "), ToDeliver=" + toDeliver + " - " + line);
                    completeOrder = false;
                    break;
                }
                //  Complete Line
                else if (fullLine && DELIVERYRULE_CompleteLine == order.DeliveryRule)
                {
                    log.Fine("CompleteLine - OnHand=" + onHand
                                                     + " (Unconfirmed=" + unconfirmedShippedQty
                                                     + ", ToDeliver=" + toDeliver + " - " + line);
                    //
                    CreateLine(order, line, toDeliver, storages, false);
                }
                //  Availability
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
                                                   + ", Delivering=" + deliver + " - " + line);
                    //
                    CreateLine(order, line, deliver, storages, false);
                }
                //  Force
                else if (DELIVERYRULE_Force == order.DeliveryRule)
                {
                    var deliver = toDeliver;
                    log.Fine("Force - OnHand=" + onHand
                                               + " (Unconfirmed=" + unconfirmedShippedQty
                                               + "), ToDeliver=" + toDeliver
                                               + ", Delivering=" + deliver + " - " + line);
                    //
                    CreateLine(order, line, deliver, storages, true);
                }
                //  Manual
                else if (DELIVERYRULE_Manual == order.DeliveryRule)
                {
                    log.Fine("Manual - OnHand=" + onHand
                                               + " (Unconfirmed=" + unconfirmedShippedQty
                                               + ") - " + line);
                }
                else
                {
                    log.Fine("Failed: " + order.DeliveryRule + " - OnHand=" + onHand
                                                                  + " (Unconfirmed="
                                                                  + unconfirmedShippedQty
                                                                  + "), ToDeliver=" + toDeliver + " - " + line);
                }
            } //  for all order lines

            //  Complete Order successful
            if (completeOrder && DELIVERYRULE_CompleteOrder == order.DeliveryRule)
            {
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (line.M_Warehouse_ID != GetWarehouseId())
                    {
                        continue;
                    }

                    var product = line.getProduct();
                    var toDeliver = (line.QtyOrdered ?? 0m) - (line.QtyDelivered ?? 0m);
                    //
                    MStorage[]? storages = null;
                    if (product is not null && product.IsStockedProduct())
                    {
                        var MMPolicy = product.GetMMPolicy();
                        storages = GetStorages(line.M_Warehouse_ID,
                            line.M_Product_ID, line.M_AttributeSetInstance_ID,
                            minGuaranteeDate, MProductCategory.MMPOLICY_FiFo == MMPolicy);
                    }

                    //
                    CreateLine(order, line, toDeliver, storages, false);
                }
            }

            m_line += 1000;
        }

        CompleteShipment();
        return "@Created@ = " + m_created + " @of@ " + counter;
    }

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
        //  Complete last Shipment - can have multiple shipments
        if (m_lastC_BPartner_Location_ID != orderLine.C_BPartner_Location_ID)
        {
            CompleteShipment();
        }

        m_lastC_BPartner_Location_ID = orderLine.C_BPartner_Location_ID;
        //  Create New Shipment
        if (shipment is null)
        {
            var newShipment = new MInOut(order, 0, GetMovementDate());
            newShipment.SetM_Warehouse_ID(orderLine.M_Warehouse_ID); //  sets Org too
            if (order.C_BPartner_ID != orderLine.C_BPartner_ID)
            {
                newShipment.C_BPartner_ID = orderLine.C_BPartner_ID;
            }

            if (order.C_BPartner_Location_ID != orderLine.C_BPartner_Location_ID)
            {
                newShipment.C_BPartner_Location_ID = orderLine.C_BPartner_Location_ID;
            }

            newShipment.SaveEx();
            shipment = newShipment;
        }

        //  The Java code uses the field directly; the local keeps the nullable analysis quiet without changing
        //  behaviour (the field is non-null after the block above).
        var currentShipment = shipment!;
        //  Non Inventory Lines
        if (storages is null)
        {
            var line = new MInOutLine(currentShipment);
            line.SetOrderLine(orderLine, 0, 0m);
            line.SetQty(qty); //  Correct UOM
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

        //  Inventory Lines
        var list = new List<MInOutLine>();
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

            //  Not enough On Hand
            if (deliver > (storage.QtyOnHand ?? 0m)
                && (storage.QtyOnHand ?? 0m) >= 0m) //  positive storage
            {
                if (!force //  Adjust to OnHand Qty
                    || i + 1 != storages.Length) //  if force not on last location
                {
                    deliver = storage.QtyOnHand ?? 0m;
                }
            }

            if (deliver == 0m) //  zero deliver
            {
                continue;
            }

            var M_Locator_ID = storage.M_Locator_ID;
            //
            MInOutLine? line = null;
            if (orderLine.M_AttributeSetInstance_ID == 0) //  find line with Locator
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

            if (line is null) //  new line
            {
                line = new MInOutLine(currentShipment);
                line.SetOrderLine(orderLine, M_Locator_ID, order.isSOTrx() ? deliver : 0m);
                line.SetQty(deliver);
                list.Add(line);
            }
            else //  existing line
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
            //  Temp adjustment, actual update happen in MInOut.completeIt
            storage.Set_ValueOfColumn(X_M_Storage.COLUMNNAME_QtyOnHand,
                (storage.QtyOnHand ?? 0m) - deliver);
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
    }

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
        //  The Java code reads the field back as the map key.
        var parameter = m_lastPP!;
        //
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
        return m_lastStorages ?? storagesResult;
    }

    /// <summary>
    /// Complete Shipment.
    /// </summary>
    private void CompleteShipment()
    {
        var currentShipment = shipment;
        if (currentShipment is not null)
        {
            //  Fails if there is a confirmation
            //  Java passes getDocAction() directly; prepare() guarantees a non-null action.
            if (!currentShipment.ProcessIt(GetDocAction()!))
            {
                log.Warning("Failed: " + currentShipment);
            }

            currentShipment.SaveEx();
            //
            AddLog(currentShipment.M_InOut_ID, currentShipment.MovementDate, null, currentShipment.DocumentNo);
            GetProcessInfo().SetRecord_ID(currentShipment.M_InOut_ID);
            m_created++;

            //reset storage cache as MInOut.completeIt will update m_storage
            m_map = [];
            m_lastPP = null;
            m_lastStorages = null;
        }

        shipment = null;
        m_line = 0;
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
    }
}
