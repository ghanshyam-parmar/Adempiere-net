using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Persistent-object base class.
/// First slice of the port of <c>org.compiere.model.PO</c>.
/// </summary>
/// <remarks>
/// This slice covers the value layer and single-key loading:
/// constructors, <c>get_Value</c>/<c>set_Value</c>, change tracking, column helpers and <c>load</c> by key.
/// <para>Not ported yet (each needs classes that do not exist):</para>
/// <list type="bullet">
/// <item><c>save</c>/<c>delete</c> and the whole write path, which need model validation, cached tables,
/// sequences and change logging;</item>
/// <item><c>loadDefaults</c> (default-value evaluation), <c>loadComplete</c> (triggers/attachments) and
/// <c>setKeyInfo</c>'s sequence assignment for new records;</item>
/// <item>attachments, custom columns, accounting columns, replication and the <c>ResultSet</c> constructor
/// overload with a pre-positioned reader is provided, but the transaction/validation hooks are not.</item>
/// </list>
/// </remarks>
public abstract class PO : Evaluatee
{
    /// <summary>Sentinel for an SQL NULL in the value arrays (Java's <c>Null.NULL</c>).</summary>
    protected static readonly object NullValue = new();

    /// <summary>Access level: system only.</summary>
    public const int ACCESSLEVEL_SYSTEM = 4;

    /// <summary>Access level: client.</summary>
    public const int ACCESSLEVEL_CLIENT = 2;

    /// <summary>Access level: organization.</summary>
    public const int ACCESSLEVEL_ORG = 1;

    /// <summary>Access level: all.</summary>
    public const int ACCESSLEVEL_ALL = 7;

    /// <summary>Access level: system + client.</summary>
    public const int ACCESSLEVEL_SYSTEMCLIENT = 6;

    /// <summary>Access level: client + organization.</summary>
    public const int ACCESSLEVEL_CLIENTORG = 3;

    private static readonly CLogger StaticLog = CLogger.GetCLogger(typeof(PO));

    /// <summary>Context.</summary>
    protected IDictionary<string, object?> p_ctx;

    /// <summary>Model info.</summary>
    protected POInfo? p_info;

    private object?[]? m_oldValues;
    private object?[]? m_newValues;
    private object?[] m_IDs = [0];
    private string[]? m_KeyColumns;
    private bool m_createNew;
    private bool m_isReplication;
    private int m_idOld;
    private string? m_trxName;
    private bool isDirectLoad;

    /// <summary>Creates an empty persistent object.</summary>
    protected PO(IDictionary<string, object?> ctx)
        : this(ctx, 0, null, null)
    {
    }

    /// <summary>Creates and loads an existing object.</summary>
    protected PO(IDictionary<string, object?> ctx, int id, string? trxName)
        : this(ctx, id, trxName, null)
    {
    }

    /// <summary>Creates and loads an existing object from the current row of <paramref name="reader"/>.</summary>
    protected PO(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName)
        : this(ctx, 0, trxName, reader)
    {
    }

    /// <summary>Creates the object, loading it by id or from <paramref name="reader"/>.</summary>
    protected PO(IDictionary<string, object?> ctx, int id, string? trxName, System.Data.Common.DbDataReader? reader)
    {
        p_ctx = ctx ?? throw new ArgumentException("No Context");
        m_trxName = trxName;

        p_info = InitPO(ctx);
        if (p_info?.GetTableName() is null)
        {
            throw new ArgumentException("Invalid PO Info - " + p_info);
        }

        var size = p_info.GetColumnCount();
        m_oldValues = new object?[size];
        m_newValues = new object?[size];

        if (reader is not null)
        {
            Load(reader); // Will not have virtual columns.
        }
        else
        {
            Load(id, trxName);
        }
    }

    /// <summary>Returns the table metadata for this object; implemented by the generated model classes.</summary>
    protected abstract POInfo InitPO(IDictionary<string, object?> ctx);

    /// <summary>Whether this record was created (not loaded from the database).</summary>
    public bool IsNewRecord() => m_createNew;

    /// <summary>Whether this object was loaded directly, e.g. from a migration.</summary>
    public bool IsDirectLoad() => isDirectLoad;

    /// <summary>Sets the direct-load flag.</summary>
    public void SetIsDirectLoad(bool directLoad) => isDirectLoad = directLoad;

    /// <summary>The table name.</summary>
    public string? Get_TableName() => p_info?.GetTableName();

    /// <summary>The AD_Table_ID.</summary>
    public int Get_Table_ID() => p_info?.GetAD_Table_ID() ?? 0;

    /// <summary>The key column names.</summary>
    public string[] GetKeyColumns()
    {
        if (m_KeyColumns is null)
        {
            SetKeyInfo();
        }

        return m_KeyColumns ?? [];
    }

    /// <summary>The ID before the last change (Java's <c>get_IDOld</c>).</summary>
    public int Get_IDOld() => m_idOld;

    /// <summary>The record ID (single-key tables).</summary>
    public int GetID() => m_IDs.Length > 0 && m_IDs[0] is int value ? value : 0;

    /// <summary>The context.</summary>
    public IDictionary<string, object?> GetCtx() => p_ctx;

    /// <summary>The number of columns.</summary>
    public int GetColumnCount() => p_info?.GetColumnCount() ?? 0;

    /// <summary>Returns the column index for <paramref name="columnName"/>, or -1.</summary>
    public int GetColumnIndex(string? columnName) => p_info?.GetColumnIndex(columnName) ?? -1;

    /// <summary>Returns the value at <paramref name="index"/>.</summary>
    public object? Get_Value(int index)
    {
        if (index < 0 || index >= GetColumnCount() || m_newValues is null || m_oldValues is null)
        {
            StaticLog.Log(LogLevel.Warning, "Index invalid - " + index);
            return null;
        }

        var newValue = m_newValues[index];
        if (newValue is not null)
        {
            return ReferenceEquals(newValue, NullValue) ? null : newValue;
        }

        var oldValue = m_oldValues[index];
        if (oldValue is not null)
        {
            return ReferenceEquals(oldValue, NullValue) ? null : oldValue;
        }

        return null;
    }

    /// <summary>Returns the value of <paramref name="columnName"/>.</summary>
    public object? Get_Value(string? columnName)
    {
        var index = GetColumnIndex(columnName);
        return index < 0 ? null : Get_Value(index);
    }

    /// <summary>Returns the value of <paramref name="variableName"/> as text (<see cref="Evaluatee"/>).</summary>
    public string? Get_ValueAsString(string? variableName)
    {
        var value = Get_Value(variableName);
        return value?.ToString() ?? "";
    }

    /// <summary>Returns the value of the column with <paramref name="adColumnId"/>.</summary>
    public object? Get_ValueOfColumn(int adColumnId)
    {
        var index = p_info?.GetColumnIndex(adColumnId) ?? -1;
        if (index < 0)
        {
            StaticLog.Log(LogLevel.Warning, "Not found - AD_Column_ID=" + adColumnId);
            return null;
        }

        return Get_Value(index);
    }

    /// <summary>Returns new - old, or <see langword="null"/> when not numeric / not changed.</summary>
    public object? Get_ValueDifference(int index)
    {
        if (index < 0 || index >= GetColumnCount() || m_newValues is null || m_oldValues is null)
        {
            StaticLog.Log(LogLevel.Warning, "Index invalid - " + index);
            return null;
        }

        var newValue = m_newValues[index];
        if (newValue is null || ReferenceEquals(newValue, NullValue))
        {
            return null;
        }

        var oldValue = m_oldValues[index];
        if (oldValue is null || ReferenceEquals(oldValue, NullValue))
        {
            return newValue;
        }

        if (newValue is decimal newDecimal && oldValue is decimal oldDecimal)
        {
            return newDecimal - oldDecimal;
        }

        if (newValue is int newInt && oldValue is int oldInt)
        {
            return newInt - oldInt;
        }

        StaticLog.Warning("Invalid type - New=" + newValue);
        return null;
    }

