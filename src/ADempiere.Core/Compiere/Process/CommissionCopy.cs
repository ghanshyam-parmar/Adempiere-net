using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Commission.
/// Port of <c>org.compiere.process.CommissionCopy</c> (77 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java empty “ignore null value”
/// branch <c>if (para[i].getParameter() == null) ;</c> is inverted to
/// <c>if (para[i].GetParameter() is not null)</c> (CS0642 is an error under <c>-warnaserror</c>).</item>
/// <item><c>para[i].getParameterName()</c> → <see cref="ProcessInfoParameter.GetParameterName"/>;
/// <c>getParameterAsInt()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; Java's textual
/// <c>String.equals</c> → <see cref="StringComparison.Ordinal"/>.</item>
/// <item><c>log.info</c> → <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MCommission(ctx, id, trxName)</c> → the ported
/// <c>MCommission(IDictionary&lt;string, object?&gt;, int, string?)</c> constructor;
/// <c>copyLinesFrom(from)</c> → <c>MCommission.CopyLinesFrom(MCommission?)</c>;
/// <c>get_ID()</c> → <c>PO.GetID()</c>.</item>
/// <item><c>AdempiereUserError</c> is ported (<c>Compiere.Util.AdempiereUserError</c>, a subclass of
/// <c>AdempiereException</c>), so the same messages are thrown with the same type.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c>; the <c>throws Exception</c> declaration.</para>
/// </remarks>
public class CommissionCopy : SvrProcess
{
    /// <summary>From Commission.</summary>
    private int p_C_Commission_ID = 0;

    /// <summary>To Commission.</summary>
    private int p_C_CommissionTo_ID = 0;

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
                if ("C_Commission_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_C_Commission_ID = para[i].GetParameterAsInt();
                }
                else
                {
                    log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
                }
            }
        }

        p_C_CommissionTo_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Process - copy.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - C_Commission_ID=" + p_C_Commission_ID + " - copy to " + p_C_CommissionTo_ID);
        var comFrom = new MCommission(GetCtx(), p_C_Commission_ID, Get_TrxName());
        if (comFrom.GetID() == 0)
        {
            throw new AdempiereUserError("No From Commission");
        }

        var comTo = new MCommission(GetCtx(), p_C_CommissionTo_ID, Get_TrxName());
        if (comTo.GetID() == 0)
        {
            throw new AdempiereUserError("No To Commission");
        }

        //
        var no = comTo.CopyLinesFrom(comFrom);
        return "@Copied@: " + no;
    }   //	doIt
}   //	CommissionCopy
