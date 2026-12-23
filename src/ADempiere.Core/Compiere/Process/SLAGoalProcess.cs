using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Service Level Agreement Goal.
/// If automatic, capture measures - and calculate/update the actual measure.
/// Line-for-line port of <c>org.compiere.sla.SLAGoalProcess</c> (84 Java lines); Java package
/// <c>org.compiere.sla</c> → C# namespace <see cref="Compiere.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c> (compile-isolated until integration); the lead
/// relocates it to <c>Compiere\Process\SLAGoalProcess.cs</c>.</para>
/// <para><b>Base class</b>: Java extends <c>org.compiere.process.SvrProcess</c>; the ported
/// <see cref="SvrProcess"/> is the base and the overrides are exactly its two abstract members:
/// <c>prepare()</c> → <see cref="SvrProcess.Prepare"/> and <c>doIt()</c> → <see cref="SvrProcess.DoIt"/> (Java's
/// <c>throws Exception</c> has no C# counterpart).</para>
/// <para><b>Ported members</b> (Java line ranges): the goal field (38-39), <c>prepare</c> (41-56) and <c>doIt</c>
/// (58-82).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.logging.Level</c> → <see cref="LogLevel"/> and the
/// inherited Java <c>log</c> → <see cref="SvrProcess.log"/>; the Java empty <c>if (...) ; else ...</c> branch becomes an
/// empty block with a comment plus the <c>else</c> (the port never emits a bare <c>;</c>); <c>getRecord_ID()</c> →
/// <see cref="SvrProcess.GetRecord_ID"/>; <c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/>/<see cref="SvrProcess.Get_TrxName"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?
/// and <c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>; <c>MSLACriteria.get</c> →
/// <see cref="MSLACriteria.Get"/>; <c>criteria.newInstance()</c> → <see cref="MSLACriteria.NewInstance"/> (the reflection
/// substitution lives there); <c>MSLAGoal.saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>AdempiereUserError</c> is the
/// ported <see cref="AdempiereUserError"/>.</para>
/// <para><b>Omitted Java members</b>: none.</para>
/// </remarks>
public class SLAGoalProcess : SvrProcess
{
    /// <summary>Goal.</summary>
    private int p_PA_SLA_Goal_ID;

    /// <inheritdoc />
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
        p_PA_SLA_Goal_ID = GetRecord_ID();
    } //	prepare

    /// <inheritdoc />
    protected override string? DoIt()
    {
        log.Info("PA_SLA_Goal_ID=" + p_PA_SLA_Goal_ID);
        var goal = new MSLAGoal(GetCtx(), p_PA_SLA_Goal_ID, Get_TrxName());
        if (goal.GetID() == 0)
            throw new AdempiereUserError("@PA_SLA_Goal_ID@ " + p_PA_SLA_Goal_ID);

        var criteria = MSLACriteria.Get(GetCtx(), goal.PA_SLA_Criteria_ID, Get_TrxName());
        if (criteria.GetID() == 0)
            throw new AdempiereUserError("@PA_SLA_Criteria_ID@ " + goal.PA_SLA_Criteria_ID);

        var pgm = criteria.NewInstance();
        var no = pgm.CreateMeasures(goal);
        //
        goal.MeasureActual = pgm.CalculateMeasure(goal);
        goal.DateLastRun = DateTime.Now; //	new Timestamp (System.currentTimeMillis())
        goal.SaveEx();
        //
        return "@Created@ " + no + " - @MeasureActual@=" + goal.MeasureActual;
    } //	doIt
} //	SLAGoalProcess