    /// <summary>Returns new - old for <paramref name="columnName"/>.</summary>
    public object? Get_ValueDifference(string? columnName)
    {
        var index = GetColumnIndex(columnName);
        if (index < 0)
        {
            StaticLog.Log(LogLevel.Warning, "Column not found - " + columnName);
            return null;
        }

        return Get_ValueDifference(index);
    }

    /// <summary>Sets a value by column name, ignoring the updateable check.</summary>
    public void Set_ValueOfColumn(string? columnName, object? value)
    {
        var index = GetColumnIndex(columnName);
        if (index < 0 || m_newValues is null)
        {
            StaticLog.Log(LogLevel.Warning, "Column not found - " + columnName);
            return;
        }

        m_newValues[index] = value ?? NullValue;
    }

    /// <summary>Sets a value by column name, ignoring the updateable check, returning success.</summary>
    public bool Set_ValueOfColumnReturningBoolean(string? columnName, object? value)
    {
        var index = GetColumnIndex(columnName);
        if (index < 0 || m_newValues is null)
        {
            return false;
        }

        m_newValues[index] = value ?? NullValue;
        return true;
    }

    /// <summary>Returns the integer value of <paramref name="index"/>, or 0.</summary>
    public int Get_ValueAsInt(int index) => Get_Value(index) is { } value ? Convert.ToInt32(value, CultureInfo.InvariantCulture) : 0;

    /// <summary>Returns the decimal value of <paramref name="index"/>, or <see langword="null"/>.</summary>
    public decimal? Get_ValueAsDecimal(int index) => Get_Value(index) switch
    {
        null => null,
        decimal value => value,
        _ => Convert.ToDecimal(Get_Value(index), CultureInfo.InvariantCulture),
    };

    /// <summary>Returns the date value of <paramref name="index"/>, or <see langword="null"/>.</summary>
    public DateTime? Get_ValueAsDateTime(int index) => Get_Value(index) switch
    {
        null => null,
        DateTime value => value,
        _ => Convert.ToDateTime(Get_Value(index), CultureInfo.InvariantCulture),
    };

    /// <summary>Returns the string value of <paramref name="index"/> (Java's <c>get_ValueAsString</c>).</summary>
    public string? Get_ValueAsString(int index) => Get_Value(index)?.ToString();

    /// <summary>Returns the flag at <paramref name="index"/>; ADempiere stores <c>"Y"</c>/<c>"N"</c>.</summary>
    public bool Get_ValueAsBool(int index) => Get_Value(index) switch
    {
        null => false,
        bool value => value,
        string value => value == "Y",
        _ => Convert.ToBoolean(Get_Value(index), CultureInfo.InvariantCulture),
    };

    /// <summary>Returns the byte array at <paramref name="index"/>, or <see langword="null"/>.</summary>
    public byte[]? Get_ValueAsBytes(int index) => Get_Value(index) as byte[];

    /// <summary>Returns the original value at <paramref name="index"/>.</summary>
    public object? Get_ValueOld(int index)
    {
        if (index < 0 || index >= GetColumnCount() || m_oldValues is null)
        {
            return null;
        }

        var oldValue = m_oldValues[index];
        return oldValue is null || ReferenceEquals(oldValue, NullValue) ? null : oldValue;
    }

    /// <summary>Returns the original value of <paramref name="columnName"/>.</summary>
    public object? Get_ValueOld(string? columnName)
    {
        var index = GetColumnIndex(columnName);
        return index < 0 ? null : Get_ValueOld(index);
    }

    /// <summary>Returns whether the value at <paramref name="index"/> changed.</summary>
    public bool Is_ValueChanged(int index)
    {
        if (index < 0 || index >= GetColumnCount())
        {
            return false;
        }

        var newValue = m_newValues?[index];
        if (newValue is null)
        {
            return false;
        }

        return !Equals(newValue, m_oldValues?[index]);
    }

    /// <summary>Returns whether the value of <paramref name="columnName"/> changed.</summary>
    public bool Is_ValueChanged(string? columnName)
    {
        var index = GetColumnIndex(columnName);
        return index >= 0 && Is_ValueChanged(index);
    }

    /// <summary>Sets a value by column name, honouring updateability and mandatory rules.</summary>
    protected bool Set_Value(string columnName, object? value)
    {
        if (value is string && columnName == "WhereClause"
            && value.ToString()!.Contains("=NULL", StringComparison.OrdinalIgnoreCase))
        {
            StaticLog.Warning("Invalid Null Value - " + columnName + "=" + value);
        }

        //	Port-only guard: the editor layer keeps Java's "unset" sentinel (new Object()) as a plain object; it must never reach
        //	the database (it produced a BOOLEAN Npgsql parameter for an integer column: "Unable to cast Object to Boolean").
        if (value is not null && value.GetType() == typeof(object))
        {
            StaticLog.Log(LogLevel.Severe, "Set_Value(" + columnName + ") got the unset sentinel (new object()) - treated as null"
                                      + Environment.NewLine + Environment.StackTrace);
            value = null;
        }

        var index = GetColumnIndex(columnName);
        if (index < 0)
        {
            StaticLog.Log(LogLevel.Severe, "Column not found - " + columnName);
            return false;
        }

        return Set_Value(index, value);
    }

    /// <summary>Sets a value by index, honouring updateability and mandatory rules.</summary>
    protected bool Set_Value(int index, object? value)
    {
        if (p_info is null || m_newValues is null || index < 0 || index >= GetColumnCount())
        {
            StaticLog.Log(LogLevel.Warning, "Index invalid - " + index);
            return false;
        }

        var columnName = p_info.GetColumnName(index);
        var colInfo = " - " + columnName;

        //	Port-only guard: Java's editor layer uses "new Object()" as the "no value yet" sentinel and never stores it in the model;
        //	the port let it through, which made a BOOLEAN Npgsql parameter out of it for an integer column
        //	("Unable to cast object of type 'System.Object' to type 'System.Boolean'" when saving C_BPartner).
        if (value is not null && value.GetType() == typeof(object))
        {
            StaticLog.Log(LogLevel.Severe, "Set_Value(" + columnName + ") got the unset sentinel (new object()) - treated as null"
                                          + Environment.NewLine + Environment.StackTrace);
            value = null;
        }

        if (p_info.IsVirtualColumn(index))
        {
            StaticLog.Log(LogLevel.Warning, "Virtual Column" + colInfo);
            return false;
        }

        if (!p_info.IsColumnUpdateable(index) && !IsNewRecord())
        {
            colInfo += " - NewValue=" + value + " - OldValue=" + Get_Value(index);
            StaticLog.Log(LogLevel.Warning, "Column not updateable" + colInfo);
            return false;
        }

        if (value is null)
        {
            if (p_info.IsColumnMandatory(index))
            {
                throw new ArgumentException(columnName + " is mandatory.");
            }

            m_newValues[index] = NullValue;
            return true;
        }

        m_newValues[index] = value;
        return true;
    }

    /// <summary>Sets a value without the updateable check (Java's <c>set_ValueNoCheck</c>).</summary>
    protected bool Set_ValueNoCheck(string columnName, object? value)
    {
        var index = GetColumnIndex(columnName);
        if (index < 0 || m_newValues is null)
        {
            return false;
        }

        m_newValues[index] = value ?? NullValue;
        return true;
    }

    /// <summary>Loads the record with <paramref name="id"/>.</summary>
    protected void Load(int id, string? trxName)
    {
        if (id > 0)
        {
            m_idOld = id;
            SetKeyInfo();
            m_IDs = [id];
            Load(trxName);
        }
        else
        {
            // loadDefaults() and sequence assignment are not ported yet.
            LoadDefaults();
            m_createNew = true;
            SetKeyInfo();
        }
    }

    /// <summary>Applies the standard defaults to a new record.</summary>
    protected void LoadDefaults() => SetStandardDefaults();

