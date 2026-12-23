using System.Data.Common;
using System.Globalization;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate Invoices from Shipments.
/// Port of <c>org.adempiere.process.InvoiceGenerateFromShipment</c> (317 lines).
/// </summary>
/// <remarks>
/// The Java class extends the generated <c>InvoiceGenerateFromShipmentAbstract</c>. That abstract class is not on disk
/// as a separate type: its parameter constants, fields, getters/setters and <c>prepare()</c> body are folded into this
/// class, and <see cref="Prepare"/> reads the same parameters with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/> - the same convention as the sibling ports <c>Compiere.Process.InOutGenerate</c> and
/// <c>Compiere.Process.SB_InOutGenerateFromOrderLine</c>.
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>PreparedStatement</c> →
/// <see cref="SqlStatement"/>; <c>ResultSet</c> → <see cref="DbDataReader"/>.</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c>: the ported <see cref="Env"/> exposes no date accessor, so
/// <see cref="GetContextAsDate"/> reads the raw context entry (Java's <c>Timestamp</c> branch) and otherwise parses
/// <see cref="Env.GetContext(IDictionary{string, object}, string)"/> with the invariant culture (the substitution the
/// sibling port <c>Compiere.Process.InOutGenerate</c> established).</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</item>
/// <item>Java builds a <c>PreparedStatement</c> and binds its parameters with <c>setInt</c>; the ported
/// <see cref="SqlStatement"/> binds them when it is prepared, so the same values are collected in a list and passed to
/// one <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> call. The Java <c>catch</c> that
/// logs the prepare failure is kept, and <c>generate(null)</c> then fails inside the same <c>try</c> the Java one does.</item>
/// <item><c>ResultSet</c> rows are materialized with the ported <see cref="MInOut"/> reader constructor
/// (Java's <c>new MInOut(ctx, rs, trxName)</c>).</item>
/// <item>The generated boolean helpers <c>isInvoiced()</c>/<c>isToBeInvoiced()</c> are not emitted for the ported
/// generated classes (the port stores Y/N columns as <see cref="string"/>), so the ported <c>IsInvoiced</c> /
/// <c>ToBeInvoiced</c> properties are compared with <c>"Y"</c> / <c>"N"</c> at the same points, and
/// <c>setIsInvoiced(true)</c> is the <c>"Y"</c> assignment.</item>
/// <item><c>MInOut.DOCSTATUS_Reversed</c> is not declared by the ported <see cref="MInOut"/>; the value is "RE", which
/// <see cref="DocAction.STATUS_Reversed"/> holds, so that constant is used. Java's
/// <c>getDocStatus().equals(...)</c> is translated with the null-safe
/// <see cref="string.Equals(string?, string?, StringComparison)"/> overload.</item>
/// <item><c>IllegalStateException</c> would be <see cref="InvalidOperationException"/>; this class does not raise it.</item>
/// <item><c>MOrder.INVOICERULE_*</c> and <c>MOrder.DELIVERYRULE_*</c> are private in the ported <see cref="MOrder"/>,
/// so the invoice rules this class needs are declared as private constants with the Java values (the sibling port
/// <c>Compiere.Process.InOutGenerate</c> declares the delivery rules the same way).</item>
/// <item><c>SimpleDateFormat</c>/<c>DisplayType.getDateFormat</c> → the ported <see cref="DisplayType"/> and
/// <see cref="SimpleDateFormat"/>; Java's <c>format.format(getMovementDate())</c> dereferences a possibly null
/// timestamp (NullPointerException), which is the explicit <see cref="DateTime"/> cast
/// <c>(DateTime)inOut.MovementDate</c> (it throws <see cref="InvalidOperationException"/> at the same point).</item>
/// </list>
/// <para>Substitutions for classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MInvoiceSchedule</c> (the model class) is not ported - only the generated <c>I_C_InvoiceSchedule</c> /
/// <c>X_C_InvoiceSchedule</c> rows exist. The Java call <c>MInvoiceSchedule.get(ctx, id, trxName)</c> is therefore the
/// generated row constructor <see cref="X_C_InvoiceSchedule"/>, and <c>canInvoice(dateOrdered, grandTotal)</c> is
/// reproduced by <see cref="CanInvoice"/> from the body of <c>MInvoiceSchedule.canInvoice</c>. The reproduction keeps the
/// Java behavior exactly, including the fact that the <c>INVOICEFREQUENCY_TwiceMonthly</c> branch at the end of that
/// method is unreachable (the monthly condition above it also matches <c>TwiceMonthly</c> and returns). That unreachable
/// "Bi-Monthly (+15)" block is omitted.</item>
/// <item><c>MInvoiceSchedule.get</c> also caches the row; the generated constructor loads it from the database. The row
/// contents are the same; only the cache is lost (documented gap of the model class).</item>
/// <item><c>MInvoiceSchedule.INVOICEFREQUENCY_*</c> / <c>INVOICEWEEKDAY_*</c> constants are not declared by the ported
/// generated class; they are declared here with the Java values. The <c>log.fine</c> diagnostics inside
/// <c>canInvoice</c> are not reproduced by <see cref="CanInvoice"/>: they only format the same intermediate dates the
/// method already computed, and the reproduction is a static helper (the process logger is per instance).</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item>The generated setters of <c>InvoiceGenerateFromShipmentAbstract</c> that the Java class never calls
/// (<c>setOrgId</c>, <c>setInOutId</c>, <c>setBPartnerId</c>, <c>setConsolidateDocument</c>, <c>setOrgTrxId</c>,
/// <c>setIsAddInvoiceReferenceLine</c>) are not reproduced; the two setters the class uses (<c>setDateInvoiced</c> and
/// <c>setDocAction</c>) are.</item>
/// <item>The generated <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c> helpers are omitted: nothing in
/// the ported code calls them.</item>
/// </list>
/// </remarks>
public class InvoiceGenerateFromShipment : SvrProcess
{
    /// <summary>Invoice rule "After Delivery" (Java <c>MOrder.INVOICERULE_AfterDelivery</c>).</summary>
    private const string INVOICERULE_AfterDelivery = "D";

