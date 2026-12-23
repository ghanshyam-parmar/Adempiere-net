using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate Invoices from the order lines selected in a Smart Browser.
/// Port of <c>org.adempiere.process.SB_InvoiceGenerateFromOrderLine</c> (420 Java lines).
/// </summary>
/// <remarks>
/// The Java class extends the generated <c>SB_InvoiceGenerateFromOrderLineAbstract</c>. That abstract class is not on
/// disk as a separate type: its parameter constants, fields, getters/setters and <c>prepare()</c> body are folded into
/// this class, and <see cref="Prepare"/> reads the same parameters with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/> - the convention the sibling ports <c>Compiere.Process.InOutGenerate</c>,
/// <c>Adempiere.Process.SB_InOutGenerateFromOrderLine</c> and <c>Adempiere.Process.InvoiceGenerateFromShipment</c>
/// established.
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>.</item>
/// <item><c>BigDecimal.subtract/compareTo</c> → <c>-</c>/<c>==</c>; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>BigDecimal.multiply(...).divide(..., 12, RoundingMode.HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/> and 12
/// digits (the substitution the sibling <c>SB_InOutGenerateFromOrderLine</c> and the ported <c>MInOut</c> use).</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c>: the ported <see cref="Env"/> exposes no date accessor, so
/// <see cref="GetContextAsDate"/> reads the raw context entry (Java's <c>Timestamp</c> branch) and otherwise parses
/// <see cref="Env.GetContext(IDictionary{string, object}, string)"/> with the invariant culture.</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</item>
/// <item><c>invoice.processIt(getDocAction())</c> → <see cref="MInvoice.ProcessIt(string)"/>;
/// <c>invoice.setC_DocType_ID(...)</c> → <see cref="MInvoice.setC_DocType_ID(int)"/>.</item>
/// <item><c>order.setInvoiceRule(...)</c> → the generated <see cref="X_C_Order.InvoiceRule"/> property.</item>
/// <item><c>line.setIsDescription(true)</c> → <c>IsDescription = "Y"</c>, and the generated boolean helpers
/// <c>isInvoiced()</c>/<c>isToBeInvoiced()</c> are the string comparisons <c>IsInvoiced != "Y"</c> /
/// <c>ToBeInvoiced != "Y"</c> (the ported generated classes store Y/N as <see cref="string"/>; the substitution the
/// sibling <c>InvoiceGenerateFromShipment</c> documents). <c>sLine.setIsInvoiced(true)</c> → <c>IsInvoiced = "Y"</c>.</item>
/// <item><c>MInOut.DOCSTATUS_Reversed</c> is not declared by the ported <see cref="MInOut"/>; the value is "RE", which
/// <see cref="DocAction.STATUS_Reversed"/> holds, so that constant is used (again the sibling substitution). Java's
/// <c>getDocStatus().equals(...)</c> becomes the null-safe <see cref="string.Equals(string?, string?, StringComparison)"/>
/// overload with the ordinal comparison.</item>
/// <item><c>MOrder.INVOICERULE_*</c> constants are private in the ported <see cref="MOrder"/>, so the invoice rules
/// this class needs are declared as private constants with the Java values.</item>
/// <item><c>getSelectionKeys().contains(...)</c> → <see cref="SvrProcess.GetSelectionKeys"/> (a list, so Java's
/// <c>contains</c> is <see cref="List{T}.Contains(T)"/>; a null list, which Java would fail to iterate, becomes an empty
/// list - the sibling substitution).</item>
/// <item><c>SimpleDateFormat</c>/<c>DisplayType.getDateFormat</c> → the ported <see cref="DisplayType"/> and
/// <c>SimpleDateFormat</c>; Java's <c>format.format(ship.getMovementDate())</c> dereferences a possibly null timestamp
/// (<c>NullPointerException</c>), which is the explicit <see cref="DateTime"/> fallback
/// <c>?? DateTime.MinValue</c> used here (the same substitution as the sibling <c>InvoiceGenerateFromShipment</c>).</item>
/// </list>
/// <para>Substitutions for classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MInvoiceSchedule</c> (the model class) is not ported - only the generated <c>I_C_InvoiceSchedule</c> /
/// <c>X_C_InvoiceSchedule</c> rows exist. The Java call <c>MInvoiceSchedule.get(ctx, id, trxName)</c> is therefore the
/// generated row constructor <see cref="X_C_InvoiceSchedule"/>, and <c>canInvoice(dateOrdered, grandTotal)</c> is
/// reproduced by <see cref="CanInvoice"/> from the body of <c>MInvoiceSchedule.canInvoice</c>. The reproduction keeps
/// the Java behavior exactly, including the fact that the <c>INVOICEFREQUENCY_TwiceMonthly</c> branch at the end of that
/// method is unreachable (the monthly condition above it also matches <c>TwiceMonthly</c> and returns). That unreachable
/// "Bi-Monthly (+15)" block is omitted. This is the identical substitution the sibling port
/// <c>InvoiceGenerateFromShipment</c> uses.</item>
/// <item><c>MInvoiceSchedule.get</c> also caches the row; the generated constructor loads it from the database. The row
/// contents are the same; only the cache is lost.</item>
/// <item><c>MInvoiceSchedule.INVOICEFREQUENCY_*</c> / <c>INVOICEWEEKDAY_*</c> constants are not declared by the ported
/// generated class; they are declared here with the Java values.</item>
/// <item><c>MOrder.getShipments()</c> is not on disk (the ported <see cref="MOrder"/> documents that gap), so
/// <see cref="GetShipments"/> reproduces its body: the same <c>Query</c> on <c>M_InOut</c> with the order-line EXISTS
/// clause, parameterised with the order id and ordered by <c>M_InOut_ID DESC</c>.</item>
/// <item><c>MOrder.getDocumentNo()</c> is not declared by the ported <see cref="MOrder"/> (the PO exposes the generated
/// <see cref="X_C_Order.DocumentNo"/> property), so the return message uses that property; a null document number
/// renders as an empty string instead of Java's "null" (in practice it is never null).</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item><c>m_values</c> (<c>LinkedHashMap&lt;Integer, LinkedHashMap&lt;String, Object&gt;&gt;</c>): Java declares the
/// field but never reads or writes it, so it is omitted under the no-unused-members rule.</item>
/// <item><c>resultMsg</c> (<c>StringBuffer</c>): Java declares the field but never reads or writes it (the sibling
/// <c>SB_InOutGenerateFromOrderLine</c> omits the same field).</item>
/// <item>The generated setters of <c>SB_InvoiceGenerateFromOrderLineAbstract</c> that the Java class never calls
/// (<c>setConsolidateDocument</c>, <c>setDocTypeId</c>, <c>setOrgTrxId</c>, <c>setIsAddInvoiceReferenceLine</c>) are not
/// reproduced; the two setters the class uses (<c>setDateInvoiced</c> and <c>setDocAction</c>) are.</item>
/// <item>The generated <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c> helpers: nothing in the Java
/// class calls them.</item>
/// </list>
/// </remarks>
public class SB_InvoiceGenerateFromOrderLine : SvrProcess
{
    /// <summary>Invoice rule "After Order Delivered" (Java <c>MOrder.INVOICERULE_AfterOrderDelivered</c>).</summary>
    private const string INVOICERULE_AfterOrderDelivered = "O";

