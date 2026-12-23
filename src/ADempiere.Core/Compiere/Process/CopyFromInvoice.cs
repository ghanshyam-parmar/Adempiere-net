using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Invoice Lines.
/// Port of <c>org.compiere.process.CopyFromInvoice</c> (73 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>((BigDecimal)parameter).intValue()</c> cast → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>
/// (the same conversion the house rules use for id parameters); <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MInvoice(ctx, id, trxName)</c> → the ported <see cref="MInvoice"/>;
/// <c>to.copyLinesFrom(from, false, false)</c> keeps Java's lower-case method name
/// (<see cref="MInvoice.copyLinesFrom(MInvoice?, bool, bool)"/>).</item>
/// <item><c>IllegalArgumentException</c> is mapped to <see cref="AdempiereException"/> by project convention, with the
/// same messages.</item>
/// </list>
/// <para>Omitted Java members: none (the class only declares the source-invoice field, <c>prepare()</c> and
/// <c>doIt()</c>); <c>serialVersionUID</c> has no C# counterpart.</para>
/// </remarks>
public class CopyFromInvoice : SvrProcess
{
    /// <summary>Source invoice.</summary>
    private int m_C_Invoice_ID = 0;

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
            else if ("C_Invoice_ID".Equals(name, StringComparison.Ordinal))
            {
                m_C_Invoice_ID = para[i].GetParameterAsInt();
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
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var To_C_Invoice_ID = GetRecord_ID();
        log.Info("From C_Invoice_ID=" + m_C_Invoice_ID + " to " + To_C_Invoice_ID);
        if (To_C_Invoice_ID == 0)
        {
            throw new AdempiereException("Target C_Invoice_ID == 0");
        }

        if (m_C_Invoice_ID == 0)
        {
            throw new AdempiereException("Source C_Invoice_ID == 0");
        }

        var from = new MInvoice(GetCtx(), m_C_Invoice_ID, Get_TrxName());
        var to = new MInvoice(GetCtx(), To_C_Invoice_ID, Get_TrxName());
        //
        var no = to.copyLinesFrom(from, false, false);
        //
        return "@Copied@=" + no;
    } //	doIt
} //	CopyFromInvoice
