using Adempiere.Exceptions;
using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Renumber Discount Schema.
/// Port of <c>org.compiere.process.DiscountSchemaReSeq</c> (61 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/> on the inherited process logger;
/// <c>new MDiscountSchema(...)</c>, <c>get_ID()</c> and <c>reSeq()</c> -&gt; the ported
/// <see cref="MDiscountSchema"/> constructor, <see cref="PO.GetID"/> and <see cref="MDiscountSchema.ReSeq"/>.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type (project convention); the failures are thrown as
/// <see cref="AdempiereException"/> with the same messages.</item>
/// <item>The Java <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class DiscountSchemaReSeq : SvrProcess
{
    /// <summary>Discount Schema.</summary>
    private int p_M_DiscountSchema_ID;

    /// <summary>Prepare.</summary>
    /// <remarks>Java documents this override with <c>@see org.compiere.process.SvrProcess#prepare()</c>.</remarks>
    protected override void Prepare()
    {
        p_M_DiscountSchema_ID = GetRecord_ID();
    }

    /// <summary>Execute.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("M_DiscountSchema_ID=" + p_M_DiscountSchema_ID);
        if (p_M_DiscountSchema_ID == 0)
        {
            throw new AdempiereException("@M_DiscountSchema_ID@ = 0");
        }

        var ds = new MDiscountSchema(GetCtx(), p_M_DiscountSchema_ID, Get_TrxName());
        if (ds.GetID() == 0)
        {
            throw new AdempiereException("@NotFound@ M_DiscountSchema_ID=" + p_M_DiscountSchema_ID);
        }

        //
        var updated = ds.ReSeq();

        return "@Updated@ #" + updated;
    }
}   //	DiscountSchemaRenumber
