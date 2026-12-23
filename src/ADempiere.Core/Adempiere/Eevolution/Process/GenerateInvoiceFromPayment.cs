using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Generate Invoice from Payment.
/// Port of <c>org.eevolution.process.GenerateInvoiceFromPayment</c> (144 Java lines); Java package
/// <c>org.eevolution.process</c> → C# namespace <c>Adempiere.Eevolution.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para>Line-for-line port: the same <c>prepare()</c> (which only delegates to the generated abstract), the same
/// validation sequence in <c>doIt()</c> (record id, payment document status, paid amount, partner location, allocation
/// flag, charge/product), the same <c>return "@Ok@"</c>, and the same private <c>generateInvoice()</c> body in the same
/// order: invoice header, save, log, invoice line, complete+save, allocation header, save, log, allocation line,
/// complete+save.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>MPayment.DOCACTION_Complete</c>/<c>MInvoice.STATUS_Drafted</c>/<c>MAllocationHdr.DOCSTATUS_Drafted</c> and
/// the other generated <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> constants do not exist on the ported generated
/// <c>X_*</c> classes; the values are taken from the ported document-action contract
/// (<see cref="DocAction.ACTION_Complete"/>, <see cref="DocAction.ACTION_Close"/>,
/// <see cref="DocAction.STATUS_Drafted"/>), which declares the identical <c>"CO"</c>/<c>"CL"</c>/<c>"DR"</c>
/// values.</item>
/// <item><c>payment.isAllocated()</c> / <c>payment.isReceipt()</c>: the generated getters expose the stored Y/N flag as
/// a string property, so the flag is compared as <c>== "Y"</c> (house rule: Y/N flags stay strings).</item>
/// <item><c>invoice.setXxx(value)</c>/<c>payment.getXxx()</c> → the generated settable properties (<c>Xxx = value</c>) of
/// the same column; <c>get_ID()</c> → <see cref="PO.GetID"/>.</item>
/// <item><c>Optional.ofNullable(MPriceList.getDefault(...)).ifPresent(...)</c> →
/// <see cref="MPriceList.GetDefault(IDictionary{string, object?}, bool)"/> plus a null test.</item>
/// <item><c>Arrays.stream(MDocType.getOfDocBaseType(...)).findFirst()</c> →
/// <see cref="MDocType.GetOfDocBaseType(IDictionary{string, object?}, string)"/> plus
/// <c>FirstOrDefault()</c>; the Java body then calls the no-argument
/// <see cref="MInvoice.setC_DocTypeTarget_ID()"/> (which Java's own overload of that name also does), so that call is
/// kept verbatim.</item>
/// <item><c>Msg.translate</c> → <see cref="Msg.Translate(IDictionary{string, object?}, string?)"/>; <c>addLog</c> →
/// <see cref="SvrProcess.AddLog(string?)"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>processIt</c> →
/// <see cref="MInvoice.ProcessIt(string)"/>/<see cref="MAllocationHdr.ProcessIt(string)"/>.</item>
/// <item><c>allocationLine.setDateTrx(...)</c>: the ported generated <c>X_C_AllocationLine.DateTrx</c> exposes no
/// setter, so the same column is set through <see cref="PO.Set_ValueOfColumn(string?, object?)"/> on the same instance
/// (no cross-instance <c>Set_ValueNoCheck</c>); every other allocation-line value goes through the ported
/// <c>SetC_Payment_ID</c>/<c>SetC_Invoice_ID</c>/<c>SetC_BPartner_ID</c> helpers.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>BigDecimal.ONE</c>/<c>BigDecimal.ZERO</c> → <c>1m</c>/<c>0m</c>;
/// the lifted <c>decimal?</c> comparison keeps Java's <c>compareTo(...) &gt; 0</c> test (a null paid amount yields
/// <see langword="false"/> instead of Java's NPE).</item>
/// </list>
/// </remarks>
public class GenerateInvoiceFromPayment : GenerateInvoiceFromPaymentAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (GetRecord_ID() <= 0)
        {
            throw new AdempiereException("@Record_ID@ @NotFound@");
        }

        var payment = new MPayment(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (DocAction.ACTION_Complete == payment.DocStatus || DocAction.ACTION_Close == payment.DocStatus)
        {
            if (GetPayAmt() is not null && GetPayAmt() > payment.PayAmt)
            {
                throw new AdempiereException("@C_Payment_ID@ @Amount@ > @PayAmt@");
            }
        }
        else
        {
            throw new AdempiereException("@C_Payment_ID@ @DocStatus@ @Invalid@");
        }

        if (GetBPartnerLocationId() <= 0)
        {
            throw new AdempiereException("@C_BPartner_Location_ID@ @NotFound@");
        }

        if (payment.IsAllocated == "Y")
        {
            throw new AdempiereException("@C_Payment_ID@ @IsAllocated@");
        }

        if (GetChargeId() <= 0 && GetProductId() <= 0)
        {
            throw new AdempiereException("@C_Payment_ID@ @C_Charge_ID@ @OR@ @C_Payment_ID@ @NotFound@");
        }

        GenerateInvoice(payment);

        return "@Ok@";
    }

    /// <summary>
    /// Creates the invoice, its single line and the completed allocation for <paramref name="payment"/>.
    /// </summary>
    /// <param name="payment">Completed/closed payment to invoice.</param>
    private void GenerateInvoice(MPayment payment)
    {
        // Create Invoice
        var invoice = new MInvoice(GetCtx(), 0, Get_TrxName());
        invoice.AD_Org_ID = payment.AD_Org_ID;
        invoice.DateInvoiced = GetDateInvoiced();
        invoice.DateAcct = GetDateAcct();
        invoice.C_BPartner_ID = payment.C_BPartner_ID;
        invoice.C_BPartner_Location_ID = GetBPartnerLocationId();
        invoice.AD_User_ID = GetUserId();
        invoice.Description = GetDescription();
        invoice.DocStatus = DocAction.STATUS_Drafted;
        invoice.DocAction = DocAction.ACTION_Complete;
        var priceList = MPriceList.GetDefault(GetCtx(), payment.IsReversal());
        if (priceList is not null)
        {
            invoice.M_PriceList_ID = priceList.GetID();
        }

        invoice.C_Currency_ID = payment.C_Currency_ID;
        invoice.C_ConversionType_ID = payment.C_ConversionType_ID;
        if (GetDocTypeTargetId() > 0)
        {
            invoice.C_DocTypeTarget_ID = GetDocTypeTargetId();
        }
        else
        {
            var documentBaseType = payment.IsReceipt == "Y"
                ? MDocType.DOCBASETYPE_ARInvoice
                : MDocType.DOCBASETYPE_APInvoice;
            var documentType = MDocType.GetOfDocBaseType(GetCtx(), documentBaseType).FirstOrDefault();
            if (documentType is not null)
            {
                invoice.setC_DocTypeTarget_ID();
            }
        }

        invoice.AD_OrgTrx_ID = payment.AD_OrgTrx_ID;
        invoice.C_Campaign_ID = payment.C_Campaign_ID;
        invoice.C_Activity_ID = payment.C_Activity_ID;
        invoice.C_Project_ID = payment.C_Project_ID;
        invoice.C_Payment_ID = payment.GetID();
        invoice.SaveEx();

        AddLog(Msg.Translate(GetCtx(), "@C_Invoice_ID@ : " + invoice.GetDocumentInfo()));

        // Create Invoice Line
        var invoiceLine = new MInvoiceLine(invoice);
        // Set Charge or Product
        if (GetChargeId() > 0)
        {
            invoiceLine.C_Charge_ID = GetChargeId();
        }

        if (GetProductId() > 0)
        {
            invoiceLine.M_Product_ID = GetProductId();
        }

        invoiceLine.setQty(1m);
        invoiceLine.setPrice(GetPayAmt());
        invoiceLine.AD_OrgTrx_ID = payment.AD_OrgTrx_ID;
        invoiceLine.C_Campaign_ID = payment.C_Campaign_ID;
        invoiceLine.C_Activity_ID = payment.C_Activity_ID;
        invoiceLine.C_Project_ID = payment.C_Project_ID;
        if (GetDescription() is not null)
        {
            invoiceLine.Description = GetDescription();
        }

        invoiceLine.SaveEx();

        if (invoice.ProcessIt(DocAction.ACTION_Complete))
        {
            invoice.SaveEx();
        }
        else
        {
            throw new AdempiereException("@C_Invoice_ID@ @Invalid@ @DocStatus@");
        }

        var allocationHdr = new MAllocationHdr(
            GetCtx(),
            false,
            payment.DateTrx,
            payment.C_Currency_ID,
            payment.Description,
            Get_TrxName());
        allocationHdr.DateAcct = payment.DateAcct;
        allocationHdr.DocStatus = DocAction.STATUS_Drafted;
        allocationHdr.DocAction = DocAction.ACTION_Complete;
        allocationHdr.SaveEx();

        AddLog(Msg.Translate(GetCtx(), "@C_AllocationHdr_ID@ : " + allocationHdr.GetDocumentInfo()));

        var allocationLine = new MAllocationLine(allocationHdr, payment.PayAmt, 0m, 0m, 0m);
        allocationLine.SetC_Payment_ID(payment.GetID());
        allocationLine.SetC_Invoice_ID(invoice.C_Invoice_ID);
        allocationLine.SetC_BPartner_ID(payment.C_BPartner_ID);
        allocationLine.Set_ValueOfColumn(MAllocationLine.COLUMNNAME_DateTrx, payment.DateTrx);
        allocationLine.SaveEx();

        if (allocationHdr.ProcessIt(DocAction.ACTION_Complete))
        {
            allocationHdr.SaveEx();
        }
        else
        {
            throw new AdempiereException("@C_AllocationHdr_ID@ @Invalid@ @DocStatus@");
        }
    }
}
