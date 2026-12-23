using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Apply or rollback a migration. The application or rollback is determined by the status of the migration: only
/// unapplied migrations are applied, all other status codes result in a rollback.
/// Port of <c>org.compiere.process.MigrationApply</c> (61 Java lines) with the parameter handling of its generated
/// parent <c>org.compiere.process.MigrationApplyAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends <c>MigrationApplyAbstract</c>. That generated parent is not on disk as a separate port, so
/// its single parameter (<c>IsForce</c>), its <c>isForce</c> field, its <c>prepare()</c> body and its
/// <c>isForce()</c> getter are folded into this class (the established house pattern used by
/// <c>Compiere.Process.RoleAccessUpdate</c>, <c>Compiere.Process.DunningPrint</c> etc.). The parent's unused
/// <c>setIsForce()</c> setter and process-id/value/name accessors are not reproduced (no unused members).
/// </para>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>getParameterAsBoolean</c> -&gt;
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item><c>log</c> -&gt; the inherited <see cref="CLogger"/>; <c>addLog(...)</c> -&gt;
/// <see cref="SvrProcess.AddLog(string?)"/>; <c>Msg.getMsg(ctx, message)</c> -&gt;
/// <see cref="Msg.GetMsg(IDictionary{string,object?}, string?)"/>.</item>
/// <item><c>Ini.isPropertyBool(Ini.P_LOGMIGRATIONSCRIPT)</c> -&gt;
/// <see cref="Ini.IsPropertyBool(string)"/> / <see cref="Ini.P_LOGMIGRATIONSCRIPT"/>.</item>
/// <item><c>new MMigration(ctx, id, null)</c> keeps the explicit Java <see langword="null"/> transaction;
/// <c>migration.is_new()</c> -&gt; <see cref="PO.Is_New"/>; <c>migration.setIsForce(...)</c> -&gt; the ported
/// <see cref="MMigration.IsForce"/> property; <c>migration.apply()</c> -&gt;
/// <see cref="MMigration.ApplyMigration"/> (the generated base owns the <c>Apply</c> column, so the method was
/// renamed by the model port); <c>AdempiereException</c> stays <see cref="AdempiereException"/> and is rethrown with
/// the same message and cause.</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: the folded parent's generated process identity constants/accessors and its unused
/// <c>setIsForce()</c>; <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MigrationApply : SvrProcess
{
    /// <summary>Parameter Name for Force.</summary>
    private const string ISFORCE = "IsForce";

    /// <summary>Parameter Value for Force.</summary>
    private bool isForce;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// The body of <c>MigrationApplyAbstract.prepare()</c> (folding of the un-ported generated parent).
    /// </summary>
    protected override void Prepare()
    {
        isForce = GetParameterAsBoolean(ISFORCE);
    }

    /// <summary>Getter Parameter Value for Force.</summary>
    /// <returns>Whether errors are forced through.</returns>
    protected bool IsForce() => isForce;

    /// <summary>Process.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (Ini.IsPropertyBool(Ini.P_LOGMIGRATIONSCRIPT))
        {
            AddLog(Msg.GetMsg(GetCtx(), "LogMigrationScriptFlagIsSetMessage"));
            return "@Error@";
        }

        // Use a null transaction to generate a read only query
        var migration = new MMigration(GetCtx(), GetRecord_ID(), null);   // Doesn't lock table
        if (migration.Is_New())
        {
            AddLog(Msg.GetMsg(GetCtx(), "NoMigrationMessage"));
            //return;
            return "@Error@";
        }

        migration.IsForce = IsForce();

        try
        {
            AddLog(migration.ApplyMigration());
        }
        catch (AdempiereException e)
        {
            AddLog(e.Message);
            if (!IsForce())    // abort on first error
            {
                throw new AdempiereException(e.Message, e);
            }
        }

        return "@OK@";
    }
}   //	MigrationApply
