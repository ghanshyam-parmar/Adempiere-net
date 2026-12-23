using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create (Generate) Shipment from Invoice.
/// Port of <c>org.compiere.process.InvoiceCreateInOut</c> (133 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c> (excluded from compilation); Java package
/// <c>org.compiere.process</c> → C# namespace <c>Compiere.Process</c>.</para>
/// <para>
/// The Java class extends the generated <c>InvoiceCreateInOutAbstract</c>, which is owned by the abstract-shells batch;
/// the port keeps the real inheritance, including the Java <c>super.prepare()</c> call inside <see cref="Prepare"/>, and
/// therefore the generated <c>getWarehouseId()</c> accessor (<see cref="GetWarehouseId"/>).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>MInOut.COLUMNNAME_M_Warehouse_ID</c> → the generated constant of the same name on
/// <see cref="MInOut"/>; <c>MInvoice.DOCSTATUS_Completed.equals(invoice.getDocStatus())</c> →
/// <see cref="DocAction.STATUS_Completed"/> compared ordinal with <see cref="MInvoice.GetDocStatus"/> (the generated
/// <c>MInvoice</c> status constant is private in the port; <see cref="DocAction"/> carries the identical Java value
/// <c>"CO"</c>, the documented substitution for <c>DOCSTATUS_*</c>).</item>
/// <item><c>new MInvoice(ctx, id, trxName)</c> and <c>invoice.get_ID()</c> → the ported <see cref="MInvoice"/> and
/// <see cref="PO.GetID"/>; <c>invoice.getLines(false)</c> → <see cref="MInvoice.GetLines(bool)"/>, which returns the
/// model rows in the same table/<c>Line</c> order as Java.</item>
/// <item><c>invoiceLine.getC_OrderLine()</c>: Java's generated navigation getter is not emitted by the C# generator, so
/// the same <c>C_OrderLine</c> row is loaded from <c>invoiceLine.C_OrderLine_ID</c> with the ported
/// <see cref="MOrderLine"/> constructor (the equivalent record, same columns — the port's usual substitution for
/// <c>get_ValueAsPO</c> navigation). <c>QtyOrdered</c>/<c>QtyInvoiced</c>/<c>C_OrderLine_ID</c>/<c>M_InOutLine_ID</c> are
/// the generated nullable/int properties (<c>?? 0m</c> where Java's <c>BigDecimal</c> would be non-null);
/// <c>signum() &lt; 0</c> → an explicit comparison with <c>0m</c>.</item>
/// <item><c>MMatchPO.getPOMatchedQuantity(orderLine)</c> → <see cref="MMatchPO.GetPOMatchedQuantity"/>
/// (<c>(BigDecimal)</c> → <see cref="decimal"/>).</item>
/// <item><c>new MInOut(invoice, 0, null, getWarehouseId())</c> → the ported
/// <see cref="MInOut"/> invoice constructor; <c>new MInOutLine(inOut)</c> → the ported
/// <see cref="MInOutLine(MInOut)"/> constructor; <c>setInvoiceLine(invoiceLine, 0, ...)</c> →
/// <see cref="MInOutLine.SetInvoiceLine(X_C_InvoiceLine, int, decimal?)"/>; <c>setQtyEntered</c>/<c>setMovementQty</c>
/// → <see cref="MInOutLine.SetQtyEntered"/>/<see cref="MInOutLine.SetMovementQty"/>;
/// <c>getQtyEntered()</c>/<c>getMovementQty()</c>/<c>getM_InOutLine_ID()</c> → the generated properties
/// <c>QtyEntered</c>/<c>MovementQty</c>/<c>M_InOutLine_ID</c>; <c>invoiceLine.setM_InOutLine_ID(...)</c> →
/// <see cref="MInvoiceLine.setM_InOutLine_ID"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>invoice.isSOTrx()</c>/<c>isCreditMemo()</c>/<c>getDocumentNo()</c> → the ported
/// <see cref="MInvoice.isSOTrx"/>/<see cref="MInvoice.isCreditMemo"/> and <see cref="MInOut.GetDocumentNo"/>; the Java
/// <c>Env.ZERO</c> → <c>0m</c>; <c>getWarehouseId()</c> → <see cref="GetWarehouseId"/>.</item>
/// <item><c>FillMandatoryException</c>/<c>AdempiereException</c>/<c>InvoiceFullyMatchedException</c> → the ported
/// <see cref="FillMandatoryException"/>/<see cref="AdempiereException"/>/<see cref="InvoiceFullyMatchedException"/> with
/// the same messages; <c>throws Exception</c> has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). The <c>PARAM_M_Warehouse_ID</c> public
/// constant keeps its Java name and value.</para>
/// </remarks>
public class InvoiceCreateInOut : InvoiceCreateInOutAbstract
{
    /// <summary>Parameter Name for Warehouse.</summary>
    public const string PARAM_M_Warehouse_ID = MInOut.COLUMNNAME_M_Warehouse_ID;

