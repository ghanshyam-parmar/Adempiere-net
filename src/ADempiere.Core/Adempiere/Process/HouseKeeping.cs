using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// House Keeping.
/// Port of <c>org.adempiere.process.HouseKeeping</c> (147 Java lines); the Java package
/// <c>org.adempiere.process</c> maps to C# namespace <see cref="Adempiere.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c> for the lead to relocate to the folder that
/// matches this namespace; the staging folder is excluded from compilation until integration.</para>
/// <para><b>Line-for-line mapping</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>X_AD_HouseKeeping</c> → <see cref="X_AD_HouseKeeping"/>; <c>houseKeeping.isSaveInHistoric()</c>/
/// <c>isExportXMLBackup()</c> → the generated Y/N properties compared with
/// <c>&quot;Y&quot;.Equals(..., StringComparison.Ordinal)</c>; <c>Timestamp</c> → <see cref="DateTime"/>;
/// <c>DB.executeUpdate(sql, trx)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// (which returns <c>-1</c> on failure like Java); <c>Msg.translate(ctx, key)</c> →
/// <see cref="Msg.Translate(IDictionary{string,object?}, string?)"/>; <c>addLog</c> →
/// <see cref="SvrProcess.AddLog(string?)"/>.</para>
/// <para><b>Gap (the only one)</b>: the Java XML-export branch (Java lines 96-131) is not portable yet. It opens a
/// <c>FileWriter</c> at <c>BackupFolder/TableName+yyyyMMddHHmmss+.xml</c>, runs <c>SELECT * FROM tableName</c> (with the
/// same <c>whereClause</c>), builds one <c>GenericPO</c> per row and appends
/// <c>PO.get_xmlString(StringBuffer)</c>. <c>get_xmlString</c> lives on Java <c>PO</c> and is inherited by
/// <c>GenericPO</c>; it needs <c>get_xmlDocument</c> plus the XML-transformer/DOM machinery, none of which exists in
/// the ported <see cref="PO"/> or <see cref="GenericPO"/> (verified: no XML member in either), so the export cannot be
/// produced. Java's <c>noexp</c> counter and its <c>@Exported@</c> log line therefore have no port counterpart. The
/// branch is not silently skipped: when <c>IsExportXMLBackup</c> is set the process throws
/// <see cref="NotSupportedException"/> before the DELETE below, because deleting the rows without the requested backup
/// would be unrecoverable data loss. The rest of the process (history insert, delete, LastRun/LastDeleted update and
/// the return message) is ported unchanged. <c>java.io.File</c>/<c>FileWriter</c> and
/// <c>java.text.SimpleDateFormat</c> imports are therefore also omitted.</para>
/// <para><b>Substitutions and gaps (small)</b>:</para>
/// <list type="bullet">
/// <item>Java redeclares <c>String sql</c> inside the history block and again at method level; C# forbids shadowing a
/// local declared in an enclosing scope, so the delete statement uses <c>deleteSql</c>.</item>
/// <item><c>Timestamp time = new Timestamp(date.getTime())</c> has no distinct C# type; <see cref="DateTime"/> is the
/// port's Timestamp representation, so <c>time</c> is the same instant.</item>
/// <item><c>table.getTableName()</c> is treated as non-null, exactly as the Java string concatenation assumes; a
/// missing <c>AD_Table</c> row would fail the same way.</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// </remarks>
public class HouseKeeping : SvrProcess
{
    private int p_AD_HouseKeeping_ID = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameter = GetParameter();
        for (var i = 0; i < parameter.Length; i++)
        {
            var name = parameter[i].GetParameterName();
            if (parameter[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("AD_HouseKeeping_ID".Equals(name, StringComparison.Ordinal))
            {
                p_AD_HouseKeeping_ID = parameter[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        if (p_AD_HouseKeeping_ID == 0)
        {
            p_AD_HouseKeeping_ID = GetRecord_ID();
        }
    }  //prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var houseKeeping = new X_AD_HouseKeeping(GetCtx(), p_AD_HouseKeeping_ID, Get_TrxName());
        var tableID = houseKeeping.AD_Table_ID;
        var table = new MTable(GetCtx(), tableID, Get_TrxName());
        var tableName = table.GetTableName()!;
        var whereClause = houseKeeping.WhereClause;
        var noins = 0;
        var nodel = 0;

        if ("Y".Equals(houseKeeping.IsSaveInHistoric, StringComparison.Ordinal))
        {
            var sql = "INSERT INTO hst_" + tableName + " SELECT * FROM " + tableName;
            if (whereClause is not null && whereClause.Length > 0)
            {
                sql = sql + " WHERE " + whereClause;
            }

            noins = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
            if (noins == -1)
            {
                throw new AdempiereSystemError("Cannot insert into hst_" + tableName);
            }

            AddLog("@Inserted@ " + noins);
        } //saveInHistoric

        var date = DateTime.Now;

        //	Gap: Java writes every selected row to BackupFolder/TableName+yyyyMMddHHmmss+.xml through a FileWriter and
        //	PO.get_xmlString(StringBuffer) (GenericPO inherits it from PO). PO.get_xmlString and its get_xmlDocument /
        //	XML-transformer dependency chain are not ported, so the export cannot be produced. Failing here is safer
        //	than deleting the rows without the requested backup.
        if ("Y".Equals(houseKeeping.IsExportXMLBackup, StringComparison.Ordinal))
        {
            throw new NotSupportedException(
                "XML export backup is not ported (PO.get_xmlString is missing); refusing to delete " + tableName);
        } //XmlExport

        var deleteSql = "DELETE FROM " + tableName;
        if (whereClause is not null && whereClause.Length > 0)
        {
            deleteSql = deleteSql + " WHERE " + whereClause;
        }

        nodel = DB.ExecuteUpdate(deleteSql, parameters: null, trxName: Get_TrxName());
        if (nodel == -1)
        {
            throw new AdempiereSystemError("Cannot delete from " + tableName);
        }

        var time = date;	//	Java: Timestamp time = new Timestamp(date.getTime()); Timestamp → DateTime in the port.
        houseKeeping.LastRun = time;
        houseKeeping.LastDeleted = nodel;
        houseKeeping.SaveEx();
        AddLog("@Deleted@ " + nodel);
        var msg = Msg.Translate(GetCtx(), tableName + "_ID") + " #" + nodel;
        return msg;
    }//doIt
}
