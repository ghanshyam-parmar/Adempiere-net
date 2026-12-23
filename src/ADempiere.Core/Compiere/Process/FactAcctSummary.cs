using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Populate Fact_Acct_Summary table with pre-calculated totals of accounting facts, grouped by the dimensions selected in
/// active report cubes.
/// Port of <c>org.compiere.process.FactAcctSummary</c> (78 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>getCtx()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameterAsBoolean()</c>/<c>getParameterAsInt()</c> -&gt;
/// <see cref="ProcessInfoParameter.GetParameterAsBoolean()"/> /
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; <c>log.log(Level.SEVERE, ...)</c> -&gt;
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new Query(ctx, tableName, where, trxName).setOnlyActiveRecords(true).setClient_ID().list()</c> -&gt;
/// <see cref="Query"/> with <see cref="Query.SetOnlyActiveRecords(bool)"/>,
/// <see cref="Query.SetClient_ID"/> and the generic <see cref="Query.List{T}"/>; the Java table constant
/// <c>MReportCube.Table_Name</c> is the inherited generated constant of the same name.</item>
/// <item><c>addLog(cube.update(reset, force))</c> -&gt; <see cref="SvrProcess.AddLog(string?)"/> with the ported
/// <see cref="MReportCube.Update(bool, bool)"/>, which returns the same summary text.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only the three parameter fields, <c>prepare()</c> and
/// <c>doIt()</c>).</para>
/// </remarks>
public class FactAcctSummary : SvrProcess
{
    /// <summary>Reset.</summary>
    private bool p_reset;

    /// <summary>Report Cube.</summary>
    private int p_Cube_ID;

    /// <summary>Force.</summary>
    private bool p_force;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameter = GetParameter();
        foreach (var p in parameter)
        {
            if (p.GetParameterName() == "Reset")
            {
                p_reset = p.GetParameterAsBoolean();
            }
            else if (p.GetParameterName() == "PA_ReportCube_ID")
            {
                p_Cube_ID = p.GetParameterAsInt();
            }
            else if (p.GetParameterName() == "Force")
            {
                p_force = p.GetParameterAsBoolean();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + p.GetParameterName());
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var where = "";
        if (p_Cube_ID > 0)
        {
            where = "PA_ReportCube_ID = " + p_Cube_ID;
        }

        var cubes = new Query(GetCtx(), MReportCube.Table_Name, where, Get_TrxName())
            .SetOnlyActiveRecords(true).SetClient_ID()
            .List<MReportCube>();

        foreach (var cube in cubes)
        {
            AddLog(cube.Update(p_reset, p_force));
        }	//	for each cube

        return "@OK@";
    }	//	doIt
}	//	FactAcctSummary