    /// <summary>Invoice rule "After Delivery" (Java <c>MOrder.INVOICERULE_AfterDelivery</c>).</summary>
    private const string INVOICERULE_AfterDelivery = "D";

    /// <summary>Invoice rule "Customer Schedule After Delivery" (Java <c>MOrder.INVOICERULE_CustomerScheduleAfterDelivery</c>).</summary>
    private const string INVOICERULE_CustomerScheduleAfterDelivery = "S";

    /// <summary>Invoice rule "Immediate" (Java <c>MOrder.INVOICERULE_Immediate</c>).</summary>
    private const string INVOICERULE_Immediate = "I";

    /// <summary>Parameter name for Date Invoiced.</summary>
    private const string DATEINVOICED = "DateInvoiced";

    /// <summary>Parameter name for Document Action.</summary>
    private const string DOCACTION = "DocAction";

    /// <summary>Parameter name for Consolidate to one Document.</summary>
    private const string CONSOLIDATEDOCUMENT = "ConsolidateDocument";

    /// <summary>Parameter name for Document Type.</summary>
    private const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Parameter name for Trx Organization.</summary>
    private const string AD_ORGTRX_ID = "AD_OrgTrx_ID";

    /// <summary>Parameter name for Add Invoice Reference Line.</summary>
    private const string ISADDINVOICEREFERENCELINE = "IsAddInvoiceReferenceLine";

