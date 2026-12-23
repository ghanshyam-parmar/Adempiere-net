using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Dictionary-driven database DDL generation and synchronisation for <see cref="MTable"/> and
/// <see cref="MColumn"/>.
/// Port of the DDL/sync half of <c>org.compiere.model.MTable</c> (<c>getSQLCreate</c>, <c>getSQLAlter</c>,
/// <c>updatePrimaryKeyColumn</c>, <c>syncDatabase</c>, <c>markSyncComplete</c>) and of
/// <c>org.compiere.model.MColumn.syncDatabase</c>/<c>markSyncComplete</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitution — JDBC metadata:</b> Java reads table/column/primary-key metadata through
/// <c>java.sql.DatabaseMetaData</c>. The port has no JDBC, so the same facts are read with SQL against
/// <c>information_schema</c> (the PostgreSQL standard catalog, which is the port's primary target; the ported
/// <c>DB_PostgreSQL</c> is the supported DDL provider). Each helper documents the metadata call it replaces. The
/// helper queries are the only behavioural substitution; every SQL statement the class <i>generates</i> is Java's, byte for
/// byte.</para>
/// <para><b>Documented substitution — connection handling:</b> Java passes a <c>java.sql.Connection</c> around to reuse
/// an open transaction. The port's ADO.NET connections are owned by the transaction/<c>DB</c> layer, so the sync methods
/// take no connection argument and run their statements through <see cref="DB"/> inside the model's transaction — the
/// same statements on the same transaction, without the manual close/restore bookkeeping (which exists in Java only
/// because a connection may be borrowed and must be returned).</para>
/// <para><b>Documented substitutions in <c>MColumn.syncDatabase</c>:</b> <c>DisplayType.isSameType</c> is the ported
/// <see cref="DisplayType.IsSameType(MColumn,int,int)"/>; a column's physical type name/size come from the catalog
/// helpers below instead of <c>ResultSet</c> columns; <c>POInfo.removeFromCache</c> is the ported
/// <see cref="POInfo.RemoveFromCache(int)"/>.</para>
/// </remarks>
public static class TableSync
{
    /// <summary>Message: cannot sync a view (Java <c>MTable.MSG_CannotSyncView</c>).</summary>
    public const string MSG_CannotSyncView = "@MTable_CannotSyncView@";

    /// <summary>Message: a table with that name already exists (Java <c>MTable.MSG_TableWithThatNameAlreadyExists</c>).</summary>
    public const string MSG_TableWithThatNameAlreadyExists = "@MTable_TableWithThatNameAlreadyExists@";

    /// <summary>Message: error while synchronising the changes (Java <c>MTable.MSG_ErrorSynchronizingChanges</c>).</summary>
    public const string MSG_ErrorSynchronizingChanges = "@MTable_ErrorSynchronizingChanges@";

    /// <summary>Message: the primary key column will be renamed (Java <c>MTable.MSG_WillUpdatePrimaryKey</c>).</summary>
    public const string MSG_WillUpdatePrimaryKey = "@MTable_WillUpdatePrimaryKey@";

    /// <summary>Message: no SQL, no changes made (Java <c>MColumn.MSG_NoSQLNOChangesMade</c>).</summary>
    public const string MSG_NoSQLNOChangesMade = "@MColumn_NoSQLNOChangesMade@";

    /// <summary>Message: the SQL was applied (Java <c>MColumn.MSG_SQLSuccessfullyApplied</c>).</summary>
    public const string MSG_SQLSuccessfullyApplied = "@MColumn_SQLSuccessfullyApplied@";

    /// <summary>Message: the column is part of the key but not a key/parent in AD (Java constant).</summary>
    public const string MSG_ColumnPartOfKeyButNotKeyOrParentInAD = "@MColumn_ColumnPartOfKeyButNotKeyOrParentInAD@";

    /// <summary>Message: the column does not exist and will be added (Java constant).</summary>
    public const string MSG_ColumnDoesNotExistAndWillBeAdded = "@MColumn_ColumnDoesNotExistAndWillBeAdded@";

    /// <summary>Message: the column name changed (Java constant).</summary>
    public const string MSG_ColumnNameChanged = "@MColumn_ColumnNameChanged@";

