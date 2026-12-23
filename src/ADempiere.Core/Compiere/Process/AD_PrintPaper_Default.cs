using System.Text;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Set Current Format as Default.
/// Port of <c>org.compiere.process.AD_PrintPaper_Default</c> (93 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>getParameter()</c> -&gt; <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>for (i ...) { if (para[i].getParameter() == null) ; else if ... }</c> loop keeps its shape, and the Java empty
/// statement for a null parameter becomes an empty block with an explanatory comment (CS0642 forbids
/// <c>if (...) ;</c>). <c>para[i].getParameterName()</c>/<c>getParameter()</c>/<c>getParameterAsInt()</c> -&gt;
/// <see cref="ProcessInfoParameter.GetParameterName"/> / <see cref="ProcessInfoParameter.GetParameter"/> /
/// <see cref="ProcessInfoParameter.GetParameterAsInt"/>; Java's <c>name.equals(...)</c> -&gt; ordinal
/// <c>==</c>.</item>
/// <item><c>log.log(Level.SEVERE, msg)</c> -&gt; <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>; <c>log.log(Level.SEVERE, msg, e)</c> -&gt;
/// <see cref="CLogger.Log(LogLevel, string, Exception)"/>; <c>log.info(...)</c>/<c>log.fine(...)</c> -&gt;
/// <see cref="CLogger.Info(string)"/> / <see cref="CLogger.Fine(string)"/>.</item>
/// <item><c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>getRecord_ID()</c> -&gt;
/// <see cref="SvrProcess.GetRecord_ID"/>.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> -&gt; <see cref="DB.ExecuteUpdate"/> with the explicit
/// <c>parameters: null, trxName:</c> arguments; <c>DB.commit(true, null)</c> -&gt; <see cref="DB.Commit"/>. Java catches
/// the checked <c>Exception</c>; C# catches <see cref="Exception"/> because there are no checked exceptions.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the unused
/// <c>org.compiere.util.DB</c> import is the <see cref="DB"/> type already covered by the namespace import.</para>
/// </remarks>
public class AD_PrintPaper_Default : SvrProcess
{
    /// <summary>The Client.</summary>
    private int p_AD_Client_ID = -1;

    /// <summary>The Record.</summary>
    private int p_Record_ID;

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
                //	Java: empty statement (a null parameter value is ignored).
            }
            else if (name == "AD_Client_ID")
            {
                p_AD_Client_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_Record_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var sql = new StringBuilder("");
        var cnt = 0;

        log.Info("Set Print Format");

        try
        {
            sql.Append("UPDATE AD_PrintFormat pf "
                       + "SET AD_PrintPaper_ID = " + p_Record_ID + " "
                       + "WHERE EXISTS (SELECT * FROM AD_PrintPaper pp "
                       + "WHERE pf.AD_PrintPaper_ID=pp.AD_PrintPaper_ID "
                       + "AND IsLandscape = (SELECT IsLandscape FROM AD_PrintPaper "
                       + "WHERE AD_PrintPaper_ID=" + p_Record_ID + "))");
            if (p_AD_Client_ID != -1)
            {
                sql.Append(" AND AD_Client_ID = " + p_AD_Client_ID);
            }

            cnt = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Info("Updated " + cnt + " columns");
            log.Fine("Committing ...");
            DB.Commit(true, null);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "set print format", e);
        }

        return "@Copied@=" + cnt;
    }	//	doIt
}	//	AD_PrintPaper_Default
