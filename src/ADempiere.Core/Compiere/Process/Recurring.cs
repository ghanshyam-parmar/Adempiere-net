using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Recurring Process.
/// Port of <c>org.compiere.process.Recurring</c> (59 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java loop's empty
/// “ignore null value” branch is kept as an empty block; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MRecurring(ctx, id, trxName)</c> → the newly ported <see cref="MRecurring"/> (this round also ported
/// <c>org.compiere.model.MRecurring</c>); <c>rec.toString()</c> → <see cref="object.ToString"/> and
/// <c>rec.executeRun()</c> → <see cref="MRecurring.ExecuteRun"/>.</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: none (the class only declares <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class Recurring : SvrProcess
{
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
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
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        var rec = new MRecurring(GetCtx(), GetRecord_ID(), Get_TrxName());
        log.Info(rec.ToString());
        return rec.ExecuteRun();
    } //	doIt
} //	Recurring
