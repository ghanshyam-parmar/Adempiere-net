using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Delete Inventory Match.
/// Port of <c>org.compiere.process.MatchInvDelete</c> (59 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/> on the inherited process logger.</item>
/// <item><c>new MMatchInv(...)</c>, <c>get_ID()</c>, <c>delete(true)</c> and <c>saveEx()</c> -&gt; the ported
/// <see cref="MMatchInv"/> constructor, <see cref="PO.GetID"/>, <see cref="PO.Delete(bool)"/> and
/// <see cref="PO.SaveEx()"/>.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type (project convention); the failure is thrown as
/// <see cref="AdempiereException"/> with the same message.</item>
/// <item>The Java <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MatchInvDelete : SvrProcess
{
    /// <summary>ID.</summary>
    private int p_M_MatchInv_ID;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        p_M_MatchInv_ID = GetRecord_ID();
    }

    /// <summary>Process.</summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("M_MatchInv_ID=" + p_M_MatchInv_ID);
        var inv = new MMatchInv(GetCtx(), p_M_MatchInv_ID, Get_TrxName());
        if (inv.GetID() == 0)
        {
            throw new AdempiereException("@NotFound@ @M_MatchInv_ID@ " + p_M_MatchInv_ID);
        }

        if (inv.Delete(true))
        {
            return "@OK@";
        }

        inv.SaveEx();
        return "@Error@";
    }
}   //	MatchInvDelete