    /// <summary>Receipt.</summary>
    private MInOut? inOut = null;

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    } //	prepare

    /// <inheritdoc />
    protected override string? DoIt()
    {
        log.Info("C_Invoice_ID=" + GetRecord_ID() + ", M_Warehouse_ID=" + GetWarehouseId());
        if (GetRecord_ID() <= 0)
        {
            throw new FillMandatoryException("C_Invoice_ID");
        }

        if (GetWarehouseId() == 0)
        {
            throw new FillMandatoryException(PARAM_M_Warehouse_ID);
        }

        //
        var invoice = new MInvoice(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (invoice.GetID() <= 0)
        {
            throw new AdempiereException("@NotFound@ @C_Invoice_ID@");
        }

        if (!string.Equals(invoice.GetDocStatus(), DocAction.STATUS_Completed, StringComparison.Ordinal))
        {
            throw new AdempiereException("@InvoiceCreateDocNotCompleted@");
        }

        //
        foreach (var invoiceLine in invoice.getLines(false))
        {
            CreateLine(invoice, invoiceLine);
        }

        if (inOut is null)
        {
            throw new InvoiceFullyMatchedException();
        }

        //
        return inOut.GetDocumentNo();
    } //	doIt

    /// <summary>
    /// Create Shipment/Receipt header.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns>Shipment/Receipt header.</returns>
    private MInOut GetCreateHeader(MInvoice invoice)
    {
        if (inOut is not null)
        {
            return inOut;
        }

        inOut = new MInOut(invoice, 0, null, GetWarehouseId());
        inOut.SaveEx();
        return inOut;
    }

    /// <summary>
    /// Create shipment/receipt line.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <param name="invoiceLine">Invoice Line.</param>
    private void CreateLine(MInvoice invoice, MInvoiceLine invoiceLine)
    {
        if (invoiceLine.M_InOutLine_ID > 0)
        {
            return;
        }

        // if is fully delivery don't create anything
        if (invoiceLine.C_OrderLine_ID > 0)
        {
            var orderLine = new MOrderLine(GetCtx(), invoiceLine.C_OrderLine_ID, Get_TrxName());
            var qtyNotMatched = (orderLine.QtyOrdered ?? 0m)
                                - MMatchPO.GetPOMatchedQuantity(orderLine)
                                - (invoiceLine.QtyInvoiced ?? 0m);
            // If is fully matched don't create anything
            if (qtyNotMatched < 0m)
            {
                return;
            }
        }

        var inOut = GetCreateHeader(invoice);
        var inOutLine = new MInOutLine(inOut);
        inOutLine.SetInvoiceLine(invoiceLine, 0, //	Locator
            invoice.isSOTrx() ? invoiceLine.QtyInvoiced : 0m);
        inOutLine.SetQtyEntered(invoiceLine.QtyInvoiced);
        inOutLine.SetMovementQty(invoiceLine.QtyInvoiced);
        if (invoice.isCreditMemo())
        {
            inOutLine.SetQtyEntered(-(inOutLine.QtyEntered ?? 0m));
            inOutLine.SetMovementQty(-(inOutLine.MovementQty ?? 0m));
        }

        inOutLine.SaveEx();
        //
        invoiceLine.setM_InOutLine_ID(inOutLine.M_InOutLine_ID);
        invoiceLine.SaveEx();
        //
    }
} //	InvoiceCreateInOut
