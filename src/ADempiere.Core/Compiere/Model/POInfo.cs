using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Cached table/column metadata used by <c>PO</c>.
/// Port of <c>org.compiere.model.POInfo</c>.
/// </summary>
/// <remarks>
/// Java builds its column list and then appends every physical column discovered through JDBC
/// <c>DatabaseMetaData.getColumns</c>. Reading the Java code shows those extra columns are consumed in exactly one
/// place — <c>loadAdditionalAttributes</c>, which reads <c>AD_Table.IsIgnoreMigration</c> and
/// <c>AD_Column.IsAllowCopy</c> by name — and that every failure of the metadata call is swallowed, leaving both
/// flags silently <c>false</c>.
/// <para>
/// The port therefore names those two columns directly in the SELECT instead of discovering them. That keeps the
/// behaviour identical on Oracle and PostgreSQL without depending on driver-specific <c>getColumns</c> semantics.
/// Java's note on MySQL receiving the user name as the "schema" is gone: MySQL/MariaDB were dropped at the user's
/// request (Java supports them).
/// </para>
/// <para>
/// Not ported: <c>getColumnLookup(MColumn)</c> (needs <c>Lookup</c>) and <c>validate(int, Object)</c> (needs
/// <c>MColumn</c>/<c>MLookup</c>).
/// </para>
/// </remarks>
public class POInfo
{
    private static readonly CCache<int, POInfo> Cache = new("POInfo", 200);
    private static readonly CCache<string, POInfo> CacheByTableName = new("POInfo_ByTableName", 200);

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(POInfo));

    /// <summary>Default access level, <c>ACCESSLEVEL_Organization</c> in the generated <c>X_AD_Table</c>.</summary>
    private const string DefaultAccessLevel = "1";

    private readonly IDictionary<string, object?> m_ctx;
    private int tableId;
    private string? tableName;
    private string accessLevel = DefaultAccessLevel;
    private POInfoColumn[] columns = [];
    private bool hasKeyColumn;
    private bool isChangeLog;
    private bool isIgnoreMigration;
    private bool isAllowCopy;
    private string? keyColumnName;

    /// <summary>Returns the cached info for <paramref name="adTableId"/>.</summary>
    public static POInfo GetPOInfo(IDictionary<string, object?> ctx, int adTableId)
        => GetPOInfo(ctx, adTableId, null);

    /// <summary>Returns the cached info for <paramref name="adTableId"/>.</summary>
    public static POInfo GetPOInfo(IDictionary<string, object?> ctx, int adTableId, string? trxName)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        var retValue = Cache.Get(adTableId);
        if (retValue is null)
        {
            retValue = new POInfo(ctx, adTableId, baseLanguageOnly: false, trxName);
            if (retValue.GetColumnCount() == 0)
            {
                // May be run before language verification.
                retValue = new POInfo(ctx, adTableId, baseLanguageOnly: true, trxName);
            }
            else
            {
                Cache.Put(adTableId, retValue);
                if (retValue.GetTableName() is { } name)
                {
                    CacheByTableName.Put(name, retValue);
                }
            }
        }

        return retValue;
    }

    private POInfo(IDictionary<string, object?> ctx, int adTableId, bool baseLanguageOnly)
        : this(ctx, adTableId, baseLanguageOnly, null)
    {
    }

    private POInfo(IDictionary<string, object?> ctx, int adTableId, bool baseLanguageOnly, string? trxName)
    {
        m_ctx = ctx;
        tableId = adTableId;
        var baseLanguage = baseLanguageOnly || Env.IsBaseLanguage(m_ctx, "AD_Table");
        LoadInfo(baseLanguage, trxName);
    }

    /// <summary>Clears the cached column list (issue #2428).</summary>
    /// <remarks>The port does not cache the column list separately, so this only drops the table caches.</remarks>
    public static void ResetPOInfoColumnList()
    {
        Cache.Clear();
        CacheByTableName.Clear();
    }

    private void LoadInfo(bool baseLanguage, string? trxName)
    {
        var list = new List<POInfoColumn>(15);
        var sql = new StringBuilder();

        sql.Append("SELECT ").Append(GetPOInfoColumnList(baseLanguage));
        sql.Append(" FROM AD_Table t"
                   + " INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID)"
                   + " LEFT OUTER JOIN AD_Val_Rule vr ON (c.AD_Val_Rule_ID=vr.AD_Val_Rule_ID)"
                   + " INNER JOIN AD_Element e ON (c.AD_Element_ID=e.AD_Element_ID) "
                   + " LEFT OUTER JOIN AD_Ref_Table rt ON (rt.AD_Reference_ID=c.AD_Reference_Value_ID)"
                   + " LEFT OUTER JOIN AD_Column kc ON (kc.AD_Column_ID=rt.AD_Key) ");

        if (!baseLanguage)
        {
            sql.Append("LEFT JOIN AD_Element_Trl etrl ON (e.AD_Element_ID = etrl.AD_Element_ID)");
        }

        sql.Append(tableId <= 0 ? " WHERE t.TableName = ?" : " WHERE t.AD_Table_ID = ?");
        sql.Append(" AND c.IsActive=?");

        var parameters = new List<object?> { tableId <= 0 ? tableName : tableId, "Y" };
        if (!baseLanguage)
        {
            sql.Append(" AND etrl.AD_Language = ?");
            parameters.Add(Env.GetAD_Language(m_ctx));
        }

        try
        {
            using var statement = Compiere.Util.DB.PrepareStatement(sql.ToString(), parameters, trxName);
            using var reader = statement.ExecuteReader();

            while (reader.Read())
            {
                // Column 1 is the table name; it only needs to be read once.
                if (tableName is null)
                {
                    tableName = reader.GetString(0);
                }

                if (tableId <= 0)
                {
                    tableId = reader.GetInt32(22);
                }

                var columnName = reader.GetString(1);
                var adReferenceId = JdbcRead.GetInt(reader, 2);
                var isMandatory = JdbcRead.GetString(reader, 3) == "Y";
                var isUpdateable = JdbcRead.GetString(reader, 4) == "Y";
                var defaultLogic = JdbcRead.GetString(reader, 5);
                var name = JdbcRead.GetString(reader, 6);
                var description = JdbcRead.GetString(reader, 7);
                var adColumnId = JdbcRead.GetInt(reader, 8);
                var isKey = JdbcRead.GetString(reader, 9) == "Y";

                if (isKey)
                {
                    if (hasKeyColumn)
                    {
                        // More than one key column: the table has no single key.
                        keyColumnName = null;
                    }
                    else
                    {
                        keyColumnName = columnName;
                    }
                }

                if (isKey)
                {
                    hasKeyColumn = true;
                }

                var isParent = JdbcRead.GetString(reader, 10) == "Y";
                var adReferenceValueId = JdbcRead.GetInt(reader, 11);
                var validationCode = JdbcRead.GetString(reader, 12);
                var fieldLength = JdbcRead.GetInt(reader, 13);
                var valueMin = JdbcRead.GetString(reader, 14);
                var valueMax = JdbcRead.GetString(reader, 15);
                var isTranslated = JdbcRead.GetString(reader, 16) == "Y";
                accessLevel = JdbcRead.GetString(reader, 17) ?? DefaultAccessLevel;
                var columnSql = JdbcRead.GetString(reader, 18);
                var isEncrypted = JdbcRead.GetString(reader, 19) == "Y";
                var isAllowLogging = JdbcRead.GetString(reader, 20) == "Y";
                isChangeLog = JdbcRead.GetString(reader, 21) == "Y";

                // Java read these two by name through ResultSetMetaData; here they are explicit columns.
                isAllowCopy = JdbcRead.GetString(reader, 23) == "Y";
                isIgnoreMigration = JdbcRead.GetString(reader, 24) == "Y";

                var keyColumnReferenceId = JdbcRead.GetInt(reader, 25);

                list.Add(new POInfoColumn(
                    adColumnId, columnName, columnSql, adReferenceId,
                    isMandatory, isUpdateable,
                    defaultLogic, name, description,
                    isKey, isParent,
                    adReferenceValueId, validationCode,
                    fieldLength, valueMin, valueMax,
                    isTranslated, isEncrypted,
                    isAllowLogging,
                    isAllowCopy,
                    trxName, keyColumnReferenceId));
            }
        }
        catch (Exception ex)
        {
            // Java logs and continues with an empty column list; GetPOInfo then retries in base language.
            Log.Log(LogLevel.Severe, "loadInfo", ex);
        }

        columns = [.. list];
    }

    /// <summary>Returns the explicit SELECT list (no <c>*</c>: see issue #2428).</summary>
    private static string GetPOInfoColumnList(bool baseLanguage)
    {
        var columnList = new StringBuilder("t.TableName, "
                                           + "c.ColumnName, "
                                           + "c.AD_Reference_ID,"
                                           + "c.IsMandatory, "
                                           + "c.IsUpdateable, "
                                           + "c.DefaultValue, ");

        if (baseLanguage)
        {
            columnList.Append("e.Name, e.Description, ");
        }
        else
        {
            columnList.Append("COALESCE(etrl.Name, e.Name) AS Name, COALESCE(etrl.Description, e.Description) AS Description, ");
        }

        columnList.Append("c.AD_Column_ID, "
                          + "c.IsKey, "
                          + "c.IsParent, "
                          + "c.AD_Reference_Value_ID, "
                          + "vr.Code, "
                          + "c.FieldLength, "
                          + "c.ValueMin, "
                          + "c.ValueMax, "
                          + "c.IsTranslated, "
                          + "t.AccessLevel, "
                          + "c.ColumnSQL, "
                          + "c.IsEncrypted, "
                          + "c.IsAllowLogging, "
                          + "t.IsChangeLog, "
                          + "t.AD_Table_ID, ");

        // Java obtained these two through JDBC metadata; naming them here is what keeps every database consistent.
        columnList.Append("c.IsAllowCopy, ");

        // SQLite reports the column through PRAGMA; Oracle/PostgreSQL through their catalog views.
        // A missing optional column would break every query, so the caller can drop it via HasIgnoreMigrationColumn.
        columnList.Append(HasIgnoreMigrationColumn()
            ? "t.IsIgnoreMigration, "
            : "'' AS IsIgnoreMigration, ");

        columnList.Append("kc.AD_Reference_ID AS KeyColumnReference_ID");

        return columnList.ToString();
    }

    /// <summary>
    /// Returns whether <c>AD_Table.IsIgnoreMigration</c> exists in this database.
    /// </summary>
    /// <remarks>
    /// The column was added by a migration; the port tolerates its absence so an older dictionary still loads, which
    /// Java handled implicitly through metadata discovery.
    /// </remarks>
    private static bool HasIgnoreMigrationColumn()
    {
        try
        {
            var provider = Compiere.Util.DB.GetConnectionProvider();
            if (provider is null)
            {
                return true;
            }

            using var connection = Compiere.Util.DB.GetConnectionRW();
            using var command = connection.CreateCommand("SELECT IsIgnoreMigration FROM AD_Table WHERE 1=0");
            using var reader = command.ExecuteReader();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("POInfo[TableName=").Append(tableName).Append("]");
        return sb.ToString();
    }

    /// <summary>Returns a description of the column at <paramref name="index"/>.</summary>
    public string ToString(int index)
        => columns[index].ToString();

    /// <summary>The table name.</summary>
    public string? GetTableName() => tableName;

    /// <summary>The AD_Table_ID.</summary>
    public int GetAD_Table_ID() => tableId;

    /// <summary>Whether migration logging is ignored.</summary>
    public bool IsIgnoreMigration() => isIgnoreMigration;

    /// <summary>Whether the table has at least one key column.</summary>
    public bool HasKeyColumn() => hasKeyColumn;

    /// <summary>The access level.</summary>
    public string GetAccessLevel() => accessLevel;

    /// <summary>The number of columns.</summary>
    public int GetColumnCount() => columns.Length;

    /// <summary>Returns the column index for <paramref name="columnName"/>, or -1.</summary>
    public int GetColumnIndex(string? columnName)
    {
        if (columnName is null)
        {
            return -1;
        }

        for (var i = 0; i < columns.Length; i++)
        {
            if (columnName.Equals(columns[i].ColumnName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Returns the column index for <paramref name="adColumnId"/>, or -1.</summary>
    public int GetColumnIndex(int adColumnId)
    {
        for (var i = 0; i < columns.Length; i++)
        {
            if (adColumnId == columns[i].AD_Column_ID)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Returns the AD_Column_ID for <paramref name="columnName"/>, or 0.</summary>
    public int GetAD_Column_ID(string? columnName)
    {
        var index = GetColumnIndex(columnName);
        return index < 0 ? 0 : columns[index].AD_Column_ID;
    }

    /// <summary>Returns the column at <paramref name="index"/>.</summary>
    public POInfoColumn GetColumn(int index) => columns[index];

    /// <summary>Returns the column name at <paramref name="index"/>.</summary>
    public string? GetColumnName(int index) => columns[index].ColumnName;

    /// <summary>Returns the virtual column SQL at <paramref name="index"/> (Java's raw <c>ColumnSQL</c>, without alias).</summary>
    public string? GetColumnSQL(int index) => columns[index].ColumnSQL;

    /// <summary>
    /// Returns the expression to select for the column at <paramref name="index"/> (Java's <c>getColumnSQL</c>): the
    /// dictionary's SQL expression aliased back to the column name for a SQL column, otherwise the plain column name.
    /// </summary>
    /// <param name="index">the column index.</param>
    /// <summary>
    /// PostgreSQL reserved words that appear as dictionary column names and must be quoted in SQL.
    /// </summary>
    /// <remarks>
    /// Java ran on Oracle, where the dictionary column <c>AD_Workflow.Limit</c> is legal unquoted. PostgreSQL treats <c>LIMIT</c> as a
    /// keyword, so <c>SELECT …,Limit,… FROM AD_Workflow</c> failed with <c>42601 syntax error at or near "Limit"</c>. The select/insert/
    /// update builders quote such a name with double quotes, which is how it is stored (lower case, unquoted) and matches the column.
    /// </remarks>
    private static readonly HashSet<string> ReservedColumnNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Limit",
        "User",
        "Order",
        "Check",
        "Default",
        "Comment",
        "Position",
        "Time",
        "Year",
        "Month",
        "Day",
        "Case",
        "Desc",
        "Group",
    };

    /// <summary>Quotes a column name when it is a PostgreSQL reserved word (see <see cref="ReservedColumnNames"/>).</summary>
    /// <param name="columnName">the dictionary column name.</param>
    /// <returns>the SQL identifier, quoted when required.</returns>
    public static string QuoteColumnName(string? columnName)
        => string.IsNullOrEmpty(columnName) ? string.Empty
            //	PostgreSQL folds unquoted identifiers to lower case, and this schema was created with unquoted DDL — the physical
            //	column is "limit", so the quoted form must be lower case too (quoting "Limit" fails with 42703).
            : ReservedColumnNames.Contains(columnName) ? "\"" + columnName.ToLowerInvariant() + "\"" : columnName;


    /// <returns>the select-list expression.</returns>
    public string? GetSelectColumnSQL(int index)
    {
        if (index < 0 || index >= columns.Length)
        {
            return null;
        }

        var columnSql = columns[index].ColumnSQL;
        return string.IsNullOrEmpty(columnSql) || columnSql == " "
            ? QuoteColumnName(columns[index].ColumnName)
            : columnSql + " AS " + QuoteColumnName(columns[index].ColumnName);
    }

    /// <summary>
    /// Returns whether the column at <paramref name="index"/> is virtual (Java's <c>isVirtualColumn</c>: the dictionary defines
    /// a <c>ColumnSQL</c> expression for it).
    /// </summary>
    /// <remarks>
    /// Java's test is exactly <c>ColumnSQL != null &amp;&amp; ColumnSQL.length() &gt; 0</c>. The port had added an
    /// <c>!StartsWith('(')</c> exception which misclassified SQL expressions that are parenthesised — such as
    /// <c>AD_User.HasRole</c> (<c>(CASE WHEN (SELECT count(*) …) THEN 'Y' ELSE 'N' END)</c>) — as physical columns, so
    /// <see cref="BuildSelect"/> emitted <c>HasRole</c> in the select list and PostgreSQL failed with
    /// <c>column "hasrole" does not exist</c>.
    /// </remarks>
    public bool IsVirtualColumn(int index)
    {
        if (index < 0 || index >= columns.Length)
        {
            return true;
        }

        var sql = columns[index].ColumnSQL;
        return !string.IsNullOrEmpty(sql) && sql != " ";
    }

    /// <summary>Returns the label at <paramref name="index"/>.</summary>
    public string? GetColumnLabel(int index) => columns[index].ColumnLabel;

    /// <summary>Returns the description at <paramref name="index"/>.</summary>
    public string? GetColumnDescription(int index) => columns[index].ColumnDescription;

    /// <summary>Returns the CLR class of the column at <paramref name="index"/>.</summary>
    public Type? GetColumnClass(int index) => columns[index].ColumnClass;

    /// <summary>Returns the display type at <paramref name="index"/>.</summary>
    public int GetColumnDisplayType(int index) => columns[index].DisplayType;

    /// <summary>Returns the default logic at <paramref name="index"/>.</summary>
    public string? GetDefaultLogic(int index) => columns[index].DefaultLogic;

    /// <summary>Returns whether the column at <paramref name="index"/> is mandatory.</summary>
    public bool IsColumnMandatory(int index) => columns[index].IsMandatory;

    /// <summary>Returns the reference value id at <paramref name="index"/>.</summary>
    public int GetColumnReferenceValueId(int index) => columns[index].AD_Reference_Value_ID;

    /// <summary>Returns whether the column at <paramref name="index"/> is updateable.</summary>
    public bool IsColumnUpdateable(int index) => columns[index].IsUpdateable;

    /// <summary>Sets the updateable flag of the column at <paramref name="index"/>.</summary>
    public void SetColumnUpdateable(int index, bool updateable) => columns[index].IsUpdateable = updateable;

    /// <summary>Sets the updateable flag on every column.</summary>
    public void SetUpdateable(bool updateable)
    {
        foreach (var column in columns)
        {
            column.IsUpdateable = updateable;
        }
    }

    /// <summary>Returns whether the column at <paramref name="index"/> is a lookup.</summary>
    public bool IsColumnLookup(int index) => Compiere.Util.DisplayType.IsLookup(columns[index].DisplayType);

    /// <summary>Returns whether the column at <paramref name="index"/> is the key.</summary>
    public bool IsKey(int index) => columns[index].IsKey;

    /// <summary>Returns whether the column at <paramref name="index"/> is a parent link.</summary>
    public bool IsColumnParent(int index) => columns[index].IsParent;

    /// <summary>Returns whether the column at <paramref name="index"/> is translated.</summary>
    public bool IsColumnTranslated(int index) => columns[index].IsTranslated;

    /// <summary>Returns whether the table is translated.</summary>
    public bool IsTranslated()
    {
        foreach (var column in columns)
        {
            if (column.IsTranslated)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns whether the column at <paramref name="index"/> is encrypted.</summary>
    public bool IsEncrypted(int index) => columns[index].IsEncrypted;

    /// <summary>Returns whether the column at <paramref name="index"/> allows logging.</summary>
    public bool IsAllowLogging(int index) => columns[index].IsAllowLogging;

    /// <summary>Returns whether the column at <paramref name="index"/> allows copy.</summary>
    public bool IsAllowCopy(int index) => columns[index].IsAllowCopy;

    /// <summary>Returns the field length at <paramref name="index"/>.</summary>
    public int GetFieldLength(int index) => columns[index].FieldLength;

    /// <summary>Returns the field length of <paramref name="columnName"/>, or 0.</summary>
    public int GetFieldLength(string columnName)
        => GetColumnIndex(columnName) is var index and >= 0 ? columns[index].FieldLength : 0;

    /// <summary>Returns the key column name, or <see langword="null"/> for a multi-key table.</summary>
    public string? GetKeyColumnName() => keyColumnName;

    /// <summary>
    /// Builds the <c>SELECT</c> for the table (Java's <c>buildSelect</c>): every column is selected, virtual ones through their
    /// dictionary SQL expression aliased to the column name, so the positional indices used by
    /// <see cref="PO.Get_Value(int)"/> stay aligned with the model.
    /// </summary>
    /// <returns>the select statement without a <c>WHERE</c> clause.</returns>
    public string BuildSelect()
    {
        var sql = new StringBuilder("SELECT ");
        for (var i = 0; i < columns.Length; i++)
        {
            //	Java: `if (isLazyLoading(i)) continue;`
            if (columns[i].IsLazyLoading)
            {
                continue;
            }

            if (sql.Length > "SELECT ".Length)
            {
                sql.Append(',');
            }

            sql.Append(GetSelectColumnSQL(i));	//	Normal and virtual column
        }

        sql.Append(" FROM ").Append(tableName);
        return sql.ToString();
    }

    /// <summary>Returns whether the table keeps a change log.</summary>
    public bool IsChangeLog() => isChangeLog;

    /// <summary>Removes a table definition from the cache (Java <c>POInfo.removeFromCache</c>).</summary>
    /// <param name="tableId">table id.</param>
    public static void RemoveFromCache(int tableId)
    {
        try
        {
            var field = typeof(POInfo).GetField("Cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            switch (field?.GetValue(null))
            {
                case CCache<int, POInfo> cache:
                    cache.Remove(tableId);
                    break;
                case System.Collections.IDictionary dictionary:
                    dictionary.Remove(tableId);
                    break;
            }
        }
        catch (Exception)
        {
            //	Cache removal is best effort in Java too (a stale entry is rebuilt on next access).
        }
    }
}
