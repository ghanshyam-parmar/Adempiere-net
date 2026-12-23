using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Re-calculate Invoice Tax (and unpost the document).
/// Port of <c>org.eevolution.process.InvoiceCalculateTax</c> (91 Java lines); Java package
/// <c>org.eevolution.process</c> → C# namespace <c>Adempiere.Eevolution.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage6</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Stage6\**\*.cs</c> from compilation.</para>
/// <para>Line-for-line port: the same <c>PARAM_C_Invoice_ID</c> constant, the same <c>p_C_Invoice_ID</c> field, the same
/// parameter loop (including the empty <c>if (para.getParameter() == null) { ; }</c> branch), the same mandatory check,
/// the same <c>doIt()</c>, and the same static <c>recalculateTax()</c> body in the same order: open-period test,
/// <c>Fact_Acct</c> deletion, tax recalculation, unpost, invoice save, then the business-partner balance update.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getParameter()</c> returns the ported <see cref="ProcessInfoParameter"/> array (empty, never
/// <c>null</c>); <c>para.getParameter() == null</c> → <see cref="ProcessInfoParameter.GetParameter"/> is
/// <see langword="null"/>; the Java empty statement is written as an empty block (an empty <c>if</c> statement body
/// would be CS0642 here, which the repository treats as an error).</item>
/// <item><c>new FillMandatoryException(PARAM_C_Invoice_ID)</c> → the ported
/// <see cref="FillMandatoryException(params string[])"/> in <c>Adempiere.Exceptions</c>.</item>
/// <item><c>MPeriod.testPeriodOpen(ctx, dateAcct, C_DocType_ID, AD_Org_ID)</c> → the ported four-argument
/// <see cref="MPeriod.TestPeriodOpen(IDictionary{string, object?}?, DateTime?, int, int)"/>; the generated columns
/// <c>DateAcct</c>/<c>C_DocType_ID</c>/<c>AD_Org_ID</c> are the settable PO properties of <see cref="MInvoice"/>.</item>
/// <item><c>MFactAcct.deleteEx(MInvoice.Table_ID, invoice.get_ID(), ...)</c> → <see cref="MFactAcct.DeleteEx"/>;
/// <c>get_ID()</c> → <see cref="PO.GetID"/>, the port's identity accessor.</item>
/// <item><c>invoice.calculateTaxTotal()</c> → <see cref="MInvoice"/>'s ported <c>CalculateTaxTotal()</c>;
/// <c>invoice.setPosted(false)</c> → the generated <c>Posted</c> string flag set to <c>"N"</c> (the port keeps Y/N
/// string flags, never a boolean).</item>
/// <item><c>MBPartner.setTotalOpenBalance()/setSOCreditStatus()</c> → the ported no-argument
/// <see cref="MBPartner.SetTotalOpenBalance()"/>/<see cref="MBPartner.SetSOCreditStatus()"/>.</item>
/// <item><c>saveEx()</c> → <c>PO.SaveEx()</c>; <c>doIt()</c> → <see cref="SvrProcess.DoIt"/>.</item>
/// </list>
/// </remarks>
public class InvoiceCalculateTax : SvrProcess
{
    /// <summary>Parameter name for the invoice to recalculate.</summary>
    public const string PARAM_C_Invoice_ID = "C_Invoice_ID";

    private int p_C_Invoice_ID;

    /// <inheritdoc />
    protected override void Prepare()
    {
        foreach (var parameter in GetParameter())
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() is null)
            {
            }
            else if (name == PARAM_C_Invoice_ID)
            {
                p_C_Invoice_ID = parameter.GetParameterAsInt();
            }
        }

        if (p_C_Invoice_ID <= 0)
        {
            throw new FillMandatoryException(PARAM_C_Invoice_ID);
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var invoice = new MInvoice(GetCtx(), p_C_Invoice_ID, Get_TrxName());
        RecalculateTax(invoice);
        //
        return "@ProcessOK@";
    }

    /// <summary>
    /// Recalculate the invoice tax, unpost the invoice and refresh the business-partner balance.
    /// </summary>
    /// <param name="invoice">Invoice to recalculate.</param>
    public static void RecalculateTax(MInvoice invoice)
    {
        //
        // Delete accounting / UnPost
        MPeriod.TestPeriodOpen(invoice.GetCtx(), invoice.DateAcct, invoice.C_DocType_ID, invoice.AD_Org_ID);
        MFactAcct.DeleteEx(MInvoice.Table_ID, invoice.GetID(), invoice.Get_TrxName());
        //
        // Update Invoice
        invoice.CalculateTaxTotal();
        invoice.Posted = "N";
        invoice.SaveEx();
        //
        // Update balance
        var bp = new MBPartner(invoice.GetCtx(), invoice.C_BPartner_ID, invoice.Get_TrxName());
        bp.SetTotalOpenBalance();
        bp.SetSOCreditStatus();
        bp.SaveEx();
    }
}
