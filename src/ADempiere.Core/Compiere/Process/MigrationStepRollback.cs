using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process to rollback a single migration step.
/// Port of <c>org.compiere.process.MigrationStepRollback</c> (56 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java marks the class <c>@Deprecated</c> ("Not used at all. See MigrationStepApply which handles both apply and
/// rollback functions."); the annotation has no C# counterpart, so the deprecation is recorded here only.
/// </para>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log</c> -&gt; the inherited <see cref="CLogger"/>; <c>addLog(...)</c> -&gt;
/// <see cref="SvrProcess.AddLog(string?)"/>; <c>Msg.getMsg(ctx, message)</c> -&gt;
/// <see cref="Msg.GetMsg(IDictionary{string,object?}, string?)"/>.</item>
/// <item><c>Ini.isPropertyBool(Ini.P_LOGMIGRATIONSCRIPT)</c> -&gt;
/// <see cref="Ini.IsPropertyBool(string)"/> / <see cref="Ini.P_LOGMIGRATIONSCRIPT"/>.</item>
/// <item><c>new MMigrationStep(ctx, id, trxName)</c> keeps the ported constructor;
/// <c>migrationStep.is_new()</c> -&gt; <see cref="PO.Is_New"/> and <c>migrationStep.rollback()</c> -&gt;
/// <see cref="MMigrationStep.Rollback"/>.</item>
/// <item>The Java <c>throws Exception</c> declarations have no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MigrationStepRollback : SvrProcess
{
    /// <summary>Migration step.</summary>
    private MMigrationStep migrationStep = null!;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        migrationStep = new MMigrationStep(GetCtx(), GetRecord_ID(), Get_TrxName());
    }

    /// <summary>Process.</summary>
    /// <returns>Result text.</returns>
    protected override string? DoIt()
    {
        if (Ini.IsPropertyBool(Ini.P_LOGMIGRATIONSCRIPT))
        {
            AddLog(Msg.GetMsg(GetCtx(), "LogMigrationScriptFlagIsSetMessage"));
            return "@Error@" + Msg.GetMsg(GetCtx(), "LogMigrationScripFlagtIsSet");
        }

        var retval = migrationStep.ToString();
        if (migrationStep is null || migrationStep.Is_New())
        {
            return "No migration step";
        }
        else
        {
            retval += migrationStep.Rollback();
        }

        return retval;
    }
}   //	MigrationStepRollback