    /// <summary>
    /// Sets client, organization, created/updated, <c>*By</c>, <c>IsActive</c> and the key column defaults.
    /// </summary>
    /// <remarks>
    /// Java's fallback branch (<c>getDefaultValue</c>) evaluates the column's <c>DefaultLogic</c> through
    /// <c>GridField</c>, a Swing UI class, so the port leaves those columns unset for now.
    /// </remarks>
    protected void SetStandardDefaults()
    {
        if (p_info is null || m_newValues is null)
        {
            return;
        }

        var size = GetColumnCount();
        for (var i = 0; i < size; i++)
        {
            if (p_info.IsVirtualColumn(i))
            {
                continue;
            }

            var columnName = p_info.GetColumnName(i) ?? "";

            if (columnName.EndsWith("tedBy", StringComparison.Ordinal))
            {
                m_newValues[i] = Env.GetContextAsInt(p_ctx, Env.AD_USER_ID);
            }
            else if (columnName is "Created" or "Updated")
            {
                m_newValues[i] = DateTime.Now;
            }
            else if (columnName == p_info.GetTableName() + "_ID")
            {
                m_newValues[i] = 0;
            }
            else if (columnName == "IsActive")
            {
                m_newValues[i] = true;
            }
            else if (columnName == "AD_Client_ID")
            {
                m_newValues[i] = Env.GetAD_Client_ID(p_ctx);
            }
            else if (columnName == "AD_Org_ID")
            {
                m_newValues[i] = Env.GetAD_Org_ID(p_ctx);
            }
            else if (columnName is "Processed" or "Processing" or "Posted")
            {
                m_newValues[i] = false;
            }
        }
    }

