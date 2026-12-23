using System.Text;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Document Translation Sync.
/// Port of <c>org.compiere.process.TranslationDocSync</c> (133 Java lines); the Java package
/// <c>org.compiere.process</c> maps to C# namespace <see cref="Compiere.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>, the folder workers stage classes in before
/// integration; it is relocated to the folder that matches this namespace when the staged classes are integrated, and
/// the staging folder is excluded from compilation until then.</para>
/// <para><b>Line-for-line mapping</b>: the same <c>prepare()</c>/<c>doIt()</c> pair, the same table query over
/// <c>AD_Table</c> for the non-<c>AD%</c> <c>_Trl</c> tables, the same per-table update statement built from the
/// String/Text columns, and the same <c>@AD_Client_ID@: @IsMultiLingualDocument@</c> user error. The Java
/// <c>StringBuffer</c> becomes <see cref="StringBuilder"/>.</para>
/// <para><b>Substitutions and gaps</b>:</para>
/// <list type="bullet">
/// <item><c>MClient.isMultiLingualDocument()</c> is a generated flag in Java; the ported <see cref="MClient"/> exposes
/// the generated <see cref="MClient.IsMultiLingualDocument"/> property, compared with <c>"Y"</c> exactly like the
/// Java boolean getter (port convention, as in <c>InvoiceGenerateFromShipment</c>).</item>
/// <item><c>AdempiereUserError</c> is ported in <see cref="Compiere.Util"/>; the port throws it with the same
/// translated message.</item>
/// <item><c>DB.prepareStatement(sql, trx)</c> → <see cref="DB.PrepareStatement(string, string?)"/> and
/// <c>pstmt.executeQuery()</c>/<c>rs.next()</c> → <see cref="SqlStatement.ExecuteReader"/> /
/// <see cref="System.Data.Common.DbDataReader.Read"/>; the Java <c>finally { DB.close(rs, pstmt); }</c> is the
/// <c>using</c> declaration pair in the port. <c>new MTable(ctx, rs, null)</c> keeps the reader constructor.</item>
/// <item><c>table.getColumns(false)</c> → <see cref="MTable.GetColumns(bool)"/>; <c>column.getAD_Reference_ID()</c> →
/// <see cref="Adempiere.Core.Domains.Models.X_AD_column.GetAD_Reference_ID()"/>; Java's <c>DisplayType.String</c> constant is
/// named <see cref="DisplayType.StringType"/> in the port (the C# name cannot be <c>String</c>).</item>
/// <item><c>client.getAD_Client_ID()</c> → <see cref="PO.GetAD_Client_ID()"/>;
/// <c>DB.executeUpdate(sql, trx)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with null parameters; <c>addLog(0, null, new BigDecimal(no), baseTable)</c> →
/// <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/> (the <see cref="int"/> converts to
/// <see cref="decimal"/>?, the same value Java boxes).</item>
/// <item>Java catches and logs the SQL exception inside <c>doIt</c> and still returns "OK"; the port keeps that
/// behaviour (checked exceptions do not exist in C#, so the block catches <see cref="Exception"/>).</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// </remarks>
public class TranslationDocSync : SvrProcess
{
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
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var client = MClient.Get(GetCtx());
        if (client.IsMultiLingualDocument == "Y")
        {
            throw new AdempiereUserError("@AD_Client_ID@: @IsMultiLingualDocument@");
        }
        //
        log.Info("" + client);
        var sql = "SELECT * FROM AD_Table "
                  + "WHERE TableName LIKE '%_Trl' AND TableName NOT LIKE 'AD%' "
                  + "ORDER BY TableName";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                ProcessTable(new MTable(GetCtx(), rs, null), client.AD_Client_ID);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
        // Java's finally calls DB.close(rs, pstmt); the using declarations above dispose both.

        return "OK";
    }	//	doIt

    /// <summary>
    /// Process Translation Table.
    /// </summary>
    /// <param name="table">table.</param>
    /// <param name="AD_Client_ID">client.</param>
    private void ProcessTable(MTable table, int AD_Client_ID)
    {
        var sql = new StringBuilder();
        var columns = table.GetColumns(false);
        for (var i = 0; i < columns.Length; i++)
        {
            var column = columns[i];
            if (column.GetAD_Reference_ID() == DisplayType.StringType
                || column.GetAD_Reference_ID() == DisplayType.Text)
            {
                var columnName = column.GetColumnName();
                if (sql.Length != 0)
                {
                    sql.Append(',');
                }

                sql.Append(columnName);
            }
        }

        var baseTable = table.GetTableName()!;
        baseTable = baseTable.Substring(0, baseTable.Length - 4);

        log.Config(baseTable + ": " + sql);
        var columnNames = sql.ToString();

        sql = new StringBuilder();
        sql.Append("UPDATE ").Append(table.GetTableName()).Append(" t SET (")
            .Append(columnNames).Append(") = (SELECT ").Append(columnNames)
            .Append(" FROM ").Append(baseTable).Append(" b WHERE t.")
            .Append(baseTable).Append("_ID=b.").Append(baseTable).Append("_ID) WHERE AD_Client_ID=")
            .Append(AD_Client_ID);

        var no = DB.ExecuteUpdate(sql.ToString(), null, Get_TrxName());
        AddLog(0, null, no, baseTable);
    }	//	processTable
}	//	TranslationDocSync