    /// <summary>Invoice frequency "Daily" (Java <c>X_C_InvoiceSchedule.INVOICEFREQUENCY_Daily</c>).</summary>
    private const string INVOICEFREQUENCY_Daily = "D";

    /// <summary>Invoice frequency "Weekly" (Java <c>X_C_InvoiceSchedule.INVOICEFREQUENCY_Weekly</c>).</summary>
    private const string INVOICEFREQUENCY_Weekly = "W";

    /// <summary>Invoice frequency "Monthly" (Java <c>X_C_InvoiceSchedule.INVOICEFREQUENCY_Monthly</c>).</summary>
    private const string INVOICEFREQUENCY_Monthly = "M";

    /// <summary>Invoice frequency "Twice Monthly" (Java <c>X_C_InvoiceSchedule.INVOICEFREQUENCY_TwiceMonthly</c>).</summary>
    private const string INVOICEFREQUENCY_TwiceMonthly = "T";

    /// <summary>Invoice week day "Sunday" (Java <c>X_C_InvoiceSchedule.INVOICEWEEKDAY_Sunday</c>).</summary>
    private const string INVOICEWEEKDAY_Sunday = "7";

    /// <summary>Invoice week day "Monday" (Java <c>X_C_InvoiceSchedule.INVOICEWEEKDAY_Monday</c>).</summary>
    private const string INVOICEWEEKDAY_Monday = "1";

    /// <summary>Invoice week day "Tuesday" (Java <c>X_C_InvoiceSchedule.INVOICEWEEKDAY_Tuesday</c>).</summary>
    private const string INVOICEWEEKDAY_Tuesday = "2";

    /// <summary>Invoice week day "Wednesday" (Java <c>X_C_InvoiceSchedule.INVOICEWEEKDAY_Wednesday</c>).</summary>
    private const string INVOICEWEEKDAY_Wednesday = "3";

    /// <summary>Invoice week day "Friday" (Java <c>X_C_InvoiceSchedule.INVOICEWEEKDAY_Friday</c>).</summary>
    private const string INVOICEWEEKDAY_Friday = "5";

    /// <summary>Invoice week day "Saturday" (Java <c>X_C_InvoiceSchedule.INVOICEWEEKDAY_Saturday</c>).</summary>
    private const string INVOICEWEEKDAY_Saturday = "6";

    /// <summary>The current Invoice.</summary>
    private MInvoice? invoice = null;

    /// <summary>The current Shipment.</summary>
    private MInOut? m_ship = null;

    /// <summary>Number of Invoices.</summary>
    private int m_created = 0;

    /// <summary>Line Number.</summary>
    private int m_line = 0;

    /// <summary>Business Partner.</summary>
    private MBPartner? m_bp = null;

    /// <summary>The selected order lines (Java <c>m_records</c>).</summary>
    private List<MOrderLine> m_records = null!;

    /// <summary>The orders to invoice (Java <c>ordersToInvoice</c>).</summary>
    private List<MOrder> ordersToInvoice = null!;

    /// <summary>The invoices created (Java <c>m_invoices</c>).</summary>
    private List<MInvoice> m_invoices = null!;

    /// <summary>Parameter Value for Date Invoiced.</summary>
    private DateTime? dateInvoiced;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool isConsolidateDocument;

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <summary>Parameter Value for Trx Organization.</summary>
    private int orgTrxId;

    /// <summary>Parameter Value for Add Invoice Reference Line.</summary>
    private bool isAddInvoiceReferenceLine;

    /// <summary>Getter Parameter Value for Date Invoiced.</summary>
    private DateTime? GetDateInvoiced() => dateInvoiced;

    /// <summary>Setter Parameter Value for Date Invoiced.</summary>
    /// <param name="dateInvoiced">Date invoiced.</param>
    private void SetDateInvoiced(DateTime? dateInvoiced) => this.dateInvoiced = dateInvoiced;

    /// <summary>Getter Parameter Value for Document Action.</summary>
    private string? GetDocAction() => docAction;