    /// <summary>Invoice rule "Customer Schedule After Delivery" (Java <c>MOrder.INVOICERULE_CustomerScheduleAfterDelivery</c>).</summary>
    private const string INVOICERULE_CustomerScheduleAfterDelivery = "S";

    /// <summary>Parameter name for Date Invoiced.</summary>
    private const string DATEINVOICED = "DateInvoiced";

    /// <summary>Parameter name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter name for Shipment/Receipt.</summary>
    private const string M_INOUT_ID = "M_InOut_ID";

    /// <summary>Parameter name for Business Partner.</summary>
    private const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter name for Document Action.</summary>
    private const string DOCACTION = "DocAction";

    /// <summary>Parameter name for Consolidate to one Document.</summary>
    private const string CONSOLIDATEDOCUMENT = "ConsolidateDocument";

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

    /// <summary>The current Shipment.</summary>
    private MInOut? m_ship;

    /// <summary>Number of Invoices.</summary>
    private int m_created;

    /// <summary>Line Number.</summary>
    private int m_line;

    /// <summary>Business Partner.</summary>
    private MBPartner? m_bp;

    /// <summary>Parameter Value for Date Invoiced.</summary>
    private DateTime? dateInvoiced;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Shipment/Receipt.</summary>
    private int inOutId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool isConsolidateDocument;

    /// <summary>Parameter Value for Trx Organization.</summary>
    private int orgTrxId;

    /// <summary>Parameter Value for Add Invoice Reference Line.</summary>
    private bool isAddInvoiceReferenceLine;

    /// <summary>Getter Parameter Value for Date Invoiced.</summary>
    private DateTime? GetDateInvoiced() => dateInvoiced;

    /// <summary>Setter Parameter Value for Date Invoiced.</summary>
    /// <param name="dateInvoiced">Date invoiced.</param>
    private void SetDateInvoiced(DateTime? dateInvoiced) => this.dateInvoiced = dateInvoiced;

    /// <summary>Getter Parameter Value for Organization.</summary>
    private int GetOrgId() => orgId;

    /// <summary>Getter Parameter Value for Shipment/Receipt.</summary>
    private int GetInOutId() => inOutId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    private int GetBPartnerId() => bPartnerId;

    /// <summary>Getter Parameter Value for Document Action.</summary>
    private string? GetDocAction() => docAction;

    /// <summary>Setter Parameter Value for Document Action.</summary>
    /// <param name="docAction">Document action.</param>
    private void SetDocAction(string? docAction) => this.docAction = docAction;

    /// <summary>Getter Parameter Value for Consolidate to one Document.</summary>
    private bool IsConsolidateDocument() => isConsolidateDocument;