    /// <summary>Message: the data type changed (Java constant).</summary>
    public const string MSG_DataTypeChanged = "@MColumn_DataTypeChanged@";

    /// <summary>Message: the mandatory value changed (Java constant, upstream spelling preserved).</summary>
    public const string MSG_ManadatoryValueChanged = "@MColumn_ManadatoryValueChanged@";

    /// <summary>Message: the default value changed (Java constant).</summary>
    public const string MSG_DefaultValueChanged = "@MColumn_DefaultValueChanged@";

    /// <summary>Message: a column with that name already exists (Java constant).</summary>
    public const string MSG_SyncErrorColumnAlreadyExists = "@MColumn_SyncErrorColumnAlreadyExists@";

    /// <summary>Message: error syncing the column (Java constant).</summary>
    public const string MSG_ErrorSyncingColumn = "@MColumn_ErrorSyncingColumn@";

    /// <summary>Message: the column already exists (Java constant).</summary>
    public const string MSG_ColumnAlreadyExists = "@MColumn_ColumnAlreadyExists@";

    /// <summary>Message: cannot sync a virtual column (Java constant).</summary>
    public const string MSG_CannotSyncVirtualColumn = "@MColumn_CannotSyncVirtualColumn@";

    /// <summary>
    /// Create-table DDL from the table's columns.
    /// Port of Java <c>MTable.getSQLCreate()</c>.
    /// </summary>
    /// <param name="table">table.</param>
    /// <returns>the CREATE TABLE statement.</returns>
    public static string GetSQLCreate(MTable table)
    {
        var builder = new StringBuilder("CREATE TABLE ");
        builder.Append(table.GetTableName()).Append(" (");
        //
        var hasPk = false;
        var hasParents = false;
        var constraints = new StringBuilder();
        var columns = table.GetColumns(true);
        for (var i = 0; i < columns.Length; i++)
        {
            var column = columns[i];
            var columnSql = column.GetSQLDDL();
            if (columnSql is not null)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(columnSql);
            }
            else
            {
                //	virtual column
                continue;
            }

            //
            if (column.IsKey())
            {
                hasPk = true;
            }

            if (column.IsParent())
            {
                hasParents = true;
            }

            var constraint = column.GetConstraint(table.GetTableName() ?? string.Empty);
            if (!string.IsNullOrEmpty(constraint))
            {
                constraints.Append(", ").Append(constraint);
            }
        }

        //	Multi Column PK
        if (!hasPk && hasParents)
        {
            var columnNames = new StringBuilder();
            foreach (var column in columns)
            {
                if (!column.IsParent())
                {
                    continue;
                }

                if (columnNames.Length > 0)
                {
                    columnNames.Append(", ");
                }

                columnNames.Append(column.GetColumnName());
            }

            var tableName = table.GetTableName() ?? string.Empty;
            // Oracle restricts object names to 30 characters
            var constraintName = tableName.Length > 26
                ? tableName[..26] + "_Key"
                : tableName + "_Key";
            builder.Append(", CONSTRAINT ")
                .Append(constraintName).Append(" PRIMARY KEY (")
                .Append(columnNames).Append(')');
        }

