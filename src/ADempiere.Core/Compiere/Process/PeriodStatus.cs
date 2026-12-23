using System.Text;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Open/Close all Period (Control).
/// Port of <c>org.compiere.process.PeriodStatus</c> (99 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c>/<c>getAD_User_ID()</c> -&gt;
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/> /
/// <see cref="SvrProcess.GetAD_User_ID"/>.</item>
/// <item><c>getParameter()</c> -&gt; <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>for (i ...) { if (para[i].getParameter() == null) ; else if ... }</c> loop keeps its shape, and the Java empty
/// statement for a null parameter becomes an empty block with an explanatory comment (CS0642 forbids
/// <c>if (...) ;</c>). <c>name.equals(...)</c> -&gt; ordinal <c>==</c>; the Java cast
/// <c>(String) para[i].getParameter()</c> -&gt; <c>(string?) para[i].GetParameter()</c>.</item>
/// <item><c>log.log(Level.SEVERE, msg)</c> -&gt; <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>; <c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>new MPeriod(ctx, id, trxName)</c>, <c>get_ID()</c>, <c>getC_Period_ID()</c> -&gt; the ported
/// <see cref="MPeriod"/> constructor, <see cref="PO.GetID"/> and <see cref="MPeriod.C_Period_ID"/>.</item>
/// <item>Java reads the action/status constants from <c>X_C_PeriodControl</c> through the model. The ported
/// <see cref="MPeriodControl"/> declares only a subset of them, so the values used here are restated below with the
/// exact values from <c>org.adempiere.core.domains.models.X_C_PeriodControl</c> (<c>PERIODACTION_OpenPeriod = "O"</c>,
/// <c>ClosePeriod = "C"</c>, <c>PermanentlyClosePeriod = "P"</c>; <c>PERIODSTATUS_Open = "O"</c>,
/// <c>Closed = "C"</c>, <c>PermanentlyClosed = "P"</c>).</item>
/// <item><c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>. <c>DB.executeUpdate(sql, get_TrxName())</c> -&gt;
/// <see cref="DB.ExecuteUpdate"/> with the explicit <c>parameters: null, trxName:</c> arguments.</item>
/// <item><c>CacheMgt.get().reset("C_PeriodControl", 0)</c> and <c>reset("C_Period", id)</c> -&gt;
/// <see cref="CacheMgt.Reset"/>: the ported <see cref="CacheMgt"/> has no table-scoped reset overload (only
/// reset-all / clear), so a single reset-all is performed; it is broader than Java's table-scoped invalidation but
/// semantically safe.</item>
/// <item><c>AdempiereUserError</c> -&gt; <see cref="AdempiereUserError"/>. The Java <c>throws Exception</c> declaration
/// has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the unused
/// <c>org.compiere.util.DB</c>/<c>org.compiere.util.CacheMgt</c> imports are the already-imported ported types.</para>
/// </remarks>
public class PeriodStatus : SvrProcess
{
    /// <summary>Period Action: Open Period (Java <c>X_C_PeriodControl.PERIODACTION_OpenPeriod</c>).</summary>
    private const string PERIODACTION_OpenPeriod = "O";

    /// <summary>Period Action: Close Period.</summary>
    private const string PERIODACTION_ClosePeriod = "C";

    /// <summary>Period Action: Permanently Close Period.</summary>
    private const string PERIODACTION_PermanentlyClosePeriod = "P";

    /// <summary>Period Status: Open.</summary>
    private const string PERIODSTATUS_Open = "O";

    /// <summary>Period Status: Closed.</summary>
    private const string PERIODSTATUS_Closed = "C";

    /// <summary>Period Status: Permanently Closed.</summary>
    private const string PERIODSTATUS_PermanentlyClosed = "P";

    /// <summary>Period.</summary>
    private int p_C_Period_ID;

    /// <summary>Action.</summary>
    private string? p_PeriodAction = null;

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
            else if (name == "PeriodAction")
            {
                p_PeriodAction = (string?)para[i].GetParameter();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_C_Period_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_Period_ID=" + p_C_Period_ID + ", PeriodAction=" + p_PeriodAction);
        var period = new MPeriod(GetCtx(), p_C_Period_ID, Get_TrxName());
        if (period.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@  @C_Period_ID@=" + p_C_Period_ID);
        }

        var sql = new StringBuilder("UPDATE C_PeriodControl ");
        sql.Append("SET PeriodStatus='");
        //	Open
        if (PERIODACTION_OpenPeriod == p_PeriodAction)
        {
            sql.Append(PERIODSTATUS_Open);
        }
        //	Close
        else if (PERIODACTION_ClosePeriod == p_PeriodAction)
        {
            sql.Append(PERIODSTATUS_Closed);
        }
        //	Close Permanently
        else if (PERIODACTION_PermanentlyClosePeriod == p_PeriodAction)
        {
            sql.Append(PERIODSTATUS_PermanentlyClosed);
        }
        else
        {
            return "-";
        }

        //
        sql.Append("', PeriodAction='N', Updated=SysDate,UpdatedBy=").Append(GetAD_User_ID());
        //	WHERE
        sql.Append(" WHERE C_Period_ID=").Append(period.C_Period_ID)
            .Append(" AND PeriodStatus<>'P'")
            .Append(" AND PeriodStatus<>'").Append(p_PeriodAction).Append("'");

        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());

        CacheMgt.Get().Reset();
        return "@Updated@ #" + no;
    }	//	doIt
}	//	PeriodStatus
