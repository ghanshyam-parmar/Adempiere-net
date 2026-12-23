using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Distribute Landed Costs.
/// Port of <c>org.compiere.process.LandedCostDistribute</c> (73 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info(...)</c> →
/// <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>new MLandedCost(ctx, id, trxName)</c> → the ported <see cref="MLandedCost"/>;
/// <c>m_lc.toString()</c> → <see cref="object.ToString"/>; <c>get_ID()</c> → <see cref="PO.GetID"/> (the generated
/// model's id getter); <c>allocateCosts()</c> → <see cref="MLandedCost.AllocateCosts"/>.</item>
/// <item><c>AdempiereUserError</c> is ported (<see cref="AdempiereUserError"/>); the message is unchanged. Java's
/// <c>throws Exception</c> declaration has no C# counterpart.</item>
/// <item>Java checks <c>error == null || error.length() == 0</c>; the port uses
/// <c>global::Compiere.Util.Util.IsEmpty(error)</c> by house rule.</item>
/// </list>
/// <para><b>Omitted Java member</b>: the private helper <c>generateCostDetail()</c> is never called in Java (its only
/// call site is commented out) and its body needs the unported <c>CostEngineFactory</c>, so it is omitted under the
/// no-unused-members rule rather than dropped silently — the commented call stays as a comment in <c>doIt()</c>.</para>
/// </remarks>
public class LandedCostDistribute : SvrProcess
{
    /// <summary>Parameter.</summary>
    private int p_C_LandedCost_ID = 0;

    /// <summary>LC.</summary>
    private MLandedCost m_lc = null!;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        p_C_LandedCost_ID = GetRecord_ID();
    } //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        m_lc = new MLandedCost(GetCtx(), p_C_LandedCost_ID, Get_TrxName());
        log.Info(m_lc.ToString());
        if (m_lc.GetID() == 0)
            throw new AdempiereUserError("@NotFound@: @C_LandedCost_ID@ - " + p_C_LandedCost_ID);

        var error = m_lc.AllocateCosts();

        //	generateCostDetail();

        if (global::Compiere.Util.Util.IsEmpty(error))
            return "@OK@";
        return error;
    } //	doIt
} //	LandedCostDistribute
