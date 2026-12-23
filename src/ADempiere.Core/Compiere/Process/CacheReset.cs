using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Reset Cache.
/// Port of <c>org.compiere.process.CacheReset</c> (49 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java calls <c>Env.reset(false)</c>. The ported <see cref="Env"/> only exposes <see cref="Env.ResetCtx"/>, so the
/// non-GUI, non-client body of Java's <c>Env.reset(boolean)</c> is inlined here, line for line against that Java
/// method:
/// <c>CacheMgt.get().reset()</c> → <see cref="CacheMgt.Reset"/>, the window-context clear (removes every context key
/// whose first character is a digit) → the same removal on <see cref="Env.GetCtx"/>, and the role-access reload
/// (<c>MRole.getDefault(ctx, false)</c> then <c>loadAccess(true)</c>) → <see cref="MRole.GetDefault(IDictionary{string,object?},bool)"/>
/// then <see cref="MRole.LoadAccess(bool)"/>. The Java client-only branches (window dismantling,
/// <c>DB.closeTarget()</c>, <c>DB.setDBTarget(...)</c>) are GUI/desktop concerns that have no server-side port.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>implements ClientProcess</c> → <see cref="ClientProcess"/> (the ported marker interface in
/// <c>Compiere.Model</c>).</item>
/// <item><c>log.info("")</c> → <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>java.lang.Exception</c> in the <c>throws</c> clause has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class CacheReset : SvrProcess, ClientProcess
{
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message to be translated.</returns>
    protected override string? DoIt()
    {
        log.Info("");

        //	Env.reset(false) - not ported as an Env method; its body is inlined here.
        //	Clear window context only (keys starting with a digit).
        var ctx = Env.GetCtx();
        var keys = ctx.Keys.ToArray();
        foreach (var tag in keys)
        {
            if (tag.Length > 0 && char.IsDigit(tag[0]))
                ctx.Remove(tag);
        }

        //	Cache
        CacheMgt.Get().Reset();
        //	Reset Role Access
        MRole? defaultRole = MRole.GetDefault(ctx, false);
        if (defaultRole is not null)
            defaultRole.LoadAccess(true); //	Reload

        return "Cache Reset";
    } //	doIt
} //	CacheReset