        builder.Append(constraints).Append(')');
        return builder.ToString();
    }

    /// <summary>
    /// Alter-table DDL that renames an old table name and rebuilds its constraints.
    /// Port of Java <c>MTable.getSQLAlter(String, Connection)</c>; the <c>Connection</c> parameter existed only to look
    /// up the existing primary-key constraint name, which the port reads from the catalog instead (see the type remarks).
    /// </summary>
    /// <param name="table">table.</param>
    /// <param name="oldTableName">previous table name.</param>
    /// <returns>the ALTER statements, or an empty string when the name did not change.</returns>
    public static string GetSQLAlter(MTable table, string? oldTableName)
    {
        // Check if the database table name changed.
        if (string.IsNullOrEmpty(oldTableName)
            || oldTableName == table.GetTableName())
        {
            return string.Empty;
        }

        var builder = new StringBuilder("ALTER TABLE IF EXISTS ")
            .Append(oldTableName).Append(" RENAME TO ")
            .Append(table.GetTableName()).Append(DB.SQLSTATEMENT_SEPARATOR);

        // Rename constraints by creating new ones and then dropping the old ones.
        var hasPk = false;
        var hasParents = false;
        var constraints = new StringBuilder();
        var tableName = table.GetTableName() ?? string.Empty;

        // Find the primary key constraints (Java: DatabaseMetaData.getPrimaryKeys)
        foreach (var constraintName in GetPrimaryKeyConstraintNames(oldTableName))
        {
            if (!string.IsNullOrEmpty(constraintName))
            {
                constraints.Append(' ').Append("ALTER TABLE IF EXISTS ")
                    .Append(tableName).Append(" DROP CONSTRAINT IF EXISTS ")
                    .Append(constraintName).Append(" CASCADE").Append(DB.SQLSTATEMENT_SEPARATOR);
            }
        }

        //
        var columns = table.GetColumns(true);
        foreach (var column in columns)
        {
            //
            if (column.IsKey())
            {
                hasPk = true;
            }

            if (column.IsParent())
            {
                hasParents = true;
            }

            var constraint = column.GetConstraint(tableName);
            if (!string.IsNullOrEmpty(constraint))
            {
                constraints.Append(' ').Append("ALTER TABLE IF EXISTS ")
                    .Append(tableName).Append(" ADD ")
                    .Append(constraint).Append(DB.SQLSTATEMENT_SEPARATOR);
            }
        }

        //	Multi Column PK
        if (!hasPk && hasParents)
        {
            var columnNames = new StringBuilder();
            foreach (var column in columns)
            {
                if (!column.IsParent())
                {
                    continue;
                }

                if (columnNames.Length > 0)
                {
                    columnNames.Append(", ");
                }

                columnNames.Append(column.GetColumnName());
            }

            var constraintName = tableName.Length > 26
                ? tableName[..26] + "_Key"
                : tableName + "_Key";
            constraints.Append(' ').Append("ALTER TABLE IF EXISTS ")
                .Append(tableName).Append(" ADD CONSTRAINT ")
                .Append(constraintName).Append(" PRIMARY KEY (")
                .Append(columnNames).Append(')').Append(DB.SQLSTATEMENT_SEPARATOR);
        }

        builder.Append(constraints);
        return builder.ToString();
    }

    /// <summary>
    /// Renames the single primary-key column to follow a table rename, keeping the element definition in sync.
    /// Port of Java <c>MTable.updatePrimaryKeyColumn(boolean)</c>.
    /// </summary>
    /// <param name="table">table.</param>
    /// <param name="isOnlyReport">when true only the report text is produced.</param>
    /// <returns>message/DDL produced, or an empty string when no rename is needed.</returns>
    public static string UpdatePrimaryKeyColumn(MTable table, bool isOnlyReport)
    {
        if (table.IsView())
        {
            return string.Empty;
        }

        // Check if the database table name changed.
        var oldTableName = table.GetNameOldValue();
        if (string.IsNullOrEmpty(oldTableName)
            || oldTableName == table.GetTableName())
        {
            return string.Empty;
        }

        var tableName = table.GetTableName() ?? string.Empty;
        if (tableName.EndsWith("_Trl", StringComparison.Ordinal)
            || tableName.EndsWith("_Access", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        if (!table.IsSingleKey())
        {
            return string.Empty;
        }

        var keyColumnName = table.GetKeyColumns()[0];
        if (!keyColumnName.EndsWith("_ID", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        var adColumnId = MColumn.GetColumn_ID(oldTableName, keyColumnName);
        if (adColumnId <= 0)
        {
            // Table record may have been saved with new name, try that.
            adColumnId = MColumn.GetColumn_ID(tableName, keyColumnName);
            if (adColumnId <= 0)
            {
                throw new global::Adempiere.Exceptions.AdempiereException(
                    "@NotFound@ @" + keyColumnName + "@ @AD_Table@ " + oldTableName);
            }
        }

        //  Rename the column in the database - this has to be done here as the column aftersave will not be able to
        //  locate the new table name in the metadata and will think a new table has been created. If we don't do this
        //  here, the column sync will create a duplicate table.
        var sql = new StringBuilder("ALTER TABLE IF EXISTS ").Append(oldTableName)
            .Append(" RENAME COLUMN ").Append(oldTableName + "_ID").Append(" TO ")
            .Append(tableName + "_ID;").ToString();

        if (isOnlyReport)
        {
            return MSG_WillUpdatePrimaryKey + " " + oldTableName + "_ID" + "->" + tableName + "_ID"
                   + "\n" + sql;
        }

        // Remove the element definition from the column to prevent element aftersave actions from affecting the column
        // and triggering any autosync activity in the column aftersave
        var column = MColumn.Get(table.GetCtx(), adColumnId);
        column.Set_TrxName(table.Get_TrxName());
        // Remove the element definition to prevent element aftersave action
        column.Set_ValueOfColumn("AD_Element_ID", 0);
        // The column should now be isolated from element changes
        column.SaveEx();

        // Create or Update the element.
        var element = M_Element.Get(table.GetCtx(), keyColumnName, table.Get_TrxName());
        // Old element exists. Update it.
        if (element is not null)
        {
            element.ColumnName = tableName + "_ID";
            element.Name = table.Get_ValueAsString(table.GetColumnIndex("Name")) + " ID";
            element.PrintName = table.Get_ValueAsString(table.GetColumnIndex("Name")) + " ID";
            element.EntityType = table.GetEntityType();
            element.AD_Reference_ID = DisplayType.ID;
            element.SaveEx();
        }
        else // Create a new element
        {
            // Check if one already exists
            element = M_Element.Get(table.GetCtx(), tableName + "_ID", table.Get_TrxName());
            if (element is not null)
            {
                // Element already exists. Update it.
                element.Name = table.Get_ValueAsString(table.GetColumnIndex("Name"));
                element.PrintName = table.Get_ValueAsString(table.GetColumnIndex("Name"));
                element.EntityType = table.GetEntityType();
                element.AD_Reference_ID = DisplayType.ID;
                // Will change the columnName in the M_Element.afterSave()
                element.SaveEx();
            }
            else
            {
                // No element - create one
                element = new M_Element(table.GetCtx(), tableName + "_ID", table.GetEntityType(),
                    table.Get_TrxName());
                element.Name = table.Get_ValueAsString(table.GetColumnIndex("Name"));
                element.PrintName = table.Get_ValueAsString(table.GetColumnIndex("Name"));
                element.AD_Reference_ID = DisplayType.ID;
                // Create the ID
                element.SaveEx();
            }
        }

        //  Finally, update the column data to match. See MColumn.beforeSave() sync terminology.
        column.Set_ValueOfColumn("AD_Element_ID", element.GetID());
        column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.ID);
        //  Set directLoad to prevent MColumn.aftersave and possible autosync which will fail because the table changed.
        column.SetIsDirectLoad(true);
        column.Set_ValueOfColumn("RequiresSync", false);
        column.Set_ValueOfColumn("NameOldValue", null);
        column.SaveEx();

        DB.ExecuteUpdateEx(sql, table.Get_TrxName());

        return sql;
    }

    /// <summary>
    /// Primary-key constraint names of a table.
    /// Substitute for <c>DatabaseMetaData.getPrimaryKeys(catalog, schema, tableName)</c>.
    /// </summary>
    /// <param name="tableName">table name.</param>
    /// <returns>constraint names.</returns>
    public static List<string> GetPrimaryKeyConstraintNames(string? tableName)
    {
        const string Sql = "SELECT tc.constraint_name FROM information_schema.table_constraints tc "
                           + "WHERE tc.constraint_type = 'PRIMARY KEY' AND tc.table_name = ?";
        var names = new List<string>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, [tableName], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    names.Add(reader.GetString(0));
                }
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, Sql, exception);
        }

        return names;
    }

    /// <summary>
    /// Whether a table exists in the database.
    /// Substitute for <c>DatabaseMetaData.getTables(catalog, schema, tableName, {"TABLE"})</c>.
    /// </summary>
    /// <param name="tableName">table name.</param>
    /// <returns>true when the table exists.</returns>
    public static bool TableExists(string? tableName)
    {
        if (string.IsNullOrEmpty(tableName))
        {
            return false;
        }

        const string Sql = "SELECT COUNT(*) FROM information_schema.tables "
                           + "WHERE table_type = 'BASE TABLE' AND table_name = ?";
        try
        {
            return DB.GetSQLValue(null, Sql, tableName) > 0;
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, Sql, exception);
            return false;
        }
    }

    /// <summary>
    /// Synchronises one table's database definition with the dictionary.
    /// Port of Java <c>MTable.syncDatabase(Connection, boolean)</c>.
    /// </summary>
    /// <param name="table">table.</param>
    /// <param name="isOnlyReport">when true, only the DDL that would run is reported.</param>
    /// <returns>report/DDL message.</returns>
    public static string SyncDatabase(MTable table, bool isOnlyReport)
    {
        if (table.IsView())
        {
            // Can't sync views - Shouldn't happen but in case, turn off the indicators so it won't happen again.
            table.MarkSyncComplete();
            Log.Warning("Can't sync a column in a view. Table ID: " + table.GetID());
            return MSG_CannotSyncView;
        }

        if (table.GetID() == 0)
        {
            throw new global::Adempiere.Exceptions.AdempiereException(
                "@NotFound@ @AD_Table_ID@ " + table.GetTable_ID());
        }

        var returnMessage = UpdatePrimaryKeyColumn(table, isOnlyReport);
        if (!string.IsNullOrEmpty(returnMessage))
        {
            returnMessage += "\n";
        }

        // Check if the database table name changed.
        var oldTableName = table.GetNameOldValue();
        if (string.IsNullOrEmpty(oldTableName) || oldTableName == table.GetTableName())
        {
            oldTableName = null;
        }

        var oldTableExists = oldTableName is not null && TableExists(oldTableName);
        var newTableExists = TableExists(table.GetTableName());

        var errorOccured = true;
        string? sql;
        var onlySyncedIdColumn = false;
        //  Four options
        //    1. the table has not been created,
        //    2. the table exists but the name has changed and doesn't match an existing table.
        //    3. the table exists and the name has changed to an existing table (this is an error)
        //    4. No name change has occurred and the table exists - no sync required.
        if (!oldTableExists && !newTableExists)
        {
            onlySyncedIdColumn = false;  // All columns will be synced
            sql = GetSQLCreate(table);
        }
        else if (oldTableExists && !newTableExists)
        {
            onlySyncedIdColumn = true;  // Other columns not synced
            sql = GetSQLAlter(table, oldTableName);
        }
        else if (oldTableExists && newTableExists)
        {
            //  The new table already exists. This is a potential problem as the underlying columns may be different.
            Log.Severe("New table already exists: " + oldTableName + "->" + table.GetTableName());
            throw new global::Adempiere.Exceptions.AdempiereException(
                MSG_TableWithThatNameAlreadyExists + ": " + oldTableName + "->" + table.GetTableName());
        }
        else
        {
            sql = null;
        }

        if (string.IsNullOrEmpty(sql))
        {
            if (!isOnlyReport)
            {
                table.MarkSyncComplete();
            }

            return returnMessage + MSG_NoSQLNOChangesMade;
        }

        returnMessage += sql;

        if (!isOnlyReport)
        {
            try
            {
                Log.Info("Syncing table " + table.GetTableName() + ": " + sql);
                DB.ExecuteUpdateMultiple(sql, false, table.Get_TrxName());
                DB.Commit(true, table.Get_TrxName());
                var error = CLogger.RetrieveException();
                if (error is null)
                {
                    returnMessage += "<br>" + MSG_SQLSuccessfullyApplied;
                    errorOccured = false;
                }
                else
                {
                    returnMessage += "<br>" + "@Error@ " + MSG_ErrorSynchronizingChanges + " " + error;
                }

                // Remove the old table definition from cache
                POInfo.RemoveFromCache(table.GetTable_ID());
            }
            catch (Exception exception)
            {
                Log.Severe("Manual intervention required: Cannot sync table: " + table.GetTableName());
                returnMessage += "@Error@: " + MSG_ErrorSynchronizingChanges + " " + table.GetTableName();
                returnMessage += "\n" + sql;
                returnMessage += "\n" + exception.Message;
            }

            //  Success. Remove the sync flags from this record
            if (!errorOccured)
            {
                table.MarkSyncComplete();
                //  Update the sync status of the columns
                foreach (var column in table.GetColumns(false))
                {
                    if (onlySyncedIdColumn)
                    {
                        if (column.IsKey())
                        {
                            column.MarkSyncComplete();
                            break;
                        }
                    }
                    else
                    {
                        column.MarkSyncComplete();
                    }
                }
            }
        }

        return returnMessage;
    }
    /// <summary>
    /// Synchronises one column's database definition with the dictionary.
    /// Port of Java <c>MColumn.syncDatabase(Connection, boolean)</c>.
    /// </summary>
    /// <param name="column">column.</param>
    /// <param name="isOnlyReport">when true, only the DDL that would run is reported.</param>
    /// <returns>report/DDL message.</returns>
    public static string SyncColumn(MColumn column, bool isOnlyReport)
    {
        Log.Config("");

        var errorOccured = true;
        var returnMessage = string.Empty;

        // Shouldn't happen - see beforeSave - but in case
        if (column.IsVirtualColumn())
        {
            column.MarkSyncComplete();
            return MSG_CannotSyncVirtualColumn;
        }

        // The table has to be in the cache or a new table will be created
        var table = MTable.Get(column.GetCtx(), column.GetAD_Table_ID());
        if (table is null || table.GetID() == 0)
        {
            throw new global::Adempiere.Exceptions.AdempiereException(
                "@NotFound@ @AD_Table_ID@ " + column.GetAD_Table_ID());
        }

        // Shouldn't happen - see beforeSave
        if (table.IsView())
        {
            column.MarkSyncComplete();
            return MSG_CannotSyncView;
        }

        table.Set_TrxName(column.Get_TrxName());  // otherwise table.getSQLCreate may miss current column

        //  Sync the table
        returnMessage = table.SyncDatabase(isOnlyReport);
        if (returnMessage == MSG_NoSQLNOChangesMade)
        {
            returnMessage = string.Empty;
        }
        else
        {
            returnMessage = table.GetTableName() + ": " + returnMessage + "<br>";
        }

        // Reload in case the table sync changed something.
        column.Load(column.Get_TrxName());

        //  Get the old column name. This could have been set some time ago.
        var oldColumnName = column.GetNameOldValue();
        if (oldColumnName is not null
            && string.Equals(oldColumnName, column.GetColumnName(), StringComparison.OrdinalIgnoreCase))
        {
            // There is no name change
            oldColumnName = null;
        }

        //  The query of database metadata will not see tables or columns changed/added in the current transaction.
        var tableName = table.GetTableName() ?? string.Empty;
        var columnDefault = column.GetDefaultValueSQL();
        var oldColumnExists = false;
        var currentColumnExists = false;
        var currentNotNull = false;
        var currentDataType = default(DbType);
        var currentColumnSize = 0;
        var currentTypeName = string.Empty;
        var currentColumnDefault = string.Empty;

        var isNewTable = !TableExists(tableName);
        if (!isNewTable)
        {
            foreach (var columnInfo in GetColumns(tableName))
            {
                if (oldColumnName is not null
                    && string.Equals(columnInfo.Name, oldColumnName, StringComparison.OrdinalIgnoreCase))
                {
                    oldColumnExists = true;
                }

                if (string.Equals(columnInfo.Name, column.GetColumnName(), StringComparison.OrdinalIgnoreCase))
                {
                    currentColumnExists = true;
                    currentNotNull = columnInfo.NotNull;
                    //	update existing column
                    currentDataType = columnInfo.DataType;
                    currentTypeName = columnInfo.TypeName;
                    currentColumnSize = columnInfo.Size;
                    currentColumnDefault = columnInfo.Default ?? string.Empty;
                }
            }

            // Check if the column is part of the primary key of the table
            var isDatabaseKey = GetPrimaryKeyColumns(tableName)
                .Any(keyColumn => string.Equals(keyColumn, column.GetColumnName(), StringComparison.OrdinalIgnoreCase));
            if (isDatabaseKey && !column.IsKey() && !column.IsParent())
            {
                returnMessage += MSG_ColumnPartOfKeyButNotKeyOrParentInAD + "<br>";
            }
        }

        string? sql;
        //	No existing column
        if (!oldColumnExists && !currentColumnExists)
        {
            returnMessage += MSG_ColumnDoesNotExistAndWillBeAdded + "<br>";
            sql = column.GetSQLAdd(table);
        }
        // Name change or no name change
        else if (oldColumnExists && !currentColumnExists || !oldColumnExists && currentColumnExists)
        {
            //  Update the current column. Check if we really need to do this.
            //  Note that the mandatory column implies the database column should be not null. The default value can be
            //  null, if using a calculated value for example. There may be errors if changing a non mandatory column to
            //  mandatory if the table already has rows with null values in this column. In this case, the null values can
            //  be set to a non null value by setting the default logic to a static value before syncing the column. Then
            //  change the default logic to the calculated equation and sync again.
            var withDefault = !string.IsNullOrEmpty(columnDefault) && columnDefault != "NULL";
            if (oldColumnName is not null)
            {
                returnMessage += MSG_ColumnNameChanged + " " + oldColumnName + " -> " + column.GetColumnName() + "<br>";
            }

            if (!DisplayType.IsSameType(column, currentDataType, currentColumnSize))
            {
                returnMessage += MSG_DataTypeChanged + " " + currentTypeName + "(" + currentColumnSize + ") -> "
                                 + column.GetSQLDataType() + "<br>";
            }

            if (column.IsMandatory() != currentNotNull)
            {
                returnMessage += MSG_ManadatoryValueChanged + " " + currentNotNull + " -> " + column.IsMandatory()
                                 + "<br>";
            }

            if (column.IsMandatory() && withDefault     //  If mandatory with a default, the default should match the database
                && currentColumnDefault is not null
                && !currentColumnDefault.StartsWith(columnDefault!, StringComparison.Ordinal))
            {
                returnMessage += MSG_DefaultValueChanged + " " + currentColumnDefault + " -> " + columnDefault + "<br>";
            }

            sql = oldColumnName is not null
                  || !DisplayType.IsSameType(column, currentDataType, currentColumnSize)
                  || column.IsMandatory() != currentNotNull //  If the column is not mandatory the database column should allow null
                  || (column.IsMandatory() && withDefault   //  If mandatory with a default, the default should match the database
                      && currentColumnDefault is not null
                      && !currentColumnDefault.StartsWith(columnDefault!, StringComparison.Ordinal))
                ? column.GetSQLModify(table, null, column.IsMandatory() != currentNotNull)
                : null;
        }
        // Both exist - which is a problem - so throw an error
        else
        {
            throw new global::Adempiere.Exceptions.AdempiereException(
                Msg.Translate(column.GetCtx(), MSG_SyncErrorColumnAlreadyExists) + " " + oldColumnName + "->"
                + column.GetColumnName());
        }

        var trxName = column.Get_TrxName();
        if (sql is not null)
        {
            returnMessage += "SQL: " + sql;

            if (!isOnlyReport)
            {
                try
                {
                    Log.Info("Syncing column " + column.GetColumnName() + ": " + sql);
                    CLogger.ResetLast();
                    DB.ExecuteUpdateMultiple(sql, false, trxName);
                    DB.Commit(true, trxName);
                    var error = CLogger.RetrieveException();
                    if (error is null)
                    {
                        returnMessage += "<br>" + MSG_SQLSuccessfullyApplied;
                        errorOccured = false;
                    }
                    else
                    {
                        returnMessage += "<br>" + "@Error@ " + MSG_ErrorSyncingColumn + " " + error;
                    }
                }
                catch (Exception exception)
                {
                    Log.Severe("Manual intervention required: Cannot sync column: " + column.GetColumnName());
                    returnMessage += "<br>" + "@Error@: " + MSG_ErrorSyncingColumn + " " + tableName + "."
                                     + column.GetColumnName();
                    returnMessage += "<br>" + exception.Message;
                }

                if (column.GetAD_Table_ID() == MColumnTableId || column.GetAD_Table_ID() == MTableTableId)
                {
                    //  #2428 - Need to explicitly identify the columns in AD_Table and AD_Column
                    Log.Config("There has been a change in the AD_Table or AD_Column structure. Resetting the columns in POInfo");
                    POInfo.ResetPOInfoColumnList();
                }

                // Remove the old table definition from cache
                POInfo.RemoveFromCache(column.GetAD_Table_ID());
            }

            //	Throw message
            if (errorOccured)
            {
                throw new global::Adempiere.Exceptions.DBException(returnMessage);
            }
        }
        else
        {
            returnMessage += MSG_NoSQLNOChangesMade;
        }

        //  Success. Remove the sync flags from this record
        if (!isOnlyReport && !errorOccured)
        {
            column.MarkSyncComplete();
        }

        return returnMessage;
    }

    /// <summary>Physical column facts read from the catalog.</summary>
    /// <param name="Name">column name.</param>
    /// <param name="NotNull">whether the column is NOT NULL.</param>
    /// <param name="DataType">mapped type.</param>
    /// <param name="Size">declared length/precision (0 when not applicable).</param>
    /// <param name="TypeName">database type name.</param>
    /// <param name="Default">column default.</param>
    public readonly record struct ColumnInfo(string Name, bool NotNull, DbType DataType, int Size, string TypeName,
        string? Default);

    /// <summary>
    /// Columns of a table, from the catalog.
    /// Substitute for <c>DatabaseMetaData.getColumns(catalog, schema, tableName, null)</c>.
    /// </summary>
    /// <param name="tableName">table name.</param>
    /// <returns>column facts.</returns>
    public static List<ColumnInfo> GetColumns(string? tableName)
    {
        const string Sql = "SELECT column_name, is_nullable, data_type, character_maximum_length, numeric_precision, "
                           + "column_default FROM information_schema.columns WHERE table_name = ? ORDER BY ordinal_position";
        var columns = new List<ColumnInfo>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, [tableName], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                var notNull = !reader.IsDBNull(1) && string.Equals(reader.GetString(1), "NO", StringComparison.Ordinal);
                var typeName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                var size = !reader.IsDBNull(3)
                    ? Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture)
                    : !reader.IsDBNull(4)
                        ? Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture)
                        : 0;
                var defaultValue = reader.IsDBNull(5) ? null : Convert.ToString(reader.GetValue(5), CultureInfo.InvariantCulture);
                columns.Add(new ColumnInfo(name, notNull, ToDbType(typeName), size, typeName, defaultValue));
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, Sql, exception);
        }

        return columns;
    }

    /// <summary>
    /// Primary-key column names of a table.
    /// Substitute for <c>DatabaseMetaData.getPrimaryKeys</c> (column list).
    /// </summary>
    /// <param name="tableName">table name.</param>
    /// <returns>column names.</returns>
    public static List<string> GetPrimaryKeyColumns(string? tableName)
    {
        const string Sql = "SELECT kcu.column_name FROM information_schema.table_constraints tc "
                           + "JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name "
                           + "AND tc.table_schema = kcu.table_schema "
                           + "WHERE tc.constraint_type = 'PRIMARY KEY' AND tc.table_name = ? "
                           + "ORDER BY kcu.ordinal_position";
        var names = new List<string>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, [tableName], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    names.Add(reader.GetString(0));
                }
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, Sql, exception);
        }

        return names;
    }

    /// <summary>
    /// Maps a catalog type name to the port's <see cref="DbType"/> (the substitute for JDBC
    /// <c>DatabaseMetaData.getColumns(...).getInt("DATA_TYPE")</c>).
    /// </summary>
    /// <param name="typeName">database type name.</param>
    /// <returns>mapped type.</returns>
    private static DbType ToDbType(string typeName)
    {
        var name = typeName.ToLowerInvariant();
        if (name is "integer" or "int4" or "int" or "smallint" or "int2" or "serial" or "bigserial" or "bigint" or "int8")
        {
            return DbType.Int32;
        }

        if (name is "numeric" or "decimal" or "real" or "double precision" or "float4" or "float8" or "money")
        {
            return DbType.Decimal;
        }

        if (name is "timestamp without time zone" or "timestamp with time zone" or "timestamp" or "date"
            or "time without time zone" or "time with time zone" or "time")
        {
            return DbType.DateTime;
        }

        if (name is "boolean" or "bool")
        {
            return DbType.Boolean;
        }

        if (name is "bytea" or "blob")
        {
            return DbType.Binary;
        }

        return DbType.String;
    }

    /// <summary>AD_Table's own table id (Java <c>MTable.Table_ID</c>).</summary>
    private static readonly int MTableTableId = MTable.GetTableID(MTable.Table_Name);

    /// <summary>AD_Column's own table id (Java <c>MColumn.Table_ID</c>).</summary>
    private static readonly int MColumnTableId = MTable.GetTableID(MColumn.Table_Name);
    /// <summary>Logger for the sync engine.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(TableSync));
}
