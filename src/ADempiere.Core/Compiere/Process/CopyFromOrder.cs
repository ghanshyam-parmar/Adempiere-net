using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Order Lines.
/// Port of <c>org.compiere.process.CopyFromOrder</c> (74 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>((BigDecimal)parameter).intValue()</c> cast → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>;
/// <c>log.log(Level.SEVERE, …)</c> → <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MOrder(ctx, id, trxName)</c> → the ported <see cref="MOrder"/>;
/// <c>to.copyLinesFrom(from, false, false)</c> keeps Java's lower-case method name
/// (<see cref="MOrder.copyLinesFrom(MOrder?, bool, bool)"/>).</item>
/// <item><c>IllegalArgumentException</c> is mapped to <see cref="AdempiereException"/> by project convention, with the
/// same messages.</item>
/// </list>
/// <para>Omitted Java members: none (the class only declares the source-order field, <c>prepare()</c> and
/// <c>doIt()</c>); <c>serialVersionUID</c> has no C# counterpart.</para>
/// </remarks>
public class CopyFromOrder : SvrProcess
{
    /// <summary>The Order.</summary>
    private int p_C_Order_ID = 0;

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
            else if ("C_Order_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_Order_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        var To_C_Order_ID = GetRecord_ID();
        log.Info("From C_Order_ID=" + p_C_Order_ID + " to " + To_C_Order_ID);
        if (To_C_Order_ID == 0)
        {
            throw new AdempiereException("Target C_Order_ID == 0");
        }

        if (p_C_Order_ID == 0)
        {
            throw new AdempiereException("Source C_Order_ID == 0");
        }

        var from = new MOrder(GetCtx(), p_C_Order_ID, Get_TrxName());
        var to = new MOrder(GetCtx(), To_C_Order_ID, Get_TrxName());
        //
        var no = to.copyLinesFrom(from, false, false); //	no Attributes
        //
        return "@Copied@=" + no;
    } //	doIt
} //	CopyFromOrder
