using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Column dictionary entry.
/// First slice of <c>org.compiere.model.MColumn</c>: identity, naming, display type, length and the flag set.
/// </summary>
/// <remarks>
/// Java's generated <c>X_AD_Column</c> supplies the typed getters; here they read the value layer directly.
/// <para>Not ported yet: the DDL/synchronisation helpers, default-value evaluation, reference/lookup creation and the
/// <c>MTable</c> parent constructors.</para>
/// </remarks>
public class MColumn : PO
{
    /// <summary>Table name.</summary>
    public const string Table_Name = "AD_Column";

    /// <summary>Column <c>ColumnName</c>.</summary>
    public const string COLUMNNAME_ColumnName = "ColumnName";

    /// <summary>Column <c>Name</c>.</summary>
    public const string COLUMNNAME_Name = "Name";

    /// <summary>Column <c>AD_Reference_ID</c>.</summary>
    public const string COLUMNNAME_AD_Reference_ID = "AD_Reference_ID";

    /// <summary>Column <c>AD_Reference_Value_ID</c>.</summary>
    public const string COLUMNNAME_AD_Reference_Value_ID = "AD_Reference_Value_ID";

    /// <summary>Column <c>FieldLength</c>.</summary>
    public const string COLUMNNAME_FieldLength = "FieldLength";

    /// <summary>Column <c>IsMandatory</c>.</summary>
    public const string COLUMNNAME_IsMandatory = "IsMandatory";

    /// <summary>Column <c>IsUpdateable</c>.</summary>
    public const string COLUMNNAME_IsUpdateable = "IsUpdateable";

    /// <summary>Column <c>IsKey</c>.</summary>
    public const string COLUMNNAME_IsKey = "IsKey";

    /// <summary>Column <c>IsParent</c>.</summary>
    public const string COLUMNNAME_IsParent = "IsParent";

    /// <summary>Column <c>IsTranslated</c>.</summary>
    public const string COLUMNNAME_IsTranslated = "IsTranslated";

    /// <summary>Column <c>IsEncrypted</c>.</summary>
    public const string COLUMNNAME_IsEncrypted = "IsEncrypted";

    /// <summary>Column <c>IsAllowLogging</c>.</summary>
    public const string COLUMNNAME_IsAllowLogging = "IsAllowLogging";

    /// <summary>Column <c>IsAllowCopy</c>.</summary>
    public const string COLUMNNAME_IsAllowCopy = "IsAllowCopy";

    /// <summary>Column <c>ColumnSQL</c>.</summary>
    public const string COLUMNNAME_ColumnSQL = "ColumnSQL";

    /// <summary>Column <c>DefaultValue</c>.</summary>
    public const string COLUMNNAME_DefaultValue = "DefaultValue";

    /// <summary>Column <c>AD_Table_ID</c>.</summary>
    public const string COLUMNNAME_AD_Table_ID = "AD_Table_ID";

    private static readonly CCache<int, MColumn> Cache = new(Table_Name, 20);

    /// <summary>Creates a column entry; use the static <c>Get</c> methods.</summary>
    public MColumn(IDictionary<string, object?> ctx, int adColumnId, string? trxName)
        : base(ctx, adColumnId, trxName)
    {
    }

    /// <summary>Creates a column entry from the current row of <paramref name="reader"/>.</summary>
    public MColumn(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override POInfo InitPO(IDictionary<string, object?> ctx)
        => POInfo.GetPOInfo(ctx, MTable.GetTableID(Table_Name));

    /// <summary>Returns the cached column with <paramref name="adColumnId"/>.</summary>
    public static MColumn Get(IDictionary<string, object?> ctx, int adColumnId)
    {
        var cached = Cache.Get(adColumnId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MColumn(ctx, adColumnId, null);
        if (retValue.GetID() != 0)
        {
            Cache.Put(adColumnId, retValue);
        }

        return retValue;
    }

    /// <summary>Returns the column name, or <see langword="null"/> when the column does not exist.</summary>
    public static string? GetColumnName(IDictionary<string, object?> ctx, int adColumnId)
    {
        var column = Get(ctx, adColumnId);
        return column.GetID() == 0 ? null : column.GetColumnName();
    }

    /// <summary>Clears the column cache (after dictionary changes).</summary>
    public static void ResetCache() => Cache.Clear();

    /// <summary>The column name.</summary>
    public string? GetColumnName() => Get_ValueAsString(COLUMNNAME_ColumnName);

    /// <summary>The display name.</summary>
    public string? GetName() => Get_ValueAsString(COLUMNNAME_Name);

    /// <summary>The display type (<c>AD_Reference_ID</c>).</summary>
    public int GetAD_Reference_ID() => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_AD_Reference_ID));

