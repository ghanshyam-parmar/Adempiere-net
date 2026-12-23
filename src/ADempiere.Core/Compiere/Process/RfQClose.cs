using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Close RfQ and Responses.
/// Port of <c>org.compiere.process.RfQClose</c> (84 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> -&gt; <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>for (i ...) { if (para[i].getParameter() == null) ; else ... }</c> loop keeps its shape, and the Java empty
/// statement for a null parameter becomes an empty block with an explanatory comment (CS0642 forbids
/// <c>if (...) ;</c>). <c>log.log(Level.SEVERE, msg)</c> -&gt; <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>; <c>log.info(msg)</c> -&gt; <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>new MRfQ(ctx, id, trxName)</c>, <c>get_ID()</c> and <c>saveEx()</c> -&gt; the ported
/// <see cref="MRfQ"/> constructor, <see cref="PO.GetID"/> and <see cref="PO.SaveEx()"/>;
/// <c>getResponses(false, false)</c> -&gt; <see cref="MRfQ.GetResponses(bool, bool)"/>.</item>
/// <item><c>setProcessed(true)</c> (generated boolean over the Y/N <c>Processed</c> column) -&gt;
/// <c>Processed = "Y"</c> on <see cref="MRfQ"/> and <see cref="MRfQResponse"/> (Y/N string flags).</item>
/// <item>Java's <c>IllegalArgumentException</c> -&gt; the .NET <see cref="ArgumentException"/> with the same message
/// (house convention, see <c>DocTypeCounterValidate</c>). The Java <c>throws Exception</c> declaration has no C#
/// counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the unused
/// <c>org.compiere.model.MRfQResponse</c> type import is not needed because the response array is consumed through
/// <c>var</c>.</para>
/// </remarks>
public class RfQClose : SvrProcess
{
    /// <summary>RfQ.</summary>
    private int p_C_RfQ_ID;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Java: empty statement (a null parameter value is ignored).
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        p_C_RfQ_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message with the number of processed responses.</returns>
    protected override string? DoIt()
    {
        var rfq = new MRfQ(GetCtx(), p_C_RfQ_ID, Get_TrxName());
        if (rfq.GetID() == 0)
        {
            throw new ArgumentException("No RfQ found");
        }

        log.Info("doIt - " + rfq);
        //
        rfq.Processed = "Y";	//	setProcessed(true)
        rfq.SaveEx();
        //
        var counter = 0;
        var responses = rfq.GetResponses(false, false);
        for (var i = 0; i < responses.Length; i++)
        {
            responses[i].Processed = "Y";	//	setProcessed(true)
            responses[i].SaveEx();
            counter++;
        }

        //
        return "# " + counter;
    }	//	doIt
}	//	RfQClose
