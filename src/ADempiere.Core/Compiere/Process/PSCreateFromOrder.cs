using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;

namespace Compiere.Process;

/// <summary>
/// Payment Selection Create From Order, used for Smart Browse (Create From Order).
/// Port of <c>org.compiere.process.PSCreateFromOrder</c> (68 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends <c>PSCreateFromOrderAbstract</c>, which is already ported as
/// <see cref="PSCreateFromOrderAbstract"/> in <c>Compiere.Process.Stage6</c>, so the port keeps the real inheritance
/// and the generated parent's empty <c>prepare()</c> is called through <c>base.Prepare()</c> exactly as Java calls
/// <c>super.prepare()</c>.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getSelectionKeys()</c> → <see cref="SvrProcess.GetSelectionKeys()"/> (nullable <c>List&lt;int&gt;</c>,
/// iterated with <c>foreach</c> as in Java); <c>getSelectionAsString</c>/<c>getSelectionAsBigDecimal</c> → the
/// same-named ported methods.</item>
/// <item><c>new MPaySelection(ctx, id, trxName)</c> → <see cref="MPaySelection"/>; <c>getLastLineNo()</c> →
/// <see cref="MPaySelection.GetLastLineNo"/>; <c>new MPaySelectionLine(paySelection, seqNo, paymentRule)</c> →
/// <see cref="MPaySelectionLine(MPaySelection, int, string?)"/>; <c>setOrder(...)</c> →
/// <see cref="MPaySelectionLine.SetOrder(int, decimal?, decimal?, decimal?, decimal?)"/>; <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c> (house rule);
/// <c>AdempiereException</c> is the ported <see cref="AdempiereException"/> with the same message; the Java
/// <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only the sequence field, <c>prepare()</c> and
/// <c>doIt()</c>).</para>
/// </remarks>
public class PSCreateFromOrder : PSCreateFromOrderAbstract
{
    /// <summary>Sequence.</summary>
    private int m_SeqNo = 10;

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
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
            int C_Order_ID = key;
            var PaymentRule = GetSelectionAsString(key, "ORD_PaymentRule");
            var GrandTotal = GetSelectionAsBigDecimal(key, "ORD_GrandTotal");
            var ConvertedAmt = GetSelectionAsBigDecimal(key, "ORD_ConvertedAmt");
            var PayAmt = GetSelectionAsBigDecimal(key, "ORD_PayAmt");
            m_SeqNo += 10;
            var line = new MPaySelectionLine(paySelection, m_SeqNo, PaymentRule);
            //	Add Order
            line.SetOrder(C_Order_ID, GrandTotal, ConvertedAmt, PayAmt, 0m /* Env.ZERO */);
            //	Save
            line.SaveEx();
        }
        //	Default Ok
        return "@OK@";
    }
}