    /// <summary>The reference value id.</summary>
    public int GetAD_Reference_Value_ID() => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_AD_Reference_Value_ID));

    /// <summary>The field length.</summary>
    public int GetFieldLength() => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_FieldLength));

    /// <summary>Whether the column is mandatory.</summary>
    public bool IsMandatory() => Get_ValueAsString(COLUMNNAME_IsMandatory) == "Y";

    /// <summary>Whether the column is updateable.</summary>
    public bool IsUpdateable() => Get_ValueAsString(COLUMNNAME_IsUpdateable) == "Y";

    /// <summary>Whether the column is the key.</summary>
    public bool IsKey() => Get_ValueAsString(COLUMNNAME_IsKey) == "Y";

    /// <summary>Whether the column is a parent link.</summary>
    public bool IsParent() => Get_ValueAsString(COLUMNNAME_IsParent) == "Y";

    /// <summary>Whether the column is translated.</summary>
    public bool IsTranslated() => Get_ValueAsString(COLUMNNAME_IsTranslated) == "Y";

    /// <summary>Whether the column is encrypted.</summary>
    public bool IsEncrypted() => Get_ValueAsString(COLUMNNAME_IsEncrypted) == "Y";

    /// <summary>Whether the column allows logging.</summary>
    public bool IsAllowLogging() => Get_ValueAsString(COLUMNNAME_IsAllowLogging) == "Y";

    /// <summary>Whether the column allows copy.</summary>
    public bool IsAllowCopy() => Get_ValueAsString(COLUMNNAME_IsAllowCopy) == "Y";

    /// <summary>Whether the column is part of the identifier (Java <c>isIdentifier()</c>).</summary>
    public bool IsIdentifier() => Get_ValueAsString("IsIdentifier") == "Y";

    /// <summary>Whether the column is a selection column (Java <c>isSelectionColumn()</c>).</summary>
    public bool IsSelectionColumn() => Get_ValueAsString("IsSelectionColumn") == "Y";

    /// <summary>The virtual column SQL.</summary>
    public string? GetColumnSQL() => Get_ValueAsString(COLUMNNAME_ColumnSQL);

    /// <summary>The default value logic.</summary>
    public string? GetDefaultValue() => Get_ValueAsString(COLUMNNAME_DefaultValue);

    /// <summary>The owning table id.</summary>
    public int GetAD_Table_ID() => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_AD_Table_ID));

    /// <summary>Whether this is a virtual (SQL) column.</summary>
    public bool IsVirtualColumn()
    {
        var sql = GetColumnSQL();
        return !string.IsNullOrEmpty(sql) && sql != " " && !sql.StartsWith('(');
    }

    /// <summary>Whether this is a standard ADempiere column.</summary>
    public bool IsStandardColumn()
    {
        var name = GetColumnName();
        return name is not null
               && (name.EndsWith("_ID", StringComparison.Ordinal)
                   || name is "AD_Client_ID" or "AD_Org_ID" or "IsActive" or "Created" or "CreatedBy"
                       or "Updated" or "UpdatedBy");
    }

    /// <inheritdoc />
    public override string ToString() => "MColumn[" + GetColumnName() + "]";

    // ---------------------------------------------------------------- DDL generation (round 55)

    /// <summary>Whether the column belongs to a table being created.</summary>
    private bool m_isNewTable;

    /// <summary>Marks the column as belonging to a new table (set by DDL synchronisation).</summary>
    internal void SetIsNewTable(bool isNewTable) => m_isNewTable = isNewTable;

    /// <summary>The SQL data type of the column.</summary>
    public string GetSQLDataType()
        => DisplayType.GetSQLDataType(GetAD_Reference_ID(), GetColumnName() ?? "", GetFieldLength(), GetAD_Reference_Value_ID());

    /// <summary>The column definition used by <c>ALTER TABLE � ADD</c>.</summary>
    public string? GetSQLDDL()
    {
        if (IsVirtualColumn())
        {
            return null;
        }

        var sql = new System.Text.StringBuilder(GetColumnName())
            .Append(' ').Append(GetSQLDataType());

        // Default.
        sql.Append(" DEFAULT ").Append(GetDefaultValueSQL());

        // Inline constraint.
        if (GetAD_Reference_ID() == DisplayType.YesNo)
        {
            sql.Append(" CHECK (").Append(GetColumnName()).Append(" IN ('Y','N'))");
        }

        // Null.
        if (IsMandatory())
        {
            sql.Append(" NOT NULL");
        }

        return sql.ToString();
    }

    /// <summary>The default value as an SQL literal.</summary>
    internal string? GetDefaultValueSQL()
    {
        var defaultValue = Get_ValueAsString(COLUMNNAME_DefaultValue);
        if (!string.IsNullOrEmpty(defaultValue))
        {
            if (defaultValue!.Contains('@', StringComparison.Ordinal) // No variables
                || defaultValue.StartsWith('#') // No context, e.g. #AD_Client_ID
                || (DisplayType.IsID(GetAD_Reference_ID()) && defaultValue == "-1")) // Not for IDs defaulting to -1
            {
                defaultValue = "NULL";
            }
            else if (DisplayType.IsText(GetAD_Reference_ID())
                     || GetAD_Reference_ID() == DisplayType.List
                     || GetAD_Reference_ID() == DisplayType.YesNo
                     || GetColumnName() is "EntityType" or "AD_Language"
                     || (GetAD_Reference_ID() == DisplayType.Button
                         && !(GetColumnName()?.EndsWith("_ID", StringComparison.Ordinal) ?? false)))
            {
                if (!defaultValue!.StartsWith('\'') && !defaultValue.EndsWith('\''))
                {
                    defaultValue = DB.To_String(defaultValue);
                }
            }
        }
        else
        {
            // Default not defined.
            defaultValue = "NULL";
        }

        return defaultValue;
    }

    /// <summary>The statements needed to add this column to <paramref name="table"/>.</summary>
    public string? GetSQLAdd(MTable table)
    {
        if (IsVirtualColumn())
        {
            return null;
        }

        System.Text.StringBuilder sql;

        // If the table is new or the column can be null, it can be added in one statement.
        if (!IsMandatory() || m_isNewTable)
        {
            sql = new System.Text.StringBuilder("ALTER TABLE ")
                .Append(table.GetTableName())
                .Append(" ADD ").Append(GetSQLDDL());
        }
        else
        {
            // Add the column, set the default in existing rows, then make it mandatory.
            sql = new System.Text.StringBuilder("ALTER TABLE ")
                .Append(table.GetTableName())
                .Append(" ADD ").Append(GetColumnName())
                .Append(' ').Append(GetSQLDataType());

            // Inline constraint.
            if (GetAD_Reference_ID() == DisplayType.YesNo)
            {
                sql.Append(" CHECK (").Append(GetColumnName()).Append(" IN ('Y','N'))");
            }

            sql.Append(DB.SQLSTATEMENT_SEPARATOR);

            // Set the default value for new records.
            var defaultValue = GetDefaultValueSQL();
            sql.Append("ALTER TABLE ")
                .Append(table.GetTableName())
                .Append(" MODIFY ").Append(GetColumnName())
                .Append(' ').Append(GetSQLDataType())
                .Append(" DEFAULT ").Append(defaultValue)
                .Append(DB.SQLSTATEMENT_SEPARATOR);

            // Set the default value in existing records.
            if (!string.IsNullOrEmpty(defaultValue) && defaultValue != "NULL")
            {
                sql.Append("UPDATE ")
                    .Append(table.GetTableName())
                    .Append(" SET ").Append(GetColumnName())
                    .Append('=').Append(defaultValue)
                    .Append(" WHERE ").Append(GetColumnName()).Append(" IS NULL")
                    .Append(DB.SQLSTATEMENT_SEPARATOR);
            }

            // Make the column mandatory.
            sql.Append("ALTER TABLE ")
                .Append(table.GetTableName())
                .Append(" MODIFY ").Append(GetColumnName())
                .Append(" NOT NULL")
                .Append(DB.SQLSTATEMENT_SEPARATOR);
        }

        // Finally add the constraint, if any.
        var constraint = GetConstraint(table.GetTableName() ?? "");
        if (!string.IsNullOrEmpty(constraint))
        {
            sql.Append("ALTER TABLE ")
                .Append(table.GetTableName())
                .Append(" ADD ").Append(constraint);
        }

        return sql.ToString();
    }

    /// <summary>The SQL modify statements for this column.</summary>
    public string? GetSQLModify(MTable table, bool setNullOption)
        => GetSQLModify(table, null, setNullOption);

    /// <summary>The SQL modify statements for this column, optionally renaming it.</summary>
    public string? GetSQLModify(MTable table, string? oldColumnName, bool setNullOption)
    {
        var sql = new System.Text.StringBuilder();
        if (oldColumnName is not null)
        {
            sql = new System.Text.StringBuilder("ALTER TABLE ")
                .Append(table.GetTableName())
                .Append(" RENAME COLUMN ").Append(oldColumnName).Append(" TO ")
                .Append(GetColumnName())
                .Append(DB.SQLSTATEMENT_SEPARATOR);
        }

        // Modifying key columns requires dropping the constraint, so only renames are handled.
        var columnName = GetColumnName() ?? "";
        if (IsKey() || (columnName.EndsWith("_ID", StringComparison.Ordinal)
                               && columnName.Replace("_ID", "", StringComparison.Ordinal) == table.GetTableName()))
        {
            return sql.Length == 0 ? null : sql.ToString();
        }

        var sqlBase = new System.Text.StringBuilder("ALTER TABLE ")
            .Append(table.GetTableName())
            .Append(" MODIFY ").Append(columnName);

        var defaultValue = GetDefaultValueSQL();
        sql.Append(sqlBase).Append(' ').Append(GetSQLDataType())
            .Append(" DEFAULT ").Append(defaultValue);

        // Set null values to the default everywhere the value is currently null.
        if (IsMandatory() && !string.IsNullOrEmpty(defaultValue) && defaultValue != "NULL")
        {
            sql.Append(DB.SQLSTATEMENT_SEPARATOR)
                .Append("UPDATE ")
                .Append(table.GetTableName())
                .Append(" SET ").Append(columnName)
                .Append('=').Append(defaultValue)
                .Append(" WHERE ").Append(columnName).Append(" IS NULL");
        }

        // Null option.
        if (setNullOption)
        {
            sql.Append(DB.SQLSTATEMENT_SEPARATOR)
                .Append(sqlBase)
                .Append(IsMandatory() ? " NOT NULL" : " NULL");
        }

        return sql.ToString();
    }

    /// <summary>The table constraint for this column (primary key only).</summary>
    public string GetConstraint(string tableName)
    {
        if (IsKey())
        {
            var constraintName = tableName.Length > 26 ? tableName[..26] + "_Key" : tableName + "_Key";
            return "CONSTRAINT " + constraintName + " PRIMARY KEY (" + GetColumnName() + ")";
        }

        return "";
    }

    /// <summary>Sets the encrypted flag.</summary>
    public void SetIsEncrypted(bool isEncrypted) => Set_Value(COLUMNNAME_IsEncrypted, isEncrypted ? "Y" : "N");

    /// <summary>The AD_Column_ID of a table column, or 0 (Java's <c>MColumn.getColumn_ID</c>).</summary>
    /// <summary>
    /// Checks whether a column is encrypted (Java static <c>MColumn.isEncrypted(int)</c>).
    /// </summary>
    /// <param name="adColumnId">Column id.</param>
    /// <returns>true when the column is flagged as encrypted.</returns>
    public static bool IsEncrypted(int adColumnId)
        => Get(Env.GetCtx(), adColumnId).IsEncrypted();
    /// <summary>
    /// Returns the id of a column by table and column name, or <c>0</c> when the dictionary has no such column.
    /// Port of Java <c>MColumn.getColumn_ID(String, String)</c>: Java resolves the table first and returns
    /// <c>0</c> when no column row is found, reserving <c>-1</c> for a SQL failure. The ported
    /// <see cref="DB.GetSQLValue"/> returns <c>-1</c> for a missing row as well, so that case is normalised here
    /// (otherwise every <c>!= 0</c> dictionary guard takes the wrong branch).
    /// </summary>
    /// <param name="tableName">table name.</param>
    /// <param name="columnName">column name.</param>
    /// <returns>the <c>AD_Column_ID</c>, <c>0</c> when absent, <c>-1</c> on a SQL failure.</returns>
    public static int GetColumn_ID(string tableName, string columnName)
    {
        var tableId = MTable.GetTableID(tableName);
        if (tableId == 0)
        {
            return 0;
        }

        const string Sql = "SELECT AD_Column_ID FROM AD_Column WHERE AD_Table_ID = ? AND ColumnName = ?";
        try
        {
            var columnId = DB.GetSQLValueEx(null, Sql, tableId, columnName);
            return columnId < 0 ? 0 : columnId;
        }
        catch (Exception exception)
        {
            CLogger.GetCLogger(typeof(MColumn)).Log(LogLevel.Severe, Sql, exception);
            return -1;
        }
    }

    /// <summary>
    /// Java <c>getTable_ID(Properties ctx, int AD_Column_ID, String trxName)</c>: the AD_Table_ID of the column
    /// (0 when the column does not exist).
    /// </summary>
    public static int GetTable_ID(IDictionary<string, object?> ctx, int adColumnId, string? trxName = null)
    {
        _ = ctx;
        var tableId = DB.GetSQLValueEx(trxName, "SELECT AD_Table_ID FROM AD_Column WHERE AD_Column_ID=?", adColumnId);
        return tableId < 0 ? 0 : tableId;
    }

    /// <summary>Column <c>RequiresSync</c> (declared here because the generated base does not emit it).</summary>
    public const string COLUMNNAME_RequiresSync = "RequiresSync";

    /// <summary>Column <c>NameOldValue</c>.</summary>
    public const string COLUMNNAME_NameOldValue = "NameOldValue";

    /// <summary>
    /// Clears the sync flags once the database matches the dictionary (Java <c>MColumn.markSyncComplete</c>).
    /// </summary>
    public string? GetNameOldValue() => Get_ValueAsString(COLUMNNAME_NameOldValue);

    public void MarkSyncComplete()
    {
        if (Get_ValueAsString(COLUMNNAME_RequiresSync) == "Y"
            || Get_ValueAsString(COLUMNNAME_NameOldValue) is not null)
        {
            SetIsDirectLoad(true);
            Set_ValueOfColumn(COLUMNNAME_RequiresSync, false);
            Set_ValueOfColumn(COLUMNNAME_NameOldValue, null);
            SaveEx();
        }
    }

    /// <summary>
    /// Synchronises this column definition with the database (Java <c>MColumn.syncDatabase()</c>);
    /// the ported engine lives in <see cref="TableSync"/> (see its remarks for the metadata substitution).
    /// </summary>
    /// <param name="isOnlyReport">when true, only report the DDL that would run.</param>
    /// <returns>report/DDL message.</returns>
    public string SyncDatabase(bool isOnlyReport) => TableSync.SyncColumn(this, isOnlyReport);

    /// <summary>Synchronises this column definition with the database (Java <c>MColumn.syncDatabase()</c>).</summary>
    /// <returns>report/DDL message.</returns>
    public string SyncDatabase() => SyncDatabase(false);
}
