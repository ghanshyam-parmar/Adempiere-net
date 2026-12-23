using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Close Expired Sessions, used for the (Close Expired Sessions) process.
/// Port of <c>org.spin.process.CloseExpiredSessions</c> (63 Java lines) plus its generated parent
/// <c>org.spin.process.CloseExpiredSessionsAbstract</c> (67 Java lines, ported in
/// <see cref="CloseExpiredSessionsAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: the <c>AtomicInteger</c> field → a local <see cref="int"/> (the stream
/// pipeline runs sequentially); <c>getActiveSessionList().stream().filter(...).forEach(...)</c> →
/// <see cref="Query.List{T}"/> driven by a <c>foreach</c> whose <c>continue</c> reproduces the filter and whose
/// <c>try</c>/<c>catch</c> keeps Java's "filter first, then log-and-continue" order of effects.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/> (the epoch-millisecond
/// mapping used by the port's <c>TimeUtil</c>/<c>MLookup</c>). <c>session.getUpdated().getTime()</c> →
/// <c>new DateTimeOffset(session.Updated ?? throw ...).ToUnixTimeMilliseconds()</c>, i.e. the same epoch value as
/// Java's <c>Timestamp.getTime()</c>; Java throws on a <see langword="null"/> <c>Updated</c> (unconditional
/// dereference), and the null-coalescing throw keeps that behaviour instead of silently skipping the row.</item>
/// <item><c>session.logout()</c> → <see cref="MSession.Logout"/>; <c>addLog(...)</c> → <c>SvrProcess.AddLog</c>;
/// <c>get_TrxName()</c> → <c>SvrProcess.Get_TrxName</c>.</item>
/// <item><c>Query.setOnlyActiveRecords(true)/list()</c> → <see cref="Query.SetOnlyActiveRecords"/> and
/// <see cref="Query.List{T}"/>; <c>I_AD_Session</c> constants → the generated
/// <see cref="I_AD_Session"/> interface (<c>Table_Name</c>, <c>COLUMNNAME_Processed</c>).</item>
/// <item>The private Java field <c>counter</c> is declared at class scope only because the stream lambda captures it;
/// the port declares it in <see cref="DoIt"/>, which has the same lifetime.</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class CloseExpiredSessions : CloseExpiredSessionsAbstract
{
    /// <inheritdoc />
    protected override string? DoIt()
    {
        var counter = 0;
        var tolerance = DateTimeOffset.Now.ToUnixTimeMilliseconds() - GetTimeout();
        foreach (var session in GetActiveSessionList())
        {
            //	Java: filter(session -> session.getUpdated().getTime() < tolerance)
            var updated = new DateTimeOffset(session.Updated ?? throw new ArgumentNullException(nameof(session)))
                .ToUnixTimeMilliseconds();
            if (updated >= tolerance)
            {
                continue;
            }

            try
            {
                session.Logout();
                counter += 1;
            }
            catch (Exception e)
            {
                AddLog(e.Message);
            }
        }

        return "@Closed@: " + counter;
    }

    /// <summary>
    /// Get Temporary Tables List.
    /// </summary>
    /// <returns>The active (not processed) sessions.</returns>
    private List<MSession> GetActiveSessionList()
    {
        return new Query(GetCtx(), I_AD_Session.Table_Name, I_AD_Session.COLUMNNAME_Processed + " = 'N'", Get_TrxName())
            .SetOnlyActiveRecords(true)
            .List<MSession>();
    }
}
