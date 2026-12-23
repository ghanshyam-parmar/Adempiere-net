using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Online Payment Process.
/// Port of <c>org.compiere.process.PaymentOnline</c> (68 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/> and <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MPayment(ctx, id, trxName)</c> keeps the ported constructor; <c>processOnline()</c> →
/// <see cref="MPayment.ProcessOnline"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>getErrorMessage()</c> →
/// <see cref="MPayment.GetErrorMessage"/>.</item>
/// <item><c>java.util.logging.Level</c> is replaced by the ported <see cref="LogLevel"/> enum; <c>Exception</c> is the
/// framework <see cref="Exception"/> (unchanged by Java's <c>throws Exception</c> declaration).</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class PaymentOnline : SvrProcess
{
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (int i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() != null)
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
        }
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("Record_ID=" + GetRecord_ID());
        //	get Payment
        var pp = new MPayment(GetCtx(), GetRecord_ID(), Get_TrxName());

        //  Process it
        var ok = pp.ProcessOnline();
        pp.SaveEx();
        if (!ok)
            throw new Exception(pp.GetErrorMessage());
        return "OK";
    }   //	doIt
}   //	PaymentOnline
