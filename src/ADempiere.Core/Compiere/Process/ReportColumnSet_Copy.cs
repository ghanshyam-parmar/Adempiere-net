using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Column Set at the end of the Column Set.
/// Port of <c>org.compiere.process.ReportColumnSet_Copy</c> (86 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java empty “ignore null value”
/// branch is inverted to <c>if (para[i].GetParameter() is not null)</c> (CS0642 is an error under
/// <c>-warnaserror</c>). <c>((BigDecimal)para[i].getParameter()).intValue()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsInt"/>, which performs the same conversion.</item>
/// <item><c>log.info</c> → <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>throw new Exception(MESSAGE_SaveErrorRowNotFound)</c> → <see cref="AdempiereException"/> with the same
/// message (the port's exception base; the constant is inherited from <c>SvrProcess</c>).</item>
/// <item><c>new MReportColumnSet(ctx, id, trxName)</c> → the ported constructor; <c>getColumns()</c> →
/// <c>MReportColumnSet.GetColumns()</c> (an array, never <see langword="null"/>);
/// <c>MReportColumn.copy(...)</c> → <c>MReportColumn.Copy(...)</c>; <c>rc.saveEx()</c> → <c>PO.SaveEx()</c>.</item>
/// </list>
/// <para>Omitted Java members: the explicit public no-argument constructor (the port generates the same default one),
/// <c>serialVersionUID</c>, and the <c>throws Exception</c> declaration.</para>
/// </remarks>
public class ReportColumnSet_Copy : SvrProcess
{
    /// <summary>Source Line Set.</summary>
    private int m_PA_ReportColumnSet_ID = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	Java: if (para[i].getParameter() == null) ; else if ...
            if (para[i].GetParameter() is not null)
            {
                if ("PA_ReportColumnSet_ID".Equals(name, StringComparison.Ordinal))
                {
                    m_PA_ReportColumnSet_ID = para[i].GetParameterAsInt();
                }
                else
                {
                    log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
                }
            }
        }
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var to_ID = GetRecord_ID();
        log.Info("From PA_ReportColumnSet_ID=" + m_PA_ReportColumnSet_ID + ", To=" + to_ID);
        if (to_ID < 1)
        {
            throw new AdempiereException(MESSAGE_SaveErrorRowNotFound);
        }

        //
        var to = new MReportColumnSet(GetCtx(), to_ID, Get_TrxName());
        var rcSet = new MReportColumnSet(GetCtx(), m_PA_ReportColumnSet_ID, Get_TrxName());
        var rcs = rcSet.GetColumns();
        for (var i = 0; i < rcs.Length; i++)
        {
            var rc = MReportColumn.Copy(GetCtx(), to.AD_Client_ID, to.AD_Org_ID, to_ID, rcs[i], Get_TrxName());
            rc.SaveEx();
        }

        //	Oper 1/2 were set to Null !
        return "@Copied@=" + rcs.Length;
    }   //	doIt
}   //	ReportColumnSet_Copy