    /// <summary>Getter Parameter Value for Trx Organization.</summary>
    private int GetOrgTrxId() => orgTrxId;

    /// <summary>Getter Parameter Value for Add Invoice Reference Line.</summary>
    private bool IsAddInvoiceReferenceLine() => isAddInvoiceReferenceLine;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        dateInvoiced = GetParameterAsTimestamp(DATEINVOICED);
        orgId = GetParameterAsInt(AD_ORG_ID);
        inOutId = GetParameterAsInt(M_INOUT_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        docAction = GetParameterAsString(DOCACTION);
        isConsolidateDocument = GetParameterAsBoolean(CONSOLIDATEDOCUMENT);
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
    }

    /// <summary>
    /// Generate Invoices from Shipments.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        log.Info("Selection=" + IsSelection() + ", DateInvoiced=" + GetDateInvoiced()
                                                         + ", AD_Org_ID=" + GetOrgId() + ", C_BPartner_ID=" + GetBPartnerId()
                                                         + ", M_InOut_ID=" + GetInOutId() + ", DocAction=" + GetDocAction()
                                                         + ", Consolidate=" + IsConsolidateDocument());
        //
        string sql;
        if (IsSelection())
        {
            //	VInvoiceGenFromShipment
            sql = "SELECT M_InOut.* FROM M_InOut, T_Selection "
                  + "WHERE M_InOut.DocStatus='CO' AND M_InOut.IsSOTrx='Y' "
                  + " AND M_InOut.M_InOut_ID = T_Selection.T_Selection_ID "
                  + " AND T_Selection.AD_PInstance_ID=? "
                  + "ORDER BY M_InOut.M_InOut_ID";
            //+ "ORDER BY M_InOut.M_Warehouse_ID, M_InOut.PriorityRule, M_InOut.C_BPartner_ID, M_InOut.C_BPartner_Location_ID, M_InOut.M_InOut_ID";
        }
        else
        {
            sql = "SELECT * FROM M_InOut o "
                  + "WHERE DocStatus IN('CO','CL') AND IsSOTrx='Y'";
            if (GetInOutId() != 0)
            {
                sql += " AND M_InOut_ID=?";
            }
            else
            {
                if (GetOrgId() != 0)
                {
                    sql += " AND AD_Org_ID=?";
                }

                if (GetBPartnerId() != 0)
                {
                    sql += " AND C_BPartner_ID=?";
                }
            }

            //
            sql += " AND EXISTS (SELECT 1 FROM M_InOutLine ol "
                   + "WHERE o.M_InOut_ID=ol.M_InOut_ID AND ol.IsInvoiced='N') "
                   + "ORDER BY M_InOut_ID";
            //+ "ORDER BY M_Warehouse_ID, PriorityRule, C_BPartner_ID, C_BPartner_Location_ID, M_InOut_ID";
        }

        var parameters = new List<object?>();
        if (IsSelection())
        {
            parameters.Add(GetAD_PInstance_ID());
        }
        else
        {
            if (GetInOutId() != 0)
            {
                parameters.Add(GetInOutId());
            }
            else
            {
                if (GetOrgId() != 0)
                {
                    parameters.Add(GetOrgId());
                }

                if (GetBPartnerId() != 0)
                {
                    parameters.Add(GetBPartnerId());
                }
            }
        }

        SqlStatement? pstmt = null;
        try
        {
            pstmt = DB.PrepareStatement(sql, parameters, Get_TrxName());
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Config(sql);
        return Generate(pstmt);
    }

    //@Trifon
    /// <summary>
    /// Generate the invoices of the selected shipments.
    /// </summary>
    /// <param name="pstmt">Job query; <see langword="null"/> when the prepare failed, as in Java.</param>
    /// <returns>info.</returns>
    private string Generate(SqlStatement? pstmt)
    {
        var rs_cnt = 0;
        MInvoice? invoice = null;
        DbDataReader? rs = null;
        try
        {
            rs = pstmt!.ExecuteReader();
            while (rs.Read())
            {
                rs_cnt++;
                var inOut = new MInOut(GetCtx(), rs, Get_TrxName());
                if (!inOut.IsComplete() //	ignore incomplete or reversals
                    || string.Equals(inOut.GetDocStatus(), DocAction.STATUS_Reversed, StringComparison.Ordinal))
                {
                    continue;
                }

                var order = new MOrder(GetCtx(), inOut.C_Order_ID, Get_TrxName());
                log.Config("inOut " + inOut);
                log.Config("order " + order + " InvoiceRule=" + order.InvoiceRule);

                //	New Invoice Location
                if (!IsConsolidateDocument()
                    || (invoice is not null && invoice.C_BPartner_Location_ID != order.Bill_Location_ID))
                {
                    invoice = CompleteInvoice(invoice);
                }

                /* Info INVOICERULEs:
                    INVOICERULE_AfterOrderDelivered = "O";
                    INVOICERULE_AfterDelivery = "D";
                    INVOICERULE_CustomerScheduleAfterDelivery = "S";
                    INVOICERULE_Immediate = "I";
                 */
                //	Schedule After Delivery
                var doInvoice = false;
                log.Config("InvoiceRule=" + order.InvoiceRule + " order " + order);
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
                        //  Java: MInvoiceSchedule.get(...).canInvoice(...): see the type remarks for the substitution.
                        var invoiceSchedule = new X_C_InvoiceSchedule(GetCtx(), m_bp.C_InvoiceSchedule_ID, Get_TrxName());
                        if (CanInvoice(invoiceSchedule, order.DateOrdered, order.GrandTotal))
                        {
                            doInvoice = true;
                        }
                        else
                        {
                            continue;
                        }
                    }
                } // CustomerScheduleAfterDelivery

                //	After Delivery - Invoice per Delivery
                if (doInvoice || INVOICERULE_AfterDelivery == order.InvoiceRule)
                {
                    var shipLines = inOut.GetLines(false);
                    foreach (var inOutLine in shipLines)
                    {
                        if (inOutLine.IsInvoiced != "Y")
                        {
                            invoice = CreateInvoiceLineFromShipmentLine(invoice, order, inOut, inOutLine);
                        }
                    }

                    m_line += 1000;
                }
                //	After Order Delivered, Immediate
                else
                {
                    throw new AdempiereException(Msg.GetMsg(GetCtx(), "GenerateInvoiceFromInOut.InvoiceRule.NotSupported"));
                }
            } // for all Shipments
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
        finally
        {
            //  Java's finally calls DB.close(rs, pstmt); the ported helpers close the ADO.NET objects they wrap.
            rs?.Dispose();
            pstmt?.Dispose();
        }

        CompleteInvoice(invoice);
        return "@Created@ = " + m_created + " @of@ " + rs_cnt;
    }

    /// <summary>
    /// Create Invoice Line from Shipment Line.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <param name="order">Order.</param>
    /// <param name="inOut">Shipment header.</param>
    /// <param name="inOutLine">Shipment line.</param>
    /// <returns>The invoice.</returns>
    private MInvoice? CreateInvoiceLineFromShipmentLine(MInvoice? invoice, MOrder order, MInOut inOut,
        MInOutLine inOutLine)
    {
        if (invoice is null)
        {
            invoice = new MInvoice(inOut, GetDateInvoiced());
            if (GetOrgTrxId() != 0)
            {
                invoice.AD_Org_ID = GetOrgTrxId();
            }

            invoice.SaveEx();
        }

        //	Create Shipment Comment Line
        if (IsAddInvoiceReferenceLine()
            && (m_ship is null || m_ship.M_InOut_ID != inOut.M_InOut_ID))
        {
            var dt = MDocType.Get(GetCtx(), inOut.C_DocType_ID);
            if (m_bp is null || m_bp.C_BPartner_ID != inOut.C_BPartner_ID)
            {
                m_bp = new MBPartner(GetCtx(), inOut.C_BPartner_ID, Get_TrxName());
            }

            //	Reference: Delivery: 12345 - 12.12.12
            var client = MClient.Get(GetCtx(), order.GetAD_Client_ID());
            string? AD_Language = client.GetAD_Language();
            if (client.IsMultiLingualDocument == "Y" && m_bp.AD_Language is { } bPartnerLanguage)
            {
                AD_Language = bPartnerLanguage;
            }

            if (AD_Language is null)
            {
                AD_Language = Language.GetBaseAD_Language();
            }

            //
            var format = DisplayType.GetDateFormat(DisplayType.Date, Language.GetLanguage(AD_Language));
            var referenceDescr = dt.GetPrintName(m_bp.AD_Language) + ": " + inOut.DocumentNo + " - "
                                 + format.Format(inOut.MovementDate ?? DateTime.MinValue);
            m_ship = inOut;
            //
            var descInvLine = new MInvoiceLine(invoice);
            descInvLine.IsDescription = "Y";
            descInvLine.Description = referenceDescr;
            descInvLine.Line = m_line + inOutLine.Line - 2;
            descInvLine.SaveEx();
            //	Optional Ship Address if not Bill Address
            if (order.Bill_Location_ID != inOut.C_BPartner_Location_ID)
            {
                //  Java dereferences getBPLocation(...) directly (a NullPointerException when it does not exist).
                var addr = MLocation.GetBPLocation(GetCtx(), inOut.C_BPartner_Location_ID, null)!;
                descInvLine = new MInvoiceLine(invoice);
                descInvLine.IsDescription = "Y";
                descInvLine.Description = addr.ToString();
                descInvLine.Line = m_line + inOutLine.Line - 1;
                descInvLine.SaveEx();
            }
        }

        //
        var invLine = new MInvoiceLine(invoice);
        invLine.setShipLine(inOutLine);
        if (inOutLine.SameOrderLineUOM())
        {
            invLine.setQtyEntered(inOutLine.QtyEntered);
        }
        else
        {
            invLine.setQtyEntered(inOutLine.MovementQty);
        }

        invLine.setQtyInvoiced(inOutLine.MovementQty);
        invLine.Line = m_line + inOutLine.Line;
        //@Trifon - special handling when ShipLine.ToBeInvoiced='N'
        if (inOutLine.ToBeInvoiced != "Y")
        {
            invLine.PriceEntered = 0m;
            invLine.setPriceActual(0m);
            invLine.PriceList = 0m;
            invLine.PriceLimit = 0m;
            //setC_Tax_ID(oLine.getC_Tax_ID());
            invLine.setLineNetAmt(0m);
            invLine.IsDescription = "Y";
        }

        invLine.SaveEx();
        //	Link
        inOutLine.IsInvoiced = "Y";
        inOutLine.SaveEx();
        log.Fine(invLine.ToString());
        return invoice;
    }

    /// <summary>
    /// Complete Invoice.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns>Always <see langword="null"/>, as in Java.</returns>
    private MInvoice? CompleteInvoice(MInvoice? invoice)
    {
        if (invoice is not null)
        {
            if (!invoice.ProcessIt(GetDocAction()!))
            {
                log.Warning("completeInvoice - failed: " + invoice);
                AddLog(Msg.GetMsg(GetCtx(), "GenerateInvoiceFromInOut.completeInvoice.Failed") + invoice); // Elaine 2008/11/25
            }

            invoice.SaveEx();
            //
            AddLog(invoice.C_Invoice_ID, invoice.DateInvoiced, null, invoice.GetDocumentNo());
            m_created++;
        }

        invoice = null;
        m_ship = null;
        m_line = 0;

        return invoice;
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
    /// <c>TwiceMonthly</c> and returns), so it is omitted.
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
            var invoice = GetWeekDay(today, GetCalendarDay(schedule.InvoiceWeekDay));
            if (invoice > today)
            {
                invoice = invoice.AddDays(-7);
            }

            if (invoiceDate > invoice)
            {
                return false;
            }

            //  Java logs "canInvoice - Date=xDate > Cutoff/Invoice=..." at FINE level here.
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

            var invoice = GetDayOfMonth(today, schedule.InvoiceDay);
            if (invoice > today)
            {
                invoice = invoice.AddMonths(-1);
            }

            if (invoiceDate > invoice)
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
        //  Java's Calendar.SUNDAY is 1 while System.DayOfWeek.Sunday is 0.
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
            return 6; //  Calendar.FRIDAY
        }

        if (INVOICEWEEKDAY_Saturday == day)
        {
            return 7; //  Calendar.SATURDAY
        }

        if (INVOICEWEEKDAY_Sunday == day)
        {
            return 1; //  Calendar.SUNDAY
        }

        if (INVOICEWEEKDAY_Monday == day)
        {
            return 2; //  Calendar.MONDAY
        }

        if (INVOICEWEEKDAY_Tuesday == day)
        {
            return 3; //  Calendar.TUESDAY
        }

        if (INVOICEWEEKDAY_Wednesday == day)
        {
            return 4; //  Calendar.WEDNESDAY
        }

        //	if (INVOICEWEEKDAY_Thursday.equals(day))
        return 5; //  Calendar.THURSDAY
    } //	getCalendarDay
}
