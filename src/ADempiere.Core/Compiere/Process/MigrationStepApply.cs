using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process to apply a single migration step.
/// Port of <c>org.compiere.process.MigrationStepApply</c> (68 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>Ini.isPropertyBool(Ini.P_LOGMIGRATIONSCRIPT)</c> → <see cref="Ini.IsPropertyBool(string)"/> /
/// <see cref="Ini.P_LOGMIGRATIONSCRIPT"/>; <c>Msg.getMsg(ctx, ...)</c> → <see cref="Msg.GetMsg(IDictionary{string,object?}, string?)"/>;
/// <c>addLog(...)</c> → <see cref="SvrProcess.AddLog(string?)"/>.</item>
/// <item><c>new MMigrationStep(ctx, id, null)</c> keeps the ported constructor (the null transaction is Java's
/// read-only query convention; no default-value parameter is used so the call is line-for-line);
/// <c>is_new()</c> → <see cref="PO.Is_New"/>.</item>
/// <item>Java <c>migrationStep.apply()</c> is exposed in the ported model as
/// <see cref="MMigrationStep.ApplyStep"/> (the Java name clashes with the generated <c>Apply</c> column
/// property); its return value is discarded exactly as Java discards <c>apply()</c>'s void result, and the process
/// still returns the empty string. The Java <c>throws Exception</c> declarations have no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares the step field, <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class MigrationStepApply : SvrProcess
{
    /// <summary>Migration step.</summary>
    private MMigrationStep migrationStep = null!;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
    }

    /// <summary>
    /// Process to apply a single migration step.
    /// </summary>
    /// <returns>Result text.</returns>
    protected override string? DoIt()
    {
        // Test if the user is logging dictionary or other changes.  If so
        // advise that the flag is set and exit as it is not a good idea to
        // log scripts and apply them at the same time.
        if (Ini.IsPropertyBool(Ini.P_LOGMIGRATIONSCRIPT))
        {
            AddLog(Msg.GetMsg(GetCtx(), "LogMigrationScriptFlagIsSetMessage"));
            return "@Error@" + Msg.GetMsg(GetCtx(), "LogMigrationScripFlagtIsSet");
        }

        // Find the migrationSetp. Use a null transaction to create a read-only
        // query.
        migrationStep = new MMigrationStep(GetCtx(), GetRecord_ID(), null);

        if (migrationStep is null || migrationStep.Is_New())
        {
            // TODO Translate
            AddLog(Msg.GetMsg(GetCtx(), "NoMigrationStepFound"));
            return "@Error@" + Msg.GetMsg(GetCtx(), "NoMigrationStepFound");
        }

        // This call will either rollback or apply based on the
        // status of the step.
        migrationStep.ApplyStep();
        return "";
    }
}