    /// <summary>Loads the record identified by the current key values.</summary>
    public bool Load(string? trxName)
    {
        m_trxName = trxName;
        if (p_info is null)
        {
            return false;
        }

        var sql = new StringBuilder(p_info.BuildSelect());
        sql.Append(" WHERE ").Append(Get_WhereClause(false));

        var parameters = new List<object?>();
        foreach (var id in m_IDs)
        {
            parameters.Add(id is int intId ? intId : id?.ToString());
        }

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, m_trxName);
            using var reader = statement.ExecuteReader();
            return reader.Read() && Load(reader);
        }
        catch (Exception ex)
        {
            StaticLog.Log(LogLevel.Severe, sql.ToString(), ex);
            return false;
        }
    }

    /// <summary>Loads from the current row of <paramref name="reader"/>.</summary>
    protected bool Load(System.Data.Common.DbDataReader reader)
    {
        if (p_info is null || m_oldValues is null)
        {
            return false;
        }

        bool success = true;
        for (var i = 0; i < p_info.GetColumnCount(); i++)
        {
            var columnName = p_info.GetColumnName(i);
            if (columnName is null)
            {
                continue;
            }

            try
            {
                var ordinal = reader.GetOrdinal(columnName);
                m_oldValues[i] = reader.IsDBNull(ordinal) ? NullValue : Normalize(p_info.GetColumnClass(i), reader.GetValue(ordinal));
            }
            catch (IndexOutOfRangeException)
            {
                // Virtual columns are not part of the select.
                if (!p_info.IsVirtualColumn(i))
                {
                    StaticLog.Log(LogLevel.Warning, "Column not found in result set: " + columnName);
                    success = false;
                }
            }
        }


        //	Java calls setKeyInfo() at the end of load(ResultSet): it fills m_KeyColumns and m_IDs from the loaded values.
        if (success)
        {
            SetKeyInfo();
        }
        return success;
    }

    /// <summary>
    /// Converts a raw provider value to the CLR type the metadata declares.
    /// </summary>
    /// <remarks>
    /// JDBC's typed getters (<c>getBigDecimal</c>, <c>getInt</c>, <c>getTimestamp</c>) hand back the declared type,
    /// while ADO.NET providers are looser ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â SQLite returns <c>double</c> for NUMERIC, which would otherwise make
    /// <see cref="Get_ValueDifference"/> and typed comparisons fail.
    /// </remarks>
    private static object? Normalize(Type? target, object? value)
    {
        if (target is null || value is null || value is DBNull)
        {
            return value;
        }

        if (target.IsInstanceOfType(value))
        {
            return value;
        }

        try
        {
            if (target == typeof(decimal))
            {
                return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            if (target == typeof(int))
            {
                return Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }

            if (target == typeof(DateTime))
            {
                return Convert.ToDateTime(value, CultureInfo.InvariantCulture);
            }

            if (target == typeof(bool))
            {
                // ADempiere stores Yes/No as CHAR(1) "Y"/"N"; keep the string, as Java's value layer does.
                return value is string ? value : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
            }

            if (target == typeof(string))
            {
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }
        catch (Exception ex)
        {
            StaticLog.Log(LogLevel.Warning, "Cannot convert " + value + " to " + target, ex);
        }

        return value;
    }

    /// <summary>Builds the WHERE clause from the key columns and current key values.</summary>
    /// <param name="withValues">
    /// When true the key values are inlined (for logging/debugging); when false placeholders are emitted, matching the
    /// parameters bound by <see cref="Load(string?)"/>.
    /// </param>
    public string Get_WhereClause(bool withValues)
    {
        var where = new StringBuilder();
        if (m_KeyColumns is null)
        {
            SetKeyInfo();
        }

        if (m_KeyColumns is null)
        {
            return "";
        }

        for (var i = 0; i < m_IDs.Length && i < m_KeyColumns.Length; i++)
        {
            if (i != 0)
            {
                where.Append(" AND ");
            }

            where.Append(m_KeyColumns[i]).Append('=');

            if (withValues)
            {
                where.Append(m_KeyColumns[i].EndsWith("_ID", StringComparison.Ordinal)
                    ? Convert.ToString(m_IDs[i], CultureInfo.InvariantCulture)
                    : "'" + m_IDs[i] + "'");
            }
            else
            {
                where.Append('?');
            }
        }

        return where.ToString();
    }

    /// <summary>The transaction name.</summary>
    public string? Get_TrxName() => m_trxName;

    /// <summary>Sets the transaction name.</summary>
    public void Set_TrxName(string? trxName) => m_trxName = trxName;

    /// <summary>Whether any value changed since the object was loaded.</summary>
    public bool Is_Changed()
    {
        for (var i = 0; i < GetColumnCount(); i++)
        {
            if (Is_ValueChanged(i))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Called before the record is saved; return false to abort.</summary>
    protected virtual bool BeforeSave(bool newRecord) => true;

    /// <summary>Called after the record was saved; return the resulting success flag.</summary>
    protected virtual bool AfterSave(bool newRecord, bool success) => success;

    /// <summary>Called before the record is deleted; return false to abort.</summary>
    protected virtual bool BeforeDelete() => true;

    /// <summary>Called after the record was deleted; return the resulting success flag.</summary>
    protected virtual bool AfterDelete(bool success) => success;

    /// <summary>Copies the client and organization from <paramref name="source"/>.</summary>
    public void SetClientOrg(PO source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var clientIndex = GetColumnIndex("AD_Client_ID");
        if (clientIndex >= 0)
        {
            Set_Value(clientIndex, source.Get_Value(source.GetColumnIndex("AD_Client_ID")));
        }

        var orgIndex = GetColumnIndex("AD_Org_ID");
        if (orgIndex >= 0)
        {
            Set_Value(orgIndex, source.Get_Value(source.GetColumnIndex("AD_Org_ID")));
        }
    }

    /// <summary>Sets the client and organization.</summary>
    public void SetClientOrg(int adClientId, int adOrgId)
    {
        var clientIndex = GetColumnIndex("AD_Client_ID");
        if (clientIndex >= 0)
        {
            Set_Value(clientIndex, adClientId);
        }

        var orgIndex = GetColumnIndex("AD_Org_ID");
        if (orgIndex >= 0)
        {
            Set_Value(orgIndex, adOrgId);
        }
    }

    /// <summary>Saves the object, creating a new record or updating the loaded one.</summary>
    public bool Save(string? trxName)
    {
        Set_TrxName(trxName);
        return Save();
    }

    /// <summary>Saves the object.</summary>
    /// <remarks>
    /// Insert and update are ported. Update does not yet write a change log, run model validation or evaluate
    /// document numbers; those need <c>MChangeLog</c>, <c>ModelValidationEngine</c> and <c>DB.getDocumentNo</c>.
    /// </remarks>
    /// <summary>Saves the record (insert when new, update otherwise).</summary>
    public virtual bool Save()
    {
        var newRecord = IsNewRecord();
        if (!BeforeSave(newRecord))
        {
            return false;
        }

        return newRecord ? SaveNew() : SaveUpdate();
    }

    /// <summary>Updates an existing record from the changed values.</summary>
    private bool SaveUpdate()
    {
        if (p_info is null || m_newValues is null)
        {
            return false;
        }

        var where = Get_WhereClause(withValues: true);
        var sql = new StringBuilder("UPDATE ").Append(p_info.GetTableName()).Append(" SET ");
        var parameters = new List<object?>();
        var changes = false;
        var updated = false;
        var updatedBy = false;

        for (var i = 0; i < GetColumnCount(); i++)
        {
            var value = m_newValues[i];
            if (value is null || p_info.IsVirtualColumn(i))
            {
                continue;
            }

            var columnName = p_info.GetColumnName(i) ?? "";
            var displayType = p_info.GetColumnDisplayType(i);

            if (columnName == "UpdatedBy")
            {
                if (updatedBy)
                {
                    continue; // Explicit
                }

                updatedBy = true;
            }
            else if (columnName == "Updated")
            {
                if (updated)
                {
                    continue;
                }

                updated = true;
            }

            if (Compiere.Util.DisplayType.IsLOB(displayType))
            {
                continue; // LOBs are not handled yet.
            }

            //	Port-only guard (see Set_Value): the editor layer's "no value" sentinel must not reach the SQL.
            if (value is not null && value.GetType() == typeof(object))
            {
                StaticLog.Log(LogLevel.Severe, "SaveUpdate: unset sentinel for " + columnName + " - treated as null");
                value = null;
            }

            if (value is null)
            {
                continue;
            }

            if (changes)
            {
                sql.Append(", ");
            }

            changes = true;
            sql.Append(columnName).Append('=').Append('?');

            // Based on the class of the definition, not of the value.
            var clrClass = p_info.GetColumnClass(i);
            parameters.Add(clrClass == typeof(bool) && value is bool flag ? (flag ? "Y" : "N") : value);
        }

        // Something changed.
        if (!changes)
        {
            // Nothing changed, so OK.
            return SaveFinish(newRecord: false, success: true);
        }

        if (!updated)
        {
            var now = DateTime.Now;
            Set_ValueNoCheck("Updated", now);
            sql.Append(",Updated=?");
            parameters.Add(now);
        }

        if (!updatedBy)
        {
            var userId = Env.GetContextAsInt(p_ctx, Env.AD_USER_ID);
            Set_ValueNoCheck("UpdatedBy", userId);
            sql.Append(",UpdatedBy=?");
            parameters.Add(userId);
        }

        sql.Append(" WHERE ").Append(where);
        // Optimistic/status locking is not ported (see Java's "@todo status locking goes here").

        try
        {
            var affected = DB.ExecuteUpdateEx(sql.ToString(), parameters, m_trxName);
            var ok = affected == 1;
            if (!ok)
            {
                StaticLog.Log(LogLevel.Warning, "#" + affected + " - " + p_info.GetTableName() + "." + where);
            }

            return SaveFinish(newRecord: false, success: ok);
        }
        catch (Exception ex)
        {
            StaticLog.Log(LogLevel.Severe, sql.ToString(), ex);
            throw;
        }
    }

    /// <summary>Inserts a new record.</summary>
    private bool SaveNew()
    {
        if (p_info is null || m_newValues is null)
        {
            return false;
        }

        // Assign the key for single-key tables.
        if (m_KeyColumns is null)
        {
            SetKeyInfo();
        }

        if (m_IDs.Length == 1 && p_info.HasKeyColumn()
            && m_KeyColumns is { Length: > 0 } && m_KeyColumns[0].EndsWith("_ID", StringComparison.Ordinal)
            && (!IsDirectLoad() || GetID() <= 0))
        {
            var nextId = DB.GetNextID(Env.GetAD_Client_ID(p_ctx), p_info.GetTableName()!, m_trxName);
            if (nextId <= 0)
            {
                StaticLog.Severe("No NextID (" + nextId + ")");
                return SaveFinish(newRecord: true, success: false);
            }

            m_IDs[0] = nextId;
            Set_ValueNoCheck(m_KeyColumns[0], nextId);
        }

        // NOTE: DocumentNo / Value / UUID generation (DB.getDocumentNo, DB.getUUID) is not ported; tables requiring
        // them will fail on a NOT NULL constraint rather than receiving a silent empty value.

        var sqlInsert = new StringBuilder("INSERT INTO ").Append(p_info.GetTableName()).Append(" (");
        var sqlValues = new StringBuilder(") VALUES (");
        var parameters = new List<object?>();
        var doComma = false;

        for (var i = 0; i < GetColumnCount(); i++)
        {
            var value = Get_Value(i);

            // Don't insert NULL values (allows database defaults).
            if (value is null || p_info.IsVirtualColumn(i))
            {
                continue;
            }

            var displayType = p_info.GetColumnDisplayType(i);
            if (Compiere.Util.DisplayType.IsLOB(displayType))
            {
                continue; // LOBs are not handled yet.
            }

            if (doComma)
            {
                sqlInsert.Append(',');
                sqlValues.Append(',');
            }
            else
            {
                doComma = true;
            }

            sqlInsert.Append(p_info.GetColumnName(i));
            sqlValues.Append('?');

            // Based on the class of the definition, not of the value.
            var clrClass = p_info.GetColumnClass(i);
            object? bound;
            if (clrClass == typeof(bool))
            {
                bound = value is bool b ? (b ? "Y" : "N") : value;
            }
            else
            {
                bound = value;
            }

            parameters.Add(bound);
        }

        sqlInsert.Append(sqlValues).Append(')');

        try
        {
            var affected = DB.ExecuteUpdateEx(sqlInsert.ToString(), parameters, m_trxName);
            return SaveFinish(newRecord: true, success: affected == 1);
        }
        catch (Exception ex)
        {
            StaticLog.Log(LogLevel.Severe, sqlInsert.ToString(), ex);
            throw;
        }
    }

    /// <summary>Finishes a save: copies new values to old and clears the change state.</summary>
    private bool SaveFinish(bool newRecord, bool success)
    {
        if (success)
        {
            SaveCustomColumns();
        }

        try
        {
            success = AfterSave(newRecord, success);
        }
        catch (Exception ex)
        {
            StaticLog.Log(LogLevel.Warning, "afterSave", ex);
            return false;
        }

        if (success && m_newValues is not null && m_oldValues is not null)
        {
            for (var i = 0; i < m_newValues.Length; i++)
            {
                if (m_newValues[i] is not null)
                {
                    m_oldValues[i] = ReferenceEquals(m_newValues[i], NullValue) ? null : m_newValues[i];
                }
            }

            m_newValues = new object?[m_newValues.Length];
        }

        m_createNew = false;
        return success;
    }

    /// <summary>
    /// Returns the translation of <paramref name="columnName"/> for <paramref name="adLanguage"/>, falling back to the
    /// base value.
    /// </summary>
    public string? Get_Translation(string? columnName, string? adLanguage)
    {
        // Check that columnName/AD_Language are valid and the table supports translation (single primary key).
        if (columnName is null || adLanguage is null || m_IDs.Length > 1)
        {
            throw new ArgumentException(
                "ColumnName=" + columnName + ", AD_Language=" + adLanguage
                + ", ID.length=" + m_IDs.Length + ", ID=" + (m_IDs.Length > 0 ? m_IDs[0] : null));
        }

        string? retValue = null;

        // Only for a non-base language on a translated column: load the translation from the database.
        if (!Env.IsBaseLanguage(adLanguage, Get_TableName())
            && p_info is not null
            && p_info.GetColumnIndex(columnName) is var index and >= 0
            && p_info.IsColumnTranslated(index))
        {
            var id = m_IDs[0] is int intId ? intId : 0;
            var sql = "SELECT " + columnName
                      + " FROM " + p_info.GetTableName() + "_Trl WHERE "
                      + (m_KeyColumns is { Length: > 0 } ? m_KeyColumns[0] : "ID")
                      + "=? AND AD_Language=?";

            retValue = DB.GetSQLValueStringEx(Get_TrxName(), sql, id, adLanguage);
        }

        // No translation found (or not translated): fall back to the base value.
        retValue ??= Get_Value(columnName)?.ToString();
        return retValue;
    }

    /// <summary>Returns the client of this record.</summary>
    public int GetAD_Client_ID() => Get_ValueAsInt(GetColumnIndex("AD_Client_ID"));

    /// <summary>Returns the organization of this record.</summary>
    public int GetAD_Org_ID() => Get_ValueAsInt(GetColumnIndex("AD_Org_ID"));

    /// <summary>Whether the record is new (alias of <see cref="IsNewRecord"/>).</summary>
    public bool Is_New() => IsNewRecord();

    /// <summary>Saves the object and throws when it fails.</summary>
    public void SaveEx(string? trxName)
    {
        Set_TrxName(trxName);
        SaveEx();
    }

    /// <summary>Saves the object and throws when it fails.</summary>
    public void SaveEx()
    {
        if (!Save())
        {
            var error = CLogger.RetrieveError()?.Name;
            throw new global::Adempiere.Exceptions.AdempiereException(
                error ?? ("Save failed: " + Get_TableName()));
        }
    }

    /// <summary>Deletes the record.</summary>
    public bool Delete(bool force) => Delete(force, null);

    /// <summary>Deletes the record.</summary>
    public bool Delete(bool force, string? trxName)
    {
        CLogger.ResetLast();

        if (IsNewRecord())
        {
            return true;
        }

        if (p_info is null)
        {
            return false;
        }

        var adTableId = p_info.GetAD_Table_ID();
        var recordId = GetID();

        if (!force)
        {
            var clientId = Env.GetAD_Client_ID(p_ctx);
            if (clientId != GetAD_Client_ID())
            {
                StaticLog.Warning("Record is other client");
                StaticLog.SaveError("CannotDeleteRecordOfAnotherClient", "", issueError: false);
                return false;
            }

            var iProcessed = GetColumnIndex("Processed");
            if (iProcessed != -1)
            {
                var processed = Get_Value(iProcessed);
                if (processed is true || Equals(processed, "Y"))
                {
                    StaticLog.Warning("Record processed");
                    StaticLog.SaveError("Processed", "Processed", issueError: false);
                    return false;
                }
            }
        }

        Trx? localTrx = null;
        var success = false;
        try
        {
            var localTrxName = m_trxName;
            if (localTrxName is null)
            {
                localTrxName = Trx.CreateTrxName("POdel");
                localTrx = Trx.Get(localTrxName, createNew: true);
                m_trxName = localTrxName;
            }

            try
            {
                if (!BeforeDelete())
                {
                    StaticLog.Warning("beforeDelete failed");
                    return false;
                }
            }
            catch (Exception ex)
            {
                StaticLog.Log(LogLevel.Warning, "beforeDelete", ex);
                StaticLog.SaveError("Error", ex, issueError: false);
                return false;
            }

            // Delete restrict AD_Table_ID/Record_ID (requests, chats).
            var errorMsg = PO_Record.Exists(adTableId, recordId, localTrxName);
            if (errorMsg is not null)
            {
                StaticLog.SaveError("CannotDelete", errorMsg);
                return false;
            }

            DeleteTranslations(localTrxName);

            // Delete cascade (attachments, archives, notes, ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¦).
            PO_Record.DeleteCascade(adTableId, recordId, localTrxName);

            // The delete statement.
            var sql = new StringBuilder("DELETE FROM ")
                .Append(p_info.GetTableName())
                .Append(" WHERE ")
                .Append(Get_WhereClause(withValues: true));

            var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, m_trxName);
            success = no == 1;

            // Save ID.
            m_idOld = GetID();

            if (!success)
            {
                StaticLog.Warning("Not deleted");
                localTrx?.Rollback();
            }
            else
            {
                success = AfterDelete(true);
                localTrx?.Commit(true);
            }
        }
        catch (Exception ex)
        {
            StaticLog.Log(LogLevel.Severe, "delete", ex);
            localTrx?.Rollback();
            success = false;
        }
        finally
        {
            localTrx?.Close();
        }

        return success;
    }

    /// <summary>Deletes the record and throws when it fails.</summary>
    public void DeleteEx(bool force, string? trxName)
    {
        Set_TrxName(trxName);
        if (!Delete(force))
        {
            throw new global::Adempiere.Exceptions.AdempiereException(
                "Delete failed: " + Get_TableName());
        }
    }

    /// <summary>Deletes the translation rows of this record (Java <c>PO.deleteTranslations</c>).</summary>
    /// <remarks>The Java guard is kept: only a single-key record of a translated table has translation rows; for every other record this is a
    /// no-op. Without the guard the ported TranslationTable looked up <c>&lt;Table&gt;_Trl</c> for tables that have none (C_BPartner: no
    /// <c>_Trl</c> table) and the delete failed with "Table Not found=C_BPartner_Trl".</remarks>
    protected void DeleteTranslations(string? trxName)
    {
        Set_TrxName(trxName);
        //	Not a translation table.
        if (m_IDs.Length != 1
            || m_IDs[0] is not int key
            || key == 0
            || p_info is null
            || !p_info.IsTranslated())
        {
            return;
        }

        TranslationTable.Delete(this);
    }

    /// <summary>Copies the old values of <paramref name="from"/> into the new values of <paramref name="to"/>.</summary>
    public static void CopyValues(PO from, PO to) => CopyValues(from, to, true);

    /// <summary>
    /// Copies the old values of <paramref name="from"/> into the new values of <paramref name="to"/>, skipping keys and
    /// client/organization.
    /// </summary>
    /// <param name="from">Existing, unchanged object.</param>
    /// <param name="to">New, unsaved object.</param>
    /// <param name="force">When true, ignore the column's <c>IsAllowCopy</c> flag.</param>
    public static void CopyValues(PO from, PO to, bool force)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        StaticLog.Fine("From ID=" + from.GetID() + " - To ID=" + to.GetID());

        if (from.GetType() != to.GetType())
        {
            // Different classes: copy by column name.
            for (var i1 = 0; i1 < from.GetColumnCount(); i1++)
            {
                if (from.p_info!.IsVirtualColumn(i1)
                    || from.p_info.IsKey(i1)
                    || (!from.p_info.IsAllowCopy(i1) && !force))
                {
                    continue;
                }

                var columnName = from.p_info.GetColumnName(i1) ?? "";
                if (IsReservedColumnName(columnName))
                {
                    continue; // Ignore standard values.
                }

                for (var i2 = 0; i2 < to.GetColumnCount(); i2++)
                {
                    if (to.p_info!.GetColumnName(i2) == columnName)
                    {
                        to.Set_ValueOfColumn(columnName, from.Get_ValueOld(i1));
                        break;
                    }
                }
            }
        }
        else
        {
            // Same class: copy by index, ignoring standard values.
            for (var i = 0; i < from.GetColumnCount(); i++)
            {
                if (from.p_info!.IsVirtualColumn(i)
                    || from.p_info.IsKey(i)
                    || (!from.p_info.IsAllowCopy(i) && !force))
                {
                    continue;
                }

                var columnName = from.p_info.GetColumnName(i) ?? "";
                if (columnName.StartsWith("Created", StringComparison.Ordinal)
                    || columnName.StartsWith("Updated", StringComparison.Ordinal)
                    || columnName is "IsActive" or "AD_Client_ID" or "AD_Org_ID" or "Processing" or "UUID")
                {
                    continue;
                }

                to.Set_ValueOfColumn(columnName, from.Get_ValueOld(i));
            }
        }
    }

    /// <summary>
    /// Returns whether a column name is reserved and must not be copied.
    /// </summary>
    /// <remarks>
    /// Mirrors <c>M_Element.isReservedColumnName</c> (a hard-coded list in the Java source, kept until
    /// <c>M_Element</c> itself is ported).
    /// </remarks>
    private static bool IsReservedColumnName(string? columnName)
    {
        if (columnName is null)
        {
            return false;
        }

        return columnName == "AD_Client_ID"
               || columnName.StartsWith("Created", StringComparison.Ordinal)
               || columnName.StartsWith("Updated", StringComparison.Ordinal)
               || columnName.StartsWith("Ref_", StringComparison.Ordinal)
               || columnName is "EntityType" or "DocumentNo" or "Processed" or "IsSelfService" or "DocAction"
                   or "DocStatus" or "Posted" or "IsReconciled" or "IsApproved" or "IsGenerated"
                   or "GrandTotal" or "TotalLines" or "C_CashLine_ID" or "C_Payment_ID" or "IsPaid"
                   or "IsAllocated" or "C_DocType_ID" or "Line" or "UUID" or "Reversal_ID"
                   or "ReversalLine_ID" or "ProcessedOn" or "Processing" or "Related_ID" or "SeqNo"
                   or "IsActive" or "RelatedPayment_ID" or "RelatedProduct_ID" or "IsReversal"
                   or "DatePrinted" or "IsPrinted" or "IsOverUnderPayment";
    }


    // ---------------------------------------------------------------- Java-parity members (round 52)

    /// <summary>Number of columns.</summary>
    public int Get_ColumnCount() => p_info?.GetColumnCount() ?? 0;

    /// <summary>Column name of an index.</summary>
    public string? Get_ColumnName(int index) => p_info?.GetColumnName(index);

    /// <summary>Column label of an index.</summary>
    protected string? Get_ColumnLabel(int index) => p_info?.GetColumnLabel(index);

    /// <summary>Column description of an index.</summary>
    protected string? Get_ColumnDescription(int index) => p_info?.GetColumnDescription(index);

    /// <summary>Whether the column is mandatory.</summary>
    protected bool IsColumnMandatory(int index) => p_info?.IsColumnMandatory(index) ?? false;

    /// <summary>Whether the column is updateable.</summary>
    protected bool IsColumnUpdateable(int index) => p_info?.IsColumnUpdateable(index) ?? false;

    /// <summary>Sets whether the column is updateable.</summary>
    protected void Set_ColumnUpdateable(int index, bool updateable) => p_info?.SetColumnUpdateable(index, updateable);

    /// <summary>Display type of a column.</summary>
    protected int Get_ColumnDisplayType(int index) => p_info?.GetColumnDisplayType(index) ?? 0;

    /// <summary>Value as a boolean ("Y" is true).</summary>
    public bool Get_ValueAsBoolean(string columnName)
    {
        var oo = Get_Value(columnName);
        if (oo is null)
        {
            return false;
        }

        return oo is bool flag ? flag : oo.ToString() == "Y";
    }

    /// <summary>Old value as an integer.</summary>
    public int Get_ValueOldAsInt(string columnName)
    {
        var value = Get_ValueOld(columnName);
        if (value is null)
        {
            return 0;
        }

        if (value is int intValue)
        {
            return intValue;
        }

        return int.TryParse(value.ToString(), System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0;
    }

    /// <summary>Sets the active flag.</summary>
    public void SetIsActive(bool active) => Set_Value("IsActive", active ? "Y" : "N");

    // NOTE: Java's isActive() is covered by the generated IsActive property (compare with "Y").

    /// <summary>Sets the processed-on timestamp when a record becomes processed.</summary>
    /// <remarks>
    /// Deviation: Java reads <c>CURRENT_TIMESTAMP</c> from the database and stores it as a <c>BigDecimal</c> of
    /// epoch/nanos; the port stores a <see cref="DateTime"/> (what the timestamp column expects).
    /// </remarks>
    public void SetProcessedOn(string columnName, object? value, object? oldValue)
    {
        var newProcessed = value is bool b ? b : value?.ToString() == "Y";
        var wasProcessed = oldValue is bool ob ? ob : oldValue?.ToString() == "Y";
        if (columnName == "Processed" && newProcessed && !wasProcessed && GetColumnIndex("ProcessedOn") > 0)
        {
            Set_Value("ProcessedOn", DateTime.Now);
        }
    }

    /// <summary>The UUID of the record.</summary>
    public string? Get_UUID() => Get_ValueAsString("UUID");

    /// <summary>The key column names.</summary>
    public string[] Get_KeyColumns() => m_KeyColumns ?? [];

    /// <summary>The logger.</summary>
    public CLogger Get_Logger() => StaticLog;

    /// <summary>A map of column name to value (skips NULLs and virtual columns).</summary>
    protected Dictionary<string, string> Get_HashMap()
    {
        var result = new Dictionary<string, string>();
        var size = Get_ColumnCount();
        for (var i = 0; i < size; i++)
        {
            var value = Get_Value(i);
            if (value is null || (p_info?.IsVirtualColumn(i) ?? true))
            {
                continue;
            }

            var name = p_info?.GetColumnName(i);
            if (name is not null)
            {
                result[name] = value.ToString() ?? "";
            }
        }

        return result;
    }

    /// <summary>Makes a LIKE parameter from a search query.</summary>
    protected static string? GetFindParameter(string? query)
    {
        if (query is null)
        {
            return null;
        }

        if (query.Length == 0 || query == "%")
        {
            return null;
        }

        if (!query.EndsWith('%'))
        {
            query += "%";
        }

        return query.ToUpperInvariant();
    }

    /// <summary>Returns all IDs of a table matching an optional where clause.</summary>
    public static int[] GetAllIDs(string tableName, string? whereClause, string? trxName)
    {
        var list = new List<int>();
        var sql = new System.Text.StringBuilder("SELECT ");
        sql.Append(tableName).Append("_ID FROM ").Append(tableName);
        if (!string.IsNullOrEmpty(whereClause))
        {
            sql.Append(" WHERE ").Append(whereClause);
        }

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters: null, trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(reader.GetInt32(0));
            }
        }
        catch (Exception ex)
        {
            StaticLog.Log(LogLevel.Severe, sql.ToString(), ex);
        }

        return [.. list];
    }

    /// <summary>Whether this object comes from replication.</summary>
    public bool IsReplication() => m_isReplication;

    /// <summary>Marks this object as coming from replication.</summary>
    public void SetReplication(bool isFromReplication) => m_isReplication = isFromReplication;

    // ---------------------------------------------------------------- Java-parity members (round 53)

    /// <summary>Value with exception semantics (Java's <c>get_ValueE</c>).</summary>
    protected object? Get_ValueE(string columnName) => Get_Value(columnName);

    /// <summary>Sets a value (Java's <c>set_ValueE</c>).</summary>
    protected bool Set_ValueE(string columnName, object? value) => Set_Value(columnName, value);

    /// <summary>Sets a value without the updateable check (Java's <c>set_ValueNoCheckE</c>).</summary>
    protected bool Set_ValueNoCheckE(string columnName, object? value) => Set_ValueNoCheck(columnName, value);

    /// <summary>Sets all columns updateable or not.</summary>
    protected void SetUpdateable(bool updateable) => p_info?.SetUpdateable(updateable);

    /// <summary>Hook for columns with a special class; base implementation returns <see langword="null"/>.</summary>
    protected virtual object? LoadSpecial(System.Data.Common.DbDataReader reader, int index)
    {
        StaticLog.Finest("(NOP) - " + p_info?.GetColumnName(index));
        return null;
    }

    /// <summary>Hook called after a record is loaded.</summary>
    protected virtual void LoadComplete(bool success)
    {
    }

    /// <summary>Hook for saving a value of a column with an unknown class.</summary>
    protected virtual string SaveNewSpecial(object? value, int index)
    {
        var columnName = p_info?.GetColumnName(index);
        var columnClass = p_info?.GetColumnClass(index)?.ToString();
        var columnValue = value is null ? "null" : value.GetType().ToString();
        StaticLog.Log(LogLevel.Severe,
            "Unknown class for column " + columnName + " (" + columnClass + ") - Value=" + columnValue);
        return value is null ? "NULL" : value.ToString() ?? "NULL";
    }

    /// <summary>The ID to use when inserting a new record (0 when assigned by 2Pack).</summary>
    protected int SaveNew_GetID() => GetID() < 999999 ? GetID() : 0;

    /// <summary>Compares two records: same class by document/value/name, otherwise by string.</summary>
    public virtual int Compare(object? o1, object? o2)
    {
        if (o1 is null)
        {
            return -1;
        }

        if (o2 is null)
        {
            return 1;
        }

        if (o1 is not PO)
        {
            throw new InvalidCastException("Not PO -1- " + o1);
        }

        if (o2 is not PO)
        {
            throw new InvalidCastException("Not PO -2- " + o2);
        }

        // Same class.
        if (o1.GetType() == o2.GetType())
        {
            var index = GetColumnIndex("DocumentNo");
            if (index == -1)
            {
                index = GetColumnIndex("Value");
            }

            if (index == -1)
            {
                index = GetColumnIndex("Name");
            }

            if (index == -1)
            {
                index = GetColumnIndex("Description");
            }

            if (index != -1)
            {
                var comp1 = ((PO)o1).Get_Value(index);
                var comp2 = ((PO)o2).Get_Value(index);
                if (comp1 is null)
                {
                    return -1;
                }

                if (comp2 is null)
                {
                    return 1;
                }

                return string.CompareOrdinal(comp1.ToString(), comp2.ToString());
            }
        }

        return string.CompareOrdinal(o1.ToString(), o2.ToString());
    }

    /// <summary>
    /// Shallow copy with the transaction cleared (Java's protected <c>clone()</c>).
    /// </summary>
    public PO ShallowClone()
    {
        var clone = (PO)MemberwiseClone();
        clone.m_trxName = null;
        return clone;
    }

    // ---------------------------------------------------------------- Java-parity members (round 54)

    /// <summary>Custom (non-PO) column values, SQL-formatted.</summary>
    private Dictionary<string, string>? m_custom;

    /// <summary>Sets a custom column value (not part of the PO's table columns).</summary>
    public void Set_CustomColumn(string columnName, object? value) => Set_CustomColumnReturningBoolean(columnName, value);

    /// <summary>Sets a custom column value, returning success.</summary>
    public bool Set_CustomColumnReturningBoolean(string columnName, object? value)
    {
        // If the column exists in the PO, use the regular setter.
        var poIndex = GetColumnIndex(columnName);
        if (poIndex >= 0)
        {
            return Set_Value(columnName, value);
        }

        m_custom ??= [];
        var valueString = value switch
        {
            null => "NULL",
            bool flag => flag ? "'Y'" : "'N'",
            DateTime date => QuoteDate(date),
            string text => QuoteString(text),
            _ => value.ToString() ?? "NULL"
        };

        StaticLog.Log(LogLevel.Info, columnName + "=" + valueString);
        m_custom[columnName] = valueString;
        return true;
    }

    /// <summary>Writes the pending custom columns (Java does this during the save).</summary>
    private void SaveCustomColumns()
    {
        if (m_custom is null || m_custom.Count == 0)
        {
            return;
        }

        var tableName = p_info?.GetTableName();
        foreach (var (columnName, value) in m_custom)
        {
            var sql = "UPDATE " + tableName + " SET " + columnName + "=" + value
                      + " WHERE " + Get_WhereClause(withValues: true);
            try
            {
                DB.ExecuteUpdate(sql, parameters: null, m_trxName);
            }
            catch (Exception ex)
            {
                StaticLog.Log(LogLevel.Severe, sql, ex);
            }
        }

        m_custom = null;
    }

    /// <summary>Quotes a string value for inline SQL.</summary>
    private static string QuoteString(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

    /// <summary>Quotes a timestamp for inline SQL.</summary>
    private static string QuoteDate(DateTime value)
        => "'" + value.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "'";

    /// <summary>Inserts the missing translation rows for the supported languages.</summary>
    public bool InsertTranslations()
    {
        // Not a translation table.
        if (m_IDs.Length > 1
            || m_IDs.Length == 0
            || Equals(m_IDs[0], 0)
            || p_info is null
            || !p_info.IsTranslated()
            || m_IDs[0] is not int)
        {
            return true;
        }

        var translatedColumns = new List<string>();
        for (var i = 0; i < p_info.GetColumnCount(); i++)
        {
            if (p_info.IsColumnTranslated(i))
            {
                translatedColumns.Add(p_info.GetColumnName(i)!);
            }
        }

        if (translatedColumns.Count == 0)
        {
            return true;
        }

        var languages = MLanguage.GetMaintainLanguage(GetCtx());
        if (languages.Length == 0)
        {
            return true;
        }

        var tableName = p_info.GetTableName() + "_Trl";
        var keyColumn = m_KeyColumns![0];

        // Verify that the translation table exists.
        if (MTable.Get(GetCtx(), tableName) is null)
        {
            StaticLog.Warning("Table [" + tableName + "] Not found");
            return false;
        }

        // Save by language.
        var no = 0;
        var userId = Env.GetAD_User_ID(GetCtx());
        foreach (var language in languages)
        {
            var columns = new List<string>
            {
                keyColumn, "IsTranslated", "AD_Language", "AD_Client_ID", "AD_Org_ID",
                "Created", "CreatedBy", "Updated", "UpdatedBy"
            };
            var values = new List<object?>
            {
                GetID(), "N", language.GetAD_Language(), GetAD_Client_ID(), 0,
                DateTime.Now, userId, DateTime.Now, userId
            };

            foreach (var translationColumn in translatedColumns)
            {
                columns.Add(translationColumn);
                values.Add(Get_Value(translationColumn));
            }

            var sql = "INSERT INTO " + tableName + " (" + string.Join(",", columns) + ") VALUES ("
                      + string.Join(",", columns.Select(_ => "?")) + ")";
            try
            {
                var affected = DB.ExecuteUpdateEx(sql, [.. values], m_trxName);
                if (affected > 0)
                {
                    no++;
                }
            }
            catch (Exception ex)
            {
                StaticLog.Log(LogLevel.Warning, sql, ex);
            }
        }

        StaticLog.Fine("insertTranslations #" + no);
        return true;
    }

    // ---------------------------------------------------------------- record locking (round 67)

    private int m_processing = -2;

    /// <summary>The index of the <c>Processing</c> column, or -1.</summary>
    protected int Get_ProcessingIndex()
    {
        if (m_processing == -2)
        {
            m_processing = GetColumnIndex("Processing");
        }

        return m_processing;
    }

    /// <summary>Whether updates should use the query timeout (Java reads an INI property; not ported).</summary>
    protected bool IsUseTimeoutForUpdate() => false;

    /// <summary>Locks the record by setting <c>Processing='Y'</c> (outside the transaction).</summary>
    public bool Lock()
    {
        var index = Get_ProcessingIndex();
        if (index == -1)
        {
            return false;
        }

        if (m_newValues is not null)
        {
            m_newValues[index] = "Y"; // Direct
        }

        var sql = "UPDATE " + p_info?.GetTableName()
                  + " SET Processing='Y' WHERE (Processing='N' OR Processing IS NULL) AND "
                  + Get_WhereClause(withValues: true);

        var success = DB.ExecuteUpdate(sql, parameters: null, null) == 1; // Outside trx
        if (success)
        {
            StaticLog.Fine("success");
        }
        else
        {
            StaticLog.Log(LogLevel.Warning, "failed");
        }

        return success;
    }

    /// <summary>Unlocks the record by setting <c>Processing='N'</c>.</summary>
    public bool Unlock(string? trxName)
    {
        var index = Get_ProcessingIndex();
        if (index == -1)
        {
            return false;
        }

        if (m_newValues is not null)
        {
            m_newValues[index] = "N"; // Direct
        }

        var sql = "UPDATE " + p_info?.GetTableName()
                  + " SET Processing='N' WHERE " + Get_WhereClause(withValues: true);

        var success = DB.ExecuteUpdate(sql, parameters: null, trxName) == 1;
        if (success)
        {
            StaticLog.Fine("success" + (trxName is null ? "" : "[" + trxName + "]"));
        }
        else
        {
            StaticLog.Log(LogLevel.Warning, "failed" + (trxName is null ? "" : " [" + trxName + "]"));
        }

        return success;
    }

    /// <summary>
    /// The access level of the table (Java's generated <c>get_AccessLevel</c>).
    /// </summary>
    /// <remarks>
    /// Java's generated <c>X_*</c> classes hard-code this per table; the port derives it from the dictionary's access
    /// level, which is the same value and avoids emitting it in 1,114 generated classes.
    /// </remarks>
    protected virtual int Get_AccessLevel()
        => int.TryParse(p_info?.GetAccessLevel(), out var level) ? level : 7;
    /// <summary>
    /// Resolves the primary-key column and the key value(s) from the loaded values.
    /// Port of Java <c>PO.setKeyInfo()</c>: Java sets <b>both</b> <c>m_KeyColumns</c> and <c>m_IDs</c> here, and calls it at the
    /// end of <c>load(ResultSet)</c>. The port previously set only the column names, so a record loaded from a reader
    /// reported <c>get_ID() == 0</c> ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â which broke every lookup that keys on the record id (for example
    /// <see cref="Get_Translation(string?, string?)"/>).
    /// </summary>
    private void SetKeyInfo()
    {
        if (p_info is null)
        {
            return;
        }

        for (var i = 0; i < p_info.GetColumnCount(); i++)
        {
            if (!p_info.IsKey(i))
            {
                continue;
            }

            var columnName = p_info.GetColumnName(i);
            if (columnName is null)
            {
                continue;
            }

            m_KeyColumns = [columnName];
            var value = Get_Value(i);
            if (columnName.EndsWith("_ID", StringComparison.Ordinal))
            {
                m_IDs = [value is null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture)];
            }
            else
            {
                m_IDs = [value];
            }

            return;
        }

        //	No primary key in the metadata (views).
        m_KeyColumns = [];
    }

    /// <inheritdoc />
    public override string ToString()
        => Get_TableName() + "_ID=" + GetID();

    /// <inheritdoc />
    public override bool Equals(object? cmp)
        => cmp is PO other && GetID() == other.GetID() && Get_TableName() == other.Get_TableName();

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(GetID(), Get_TableName());

    /// <summary>Returns the POs of a table for the given record ids (Java's <c>PO.getInstances</c>).</summary>
    public static List<PO> GetInstances(int tableId, IList<int>? ids, string? trxName)
    {
        var list = new List<PO>();
        if (ids is null || ids.Count == 0)
        {
            return list;
        }

        var table = MTable.Get(Env.GetCtx(), tableId);
        if (table is null)
        {
            return list;
        }

        foreach (var id in ids)
        {
            var po = table.GetPO(id, trxName);
            if (po is not null)
            {
                list.Add(po);
            }
        }

        return list;
    }

    private static List<string>? s_acctColumns;
    private static readonly CLogger s_accountLog = CLogger.GetCLogger(typeof(PO));

    /// <summary>
    /// Creates the accounting records of this object for every client accounting schema that has them missing
    /// (Java's <c>insert_Accounting</c>), copying the account columns from the base table.
    /// </summary>
    protected bool Insert_Accounting(string acctTable, string acctBaseTable, string? whereClause)
    {
        if (s_acctColumns is null // cannot cache C_BP_*_Acct as there are 3
            || acctTable.StartsWith("C_BP_", StringComparison.Ordinal))
        {
            s_acctColumns = [];
            const string Sql = "SELECT c.ColumnName "
                               + "FROM AD_Column c INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID) "
                               + "WHERE t.TableName=? AND c.IsActive='Y' AND c.AD_Reference_ID=25 ORDER BY c.ColumnName";
            try
            {
                using var statement = DB.PrepareStatement(Sql, [acctTable]);
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    s_acctColumns.Add(reader.GetString(0));
                }
            }
            catch (Exception e)
            {
                s_accountLog.Log(LogLevel.Severe, acctTable, e);
            }

            if (s_acctColumns.Count == 0)
            {
                s_accountLog.Log(LogLevel.Severe, "No Columns for " + acctTable);
                return false;
            }
        }

        var inserted = false;
        foreach (var accountSchema in Compiere.Model.Acct.Core.MAcctSchema.GetClientAcctSchema(GetCtx(), GetAD_Client_ID(),
                     Get_TrxName()))
        {
            if (accountSchema is null)
            {
                continue;
            }

            try
            {
                var parameters = new List<object?>
                {
                    GetAD_Client_ID(),
                    accountSchema.Get_ValueAsInt(accountSchema.GetColumnIndex("C_AcctSchema_ID"))
                };
                var select = new System.Text.StringBuilder();
                select.Append("SELECT  * FROM ").Append(acctBaseTable).Append(" p WHERE p.AD_Client_ID=? AND ")
                    .Append("p.C_AcctSchema_ID=?");
                if (!string.IsNullOrEmpty(whereClause))
                {
                    select.Append(" AND ").Append(whereClause);
                }

                select.Append(" AND NOT EXISTS (SELECT * FROM ").Append(acctTable)
                    .Append(" e WHERE e.C_AcctSchema_ID=p.C_AcctSchema_ID AND e.")
                    .Append(Get_TableName()).Append("_ID=? )");
                parameters.Add(GetID());
                using var statement = DB.PrepareStatement(select.ToString(), parameters, Get_TrxName());
                using var reader = statement.ExecuteReader();
                PO? accountBase = reader.Read()
                    ? MTable.Get(GetCtx(), acctBaseTable)!.GetPO(reader, Get_TrxName())
                    : null;
                if (accountBase is not null)
                {
                    var where = Compiere.Model.Acct.Core.MAcctSchema.COLUMNNAME_C_AcctSchema_ID + "=? AND "
                                + Get_TableName() + "_ID=?";
                    var accountSetting = MTable.Get(GetCtx(), acctTable)!
                        .GetPO(where,
                            [
                                accountSchema.Get_ValueAsInt(accountSchema.GetColumnIndex("C_AcctSchema_ID")),
                                GetID()
                            ], Get_TrxName());
                    if (accountSetting is null)
                    {
                        accountSetting = MTable.Get(GetCtx(), acctTable)!.GetPO(0, Get_TrxName());
                        if (accountSetting is null)
                        {
                            continue;
                        }

                        accountSetting.SetClientOrg(GetAD_Client_ID(), 0);
                        accountSetting.Set_ValueNoCheck(
                            Compiere.Model.Acct.Core.MAcctSchema.COLUMNNAME_C_AcctSchema_ID,
                            accountSchema.Get_ValueAsInt(accountSchema.GetColumnIndex("C_AcctSchema_ID")));
                        accountSetting.Set_ValueNoCheck(Get_TableName() + "_ID", GetID());
                        foreach (var columnName in s_acctColumns)
                        {
                            accountSetting.Set_ValueNoCheck(columnName, accountBase.Get_Value(columnName));
                        }

                        accountSetting.SaveEx();
                        inserted = true;
                    }
                }
            }
            catch (Exception e)
            {
                s_accountLog.Log(LogLevel.Severe, acctTable, e);
            }
        }

        return inserted;
    }

    /// <summary>

    /// <summary>Deletes the accounting records (Java's <c>delete_Accounting</c>, a no-op in this version).</summary>
    protected bool Delete_Accounting(string acctTable) => true;
}