    /// <summary>Setter Parameter Value for Document Action.</summary>
    /// <param name="docAction">Document action.</param>
    private void SetDocAction(string? docAction) => this.docAction = docAction;

    /// <summary>Getter Parameter Value for Consolidate to one Document.</summary>
    private bool IsConsolidateDocument() => isConsolidateDocument;

    /// <summary>Getter Parameter Value for Document Type.</summary>
    private int GetDocTypeId() => docTypeId;

    /// <summary>Getter Parameter Value for Trx Organization.</summary>
    private int GetOrgTrxId() => orgTrxId;

    /// <summary>Getter Parameter Value for Add Invoice Reference Line.</summary>
    private bool IsAddInvoiceReferenceLine() => isAddInvoiceReferenceLine;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        //	Java: super.prepare() - the folded generated parameter block.
        dateInvoiced = GetParameterAsTimestamp(DATEINVOICED);
        docAction = GetParameterAsString(DOCACTION);
        isConsolidateDocument = GetParameterAsBoolean(CONSOLIDATEDOCUMENT);
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
        orgTrxId = GetParameterAsInt(AD_ORGTRX_ID);
        isAddInvoiceReferenceLine = GetParameterAsBoolean(ISADDINVOICEREFERENCELINE);

        //	Login Date
        if (GetDateInvoiced() is null)
        {
            SetDateInvoiced(GetContextAsDate(GetCtx(), "#Date"));
            if (GetDateInvoiced() is null)
            {
                SetDateInvoiced(DateTime.Now);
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
    }	//	prepare

    /// <summary>
    /// Generate Invoices.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        var orderClause = new System.Text.StringBuilder();
        m_invoices = [];
        if (!IsConsolidateDocument())
        {
            orderClause.Append("C_BPartner_ID, C_Order_ID, line");
        }
        else
        {
            orderClause.Append("C_BPartner_ID");
        }

        var whereClause = "EXISTS (SELECT T_Selection_ID FROM T_Selection WHERE  T_Selection.AD_PInstance_ID=? "
                          + " AND T_Selection.T_Selection_ID=c_orderLine.C_OrderLine_ID)";
        m_records = new Query(GetCtx(), MOrderLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetAD_PInstance_ID())
            .SetOrderBy(orderClause.ToString())
            .SetClient_ID()
            .List<MOrderLine>();

        ordersToInvoice = [];
        foreach (var orderLine in m_records)
        {
            var isadded = false;
            foreach (var order in ordersToInvoice)
            {
                if (order.C_Order_ID == orderLine.C_Order_ID)
                {
                    isadded = true;
                    break;
                }
            }

            if (!isadded)
            {
                ordersToInvoice.Add(orderLine.getParent());
            }
        }

        var msg = new System.Text.StringBuilder();
        foreach (var order in ordersToInvoice)
        {
            if (msg.Length > 0)
            {
                msg.Append(", ");
            }

            //
            msg.Append(Generate(order));
        }

        //
        return msg.ToString();
    }	//	doIt

