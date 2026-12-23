using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Reverse Payment, used for the (Reverse Payment Generated) process.
/// Port of <c>org.spin.process.PaySelectionReversePayment</c> (66 Java lines) plus its generated parent
/// <c>org.spin.process.PaySelectionReversePaymentAbstract</c> (52 Java lines, ported in
/// <see cref="PaySelectionReversePaymentAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → a plain <see cref="int"/> (the stream pipeline
/// runs sequentially, so the counter is an ordinary local); <c>Query&lt;MPayment&gt;.list().stream().forEach(...)</c> →
/// <see cref="Query.List{T}"/> driven by a <c>foreach</c> with the same order of effects; <c>doIt() throws
/// Exception</c> → <see cref="SvrProcess"/>'s override.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item>The Java generated <c>MPayment.DOCACTION_*</c>/<c>DOCSTATUS_*</c> constants are not emitted by the C#
/// generator, so the identical <see cref="DocAction"/> values are used (<c>DOCACTION_Reverse_Correct</c> → <c>"RC"</c>
/// = <see cref="DocAction.ACTION_Reverse_Correct"/>, <c>DOCACTION_Void</c> → <c>"VO"</c> =
/// <see cref="DocAction.ACTION_Void"/>, <c>DOCSTATUS_Completed</c> → <c>"CO"</c> =
/// <see cref="DocAction.STATUS_Completed"/>) — the same substitution the ported <c>PaymentIdentify</c> and
/// <c>PaymentReturn</c> document.</item>
/// <item><c>payment.getDocStatus()</c> → <see cref="MPayment.GetDocStatus"/>; <c>payment.processIt(...)</c> →
/// <see cref="MPayment.ProcessIt(string)"/>; <c>payment.saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>Query.setParameters(...)/setClient_ID()/list()</c> → <see cref="Query.SetParameters"/>,
/// <see cref="Query.SetClient_ID"/> and <see cref="Query.List{T}"/>.</item>
/// <item><c>AdempiereException</c> → <see cref="AdempiereException"/> (<c>Adempiere.Exceptions</c>).</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class PaySelectionReversePayment : PaySelectionReversePaymentAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@C_PaySelection_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var voided = 0;
        foreach (var payment in new Query(GetCtx(), I_C_Payment.Table_Name,
                     "EXISTS(SELECT 1 FROM C_PaySelectionCheck psc "
                     + "	WHERE psc.C_PaySelection_ID = ? "
                     + "	AND psc.C_Payment_ID = C_Payment.C_Payment_ID)"
                     + " AND DocStatus IN('CO', 'DR', 'IP', 'IN')", Get_TrxName())
                 .SetParameters(GetRecord_ID())
                 .SetClient_ID()
                 .List<MPayment>())
        {
            if (payment.GetDocStatus() == DocAction.STATUS_Completed)
            {
                payment.ProcessIt(DocAction.ACTION_Reverse_Correct);
            }
            else
            {
                payment.ProcessIt(DocAction.ACTION_Void);
            }

            payment.SaveEx();
            voided += 1;
        }

        //	
        return "@Voided@: " + voided;
    }
}
