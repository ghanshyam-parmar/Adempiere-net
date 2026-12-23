using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Open/Close Period Control.
/// Port of <c>org.compiere.process.PeriodControlStatus</c> (94 Java lines).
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
/// <see cref="LogLevel.Severe"/>; <c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>new MPeriodControl(ctx, id, trxName)</c>, <c>get_ID()</c>, <c>getPeriodStatus()</c>,
/// <c>setPeriodStatus(...)</c>, <c>getPeriodAction()</c>, <c>setPeriodAction(...)</c>, <c>save()</c> and
/// <c>getC_Period_ID()</c> -&gt; the ported <see cref="MPeriodControl"/> constructor, <see cref="PO.GetID"/>,
/// <see cref="MPeriodControl.PeriodStatus"/> (generated read-only property), <see cref="PO.Set_ValueOfColumn"/>
/// (the generated row has no <c>PeriodStatus</c> setter), <see cref="MPeriodControl.PeriodAction"/>,
/// <see cref="PO.Save()"/> and <see cref="MPeriodControl.C_Period_ID"/>.</item>
/// <item>Java reads the action/status constants from <c>X_C_PeriodControl</c> through the model. The ported
/// <see cref="MPeriodControl"/> declares only <c>PERIODACTION_NoAction</c> (<c>"-"</c>), <c>PERIODSTATUS_NeverOpened</c>
/// and <c>PERIODSTATUS_Open</c>, so the full value set used here is restated below with the exact values from
/// <c>org.adempiere.core.domains.models.X_C_PeriodControl</c> (Java: <c>PERIODACTION_NoAction = "N"</c>,
/// <c>OpenPeriod = "O"</c>, <c>ClosePeriod = "C"</c>, <c>PermanentlyClosePeriod = "P"</c>;
/// <c>PERIODSTATUS_Open = "O"</c>, <c>Closed = "C"</c>, <c>PermanentlyClosed = "P"</c>). Note that the ported
/// <see cref="MPeriodControl.PERIODACTION_NoAction"/> value differs from the Java generated value and is therefore not
/// used; this is an upstream gap that the lead may want to fix in <c>MPeriodControl</c>.</item>
/// <item><c>AdempiereUserError</c> -&gt; <see cref="AdempiereUserError"/>. <c>CacheMgt.get().reset("C_PeriodControl", 0)</c>
/// and <c>reset("C_Period", id)</c> -&gt; <see cref="CacheMgt.Reset"/>: the ported <see cref="CacheMgt"/> has no
/// table-scoped reset overload (only reset-all / clear), so a single reset-all is performed; it is broader than Java's
/// table-scoped invalidation but semantically safe. The Java <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the unused
/// <c>org.compiere.util.CacheMgt</c> import is the <see cref="CacheMgt"/> type already covered by the namespace
/// import.</para>
/// </remarks>
public class PeriodControlStatus : SvrProcess
{
    /// <summary>Period Action: No Action (Java <c>X_C_PeriodControl.PERIODACTION_NoAction</c>).</summary>
    private const string PERIODACTION_NoAction = "N";

    /// <summary>Period Action: Open Period.</summary>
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

    /// <summary>Period Control.</summary>
    private int p_C_PeriodControl_ID;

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
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_C_PeriodControl_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_PeriodControl_ID=" + p_C_PeriodControl_ID);
        var pc = new MPeriodControl(GetCtx(), p_C_PeriodControl_ID, Get_TrxName());
        if (pc.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@  @C_PeriodControl_ID@=" + p_C_PeriodControl_ID);
        }

        //	Permanently closed
        if (PERIODACTION_PermanentlyClosePeriod == pc.PeriodStatus)
        {
            throw new AdempiereUserError("@PeriodStatus@ = " + pc.PeriodStatus);
        }

        //	No Action
        if (PERIODACTION_NoAction == pc.PeriodAction)
        {
            return "@OK@";
        }

        //	Open
        if (PERIODACTION_OpenPeriod == pc.PeriodAction)
        {
            pc.Set_ValueOfColumn(MPeriodControl.COLUMNNAME_PeriodStatus, PERIODSTATUS_Open);
        }

        //	Close
        if (PERIODACTION_ClosePeriod == pc.PeriodAction)
        {
            pc.Set_ValueOfColumn(MPeriodControl.COLUMNNAME_PeriodStatus, PERIODSTATUS_Closed);
        }

        //	Close Permanently
        if (PERIODACTION_PermanentlyClosePeriod == pc.PeriodAction)
        {
            pc.Set_ValueOfColumn(MPeriodControl.COLUMNNAME_PeriodStatus, PERIODSTATUS_PermanentlyClosed);
        }

        pc.PeriodAction = PERIODACTION_NoAction;
        //
        var ok = pc.Save();

        //	Reset Cache
        CacheMgt.Get().Reset();

        if (!ok)
        {
            return "@Error@";
        }

        return "@OK@";
    }	//	doIt
}	//	PeriodControlStatus
