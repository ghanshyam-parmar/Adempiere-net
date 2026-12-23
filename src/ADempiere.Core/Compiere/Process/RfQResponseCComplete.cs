using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Check if Response is Complete.
/// Port of <c>org.compiere.process.RfQResponseCComplete</c> (69 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/> and <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MRfQResponse(ctx, id, trxName)</c> keeps the ported constructor; <c>checkComplete()</c> →
/// <see cref="MRfQResponse.checkComplete"/> (the port keeps Java's lower-case name because the generated base row
/// already exposes a <c>CheckComplete</c> column property); <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.
/// The Java <c>doIt() - response</c> log line therefore uses <c>MRfQResponse.ToString()</c>.</item>
/// <item><c>java.util.logging.Level</c> is replaced by the ported <see cref="LogLevel"/> enum; the Java
/// <c>error.length() &gt; 0</c> test becomes <c>error.Length &gt; 0</c>; <c>Exception</c> is the framework
/// <see cref="Exception"/> (unchanged by Java's <c>throws Exception</c> declaration).</item>
/// </list>
/// <para>Omitted Java members: none (the class declares the response field, <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class RfQResponseCComplete : SvrProcess
{
    /// <summary>RfQ Response.</summary>
    private int p_C_RfQResponse_ID = 0;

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
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
        }
        p_C_RfQResponse_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var response = new MRfQResponse(GetCtx(), p_C_RfQResponse_ID, Get_TrxName());
        log.Info("doIt - " + response);
        //
        var error = response.checkComplete();
        if (error is not null && error.Length > 0)
            throw new Exception(error);
        //
        response.SaveEx();
        return "OK";
    }   //	doIt
}   //	RfQResponseCComplete
