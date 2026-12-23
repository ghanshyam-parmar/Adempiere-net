using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Delete PO Match.
/// Port of <c>org.compiere.process.MatchPODelete</c> (79 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info(...)</c> -&gt;
/// <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>new MMatchPO(...)</c>/<c>new MOrderLine(...)</c> -&gt; the ported <see cref="MMatchPO"/> /
/// <see cref="MOrderLine"/>; <c>getM_InOutLine_ID()</c>/<c>getC_OrderLine_ID()</c>/<c>getQty()</c> -&gt; the generated
/// <see cref="MMatchPO.M_InOutLine_ID"/> / <see cref="MMatchPO.C_OrderLine_ID"/> / <see cref="MMatchPO.Qty"/>
/// properties.</item>
/// <item><c>orderLine.getQtyReserved().add(po.getQty())</c> -&gt; the same decimal sum on the generated
/// <see cref="MOrderLine.QtyReserved"/> property with the house <c>?? 0m</c> null substitution;
/// <c>setQtyReserved(...)</c> -&gt; <see cref="MOrderLine.setQtyReserved"/> (the Java generated setter writes
/// <c>set_ValueNoCheck</c>, which the port keeps as a Java-named method).</item>
/// <item><c>delete(true)</c>/<c>save(trxName)</c>/<c>saveEx()</c> -&gt; <see cref="PO.Delete(bool)"/> /
/// <see cref="PO.Save(string?)"/> / <see cref="PO.SaveEx()"/>; <c>AdempiereUserError</c> -&gt;
/// <see cref="AdempiereUserError"/>.</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions). The Java
/// <c>orderLine = null</c> declaration stays nullable (<c>MOrderLine?</c>) with the null-forgiving <c>!</c> at the
/// guarded use, exactly where the <c>isMatchReceipt</c> branch guarantees a value.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MatchPODelete : SvrProcess
{
    /// <summary>ID.</summary>
    private int p_M_MatchPO_ID;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        p_M_MatchPO_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("M_MatchPO_ID=" + p_M_MatchPO_ID);
        var po = new MMatchPO(GetCtx(), p_M_MatchPO_ID, Get_TrxName());
        if (po.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@ @M_MatchPO_ID@ " + p_M_MatchPO_ID);
        }
        //
        MOrderLine? orderLine = null;
        var isMatchReceipt = po.M_InOutLine_ID != 0;
        if (isMatchReceipt)
        {
            orderLine = new MOrderLine(GetCtx(), po.C_OrderLine_ID, Get_TrxName());
            orderLine.setQtyReserved((orderLine.QtyReserved ?? 0m) + (po.Qty ?? 0m));
        }
        //
        if (po.Delete(true))
        {
            if (isMatchReceipt)
            {
                if (!orderLine!.Save(Get_TrxName()))
                {
                    throw new AdempiereUserError("Delete MatchPO failed to restore PO's On Ordered Qty");
                }
            }

            return "@OK@";
        }

        po.SaveEx();
        return "@Error@";
    }	//	doIt
}	//	MatchPODelete
