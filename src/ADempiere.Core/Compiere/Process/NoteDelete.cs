using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Delete Notes (Notice).
/// Port of <c>org.compiere.process.NoteDelete</c> (79 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>get_TrxName()</c>/<c>getAD_Client_ID()</c> -&gt; <see cref="SvrProcess.Get_TrxName"/> /
/// <see cref="SvrProcess.GetAD_Client_ID"/>.</item>
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> -&gt;
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/> (the house conversion for id/count parameters);
/// <c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> -&gt;
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> -&gt; <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?)"/>
/// with an explicit <c>parameters: null</c>.</item>
/// <item>Java's <c>if (parameter == null) ; else if (...)</c> chain becomes a <c>continue</c> for the null parameter,
/// which is the same control flow and avoids the empty statement (CS0642 is an error here).</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only the two parameter fields, <c>prepare()</c> and
/// <c>doIt()</c>).</para>
/// </remarks>
public class NoteDelete : SvrProcess
{
    /// <summary>User.</summary>
    private int p_AD_User_ID = -1;

    /// <summary>Keep Log Days.</summary>
    private int p_KeepLogDays;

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
                continue;
            }

            if (name == "AD_User_ID")
            {
                p_AD_User_ID = para[i].GetParameterAsInt();
            }
            else if (name == "KeepLogDays")
            {
                p_KeepLogDays = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - AD_User_ID=" + p_AD_User_ID);

        var sql = "DELETE FROM AD_Note WHERE AD_Client_ID=" + GetAD_Client_ID();
        if (p_AD_User_ID > 0)
        {
            sql += " AND AD_User_ID=" + p_AD_User_ID;
        }

        if (p_KeepLogDays > 0)
        {
            sql += " AND (Created+" + p_KeepLogDays + ") < SysDate";
        }
        //
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        return "@Deleted@ = " + no;
    }	//	doIt
}	//	NoteDelete
