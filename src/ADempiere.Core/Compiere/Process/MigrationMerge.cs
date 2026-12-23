using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Merge two migrations together.
/// Port of <c>org.compiere.process.MigrationMerge</c> (72 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; <c>p.getParameterName()</c> →
/// <see cref="ProcessInfoParameter.GetParameterName"/>;
/// <c>p.getParameterAsInt()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; Java's
/// <c>String.equals</c> textual identity → <see cref="StringComparison.Ordinal"/>.</item>
/// <item><c>migration.is_new()</c> → <see cref="PO.Is_New"/>; <c>getAD_Migration_ID()</c> → the generated
/// <see cref="X_AD_Migration.AD_Migration_ID"/> property; <c>mergeMigration(...)</c> →
/// <see cref="MMigration.MergeMigration"/>; <c>addLog(...)</c> → <see cref="SvrProcess.AddLog(string?)"/>.</item>
/// <item>The two Java fields are assigned in <c>prepare()</c> exactly as in Java, so they are declared with
/// <c>null!</c> and the Java <c>null</c> checks in <c>doIt()</c> are kept.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); Java's <c>throws Exception</c>
/// declarations have no C# counterpart.</para>
/// </remarks>
public class MigrationMerge : SvrProcess
{
    /// <summary>Source migration (Java <c>migrationFrom</c>).</summary>
    private MMigration migrationFrom = null!;

    /// <summary>Target migration (Java <c>migrationTo</c>).</summary>
    private MMigration migrationTo = null!;

    /// <summary>
    /// Process to merge two migrations together.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (migrationFrom is null || migrationFrom.Is_New()
                                 || migrationTo is null || migrationTo.Is_New()
                                 || migrationFrom.AD_Migration_ID == migrationTo.AD_Migration_ID)
        {
            AddLog("Two different existing migrations required for merge");
            return "@Error@";
        }

        migrationTo.MergeMigration(migrationFrom);

        return "@OK@";
    } //	doIt

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        int fromId = 0, toId = 0;

        var parameters = GetParameter();
        foreach (var p in parameters)
        {
            var para = p.GetParameterName();
            if ("AD_Migration_ID".Equals(para, StringComparison.Ordinal))
            {
                fromId = p.GetParameterAsInt();
            }
            else if ("AD_MigrationTo_ID".Equals(para, StringComparison.Ordinal))
            {
                toId = p.GetParameterAsInt();
            }
        }

        // launched from migration window
        if (toId == 0)
        {
            toId = GetRecord_ID();
        }

        migrationTo = new MMigration(GetCtx(), toId, Get_TrxName());
        migrationFrom = new MMigration(GetCtx(), fromId, Get_TrxName());
    } //	prepare
} //	MigrationMerge
