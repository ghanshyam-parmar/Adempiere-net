using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Delete Data in Import Table.
/// Port of <c>org.compiere.process.ImportDelete</c> (77 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>getCtx()</c>/<c>get_TrxName()</c>/<c>getAD_Client_ID()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.Get_TrxName"/> / <see cref="SvrProcess.GetAD_Client_ID"/>.</item>
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> -&gt;
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/> (the house conversion for id parameters);
/// <c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> -&gt;
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MTable(...)</c> -&gt; the ported <see cref="MTable"/>; <c>getTableName()</c> -&gt;
/// <see cref="MTable.GetTableName"/>, which is nullable in the port, so the Java dereference becomes the null-forgiving
/// <c>!</c> exactly where Java would throw a <c>NullPointerException</c>.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> -&gt; <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?)"/>
/// with an explicit <c>parameters: null</c>; <c>Msg.translate(getCtx(), ...)</c> -&gt;
/// <see cref="Msg.Translate(IDictionary{string,object?}, string?)"/>.</item>
/// <item><c>IllegalArgumentException</c> -&gt; <see cref="ArgumentException"/>, with the same messages. Java's
/// <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class ImportDelete : SvrProcess
{
    /// <summary>Table be deleted.</summary>
    private int p_AD_Table_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (name == "AD_Table_ID")
            {
                p_AD_Table_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Clear message.</returns>
    protected override string? DoIt()
    {
        log.Info("AD_Table_ID=" + p_AD_Table_ID);
        //	get Table Info
        var table = new MTable(GetCtx(), p_AD_Table_ID, Get_TrxName());
        if (table.GetID() == 0)
        {
            throw new ArgumentException("No AD_Table_ID=" + p_AD_Table_ID);
        }

        var tableName = table.GetTableName();
        if (!tableName!.StartsWith("I", StringComparison.Ordinal))
        {
            throw new ArgumentException("Not an import table = " + tableName);
        }

        //	Delete
        var sql = "DELETE FROM " + tableName + " WHERE AD_Client_ID=" + GetAD_Client_ID();
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        var msg = Msg.Translate(GetCtx(), tableName + "_ID") + " #" + no;
        return msg;
    }	//	doIt
}	//	ImportDelete
