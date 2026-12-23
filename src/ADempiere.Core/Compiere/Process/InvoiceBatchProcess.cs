using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process an invoice batch: creates one invoice per business partner/location/document number, adds the batch lines
/// to it, completes the invoice and links the batch line to the invoice/line.
/// Port of <c>org.compiere.process.InvoiceBatchProcess</c> (167 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the same two parameters (<c>DocAction</c> plus the <c>C_InvoiceBatch_ID</c> record id),
/// the same control-amount check, the same "complete the previous invoice when the grouping key changes" state machine
/// and the same return value (<c>"#count"</c>).</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Timestamp</c>/<c>BigDecimal</c> → <see cref="DateTime"/>?/<see cref="decimal"/>?;
/// <c>getParameterAsString</c>/<c>getRecord_ID</c> → <see cref="SvrProcess.GetParameterAsString(string?)"/>/
/// <see cref="SvrProcess.GetRecord_ID"/>; <c>addLog(0, date, number, msg)</c> →
/// <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>.</item>
/// <item>The generated <c>X_C_InvoiceBatchLine</c> columns are read through their generated properties
/// (<c>getC_Invoice_ID()</c> → <see cref="X_C_InvoiceBatchLine.C_Invoice_ID"/>, and so on); the Y/N columns are
/// <see cref="string"/> flags, so Java's <c>isTaxIncluded()</c> is <c>IsTaxIncluded == "Y"</c>.</item>
/// <item><c>batch.isProcessed()</c> → <c>Processed == "Y"</c> (generated <see cref="string"/> flag);
/// <c>batch.setProcessed(true)</c> is <c>MInvoiceBatch.setProcessed(boolean)</c>, which also marks the lines, so the
/// ported <see cref="MInvoiceBatch.SetProcessed"/> is called (<c>batch.setProcessed</c> is not overridden in the
/// generated base).</item>
/// <item><c>MInvoiceInvoiceLine.setQty(BigDecimal)</c>/<c>setPrice(BigDecimal)</c> are the ported model methods
/// <c>setQty</c>/<c>setPrice</c>; the remaining Java setters that only write a column are the generated property
/// setters (<c>Description</c>, <c>C_Charge_ID</c>, <c>C_Tax_ID</c>, <c>TaxAmt</c>, <c>LineTotalAmt</c>);
/// <c>setLineNetAmt(BigDecimal)</c> is the ported method because the generated <c>LineNetAmt</c> property is get-only.</item>
/// <item>The generated <c>X_C_InvoiceBatchLine</c> <c>C_Invoice_ID</c>/<c>C_InvoiceLine_ID</c> properties are get-only
/// in the port (Java's generated setters write non-updateable keys), so the two links are written through the public
/// <see cref="Compiere.Model.PO.Set_ValueOfColumn(string?, object?)"/> with the generated column-name constants (the
/// substitution the ported <c>ExportFormatGenerator</c>/<c>GenerateLandedCost</c> document).</item>
/// <item><c>AdempiereUserError</c> stays <see cref="AdempiereUserError"/>; Java's <c>throws Exception</c> has no C#
/// counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class InvoiceBatchProcess : SvrProcess
{
    /// <summary>Batch to process.</summary>
    private int p_C_InvoiceBatch_ID = 0;

    /// <summary>Action.</summary>
    private string? p_DocAction;

    /// <summary>Invoice.</summary>
    private MInvoice? m_invoice;

    /// <summary>Old DocumentNo.</summary>
    private string? m_oldDocumentNo;

    /// <summary>Old BPartner.</summary>
    private int m_oldC_BPartner_ID = 0;

    /// <summary>Old BPartner Location.</summary>
    private int m_oldC_BPartner_Location_ID = 0;

    /// <summary>Counter.</summary>
    private int m_count = 0;

    /// <summary>
    /// Prepare - get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("DocAction".Equals(name))
            {
                p_DocAction = para[i].GetParameterAsString();
            }
        }

        p_C_InvoiceBatch_ID = GetRecord_ID();
    }   //  prepare

    /// <summary>
    /// Process Invoice Batch.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_InvoiceBatch_ID=" + p_C_InvoiceBatch_ID + ", DocAction=" + p_DocAction);
        if (p_C_InvoiceBatch_ID == 0)
        {
            throw new AdempiereUserError("C_InvoiceBatch_ID = 0");
        }

        var batch = new MInvoiceBatch(GetCtx(), p_C_InvoiceBatch_ID, Get_TrxName());
        if (batch.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@: @C_InvoiceBatch_ID@ - " + p_C_InvoiceBatch_ID);
        }

        if (batch.Processed == "Y")
        {
            throw new AdempiereUserError("@Processed@");
        }

        //
        if (batch.ControlAmt is { } controlAmt && controlAmt != 0m
            && controlAmt != (batch.DocumentAmt ?? 0m))
        {
            throw new AdempiereUserError("@ControlAmt@ <> @DocumentAmt@");
        }

        //
        var lines = batch.GetLines(false);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.C_Invoice_ID != 0 || line.C_InvoiceLine_ID != 0)
            {
                continue;
            }

            if ((m_oldDocumentNo is not null
                    && !m_oldDocumentNo.Equals(line.DocumentNo))
                || m_oldC_BPartner_ID != line.C_BPartner_ID
                || m_oldC_BPartner_Location_ID != line.C_BPartner_Location_ID)
            {
                CompleteInvoice();
            }

            //	New Invoice
            if (m_invoice is null)
            {
                m_invoice = new MInvoice(batch, line);
                if (!m_invoice.Save())
                {
                    throw new AdempiereUserError("Cannot save Invoice");
                }

                //
                m_oldDocumentNo = line.DocumentNo;
                m_oldC_BPartner_ID = line.C_BPartner_ID;
                m_oldC_BPartner_Location_ID = line.C_BPartner_Location_ID;
            }

            if ((line.IsTaxIncluded == "Y") != (m_invoice.IsTaxIncluded == "Y"))
            {
                //	rollback
                throw new AdempiereUserError("Line " + line.Line + " TaxIncluded inconsistent");
            }

            //	Add Line
            var invoiceLine = new MInvoiceLine(m_invoice);
            invoiceLine.Description = line.Description;
            invoiceLine.C_Charge_ID = line.C_Charge_ID;
            invoiceLine.setQty(line.QtyEntered);	//	Entered/Invoiced
            invoiceLine.setPrice(line.PriceEntered);
            invoiceLine.C_Tax_ID = line.C_Tax_ID;
            invoiceLine.TaxAmt = line.TaxAmt;
            invoiceLine.setLineNetAmt(line.LineNetAmt);
            invoiceLine.LineTotalAmt = line.LineTotalAmt;
            if (!invoiceLine.Save())
            {
                //	rollback
                throw new AdempiereUserError("Cannot save Invoice Line");
            }

            //	Update Batch Line
            line.Set_ValueOfColumn(X_C_InvoiceBatchLine.COLUMNNAME_C_Invoice_ID, m_invoice.C_Invoice_ID);
            line.Set_ValueOfColumn(X_C_InvoiceBatchLine.COLUMNNAME_C_InvoiceLine_ID, invoiceLine.C_InvoiceLine_ID);
            line.SaveEx();
        }	//	for all lines

        CompleteInvoice();
        //
        batch.SetProcessed(true);
        batch.SaveEx();

        return "#" + m_count;
    }   //  doIt

    /// <summary>
    /// Complete Invoice.
    /// </summary>
    private void CompleteInvoice()
    {
        if (m_invoice is null)
        {
            return;
        }

        m_invoice.DocAction = p_DocAction;
        m_invoice.ProcessIt(p_DocAction!);
        m_invoice.SaveEx();

        AddLog(0, m_invoice.DateInvoiced, m_invoice.GrandTotal, m_invoice.DocumentNo);
        m_count++;

        m_invoice = null;
    }   //  completeInvoice
}   //  InvoiceBatchProcess
