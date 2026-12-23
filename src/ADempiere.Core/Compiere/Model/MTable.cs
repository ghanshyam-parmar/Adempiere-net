using System.Reflection;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Table dictionary entry.
/// First slice of <c>org.compiere.model.MTable</c>: identity, name, access level and the dictionary flags.
/// </summary>
/// <remarks>
/// Java's generated <c>X_AD_Table</c> supplies the typed getters; here they read the value layer directly.
/// <para>Not ported yet: <c>getColumns</c>/<c>getColumn</c> (need <c>MColumn</c>), <c>createQuery</c> (needs
/// <c>Query</c>), the persistence-class lookup and the DDL/synchronisation helpers.</para>
/// </remarks>
public class MTable : PO
{
    /// <summary>Table name.</summary>
    public const string Table_Name = "AD_Table";

    /// <summary>Column <c>TableName</c>.</summary>
    public const string COLUMNNAME_TableName = "TableName";

    /// <summary>Column <c>AccessLevel</c>.</summary>
    public const string COLUMNNAME_AccessLevel = "AccessLevel";

    /// <summary>Column <c>IsView</c>.</summary>
    public const string COLUMNNAME_IsView = "IsView";

    /// <summary>Column <c>IsChangeLog</c>.</summary>
    public const string COLUMNNAME_IsChangeLog = "IsChangeLog";

    /// <summary>Column <c>IsDeleteable</c>.</summary>
    public const string COLUMNNAME_IsDeleteable = "IsDeleteable";

    /// <summary>Column <c>IsSecurityEnabled</c>.</summary>
    public const string COLUMNNAME_IsSecurityEnabled = "IsSecurityEnabled";

    /// <summary>Column <c>EntityType</c>.</summary>
    public const string COLUMNNAME_EntityType = "EntityType";

    /// <summary>Access level 4 — system only.</summary>
    public const string ACCESSLEVEL_SystemOnly = "4";

    /// <summary>Access level 1 — organization.</summary>
    public const string ACCESSLEVEL_Organization = "1";

    /// <summary>Access level 3 — client and organization.</summary>
    public const string ACCESSLEVEL_ClientPlusOrganization = "3";

