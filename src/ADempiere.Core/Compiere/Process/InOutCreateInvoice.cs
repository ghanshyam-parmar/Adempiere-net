using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Generate Invoice from Receipt.
/// Port of <c>org.compiere.process.InOutCreateInvoice</c> (102 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>InOutCreateInvoiceAbstract</c>, which is owned by the abstract-shells batch;
/// the port keeps the real inheritance, so <c>getPriceListId()</c>/<c>getInvoiceDocumentNo()</c> are the generated parent
/// accessors (<see cref="GetPriceListId"/>, <see cref="GetInvoiceDocumentNo"/>).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>new MInOut(ctx, id, trxName)</c> → <see cref="MInOut"/>; <c>getLines(false)</c> →
/// <see cref="MInOut.GetLines(bool)"/>; <c>getM_RMA_ID()</c> → the generated <c>M_RMA_ID</c> property;
/// <c>materialReceipt.getDocStatus()</c> → <see cref="MInOut.GetDocStatus"/>.</item>
/// <item><c>MInOut.DOCSTATUS_Completed.equals(...)</c>: the ported <see cref="MInOut"/> keeps its <c>DOCSTATUS_*</c>
/// constants private, so the identical value is taken from <see cref="DocAction.STATUS_Completed"/>.</item>
/// <item><c>Optional.ofNullable(MInvoiceLine.getOfInOutLine(line))</c> → the ported
/// <see cref="MInvoiceLine.getOfInOutLine(MInOutLine)"/>, which already returns <see langword="null"/> when there is no
/// matching invoice line, tested with <c>is not null</c>; the <c>Optional.isPresent()</c> check keeps the same
/// control flow.</item>
/// <item><c>new MInvoice(shipment, null)</c> → <see cref="MInvoice(MInOut, DateTime?)"/>;
/// <c>setM_PriceList_ID</c> → the generated <c>M_PriceList_ID</c> property; <c>setDocumentNo</c> →
/// <see cref="MInvoice.setDocumentNo(string?)"/> (the generated <c>DocumentNo</c> is getter-only in the port);
/// <c>save()</c> → <see cref="PO.Save()"/>; <c>getDocumentNo()</c> → <see cref="MInvoice.GetDocumentNo"/>.</item>
/// <item><c>new MInvoiceLine(invoice)</c> → <see cref="MInvoiceLine(MInvoice)"/>; <c>setShipLine</c> →
/// <see cref="MInvoiceLine.setShipLine(MInOutLine)"/>; <c>setQtyEntered</c>/<c>setQtyInvoiced</c> →
/// <see cref="MInvoiceLine.setQtyEntered(decimal?)"/> / <see cref="MInvoiceLine.setQtyInvoiced(decimal?)"/>;
/// <c>materialReceiptLine.sameOrderLineUOM()</c> → <see cref="MInOutLine.SameOrderLineUOM"/>;
/// <c>getQtyEntered()</c> → the generated <c>QtyEntered</c> property; <c>getMovementQty()</c> →
/// <see cref="MInOutLine.GetMovementQty"/>.</item>
/// <item><c>if (getInvoiceDocumentNo() != null &amp;&amp; getInvoiceDocumentNo().length() &gt; 0)</c> is written as the
/// equivalent <c>is { Length: &gt; 0 }</c> pattern (a single call, the same null/length test).</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> with the same message;
/// <c>AdempiereException</c> → the ported <see cref="AdempiereException"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>; the Java <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>The Java field/local shadowing is preserved: the field <c>invoice</c> (the header created for the receipt) is
/// shadowed inside the loop by the local returned from <c>getCreateHeader</c>, so the final <c>invoice == null</c> test
/// still inspects the field, exactly as in Java.</para>
/// <para>Omitted Java members: none (the class declares the header field, <c>prepare()</c>, <c>doIt()</c> and
/// <c>getCreateHeader</c>, the last ported as <see cref="GetCreateHeader"/>).</para>
/// </remarks>
public class InOutCreateInvoice : InOutCreateInvoiceAbstract
{
    /* Invoice Header */
    private MInvoice? invoice = null;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        base.Prepare();
    } //	prepare

    /// <summary>
    /// Create Invoice.
    /// </summary>
    /// <returns>document no.</returns>
    protected override string? DoIt()
    {
        log.Info("M_InOut_ID=" + GetRecord_ID()
            + ", M_PriceList_ID=" + GetPriceListId()
            + ", InvoiceDocumentNo=" + GetInvoiceDocumentNo());
        if (GetRecord_ID() == 0)
            throw new ArgumentException("No Shipment");
        //
        var materialReceipt = new MInOut(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (materialReceipt.GetID() == 0)
            throw new ArgumentException("Shipment not found");
        if (!DocAction.STATUS_Completed.Equals(materialReceipt.GetDocStatus()))
            throw new ArgumentException("Shipment not completed");

        var materialReceiptLines = materialReceipt.GetLines(false);
        foreach (var materialReceiptLine in materialReceiptLines)
        {
            var maybeInvoiceLine = MInvoiceLine.getOfInOutLine(materialReceiptLine);
            if (maybeInvoiceLine is not null)
                continue;

            var invoice = GetCreateHeader(materialReceipt);
            var invoiceLine = new MInvoiceLine(invoice);
            invoiceLine.setShipLine(materialReceiptLine);
            if (materialReceiptLine.SameOrderLineUOM())
                invoiceLine.setQtyEntered(materialReceiptLine.QtyEntered);
            else
                invoiceLine.setQtyEntered(materialReceiptLine.GetMovementQty());
            invoiceLine.setQtyInvoiced(materialReceiptLine.GetMovementQty());
            if (!invoiceLine.Save())
                throw new ArgumentException("Cannot save Invoice Line");
        }

        if (invoice is null)
            throw new AdempiereException("@InvoiceFullyMatched@");

        return invoice.GetDocumentNo();
    } //	InOutCreateInvoice

    /// <summary>
    /// Get or create the invoice header for the shipment.
    /// </summary>
    /// <param name="shipment">Shipment/receipt.</param>
    /// <returns>The invoice header.</returns>
    private MInvoice GetCreateHeader(MInOut shipment)
    {
        if (invoice is not null)
            return invoice;

        invoice = new MInvoice(shipment, null);
        // Should not override pricelist for RMA
        if (GetPriceListId() != 0 && shipment.M_RMA_ID == 0)
            invoice.M_PriceList_ID = GetPriceListId();
        if (GetInvoiceDocumentNo() is { Length: > 0 } invoiceDocumentNo)
            invoice.setDocumentNo(invoiceDocumentNo);
        if (!invoice.Save())
            throw new ArgumentException("Cannot save Invoice");
        return invoice;
    }
} //	InOutCreateInvoice
