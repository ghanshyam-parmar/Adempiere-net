using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Delete Temporary Tables, used for the (Delete Temporary Tables) process.
/// Port of <c>org.spin.process.DeleteTemporaryTables</c> (81 Java lines) plus its generated parent
/// <c>org.spin.process.DeleteTemporaryTablesAbstract</c> (67 Java lines, ported in
/// <see cref="DeleteTemporaryTablesAbstract"/>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.</para>
/// <para>Line-for-line port. Language mappings: the <c>AtomicInteger</c> field → a plain <see cref="int"/> field (the
/// Java stream pipeline runs sequentially, so the counter has the same lifetime); <c>List</c> →
/// <see cref="List{T}"/>; <c>get_TrxName()</c> → <see cref="SvrProcess.Get_TrxName"/>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Trx.run(new TrxRunnable(){...})</c> → the ported <see cref="Trx.Run(Action{string})"/> overload; the
/// callback keeps Java's <c>get_TrxName()</c> as the transaction name, exactly as the Java anonymous class does.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> → <see cref="DB.ExecuteUpdate(string?, IReadOnlyList{object?}?, string?, int)"/>
/// with a <see langword="null"/> parameter list (the Java call passes no bind variables).</item>
/// <item><c>log.info(...)</c> → <see cref="CLogger.Info"/>; <c>addLog(...)</c> → <see cref="SvrProcess.AddLog(string?)"/>.</item>
/// <item><c>table.getTableName()</c> → <see cref="MTable.GetTableName"/>; <c>I_AD_Table</c> constants → the generated
/// <see cref="I_AD_Table"/> interface (<c>Table_Name</c>, <c>COLUMNNAME_TableName</c>).</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class DeleteTemporaryTables : DeleteTemporaryTablesAbstract
{
    /// <summary>Counter for tables.</summary>
    private int counter;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        foreach (var table in GetTemporaryTablesList())
        {
            ProcessTable(table.GetTableName());
        }

        return "@Processed@: " + counter;
    }

    /// <summary>
    /// Process table to delete record.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    private void ProcessTable(string? tableName)
    {
        try
        {
            Trx.Run(trxName =>
            {
                log.Info("doIt - TableName=" + tableName);
                var sql = "DELETE FROM " + tableName;
                if (GetKeepLogDays() > 0)
                {
                    sql += " WHERE (Created+" + GetKeepLogDays() + ") < SysDate";
                }

                //
                var no = DB.ExecuteUpdate(sql, null, Get_TrxName());
                if (no > 0)
                {
                    AddLog("@AD_Table_ID@: " + tableName + " @Deleted@ = " + no);
                }

                counter++;
            });
        }
        catch (Exception e)
        {
            AddLog(e.Message);
        }
    }

    /// <summary>
    /// Get Temporary Tables List.
    /// </summary>
    /// <returns>The active, non-view tables whose name starts with <c>T_</c>.</returns>
    private List<MTable> GetTemporaryTablesList()
    {
        return new Query(GetCtx(), I_AD_Table.Table_Name,
                I_AD_Table.COLUMNNAME_TableName + " LIKE 'T_%' AND IsView = 'N'", Get_TrxName())
            .SetOnlyActiveRecords(true)
            .List<MTable>();
    }
}
