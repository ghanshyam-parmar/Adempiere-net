using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;

namespace Compiere.Process;

/// <summary>
/// Payment Selection Create From Payment Selection, used for Smart Browse (Create From Payment Selection).
/// Port of <c>org.compiere.process.PSCreateFromPaySelection</c> (66 Java lines) together with the identity constants of
/// its generated parent <c>org.compiere.process.PSCreateFromPaySelectionAbstract</c> (52 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>PSCreateFromPaySelectionAbstract</c>. That parent is not on disk as a
/// separate port, so its (empty) <c>prepare()</c> body is folded away — it had no parameters — and the concrete
/// class's <c>prepare()</c> override therefore only keeps the record-id validation. The parent's unused
/// <c>getProcessId()</c>/<c>getProcessValue()</c>/<c>getProcessName()</c> accessors are omitted (no unused members).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getSelectionKeys()</c> → <see cref="SvrProcess.GetSelectionKeys()"/> (a nullable
/// <c>List&lt;int&gt;</c>; the Java <c>List&lt;Integer&gt;</c> is iterated with <c>foreach</c> exactly as in Java and
/// the null-forgiving operator matches Java's assumption that the selection exists);
/// <c>getSelectionAsString</c>/<c>getSelectionAsBigDecimal</c> → the same-named ported methods.</item>
/// <item><c>new MPaySelection(ctx, id, trxName)</c> → <see cref="MPaySelection"/>; <c>getLastLineNo()</c> →
/// <see cref="MPaySelection.GetLastLineNo"/>; <c>new MPaySelectionLine(paySelection, seqNo, paymentRule)</c> →
/// <see cref="MPaySelectionLine(MPaySelection, int, string?)"/>; <c>setPaySelectionLineParent(...)</c> →
/// <see cref="MPaySelectionLine.SetPaySelectionLineParent(int, decimal?, decimal?)"/>; <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; the Java <c>throws Exception</c> declaration has no C#
/// counterpart. <c>AdempiereException</c> keeps the same message (Java <c>IllegalArgumentException</c> family is
/// mapped to it by project convention).</item>
/// </list>
/// <para>Omitted Java members: the folded parent's process identity accessors and Java serialization identifiers.</para>
/// </remarks>
public class PSCreateFromPaySelection : SvrProcess
{
    /// <summary>Sequence.</summary>
    private int m_SeqNo = 10;

    /// <inheritdoc />
    protected override void Prepare()
    {
        //	Valid Record Identifier
        if (GetRecord_ID() <= 0)
            throw new AdempiereException("@C_PaySelection_ID@ @NotFound@");
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Instance current Payment Selection
        var paySelection = new MPaySelection(GetCtx(), GetRecord_ID(), Get_TrxName());
        m_SeqNo = paySelection.GetLastLineNo();
        //	Loop for keys
        foreach (var key in GetSelectionKeys()!)
        {
            //	get values from result set
            int C_PaySelectionLine_ID = key;
            var PaymentRule = GetSelectionAsString(key, "PSL_PaymentRule");
            var PayAmt = GetSelectionAsBigDecimal(key, "PSL_PayAmt");
            var DiscountAmt = GetSelectionAsBigDecimal(key, "PSL_DiscountAmt");
            m_SeqNo += 10;
            var line = new MPaySelectionLine(paySelection, m_SeqNo, PaymentRule);
            //	Add Order
            line.SetPaySelectionLineParent(C_PaySelectionLine_ID, PayAmt, DiscountAmt);
            //	Save
            line.SaveEx();
        }
        //	Default Ok
        return "@OK@";
    }
}
