using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Verify GL Distribution.
/// Port of <c>org.compiere.process.DistributionVerify</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>new MDistribution(ctx, id, trxName)</c> keeps the ported constructor; <c>get_ID()</c> →
/// <see cref="PO.GetID"/>; <c>validate()</c> → <see cref="MDistribution.Validate"/>; <c>save()</c> →
/// <see cref="PO.Save"/> (both return the same nullable message / boolean).</item>
/// <item><c>Trx.get(get_TrxName(), false)</c> → <see cref="Trx.Get(string, bool)"/> with the null-forgiving
/// operator (the process always runs inside a transaction, as Java assumes); <c>trx.commit()</c> →
/// <see cref="Trx.Commit()"/>.</item>
/// <item><c>AdempiereUserError</c> and <c>AdempiereSystemError</c> are not ported as separate types; the project
/// convention throws <see cref="AdempiereException"/> with the same message (they all extend the Java
/// <c>AdempiereException</c>), which keeps the failure semantics of both throws.</item>
/// </list>
/// <para>Omitted Java members: none (the class only declares <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class DistributionVerify : SvrProcess
{
    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - GL_Distribution_ID=" + GetRecord_ID());
        var distribution = new MDistribution(GetCtx(), GetRecord_ID(), Get_TrxName());
        if (distribution.GetID() == 0)
            throw new AdempiereException("Not found GL_Distribution_ID=" + GetRecord_ID());

        var error = distribution.Validate();
        var saved = distribution.Save();

        var trx = Trx.Get(Get_TrxName()!, false)!;
        trx.Commit();

        if (error is not null)
            throw new AdempiereException(error);
        if (!saved)
            throw new AdempiereException("@NotSaved@");

        return "@OK@";
    }   //	doIt
}   //	DistributionVerify
