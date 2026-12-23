using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy GL Batch Journal/Lines.
/// Port of <c>org.compiere.process.CopyFromJournal</c> (74 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; <c>getParameterName()</c> →
/// <see cref="ProcessInfoParameter.GetParameterName"/>; the loop's empty "ignore null value" branch is kept as an empty
/// block.</item>
/// <item>The Java <c>((BigDecimal)para[i].getParameter()).intValue()</c> cast for <c>GL_JournalBatch_ID</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsInt"/> (the same conversion the sibling <c>CopyFromInvoice</c> port
/// documents).</item>
/// <item><c>log.info(...)</c> → <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MJournalBatch(ctx, id, trxName)</c> → the ported <see cref="MJournalBatch"/>;
/// <c>to.copyDetailsFrom(from)</c> → <see cref="MJournalBatch.CopyDetailsFrom"/>.</item>
/// <item>Java throws <c>IllegalArgumentException</c> for the zero id cases; by project convention that maps to
/// <see cref="AdempiereException"/> with the same messages. Java's <c>throws Exception</c> declaration has no C#
/// counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only the source batch field, <c>prepare()</c> and
/// <c>doIt()</c>).</para>
/// </remarks>
public class CopyFromJournal : SvrProcess
{
    /// <summary>Source GL Journal Batch.</summary>
    private int m_GL_JournalBatch_ID = 0;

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
            else if (string.Equals(name, "GL_JournalBatch_ID", StringComparison.Ordinal))
            {
                m_GL_JournalBatch_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        var To_GL_JournalBatch_ID = GetRecord_ID();
        log.Info("doIt - From GL_JournalBatch_ID=" + m_GL_JournalBatch_ID + " to " + To_GL_JournalBatch_ID);
        if (To_GL_JournalBatch_ID == 0)
            throw new AdempiereException("Target GL_JournalBatch_ID == 0");
        if (m_GL_JournalBatch_ID == 0)
            throw new AdempiereException("Source GL_JournalBatch_ID == 0");
        var from = new MJournalBatch(GetCtx(), m_GL_JournalBatch_ID, Get_TrxName());
        var to = new MJournalBatch(GetCtx(), To_GL_JournalBatch_ID, Get_TrxName());
        //
        var no = to.CopyDetailsFrom(from);
        //
        return "@Copied@=" + no;
    } //	doIt
}