    /// <summary>
    /// Generate Invoices.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <returns>info.</returns>
    private string Generate(MOrder order)
    {
        try
        {
            //	New Invoice Location
            if (!IsConsolidateDocument()
                || (invoice is not null
                    && invoice.C_BPartner_Location_ID != order.Bill_Location_ID))
            {
                CompleteInvoice();
            }

            var completeOrder = INVOICERULE_AfterOrderDelivered == order.InvoiceRule;

            //	Schedule After Delivery
            var doInvoice = false;
            if (INVOICERULE_CustomerScheduleAfterDelivery == order.InvoiceRule)
            {
                m_bp = new MBPartner(GetCtx(), order.Bill_BPartner_ID, null);
                if (m_bp.C_InvoiceSchedule_ID == 0)
                {
                    log.Warning("BPartner has no Schedule - set to After Delivery");
                    order.InvoiceRule = INVOICERULE_AfterDelivery;
                    order.SaveEx();
                }
                else
                {
                    //	Java: MInvoiceSchedule.get(...).canInvoice(...): see the type remarks for the substitution.
                    var invoiceSchedule = new X_C_InvoiceSchedule(GetCtx(), m_bp.C_InvoiceSchedule_ID, Get_TrxName());
                    if (CanInvoice(invoiceSchedule, order.DateOrdered, order.GrandTotal))
                    {
                        doInvoice = true;
                    }
                    else
                    {
                        return "";
                    }
                }
            }	//	Schedule

            //	After Delivery
            if (doInvoice || INVOICERULE_AfterDelivery == order.InvoiceRule)
            {
                var shipments = GetShipments(order);
                foreach (var ship in shipments)
                {
                    if (!ship.IsComplete() //	ignore incomplete or reversals
                        || string.Equals(ship.GetDocStatus(), DocAction.STATUS_Reversed, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var shipLines = ship.GetLines(false);
                    foreach (var shipLine in shipLines)
                    {
                        if (!order.isOrderLine(shipLine.C_OrderLine_ID))
                        {
                            continue;
                        }

                        if (!(GetSelectionKeys() ?? []).Contains(shipLine.C_OrderLine_ID))
                        {
                            continue;
                        }

                        if (shipLine.IsInvoiced != "Y")
                        {
                            CreateLine(order, ship, shipLine);
                        }
                    }

                    m_line += 1000;
                }
            }
            //	After Order Delivered, Immediate
            else
            {
                var oLines = order.getLines(true, null);
                foreach (var oLine in oLines)
                {
                    if (!(GetSelectionKeys() ?? []).Contains(oLine.C_OrderLine_ID))
                    {
                        continue;
                    }

                    var toInvoice = (oLine.QtyOrdered ?? 0m) - (oLine.QtyInvoiced ?? 0m);
                    if (toInvoice == 0m && oLine.M_Product_ID != 0)
                    {
                        continue;
                    }

                    //
                    var fullyDelivered = (oLine.QtyOrdered ?? 0m) == (oLine.QtyDelivered ?? 0m);

                    //	Complete Order
                    if (completeOrder && !fullyDelivered)
                    {
                        log.Fine("Failed CompleteOrder - " + oLine);
                        AddLog(Msg.GetMsg(GetCtx(), "GenerateInvoiceFromInOut.InvoiceRule.NotSupported") + oLine); // Elaine 2008/11/25
                        completeOrder = false;
                        break;
                    }
                    //	Immediate
                    else if (INVOICERULE_Immediate == order.InvoiceRule)
                    {
                        log.Fine("Immediate - ToInvoice=" + toInvoice + " - " + oLine);
                        var qtyEntered = toInvoice;
                        //	Correct UOM for QtyEntered
                        if ((oLine.QtyEntered ?? 0m) != (oLine.QtyOrdered ?? 0m))
                        {
                            qtyEntered = Math.Round(
                                toInvoice * (oLine.QtyEntered ?? 0m) / (oLine.QtyOrdered ?? 0m),
                                12, MidpointRounding.AwayFromZero);
                        }

                        CreateLine(order, oLine, toInvoice, qtyEntered);
                    }
                    else
                    {
                        log.Fine("Failed: " + order.InvoiceRule
                                              + " - ToInvoice=" + toInvoice + " - " + oLine);
                        AddLog("Failed: " + order.InvoiceRule
                                           + " - ToInvoice=" + toInvoice + " - " + oLine);
                    }
                }	//	for all order lines

                if (INVOICERULE_Immediate == order.InvoiceRule)
                {
                    m_line += 1000;
                }
            }

            //	Complete Order successful
            if (completeOrder && INVOICERULE_AfterOrderDelivered == order.InvoiceRule)
            {
                var shipments = GetShipments(order);
                foreach (var ship in shipments)
                {
                    if (!ship.IsComplete() //	ignore incomplete or reversals
                        || string.Equals(ship.GetDocStatus(), DocAction.STATUS_Reversed, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var shipLines = ship.GetLines(false);
                    foreach (var shipLine in shipLines)
                    {
                        if (!order.isOrderLine(shipLine.C_OrderLine_ID))
                        {
                            continue;
                        }

                        if (shipLine.IsInvoiced != "Y")
                        {
                            CreateLine(order, ship, shipLine);
                        }
                    }

                    m_line += 1000;
                }
            }	//	complete Order
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        CompleteInvoice();
        return "@C_Order_ID@: " + order.DocumentNo + "[@C_Invoice_ID@ @Created@: " + m_created + "]";
    }	//	generate

    /**************************************************************************
     * 	Create Invoice Line from Order Line
     *	@param order order
     *	@param orderLine line
     *	@param qtyInvoiced qty
     *	@param qtyEntered qty
     */
    /// <summary>
    /// Create Invoice Line from Order Line.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <param name="orderLine">Order line.</param>
    /// <param name="qtyInvoiced">Quantity invoiced.</param>
    /// <param name="qtyEntered">Quantity entered.</param>
    private void CreateLine(MOrder order, MOrderLine orderLine, decimal qtyInvoiced, decimal qtyEntered)
    {
        if (invoice is null)
        {
            invoice = new MInvoice(order, 0, GetDateInvoiced());
            if (GetOrgTrxId() != 0)
            {
                invoice.AD_Org_ID = GetOrgTrxId();
            }

            if (GetDocTypeId() != 0)
            {
                invoice.setC_DocType_ID(GetDocTypeId());
            }

            invoice.SaveEx();
        }

        //	The Java code uses the field directly; the local keeps the nullable analysis quiet without changing
        //	behaviour (the field is non-null after the block above).
        var currentInvoice = invoice;
        //
        var line = new MInvoiceLine(currentInvoice);
        line.setOrderLine(orderLine);
        line.setQtyInvoiced(qtyInvoiced);
        line.setQtyEntered(qtyEntered);
        line.Line = m_line + orderLine.Line;
        line.SaveEx();
        log.Fine(line.ToString());
    }	//	createLine

    /// <summary>
    /// Create Invoice Line from Shipment.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <param name="ship">Shipment header.</param>
    /// <param name="sLine">Shipment line.</param>
    private void CreateLine(MOrder order, MInOut ship, MInOutLine sLine)
    {
        if (invoice is null)
        {
            invoice = new MInvoice(order, 0, GetDateInvoiced());
            if (GetOrgTrxId() != 0)
            {
                invoice.AD_Org_ID = GetOrgTrxId();
            }

            if (GetDocTypeId() != 0)
            {
                invoice.setC_DocType_ID(GetDocTypeId());
            }

            invoice.SaveEx();
        }

        //	The Java code uses the field directly; see the other CreateLine overload.
        var currentInvoice = invoice;
        //	Create Shipment Comment Line
        if (IsAddInvoiceReferenceLine()
            && (m_ship is null
                || m_ship.M_InOut_ID != ship.M_InOut_ID))
        {
            var dt = MDocType.Get(GetCtx(), ship.C_DocType_ID);
            if (m_bp is null || m_bp.C_BPartner_ID != ship.C_BPartner_ID)
            {
                m_bp = new MBPartner(GetCtx(), ship.C_BPartner_ID, Get_TrxName());
            }

            //	Reference: Delivery: 12345 - 12.12.12
            var client = MClient.Get(GetCtx(), order.AD_Client_ID);
            string? AD_Language = client.GetAD_Language();
            if (client.IsMultiLingualDocument == "Y" && m_bp.AD_Language is not null)
            {
                AD_Language = m_bp.AD_Language;
            }

            if (AD_Language is null)
            {
                AD_Language = Language.GetBaseAD_Language();
            }

            var format = DisplayType.GetDateFormat(DisplayType.Date, Language.GetLanguage(AD_Language));
            var reference = dt.GetPrintName(m_bp.AD_Language)
                            + ": " + ship.DocumentNo
                            + " - " + format.Format(ship.MovementDate ?? DateTime.MinValue);
            m_ship = ship;
            //
            var line = new MInvoiceLine(currentInvoice);
            line.IsDescription = "Y";
            line.Description = reference;
            line.Line = m_line + sLine.Line - 2;
            line.SaveEx();
            //	Optional Ship Address if not Bill Address
            if (order.Bill_Location_ID != ship.C_BPartner_Location_ID)
            {
                //	Java dereferences getBPLocation(...) directly (a NullPointerException when it does not exist).
                var addr = MLocation.GetBPLocation(GetCtx(), ship.C_BPartner_Location_ID, null)!;
                line = new MInvoiceLine(currentInvoice);
                line.IsDescription = "Y";
                line.Description = addr.ToString();
                line.Line = m_line + sLine.Line - 1;
                line.SaveEx();
            }
        }

        //
        var invLine = new MInvoiceLine(currentInvoice);
        invLine.setShipLine(sLine);
        if (sLine.SameOrderLineUOM())
        {
            invLine.setQtyEntered(sLine.QtyEntered);
        }
        else
        {
            invLine.setQtyEntered(sLine.MovementQty);
        }

        invLine.setQtyInvoiced(sLine.MovementQty);
        invLine.Line = m_line + sLine.Line;
        //@Trifon - special handling when ShipLine.ToBeInvoiced='N'
        if (sLine.ToBeInvoiced != "Y")
        {
            invLine.PriceEntered = 0m;
            invLine.setPriceActual(0m);
            invLine.PriceLimit = 0m;
            invLine.PriceList = 0m;
            //setC_Tax_ID(oLine.getC_Tax_ID());
            invLine.setLineNetAmt(0m);
            invLine.IsDescription = "Y";
        }

        invLine.SaveEx();
        //	Link
        sLine.IsInvoiced = "Y";
        sLine.SaveEx();

        log.Fine(invLine.ToString());
    }	//	createLine

    /// <summary>
    /// Complete Invoice.
    /// </summary>
    private void CompleteInvoice()
    {
        var currentInvoice = invoice;
        if (currentInvoice is not null)
        {
            //	Java passes getDocAction() directly; prepare() guarantees a non-null action.
            if (!currentInvoice.ProcessIt(GetDocAction()!))
            {
                log.Warning("completeInvoice - failed: " + currentInvoice);
                AddLog(Msg.GetMsg(GetCtx(), "GenerateInvoiceFromInOut.completeInvoice.Failed") + currentInvoice); // Elaine 2008/11/25
            }

            currentInvoice.SaveEx();

            AddLog(currentInvoice.C_Invoice_ID, currentInvoice.DateInvoiced, null,
                currentInvoice.GetDocumentNo());
            m_invoices.Add(currentInvoice);
            m_created++;
        }

        invoice = null;
        m_ship = null;
        m_line = 0;
    }	//	completeInvoice

    /// <summary>
    /// Reproduction of <c>MOrder.getShipments()</c>: the shipments whose lines reference lines of this order.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <returns>The shipments, newest first.</returns>
    /// <remarks>The ported <see cref="MOrder"/> does not declare <c>getShipments()</c> (its remarks document the gap),
    /// so this helper runs the same query the Java method runs.</remarks>
    private List<MInOut> GetShipments(MOrder order)
    {
        const string whereClause = "EXISTS (SELECT 1 FROM M_InOutLine iol, C_OrderLine ol"
                                   + " WHERE iol.M_InOut_ID=M_InOut.M_InOut_ID"
                                   + " AND iol.C_OrderLine_ID=ol.C_OrderLine_ID"
                                   + " AND ol.C_Order_ID=?)";
        return new Query(GetCtx(), X_M_InOut.Table_Name, whereClause, Get_TrxName())
            .SetParameters(order.C_Order_ID)
            .SetOrderBy("M_InOut_ID DESC")
            .List<MInOut>();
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
    /// Reproduction of <c>MInvoiceSchedule.canInvoice(Timestamp, BigDecimal)</c>.
    /// </summary>
    /// <param name="schedule">Invoice schedule (the ported generated row).</param>
    /// <param name="xDate">Date to test.</param>
    /// <param name="orderAmount">Order amount.</param>
    /// <returns><see langword="true"/> when an invoice may be created.</returns>
    /// <remarks>
    /// The <c>MInvoiceSchedule</c> model class is not ported; this method reproduces its body over the generated
    /// <see cref="X_C_InvoiceSchedule"/> row (see the type remarks). Java's <c>INVOICEFREQUENCY_TwiceMonthly</c>
    /// "Bi-Monthly (+15)" block is unreachable in that body (the monthly condition above it also matches
    /// <c>TwiceMonthly</c> and returns), so it is omitted. This is the identical helper the sibling port
    /// <c>InvoiceGenerateFromShipment</c> carries.
    /// </remarks>
    private static bool CanInvoice(X_C_InvoiceSchedule schedule, DateTime? xDate, decimal? orderAmount)
    {
        //	Amount
        if (schedule.IsAmount == "Y" && schedule.Amt is not null && orderAmount is not null
            && orderAmount >= schedule.Amt)
        {
            return true;
        }

        //	Daily
        if (INVOICEFREQUENCY_Daily == schedule.InvoiceFrequency)
        {
            return true;
        }

        //	Remove time
        var invoiceDate = TimeUtil.GetDay(xDate);
        var today = TimeUtil.GetToday();

        //	Weekly
        if (INVOICEFREQUENCY_Weekly == schedule.InvoiceFrequency)
        {
            var cutoff = GetWeekDay(today, GetCalendarDay(schedule.InvoiceWeekDayCutoff));
            if (cutoff > today)
            {
                cutoff = cutoff.AddDays(-7);
            }

            if (invoiceDate > cutoff)
            {
                return false;
            }

            //
            var invoiceDay = GetWeekDay(today, GetCalendarDay(schedule.InvoiceWeekDay));
            if (invoiceDay > today)
            {
                invoiceDay = invoiceDay.AddDays(-7);
            }

            if (invoiceDate > invoiceDay)
            {
                return false;
            }

            //	Java logs "canInvoice - Date=xDate > Cutoff/Invoice=..." at FINE level here.
            return true;
        }

        //	Monthly
        if (INVOICEFREQUENCY_Monthly == schedule.InvoiceFrequency
            || INVOICEFREQUENCY_TwiceMonthly == schedule.InvoiceFrequency)
        {
            if (schedule.InvoiceDayCutoff > 0)
            {
                var cutoff = GetDayOfMonth(today, schedule.InvoiceDayCutoff);
                if (cutoff > today)
                {
                    cutoff = cutoff.AddMonths(-1);
                }

                if (invoiceDate > cutoff)
                {
                    return false;
                }
            }

            var invoiceDay = GetDayOfMonth(today, schedule.InvoiceDay);
            if (invoiceDay > today)
            {
                invoiceDay = invoiceDay.AddMonths(-1);
            }

            if (invoiceDate > invoiceDay)
            {
                return false;
            }

            return true;
        }

        return false;
    } //	canInvoice

    /// <summary>
    /// Java's <c>Calendar.set(Calendar.DAY_OF_MONTH, day)</c> on today's calendar: the date of the given day of the
    /// current month, rolling into the next month when the day does not exist.
    /// </summary>
    /// <param name="today">Today.</param>
    /// <param name="day">Day of month.</param>
    /// <returns>The date.</returns>
    private static DateTime GetDayOfMonth(DateTime today, int day)
        => new DateTime(today.Year, today.Month, 1).AddDays(day - 1);

    /// <summary>
    /// Java's <c>Calendar.set(Calendar.DAY_OF_WEEK, day)</c> on today's calendar: the given weekday inside the current
    /// week, i.e. the same day when it is today and otherwise the most recent such day.
    /// </summary>
    /// <param name="today">Today.</param>
    /// <param name="calendarDay">Java <see cref="DayOfWeek"/> value (SUNDAY=1 .. SATURDAY=7).</param>
    /// <returns>The date.</returns>
    private static DateTime GetWeekDay(DateTime today, int calendarDay)
    {
        //	Java's Calendar.SUNDAY is 1 while System.DayOfWeek.Sunday is 0.
        var target = (DayOfWeek)(calendarDay - 1);
        var delta = ((int)today.DayOfWeek - (int)target + 7) % 7;
        return today.AddDays(-delta);
    }

    /// <summary>
    /// Convert to Calendar day.
    /// </summary>
    /// <param name="day">Invoice week day.</param>
    /// <returns>day.</returns>
    private static int GetCalendarDay(string? day)
    {
        if (INVOICEWEEKDAY_Friday == day)
        {
            return 6; //	Calendar.FRIDAY
        }

        if (INVOICEWEEKDAY_Saturday == day)
        {
            return 7; //	Calendar.SATURDAY
        }

        if (INVOICEWEEKDAY_Sunday == day)
        {
            return 1; //	Calendar.SUNDAY
        }

        if (INVOICEWEEKDAY_Monday == day)
        {
            return 2; //	Calendar.MONDAY
        }

        if (INVOICEWEEKDAY_Tuesday == day)
        {
            return 3; //	Calendar.TUESDAY
        }

        if (INVOICEWEEKDAY_Wednesday == day)
        {
            return 4; //	Calendar.WEDNESDAY
        }

        //	if (INVOICEWEEKDAY_Thursday.equals(day))
        return 5; //	Calendar.THURSDAY
    } //	getCalendarDay
}	//	InvoiceGenerate
