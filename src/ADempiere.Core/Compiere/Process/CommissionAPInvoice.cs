using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create AP Invoices for Commission.
/// Port of <c>org.compiere.process.CommissionAPInvoice</c> (126 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>CommissionAPInvoiceAbstract</c>. That abstract class is not on disk as a
/// separate type in the port: its parameter constant, field, getters/setters and <c>prepare()</c> are folded into this
/// class (same parameter name) and <see cref="Prepare"/> reads it with the ported
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> accessor. The generated process-id/value/name constants and the
/// unused setters are not reproduced (the Java class never calls the setters).</para>
/// <para>Language mappings (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>String</c> list →
/// <see cref="List{T}"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/> (the CLR equivalent used by
/// the other ported process classes); <c>MCommissionRun.DOCSTATUS_Completed</c> is not emitted by the C# generator, so
/// <see cref="DocAction.STATUS_Completed"/> is used (same value <c>"CO"</c>); <c>Env.ZERO.compareTo(grandTotal)==0</c> →
/// comparison with <see cref="decimal.Zero"/> (<see cref="Env"/> declares no <c>ZERO</c>).</para>
/// <para><c>forEach</c> over the commission amounts and <c>Trx.run(transactionName -&gt; ...)</c> are kept as a
/// <c>foreach</c> plus <see cref="Trx.Run(Action{string})"/>. <c>created.toString()</c> (Java list rendering
/// <c>[a, b]</c>) is reproduced with <see cref="string.Join(string?, IEnumerable{string})"/> to keep the exact process
/// message.</para>
/// <para><c>commissionLine.getC_Commission()</c> is the generated relation getter of Java's <c>X_C_CommissionLine</c>; the
/// ported <see cref="MCommissionLine"/> only exposes the generated <c>C_Commission_ID</c> column, so the same
/// <see cref="MCommission"/> row is loaded from that id with the same transaction name — exactly what the generated
/// getter does. <c>invoice.setSalesRep_ID(...)</c> → the generated <see cref="X_C_Invoice.SalesRep_ID"/> setter;
/// <c>invoiceLine.setC_Charge_ID(...)</c> → the generated <see cref="X_C_InvoiceLine.C_Charge_ID"/> setter; the other
/// setters are the ported <see cref="MInvoice"/>/<see cref="MInvoiceLine"/> members. <c>MCurrency.get(...).getISO_Code()</c>
/// → <see cref="MCurrency.Get(IDictionary{string,object?}, int)"/>.<see cref="X_C_Currency.ISO_Code"/>;
/// <c>MPriceList.getDefault(ctx, true, iso)</c> → <see cref="MPriceList.GetDefault(IDictionary{string,object?}, bool,
/// string?)"/>.</para>
/// <para>The Java <c>commissionDefinition == null</c> test is kept: the ported constructor cannot return
/// <see langword="null"/>, so it can never fire, which is also true of Java's generated getter when the row exists (it
/// returns <see langword="null"/> only when no record is found, in which case <c>get_ID()==0</c> is the observable
/// difference); the same not-found message is still raised here through the zero-id checks that follow.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class CommissionAPInvoice : SvrProcess
{
    /// <summary>Parameter Name for Business Partner.</summary>
    private const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Created invoices.</summary>
    private readonly List<string> created = [];

    /// <inheritdoc />
    protected override void Prepare()
    {
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
    }

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    /// <returns>Business partner id.</returns>
    private int GetBPartnerId() => bPartnerId;

    /// <summary>Perform process.</summary>
    /// <returns>Message (variables are parsed).</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - C_CommissionRun_ID=" + GetRecord_ID());
        //	Load Data
        var commissionRun = new MCommissionRun(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (commissionRun.C_CommissionRun_ID == 0)
        {
            throw new ArgumentException("@C_CommissionRun_ID@ @NotFound@");
        }

        if (!string.Equals(commissionRun.DocStatus, DocAction.STATUS_Completed, StringComparison.Ordinal))
        {
            throw new ArgumentException("@C_CommissionRun_ID@ @document.status.invalid@");
        }

        if (commissionRun.GrandTotal == decimal.Zero)
        {
            throw new ArgumentException("@GrandTotal@ = 0");
        }

        //
        foreach (var commissionAmount in GetCommissionAmtList(commissionRun))
        {
            Trx.Run(transactionName => CreateInvoiceFromCommissionAmount(commissionAmount, transactionName));
        }

        //
        return "@Created@: [" + string.Join(", ", created) + "]";
    }   //	doIt

    /// <summary>Commission amounts of the run (optionally filtered by business partner).</summary>
    /// <param name="commissionRun">Commission run.</param>
    /// <returns>Commission amounts.</returns>
    private List<MCommissionAmt> GetCommissionAmtList(MCommissionRun commissionRun)
    {
        if (GetBPartnerId() > 0)
        {
            return new Query(GetCtx(), I_C_CommissionAmt.Table_Name,
                    "C_CommissionRun_ID = ? AND C_BPartner_ID = ?", null)
                .SetParameters(GetRecord_ID(), GetBPartnerId())
                .List<MCommissionAmt>();
        }

        return commissionRun.GetCommissionAmtList();
    }

    /// <summary>Create the AP invoice for one commission amount.</summary>
    /// <param name="commissionAmount">Commission amount.</param>
    /// <param name="transactionName">Transaction name (from <see cref="Trx.Run(Action{string})"/>).</param>
    private void CreateInvoiceFromCommissionAmount(MCommissionAmt commissionAmount, string transactionName)
    {
        var commissionLine = new MCommissionLine(GetCtx(), commissionAmount.C_CommissionLine_ID, transactionName);
        var commissionDefinition = new MCommission(GetCtx(), commissionLine.C_Commission_ID, transactionName);
        if (commissionDefinition is null)
        {
            throw new ArgumentException("@C_Commission_ID@ @NotFound@");
        }

        if (commissionDefinition.C_Charge_ID == 0)
        {
            throw new ArgumentException("@C_Charge_ID@ @NotFound@");
        }

        MBPartner? businessPartner = null;
        if (commissionAmount.C_BPartner_ID > 0)
        {
            businessPartner = new MBPartner(GetCtx(), commissionAmount.C_BPartner_ID, Get_TrxName());
        }
        else if (commissionDefinition.C_BPartner_ID > 0)
        {
            businessPartner = new MBPartner(GetCtx(), commissionDefinition.C_BPartner_ID, Get_TrxName());
        }

        if (businessPartner is null || businessPartner.GetID() == 0)
        {
            throw new ArgumentException("@C_BPartner_ID@ @NotFound@");
        }

        //	Create Invoice
        var invoice = new MInvoice(GetCtx(), 0, transactionName);
        invoice.SetClientOrg(commissionDefinition.AD_Client_ID, commissionDefinition.AD_Org_ID);
        invoice.setC_DocTypeTarget_ID(MDocType.DOCBASETYPE_APInvoice);	//	API
        invoice.setBPartner(businessPartner);
        invoice.SalesRep_ID = GetAD_User_ID();	//	caller
        var currencyIsoCode = MCurrency.Get(GetCtx(), commissionDefinition.C_Currency_ID).ISO_Code;
        var priceList = MPriceList.GetDefault(GetCtx(), true, currencyIsoCode);
        if (priceList is null)
        {
            throw new ArgumentException("@M_PriceList_ID@ @NotFound@ (@C_Currency_ID@ " + currencyIsoCode + ")");
        }

        invoice.setM_PriceList_ID(priceList.M_PriceList_ID);
        //
        invoice.SaveEx();

        //	Create Invoice Line
        var invoiceLine = new MInvoiceLine(invoice);
        invoiceLine.C_Charge_ID = commissionDefinition.C_Charge_ID;
        invoiceLine.setQty(1);
        invoiceLine.setPrice(commissionAmount.CommissionAmt);
        invoiceLine.setTax();
        invoiceLine.SaveEx();
        //
        created.Add(businessPartner.Value + " - " + businessPartner.Name + ": " + invoice.DocumentNo);
    }
}   //	CommissionAPInvoice