    /// <summary>Entity type <c>U</c> — user maintained.</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    private static readonly CCache<int, MTable> Cache = new("MTable", 100, 0);
    private static readonly Dictionary<string, int> TableIdCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTable));
    private List<MColumn>? m_columns;

    /// <summary>Creates a table entry; use the static <c>Get</c> methods.</summary>
    public MTable(IDictionary<string, object?> ctx, int adTableId, string? trxName)
        : base(ctx, adTableId, trxName)
    {
    }

    /// <summary>Creates a table entry from the current row of <paramref name="reader"/>.</summary>
    public MTable(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override POInfo InitPO(IDictionary<string, object?> ctx)
        => POInfo.GetPOInfo(ctx, GetTableID(Table_Name));

    /// <summary>Returns the AD_Table_ID for <paramref name="tableName"/>.</summary>
    public static int GetTableID(string? tableName)
    {
        if (string.IsNullOrEmpty(tableName))
        {
            return 0;
        }

        if (TableIdCache.TryGetValue(tableName!, out var cached))
        {
            return cached;
        }

        var retValue = DB.GetSQLValue(null, "SELECT AD_Table_ID FROM AD_Table WHERE TableName = ?", tableName);
        TableIdCache[tableName!] = retValue;
        return retValue;
    }

    /// <summary>Returns the table entry for <paramref name="adTableId"/>.</summary>
    public static MTable? Get(IDictionary<string, object?> ctx, int adTableId)
    {
        if (adTableId <= 0)
        {
            return null;
        }

        var cached = Cache.Get(adTableId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MTable(ctx, adTableId, null);
        if (retValue.GetID() != 0)
        {
            Cache.Put(adTableId, retValue);
        }

        return retValue;
    }

    /// <summary>Returns the table entry for <paramref name="tableName"/>.</summary>
    public static MTable? Get(IDictionary<string, object?> ctx, string? tableName)
    {
        if (tableName is null)
        {
            return null;
        }

        var tableId = GetTableID(tableName);
        return tableId <= 0 ? null : Get(ctx, tableId);
    }

    /// <summary>Returns the table name for <paramref name="adTableId"/>.</summary>
    public static string? GetTableName(IDictionary<string, object?> ctx, int adTableId)
        => Get(ctx, adTableId)?.GetTableName();

    /// <summary>Clears the table caches (after dictionary changes).</summary>
    public static void ResetCache()
    {
        Cache.Clear();
        TableIdCache.Clear();
    }

    /// <summary>The table name.</summary>
    public string? GetTableName() => Get_ValueAsString(COLUMNNAME_TableName);

    /// <summary>The access level.</summary>
    public string? GetAccessLevel() => Get_ValueAsString(COLUMNNAME_AccessLevel) is { Length: > 0 } value
        ? value
        : ACCESSLEVEL_Organization;

    /// <summary>Whether the table is a view.</summary>
    public bool IsView() => Get_ValueAsString(COLUMNNAME_IsView) == "Y";

    /// <summary>Whether the table keeps a change log.</summary>
    public bool IsChangeLog() => Get_ValueAsString(COLUMNNAME_IsChangeLog) == "Y";

    /// <summary>Whether records can be deleted.</summary>
    public bool IsDeleteable() => Get_ValueAsString(COLUMNNAME_IsDeleteable) == "Y";

    /// <summary>Whether security is enabled.</summary>
    public bool IsSecurityEnabled() => Get_ValueAsString(COLUMNNAME_IsSecurityEnabled) == "Y";

    /// <summary>The entity type.</summary>
    public string? GetEntityType() => Get_ValueAsString(COLUMNNAME_EntityType);

    /// <summary>Returns the columns of this table.</summary>
    public MColumn[] GetColumns(bool requery)
    {
        if (requery)
        {
            m_columns = null;
        }

        var list = GetColumnsAsList(requery);
        return [.. list];
    }

    /// <summary>Returns the columns of this table as a list.</summary>
    public List<MColumn> GetColumnsAsList() => GetColumnsAsList(false);

    /// <summary>Returns the columns of this table as a list, optionally clearing the cache first.</summary>
    public List<MColumn> GetColumnsAsList(bool requery)
    {
        if (requery)
        {
            m_columns = null;
        }

        if (m_columns is not null)
        {
            return m_columns;
        }

        var tableId = GetID();
        m_columns = new Query(GetCtx(), MColumn.Table_Name, "AD_Table_ID=?", Get_TrxName())
            .SetParameters(tableId)
            .SetOrderBy(MColumn.COLUMNNAME_ColumnName)
            .List<MColumn>();

        return m_columns;
    }

    /// <summary>Returns the column with <paramref name="columnName"/>, or <see langword="null"/>.</summary>
    public MColumn? GetColumn(string? columnName)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return null;
        }

        foreach (var column in GetColumns(false))
        {
            if (string.Equals(column.GetColumnName(), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return column;
            }
        }

        return null;
    }

    /// <summary>Creates a query for this table.</summary>
    public Query CreateQuery(string? whereClause, string? trxName) => new(GetCtx(), this, whereClause, trxName);

    /// <inheritdoc />
    public override string ToString() => "MTable[" + GetTableName() + "]";

    /// <summary>The table ID (Java's <c>getTable_ID</c>).</summary>
    public int GetTable_ID() => GetID();

    /// <summary>The key column names.</summary>
    public new string[] GetKeyColumns()
        => [.. GetColumns(false).Where(c => c.IsKey()).Select(c => c.GetColumnName() ?? "")];

    /// <summary>Whether the table has a single key column.</summary>

    /// <summary>Column <c>RequiresSync</c>.</summary>
    public const string COLUMNNAME_RequiresSync = "RequiresSync";

    /// <summary>Column <c>NameOldValue</c>.</summary>
    public const string COLUMNNAME_NameOldValue = "NameOldValue";

    /// <summary>Previous table name, when a rename still has to be synchronised (Java <c>getNameOldValue</c>).</summary>
    /// <returns>previous name or null.</returns>
    public string? GetNameOldValue() => Get_ValueAsString(COLUMNNAME_NameOldValue);

    /// <summary>Whether the table definition still has to be synchronised (Java <c>isRequiresSync</c>).</summary>
    /// <returns>true when a sync is pending.</returns>
    public bool IsRequiresSync() => Get_ValueAsString(COLUMNNAME_RequiresSync) == "Y";

    /// <summary>
    /// Clears the sync flags once the database matches the dictionary (Java <c>markSyncComplete</c>).
    /// </summary>
    public void MarkSyncComplete()
    {
        if (IsRequiresSync() || GetNameOldValue() is not null)
        {
            SetIsDirectLoad(true);
            Set_ValueOfColumn(COLUMNNAME_RequiresSync, false);
            Set_ValueOfColumn(COLUMNNAME_NameOldValue, null);
            SaveEx();
        }
    }

    /// <summary>
    /// Synchronises the table definition with the database (Java <c>MTable.syncDatabase(Connection, boolean)</c>);
    /// the ported engine lives in <see cref="TableSync"/> (see its remarks for the metadata substitution).
    /// </summary>
    /// <param name="isOnlyReport">when true, only report the DDL that would run.</param>
    /// <returns>report/DDL message.</returns>
    public string SyncDatabase(bool isOnlyReport) => TableSync.SyncDatabase(this, isOnlyReport);

    /// <summary>Create-table DDL for this table (Java <c>getSQLCreate</c>).</summary>
    /// <returns>CREATE TABLE statement.</returns>
    public string GetSQLCreate() => TableSync.GetSQLCreate(this);

    /// <summary>Alter-table DDL for a table rename (Java <c>getSQLAlter</c>).</summary>
    /// <param name="oldTableName">previous table name.</param>
    /// <returns>ALTER statements.</returns>
    public string GetSQLAlter(string? oldTableName) => TableSync.GetSQLAlter(this, oldTableName);
    public bool IsSingleKey() => GetKeyColumns().Length == 1;

    /// <summary>Whether this is a translation table.</summary>
    public bool HasTranslation() => (GetTableName() ?? "").EndsWith("_Trl", StringComparison.Ordinal);

    // ---------------------------------------------------------------- PO class resolution (round 56)

    private static readonly Assembly SelfAssembly = typeof(MTable).Assembly;

    private static readonly CCache<string, Type> s_classCache = new("AD_TableClass", 20);

    /// <summary>
    /// Returns the model class for a table, or <see langword="null"/> when the table has none.
    /// </summary>
    /// <remarks>
    /// Deviation: Java resolves classes through the EntityType model packages and its special-name list; the port looks up
    /// the generated <c>X_&lt;Table&gt;</c> class and the hand-ported <c>M&lt;Table&gt;</c> class in this assembly, and
    /// validates the class's <c>Table_Name</c> constant just as Java does.
    /// </remarks>
    public static Type? GetClass(string? tableName)
    {
        // Not supported.
        if (tableName is null || tableName.EndsWith("_Trl", StringComparison.Ordinal))
        {
            return null;
        }

        // Check the cache.
        var cached = s_classCache.Get(tableName);
        if (cached is not null)
        {
            return cached == typeof(object) ? null : cached;
        }

        Type? clazz;
        if (tableName.StartsWith("I_", StringComparison.Ordinal))
        {
            clazz = GetPoClass("Adempiere.Core.Domains.Models.X_" + tableName, tableName);
            if (clazz is null)
            {
                Log.Warning("No class for table: " + tableName);
            }
        }
        else
        {
            clazz = GetPoClass("Compiere.Model.M" + tableName, tableName);
            if (clazz is null)
            {
                //	Java getClass: strip the table prefix (only index < 3, e.g. AD_, A_, C_, M_) and remove the underscores, then try the
                //	hand-ported model class: C_Order -> MOrder, M_InOut -> MInOut, C_BPartner -> MBPartner.
                //	Without this the port resolved every prefixed table to its generated X_ class, so MTable.GetPO never returned the
                //	model class (its logic - DocAction.ProcessIt, validations, defaults - was bypassed; e.g. an order was not a DocAction).
                var className = tableName;
                var underscore = className.IndexOf('_');
                if (underscore > 0 && underscore < 3)
                {
                    className = className.Substring(underscore + 1);
                }

                className = className.Replace("_", string.Empty);
                clazz = GetPoClass("Compiere.Model.M" + className, tableName);

                //	The hand-ported model classes live in several namespaces (Compiere.Model.Documents, .Product, .Acct, ...), so the
                //	class is looked up by its Java name M<class> and by the generated X_<table> it derives from instead of one namespace.
                clazz ??= FindModelClass(className, tableName);
            }

            clazz ??= GetPoClass("Adempiere.Core.Domains.Models.X_" + tableName, tableName);
        }

        // Object.class indicates that no PO class exists for the table.
        s_classCache.Put(tableName, clazz ?? typeof(object));
        return clazz;
    }

    /// <summary>
    /// Finds the hand-ported model class by its Java name <c>M&lt;class&gt;</c> in any namespace, preferring the one derived from the generated
    /// <c>X_&lt;table&gt;</c> class (so its table derivation is right); the class name comes from Java's getClass naming (prefix stripped).
    /// </summary>
    private static Type? FindModelClass(string className, string tableName)
    {
        var modelName = "M" + className;
        var xName = "X_" + tableName;
        Type? nameOnly = null;
        foreach (var type in SelfAssembly.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract || type.Name != modelName)
            {
                continue;
            }

            for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
            {
                if (baseType.Name == xName)
                {
                    return type;
                }
            }

            nameOnly ??= type;
        }

        return nameOnly;
    }

    /// <summary>Resolves a class name and validates it against the table name.</summary>
    private static Type? GetPoClass(string className, string? tableName)
    {
        try
        {
            var clazz = SelfAssembly.GetType(className, throwOnError: false);
            if (clazz is null)
            {
                return null;
            }

            // Validate that the class belongs to the specified table.
            if (tableName is not null)
            {
                var field = clazz.GetField("Table_Name", BindingFlags.Public | BindingFlags.Static);
                var classTableName = field?.GetValue(null)?.ToString();
                if (classTableName is not null && !tableName.Equals(classTableName, StringComparison.Ordinal))
                {
                    Log.Finest("Invalid class for table: " + className + " (tableName=" + tableName
                                     + ", classTableName=" + classTableName + ")");
                    return null;
                }
            }

            return clazz;
        }
        catch (Exception ex)
        {
            Log.Finest("Class not found: " + className + " - " + ex.Message);
            return null;
        }
    }

    /// <summary>Returns the PO with the given ID, or <see langword="null"/>.</summary>
    public PO? GetPO(int recordId, string? trxName)
    {
        var tableName = GetTableName();
        if (recordId != 0 && !IsSingleKey())
        {
            Log.Warning("(id) - Multi-Key " + tableName);
            return null;
        }

        var clazz = GetClass(tableName);
        if (clazz is null)
        {
            Log.Info("Using GenericPO for " + tableName);
            return new GenericPO(tableName!, GetCtx(), recordId, trxName);
        }

        try
        {
            var constructor = clazz.GetConstructor([typeof(IDictionary<string, object?>), typeof(int), typeof(string)]);
            if (constructor is null)
            {
                Log.Warning("No transaction Constructor for " + clazz);
                return null;
            }

            var po = (PO?)constructor.Invoke([GetCtx(), recordId, trxName]);
            if (po is not null && po.GetID() != recordId && recordId > 0)
            {
                return null;
            }

            return po;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "(id) - Table=" + tableName + ", Class=" + clazz, ex);
            return null;
        }
    }

    /// <summary>Returns the PO for the current reader row, or <see langword="null"/>.</summary>
    public PO? GetPO(System.Data.Common.DbDataReader reader, string? trxName)
    {
        var tableName = GetTableName();
        var clazz = GetClass(tableName);
        if (clazz is null)
        {
            Log.Info("Using GenericPO for " + tableName);
            return new GenericPO(tableName!, GetCtx(), reader, trxName);
        }

        try
        {
            var constructor = clazz.GetConstructor(
                [typeof(IDictionary<string, object?>), typeof(System.Data.Common.DbDataReader), typeof(string)]);
            if (constructor is null)
            {
                Log.Severe("(rs) - No reader Constructor for " + clazz);
                return null;
            }

            return (PO?)constructor.Invoke([GetCtx(), reader, trxName]);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "(rs) - Table=" + tableName + ", Class=" + clazz, ex);
            return null;
        }
    }

    /// <summary>Returns the first PO matching the where clause, or <see langword="null"/>.</summary>
    public PO? GetPO(string? whereClause, string? trxName) => GetPO(whereClause, null, trxName);

    /// <summary>Returns the first PO matching the where clause with parameters, or <see langword="null"/>.</summary>
    public PO? GetPO(string? whereClause, object?[]? parameters, string? trxName)
    {
        if (string.IsNullOrEmpty(whereClause))
        {
            return null;
        }

        var info = POInfo.GetPOInfo(GetCtx(), GetID(), trxName);
        if (info is null)
        {
            return null;
        }

        var sql = info.BuildSelect() + " WHERE " + whereClause;

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, trxName);
            using var reader = statement.ExecuteReader();
            return reader.Read() ? GetPO(reader, trxName) : null;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
            return null;
        }
    }
}
