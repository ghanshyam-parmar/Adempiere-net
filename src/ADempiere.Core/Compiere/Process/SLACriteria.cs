using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Service Level Agreement Criteria (abstract strategy).
/// Line-for-line port of <c>org.compiere.sla.SLACriteria</c> (85 Java lines); Java package
/// <c>org.compiere.sla</c> → C# namespace <see cref="Compiere.Process"/> (the batch places the SLA classes with the
/// process folder/namespace; the two processes and the criteria strategy are one unit).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c> (compile-isolated until integration); the lead
/// relocates it to its final process folder.</para>
/// <para><b>Ported members</b> (Java line ranges): the two abstract methods <c>createMeasures(MSLAGoal)</c> (33-38) and
/// <c>calculateMeasure(MSLAGoal)</c> (40-45), the concrete <c>createMeasures(MSLACriteria)</c> (48-64) and
/// <c>calculateMeasures(MSLACriteria)</c> (66-83).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.math.BigDecimal</c> → <see cref="decimal"/>;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>? and <c>new Timestamp(System.currentTimeMillis())</c> →
/// <see cref="DateTime.Now"/>; <c>isActive()</c> → <c>IsActive == "Y"</c> (the generated column is the
/// <c>"Y"</c>/<c>"N"</c> string); <c>goal.setMeasureActual(...)</c>/<c>goal.setDateLastRun(...)</c> → the generated
/// properties <c>goal.MeasureActual</c>/<c>goal.DateLastRun</c>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>; the
/// <c>MSLAGoal[]</c>/<c>MSLACriteria</c> references are the ported models (<c>Compiere.Model</c>).</para>
/// <para><b>Note</b>: Java's concrete <c>createMeasures(MSLACriteria)</c> overload coexists with the abstract
/// <c>createMeasures(MSLAGoal)</c>; the C# overload resolution is the same. The no-argument constructor is the implicit
/// one (the ported <c>MSLACriteria.NewInstance</c> activates subclasses through
/// <see cref="Activator.CreateInstance(Type)"/>, the <c>Class.forName</c> substitution).</para>
/// <para><b>Omitted Java members</b>: none.</para>
/// </remarks>
public abstract class SLACriteria
{
    /// <summary>Create new Measures for the Goal (Java <c>createMeasures(MSLAGoal)</c>).</summary>
    /// <param name="goal">the goal.</param>
    /// <returns>number created.</returns>
    public abstract int CreateMeasures(MSLAGoal goal);

    /// <summary>Calculate Goal Actual from unprocessed Measures of the Goal (Java <c>calculateMeasure(MSLAGoal)</c>).</summary>
    /// <param name="goal">the goal.</param>
    /// <returns>new Actual Measure.</returns>
    public abstract decimal CalculateMeasure(MSLAGoal goal);

    /// <summary>Create new Measures for the Criteria (Java <c>createMeasures(MSLACriteria)</c>).</summary>
    /// <param name="criteria">the criteria.</param>
    /// <returns>measures created.</returns>
    public int CreateMeasures(MSLACriteria criteria)
    {
        var counter = 0;
        var goals = criteria.GetGoals();
        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if (goal.IsActive == "Y")
                counter += CreateMeasures(goal);
        }
        return counter;
    } //	createMeasures

    /// <summary>Calculate Goal Actual from unprocessed Measures of the Goal (Java <c>calculateMeasures(MSLACriteria)</c>).</summary>
    /// <param name="criteria">SLA criteria.</param>
    public void CalculateMeasures(MSLACriteria criteria)
    {
        var goals = criteria.GetGoals();
        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if (goal.IsActive == "Y")
            {
                goal.MeasureActual = CalculateMeasure(goal);
                goal.DateLastRun = DateTime.Now; //	new Timestamp (System.currentTimeMillis())
                goal.SaveEx();
            }
        }
    } //	calculateMeasures
} //	SLACriteria
