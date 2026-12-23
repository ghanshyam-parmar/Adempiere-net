using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Validate Business Partner.
/// Port of <c>org.compiere.process.BPartnerValidate</c> (173 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>;
/// <c>AdempiereUserError</c> → <see cref="AdempiereException"/> with the same message (the Java user-error type is not
/// ported); <c>log.info</c> → <see cref="CLogger.Info(string)"/>;</para>
/// <para><c>Query.iterate()</c> (Java's <c>Iterator&lt;MBPartner&gt;</c>) → <see cref="Query.List{T}"/> plus a
/// <c>foreach</c>; the where clause, parameters and active-record filter are unchanged.
/// <c>MBPartner.get_ID()</c> → <see cref="PO.GetID"/>; <c>getC_BPartner_ID</c>/<c>getSO_CreditUsed</c>/
/// <c>getTotalOpenBalance</c>/<c>getActualLifeTimeValue</c>/<c>getName</c> are the generated <c>X_C_BPartner</c> getters
/// and are the same properties on the ported <see cref="MBPartner"/>; <c>setTotalOpenBalance()</c>/
/// <c>setActualLifeTimeValue()</c> are the ported <see cref="MBPartner"/> members; <c>saveEx</c> →
/// <see cref="PO.SaveEx()"/>.</para>
/// <para><c>Message.getElement(ctx, columnName)</c> → <see cref="Msg.GetElement(IDictionary{string,object?}, string?)"/>.
/// <c>MPayment.getOfBPartner</c> → <see cref="MPayment.GetOfBPartner"/>; <c>MInvoice.getOfBPartner</c> →
/// <see cref="MInvoice.getOfBPartner"/> (the port keeps the Java spelling on that member); <c>testAllocation</c> →
/// <see cref="MPayment.TestAllocation()"/> / <see cref="MInvoice.testAllocation()"/>.</para>
/// <para>Java's checked <c>SQLException</c> on <c>checkBP</c> has no C# counterpart, so the method declares no checked
/// exception; the process-level transaction commit is <see cref="SvrProcess.CommitEx()"/>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class BPartnerValidate : SvrProcess
{
    /// <summary>BPartner ID.</summary>
    private int p_C_BPartner_ID;

    /// <summary>BPartner Group.</summary>
    private int p_C_BP_Group_ID;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        p_C_BPartner_ID = GetRecord_ID();
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("C_BPartner_ID".Equals(name))
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if ("C_BP_Group_ID".Equals(name))
            {
                p_C_BP_Group_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>Process.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("C_BPartner_ID=" + p_C_BPartner_ID + ", C_BP_Group_ID=" + p_C_BP_Group_ID);
        if (p_C_BPartner_ID == 0 && p_C_BP_Group_ID == 0)
        {
            throw new AdempiereException("No Business Partner/Group selected");
        }

        if (p_C_BP_Group_ID == 0)
        {
            var bp = new MBPartner(GetCtx(), p_C_BPartner_ID, Get_TrxName());
            if (bp.GetID() == 0)
            {
                throw new AdempiereException("Business Partner not found - C_BPartner_ID=" + p_C_BPartner_ID);
            }

            CheckBP(bp);
        }
        else
        {
            const string whereClause = "C_BP_Group_ID=?";
            var list = new Query(GetCtx(), I_C_BPartner.Table_Name, whereClause, Get_TrxName())
                .SetParameters(p_C_BP_Group_ID)
                .SetOnlyActiveRecords(true)
                .List<MBPartner>();
            foreach (var bp in list)
            {
                CheckBP(bp);
            }
        }

        //
        return "OK";
    }   //	doIt

    /// <summary>Check BP.</summary>
    /// <param name="bp">bp.</param>
    private void CheckBP(MBPartner bp)
    {
        AddLog(0, null, null, bp.Name + ":");
        //	See also VMerge.postMerge
        CheckPayments(bp);
        CheckInvoices(bp);
        //
        bp.SetTotalOpenBalance();
        bp.SetActualLifeTimeValue();
        bp.SaveEx();
        //
        //	if (bp.getSO_CreditUsed().signum() != 0)
        AddLog(0, null, bp.SO_CreditUsed, Msg.GetElement(GetCtx(), "SO_CreditUsed"));
        AddLog(0, null, bp.TotalOpenBalance, Msg.GetElement(GetCtx(), "TotalOpenBalance"));
        AddLog(0, null, bp.ActualLifeTimeValue, Msg.GetElement(GetCtx(), "ActualLifeTimeValue"));
        //
        CommitEx();
    }   //	checkBP

    /// <summary>Check Payments.</summary>
    /// <param name="bp">business partner.</param>
    private void CheckPayments(MBPartner bp)
    {
        //	See also VMerge.postMerge
        var changed = 0;
        var payments = MPayment.GetOfBPartner(GetCtx(), bp.C_BPartner_ID, Get_TrxName());
        for (var i = 0; i < payments.Length; i++)
        {
            var payment = payments[i];
            if (payment.TestAllocation())
            {
                payment.SaveEx();
                changed++;
            }
        }

        if (changed != 0)
        {
            AddLog(0, null, payments.Length,
                Msg.GetElement(GetCtx(), "C_Payment_ID") + " - #" + changed);
        }
    }   //	checkPayments

    /// <summary>Check Invoices.</summary>
    /// <param name="bp">business partner.</param>
    private void CheckInvoices(MBPartner bp)
    {
        //	See also VMerge.postMerge
        var changed = 0;
        var invoices = MInvoice.getOfBPartner(GetCtx(), bp.C_BPartner_ID, Get_TrxName());
        for (var i = 0; i < invoices.Length; i++)
        {
            var invoice = invoices[i];
            if (invoice.testAllocation())
            {
                invoice.SaveEx();
                changed++;
            }
        }

        if (changed != 0)
        {
            AddLog(0, null, invoices.Length,
                Msg.GetElement(GetCtx(), "C_Invoice_ID") + " - #" + changed);
        }
    }   //	checkInvoices
}   //	BPartnerValidate
