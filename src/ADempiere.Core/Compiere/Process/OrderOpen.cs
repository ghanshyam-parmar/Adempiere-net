using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Re-Open Order Process (from Closed to Completed).
/// Port of <c>org.compiere.process.OrderOpen</c> (74 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; <c>getParameterName()</c> →
/// <see cref="ProcessInfoParameter.GetParameterName"/>; <c>getParameterAsInt()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/>. The loop's empty "ignore null value" branch is kept as an
/// empty block (never <c>if (...) ; else</c>, which is CS0642 under warnings-as-errors).</item>
/// <item><c>log.info(...)</c> → <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MOrder(ctx, id, trxName)</c> → the ported <see cref="MOrder"/> (Compiere.Model.Documents);
/// <c>order.reopenIt()</c> keeps Java's lower-case method name (<see cref="MOrder.reopenIt"/>);
/// <c>order.save()</c> → <see cref="PO.Save()"/>.</item>
/// <item><c>AdempiereSystemError</c> is ported (<see cref="AdempiereSystemError"/>); Java's
/// <c>throws AdempiereSystemError</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only the parameter field, <c>prepare()</c> and
/// <c>doIt()</c>).</para>
/// </remarks>
public class OrderOpen : SvrProcess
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
            else if (string.Equals(name, "C_Order_ID", StringComparison.Ordinal))
            {
                p_C_Order_ID = para[i].GetParameterAsInt();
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
        log.Info("doIt - Open C_Order_ID=" + p_C_Order_ID);
        if (p_C_Order_ID == 0)
            return "";
        //
        var order = new MOrder(GetCtx(), p_C_Order_ID, Get_TrxName());
        var msg = order.reopenIt();
        if (msg.Length != 0)
        {
            throw new AdempiereSystemError(msg);
        }

        return order.Save() ? "@OK@" : "@Error@";
    } //	doIt
} //	OrderOpen
