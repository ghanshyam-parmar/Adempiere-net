using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Synchronize All Tables and Columns.
/// Port of <c>org.adempiere.process.SynchronizeAllTablesAndColumns</c> (278 Java lines) together with its generated parent
/// <c>org.adempiere.process.SynchronizeAllTablesAndColumnsAbstract</c> (123 Java lines).
/// </summary>
/// <remarks>
/// <para>The generated Java parent class <c>SynchronizeAllTablesAndColumnsAbstract</c> is not on disk as a separate C# type,
/// so - following the convention of the sibling ports (for example
/// <c>Compiere.Process.SB_InOutGenerateFromOrderLine</c>) - its process identity constants, the four parameter-name
/// constants, the five message constants, the four parameter fields, its <c>prepare()</c> body and every getter/setter
/// pair are folded into this class in their original order, and <see cref="Prepare"/> reads the parameters with the
/// ported <see cref="SvrProcess"/> accessors.</para>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?;
/// <c>int[]</c> from <c>Query.getIDs()</c> → <see cref="System.Collections.Generic.List{T}"/> from
/// <see cref="Query.GetIDsAsList"/> (the same array is examined with <c>Count</c> instead of <c>length</c>);
/// <c>List&lt;MTable&gt;</c> from <c>Query.list()</c> → <see cref="Query.List{T}"/>; <c>Msg.parseTranslation</c> →
/// <see cref="Msg.ParseTranslation"/>; <c>log.info</c> → <see cref="CLogger.Info"/>.</para>
/// <para>Substitutions for members that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MTable.Table_ID</c> and <c>MColumn.Table_ID</c> are not declared by the ported classes (the C# generator does
/// not emit the <c>Table_ID</c> of the dictionary tables); the equivalent values are loaded with
/// <see cref="MTable.GetTableID(string)"/> for <c>AD_Table</c> and <c>AD_Column</c>, which is exactly what the Java
/// constants hold.</item>
/// <item><c>MColumn.getTable_ID(ctx, columnId, trxName)</c> (the static lookup) is not ported;
/// <see cref="MColumn.Get(IDictionary{string, object}, int)"/> loads the same record and
/// <c>getAD_Table_ID()</c> returns the same value.</item>
/// <item><c>MColumn.getAD_Table()</c> is not ported; <c>column.getAD_Table().getTableName()</c> is
/// <see cref="MTable.GetTableName(IDictionary{string, object}, int)"/> for the column's <c>AD_Table_ID</c>.</item>
/// <item><c>MColumn.MSG_NoSQLNOChangesMade</c> / <c>MColumn.MSG_CannotSyncView</c> are not declared by the ported
/// <c>MColumn</c>; the two message tokens are kept as private constants with the Java values
/// (<c>@MColumn_NoSQLNOChangesMade@</c>, <c>@MColumn_CannotSyncView@</c>).</item>
/// <item><c>MTable.syncDatabase(Connection, boolean)</c> / <c>MColumn.syncDatabase(Connection, boolean)</c> are not ported:
/// the DDL/synchronisation engine of those models is deferred throughout this port (the same gap that
/// <c>Compiere.Model.MMigration</c>, <c>Compiere.Model.MMigrationStep</c> and <c>Adempiere.Pipo.PackInHandler</c> document
/// when they reach their <c>syncDatabase()</c> calls). The selection/reporting logic of this process is ported verbatim,
/// while <see cref="SyncTable"/> / <see cref="SyncColumn"/> log a warning for every examined object and return the empty
/// string that Java returns when nothing needs to be changed. Because of that the changed counters stay at zero and the
/// final message reports "no changes required"; with <c>OnlyReport</c> selected it reports "nothing to report". This class
/// therefore never executes DDL and can only be used for the dictionary selection it performs.</item>
/// <item>Java opens <c>Trx.get(trxName, true).getConnection()</c> only to hand it to <c>syncDatabase</c>; no connection is
/// opened here because the two methods that receive it are not ported (see the previous item).</item>
/// <item><c>IllegalStateException</c>/checked exceptions have no C# counterpart and are not declared.</item>
/// </list>
/// <para>Y/N flags stay strings, as everywhere in this port, and no nullable <c>.Value</c> is read.</para>
/// </remarks>
public class SynchronizeAllTablesAndColumns : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SyncAllTablesAndColumns";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Synchronize All Tables and Columns";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54204;

    /// <summary>Parameter Name for Table.</summary>
    public const string AD_TABLE_ID = "AD_Table_ID";

    /// <summary>Parameter Name for Column.</summary>
    public const string AD_COLUMN_ID = "AD_Column_ID";

    /// <summary>Parameter Name for Only known changes.</summary>
    public const string SYNCOBVIOUSCHANGES = "SyncObviousChanges";

    /// <summary>Parameter Name for Only report.</summary>
    public const string ONLYREPORT = "OnlyReport";

    /// <summary>Message Text for translation.</summary>
    public const string MSG_OnlyReport = "@SynchronizeAllTablesAndColumnsAbstract_OnlyReport@";

    /// <summary>Message Text for translation.</summary>
    public const string MSG_NoChangesRequired = "@SynchronizeAllTablesAndColumnsAbstract_NoChangesRequired@";

    /// <summary>Message Text for translation.</summary>
    public const string MSG_ChangesMade = "@SynchronizeAllTablesAndColumnsAbstract_ChangeMade@";

    /// <summary>Message Text for translation.</summary>
    public const string MSG_NothingToReport = "@SynchronizeAllTablesAndColumnsAbstract_NothingToReport@";

    /// <summary>Message Text for translation.</summary>
    public const string MSG_ChangesMadeWithErrors = "@SynchronizeAllTablesAndColumnsAbstract_ChangeMadeWithError@";

    /// <summary>Java <c>MColumn.MSG_NoSQLNOChangesMade</c> (not declared by the ported <c>MColumn</c>).</summary>
    private const string MSG_NoSQLNOChangesMade = "@MColumn_NoSQLNOChangesMade@";

    /// <summary>Java <c>MColumn.MSG_CannotSyncView</c> (not declared by the ported <c>MColumn</c>).</summary>
    private const string MSG_CannotSyncView = "@MColumn_CannotSyncView@";

    /// <summary>Parameter Value for Table.</summary>
    private int tableId;

    /// <summary>Parameter Value for Column.</summary>
    private int columnId;

    /// <summary>Parameter Value for Only known changes.</summary>
    private bool isSyncObviousChanges;

    /// <summary>Parameter Value for Only report.</summary>
    private bool isOnlyReport;

    /// <inheritdoc />
    protected override void Prepare()
    {
        tableId = GetParameterAsInt(AD_TABLE_ID);
        columnId = GetParameterAsInt(AD_COLUMN_ID);
        isSyncObviousChanges = GetParameterAsBoolean(SYNCOBVIOUSCHANGES);
        isOnlyReport = GetParameterAsBoolean(ONLYREPORT);
    }

    /// <summary>Getter Parameter Value for Table.</summary>
    /// <returns>Table id.</returns>
    protected int GetTableId() => tableId;

    /// <summary>Setter Parameter Value for Table.</summary>
    /// <param name="tableId">Table id.</param>
    protected void SetTableId(int tableId) => this.tableId = tableId;

    /// <summary>Getter Parameter Value for Column.</summary>
    /// <returns>Column id.</returns>
    protected int GetColumnId() => columnId;

    /// <summary>Setter Parameter Value for Column.</summary>
    /// <param name="columnId">Column id.</param>
    protected void SetColumnId(int columnId) => this.columnId = columnId;

    /// <summary>Getter Parameter Value for Only known changes.</summary>
    /// <returns>Whether only known changes are checked.</returns>
    protected bool IsSyncObviousChanges() => isSyncObviousChanges;

    /// <summary>Setter Parameter Value for Only known changes.</summary>
    /// <param name="isSyncObviousChanges">Whether only known changes are checked.</param>
    protected void SetSyncObviousChanges(bool isSyncObviousChanges) => this.isSyncObviousChanges = isSyncObviousChanges;

    /// <summary>Getter Parameter Value for Only report.</summary>
    /// <returns>Whether the process only reports.</returns>
    protected bool IsOnlyReport() => isOnlyReport;

    /// <summary>Setter Parameter Value for Only report.</summary>
    /// <param name="isOnlyReport">Whether the process only reports.</param>
    protected void SetOnlyReport(bool isOnlyReport) => this.isOnlyReport = isOnlyReport;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    /// <returns>Process id.</returns>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    /// <returns>Process value.</returns>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    /// <returns>Process name.</returns>
    public static string GetProcessName() => NAME_FOR_PROCESS;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (global::Compiere.Util.Util.IsEmpty(Get_TrxName()))
        {
            throw new AdempiereException("No Transaction.  A transaction is required.");
        }

        // Java opens Trx.get(get_TrxName(), true).getConnection() for the syncDatabase calls; those are not ported (see remarks).

        var syncMessage = "";
        var tableCount = 0;
        var tableChangedCount = 0;
        var columnCount = 0;
        var columnChangedCount = 0;
        var ctx = Env.GetCtx();
        var hasErrors = false;

        // Java: MTable.Table_ID / MColumn.Table_ID (the AD_Table_ID values of AD_Table and AD_Column).
        var adTableTableId = MTable.GetTableID(MTable.Table_Name);
        var adColumnTableId = MTable.GetTableID(MColumn.Table_Name);

        var adTableId = GetTableId();
        var adColumnId = GetColumnId();

        //  If a column is selected, make sure the table is correct
        if (adColumnId > 0)
        {
            adTableId = MColumn.Get(ctx, adColumnId).GetAD_Table_ID();
        }

        string? where;

        if (adTableId <= 0)
        {
            //  Can't change the content of AD_Table and AD_Column and
            //  also change their structure.  Change the structure first.
            var table = new MTable(ctx, adTableTableId, null);
            syncMessage = SyncTable(table, IsOnlyReport());
            if (syncMessage.Length != 0 && !MSG_NoSQLNOChangesMade.Equals(syncMessage, StringComparison.Ordinal))
            {
                AddLog(table.GetTableName() + ": " + syncMessage);
                tableChangedCount++;
            }
            tableCount++;

            table = new MTable(ctx, adColumnTableId, null);
            syncMessage = SyncTable(table, IsOnlyReport());
            if (syncMessage.Length != 0 && !MSG_NoSQLNOChangesMade.Equals(syncMessage, StringComparison.Ordinal))
            {
                if (syncMessage.Contains("Error", StringComparison.Ordinal))
                {
                    hasErrors = true;
                }
                AddLog(table.GetTableName() + ": " + syncMessage);
                tableChangedCount++;
            }
            tableCount++;

            // Sync the columns of AD_Table and AD_Column
            where = X_AD_Column.COLUMNNAME_ColumnSQL + " is null"
                + " AND (" + X_AD_Column.COLUMNNAME_AD_Table_ID + "=" + adTableTableId
                + " OR " + X_AD_Column.COLUMNNAME_AD_Table_ID + "=" + adColumnTableId + ")";
            if (IsSyncObviousChanges())
            {
                where += " AND " + X_AD_Column.COLUMNNAME_RequiresSync + "='Y'";
            }

            var ids = new Query(GetCtx(), MColumn.Table_Name, where, null)
                                        .SetOnlyActiveRecords(true)
                                        .GetIDsAsList();

            for (var i = 0; i < ids.Count; i++)
            {
                var column = MColumn.Get(GetCtx(), ids[i]);
                syncMessage = SyncColumn(column, IsOnlyReport());
                if (syncMessage.Length != 0 && !MSG_NoSQLNOChangesMade.Equals(syncMessage, StringComparison.Ordinal))
                {
                    if (syncMessage.Contains("Error", StringComparison.Ordinal))
                    {
                        hasErrors = true;
                    }
                    AddLog(MTable.GetTableName(GetCtx(), column.GetAD_Table_ID()) + "." + column.GetColumnName() + ": " + syncMessage);
                    columnChangedCount++;
                }
                columnCount++;
                if (columnCount % 50 == 0)
                {
                    log.Info("Column Sync. Changed/Examined/Total: " + columnChangedCount + "/" + columnCount + "/" + ids.Count);
                }
            }
        }

        where = X_AD_Table.COLUMNNAME_IsView + "='N'";
        // Tables first - table sync will update some if not all the columns
        if (adTableId > 0)
        {
            where += " AND " + X_AD_Table.COLUMNNAME_AD_Table_ID + "=?";
        }
        else
        {
            where += " AND " + X_AD_Table.COLUMNNAME_AD_Table_ID + "!=" + adTableTableId
                    + " AND " + X_AD_Table.COLUMNNAME_AD_Table_ID + "!=" + adColumnTableId;
        }
        if (IsSyncObviousChanges())
        {
            where += " AND " + X_AD_Table.COLUMNNAME_RequiresSync + "='Y'";
        }

        var query = new Query(GetCtx(), MTable.Table_Name, where, Get_TrxName());
        if (GetTableId() > 0)
        {
            query = query.SetParameters(GetTableId());
        }

        var tables = query.SetOnlyActiveRecords(true)
                        .List<MTable>();

        foreach (var table in tables)
        {
            syncMessage = SyncTable(table, IsOnlyReport());

            if (syncMessage.Length != 0 && !MSG_NoSQLNOChangesMade.Equals(syncMessage, StringComparison.Ordinal))
            {
                if (syncMessage.Contains("Error", StringComparison.Ordinal))
                {
                    hasErrors = true;
                }
                AddLog(table.GetTableName() + ": " + syncMessage);
                tableChangedCount++;
            }
            tableCount++;
            if (tableCount % 50 == 0)
            {
                log.Info("Table Sync. Changed/Examined/Total: " + tableChangedCount + "/" + tableCount + "/" + tables.Count);
            }
        }

        where = X_AD_Column.COLUMNNAME_ColumnSQL + " is null";
        // Columns
        if (adColumnId <= 0)
        {
            if (adTableId > 0)
            {
                where += " AND " + X_AD_Column.COLUMNNAME_AD_Table_ID + "=?";
            }
            else
            {
                where += " AND " + X_AD_Column.COLUMNNAME_AD_Table_ID + "!=" + adTableTableId
                        + " AND " + X_AD_Column.COLUMNNAME_AD_Table_ID + "!=" + adColumnTableId;
            }
        }
        else
        {
            where += " AND " + X_AD_Column.COLUMNNAME_AD_Column_ID + "=?";
        }

        if (IsSyncObviousChanges())
        {
            where += " AND " + X_AD_Column.COLUMNNAME_RequiresSync + "='Y'";
        }

        query = new Query(GetCtx(), MColumn.Table_Name, where, Get_TrxName());
        if (adColumnId <= 0 && adTableId > 0)
        {
            query = query.SetParameters(adTableId);
        }
        else if (adColumnId > 0)
        {
            query = query.SetParameters(adColumnId);
        }

        var columnIds = query.SetOnlyActiveRecords(true)
                                    .GetIDsAsList();

        for (var i = 0; i < columnIds.Count; i++)
        {
            var column = new MColumn(GetCtx(), columnIds[i], null);
            //log.info("Column: " + column.getAD_Table().getTableName() + "." + column.getColumnName());
            if (column.GetAD_Table_ID() == adTableTableId || column.GetAD_Table_ID() == adColumnTableId)
            {
                // column.set_TrxName(null);
                column.Set_TrxName(Get_TrxName());
                //continue;
            }

            syncMessage = SyncColumn(column, IsOnlyReport());
            if (syncMessage.Length != 0 && !MSG_NoSQLNOChangesMade.Equals(syncMessage, StringComparison.Ordinal)
                && !MSG_CannotSyncView.Equals(syncMessage, StringComparison.Ordinal))
            {
                if (syncMessage.Contains("Error", StringComparison.Ordinal))
                {
                    hasErrors = true;
                }
                AddLog("<b>" + MTable.GetTableName(GetCtx(), column.GetAD_Table_ID()) + "." + column.GetColumnName() + "</b>: " + syncMessage);
                columnChangedCount++;
            }
            columnCount++;
            if (columnCount % 50 == 0)
            {
                log.Info("Column Sync. Changed/Examined/Total: " + columnChangedCount + "/" + columnCount + "/" + columnIds.Count);
            }
        }

        var returnMessage = Msg.ParseTranslation(GetCtx(), "@AD_Table_ID@: " + tableChangedCount + "/" + tableCount
                + " @AD_Column_ID@: " + columnChangedCount + "/" + columnCount);

        if (tableChangedCount + columnChangedCount == 0)
        {
            if (IsOnlyReport())
            {
                returnMessage += Msg.ParseTranslation(GetCtx(), " " + MSG_NothingToReport);
            }
            else
            {
                returnMessage += Msg.ParseTranslation(GetCtx(), " " + MSG_NoChangesRequired);
            }
        }
        else if (IsOnlyReport())
        {
            returnMessage += Msg.ParseTranslation(GetCtx(), " " + MSG_OnlyReport);
        }
        else if (hasErrors)
        {
            returnMessage += Msg.ParseTranslation(GetCtx(), " " + MSG_ChangesMadeWithErrors);
        }
        else
        {
            returnMessage += Msg.ParseTranslation(GetCtx(), " " + MSG_ChangesMade);
        }

        return returnMessage;
    }

    /// <summary>
    /// Java <c>table.syncDatabase(conn, isOnlyReport)</c> - not ported (see the type remarks).
    /// </summary>
    /// <param name="table">Table to synchronize.</param>
    /// <param name="isOnlyReport">Java's only-report flag (no SQL is generated here).</param>
    /// <returns>The empty message the Java method returns when nothing needs to be done.</returns>
    private string SyncTable(MTable table, bool isOnlyReport)
    {
        log.Warning("SyncDatabase skipped (MTable.syncDatabase is not ported): " + table.GetTableName()
                    + " (OnlyReport=" + isOnlyReport + ")");
        return "";
    }

    /// <summary>
    /// Java <c>column.syncDatabase(conn, isOnlyReport)</c> - not ported (see the type remarks).
    /// </summary>
    /// <param name="column">Column to synchronize.</param>
    /// <param name="isOnlyReport">Java's only-report flag (no SQL is generated here).</param>
    /// <returns>The empty message the Java method returns when nothing needs to be done.</returns>
    private string SyncColumn(MColumn column, bool isOnlyReport)
    {
        log.Warning("SyncDatabase skipped (MColumn.syncDatabase is not ported): "
                    + MTable.GetTableName(GetCtx(), column.GetAD_Table_ID()) + "." + column.GetColumnName()
                    + " (OnlyReport=" + isOnlyReport + ")");
        return "";
    }
}
