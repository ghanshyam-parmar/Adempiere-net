using System.Globalization;
using Compiere.Model;

namespace Adempiere.Util.Rpl;

/// <summary>
/// Persistence Object wrapper for data.
/// Port of <c>org.adempiere.util.rpl.EntityWrapper</c> (660 lines).
/// </summary>
/// <remarks>
/// Language mappings: <c>Map&lt;String,Object&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of string/object?;
/// <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>Timestamp</c> →
/// <see cref="DateTime"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>ArrayList</c> → <see cref="List{T}"/>.
/// <para>
/// Substitutions for members that are not on disk:
/// <list type="bullet">
/// <item><c>Env.ZERO</c> is not declared by the ported <c>Compiere.Util.Env</c>; the <c>BigDecimal</c> zero it denotes is
/// <c>0m</c>, which is why <see cref="GetValueAsBigDecimal(string)"/> returns a non-nullable <see cref="decimal"/> exactly
/// like Java's non-null <c>BigDecimal</c> result.</item>
/// <item>Java's <c>HashMap</c> accepts a null key; <see cref="Dictionary{TKey,TValue}"/> does not. A null attribute key is
/// therefore read as absent (Java's <c>get(null)</c>, which returns null unless a null-key entry was stored) and a write
/// through a null key is ignored (a null-key entry cannot be represented). Every key used by the replication model is
/// either one of the <c>*_KEY</c> constants, a column name or a format-line value.</item>
/// <item><c>new BigDecimal(double)</c>, <c>new BigDecimal(float)</c> and <c>new BigDecimal(int)</c> → the
/// <see cref="decimal"/> conversions: the Java constructors keep the exact binary value of the argument, while the C#
/// conversion rounds to the decimal value.</item>
/// <item><c>new Timestamp(Long)</c> → <see cref="DateTimeOffset.FromUnixTimeMilliseconds(long)"/> followed by
/// <see cref="DateTimeOffset.LocalDateTime"/> (the epoch-millisecond substitution established by
/// <c>AbstractElementHandler</c> and <c>PoFiller</c>).</item>
/// <item>Java's <c>List</c> cast in the private <c>getValueAsList(Object)</c> is unchecked and would hand back a list of
/// another element type; the port uses <see cref="object"/>-typed <c>as</c>, which reports an incompatible list as absent
/// instead.</item>
/// <item>Java's <c>Map.toString()</c> renders <c>{key=value, ...}</c>; <see cref="object.ToString"/> on
/// <see cref="Dictionary{TKey,TValue}"/> renders the type name, so <see cref="ToString"/> is not a Java-shaped map dump.
/// </item>
/// </list>
/// </para>
/// </remarks>
public class EntityWrapper
{
    /// <summary>Map for key and values.</summary>
    private readonly Dictionary<string, object?> attributes = new();

    /// <summary>Static constant for ID.</summary>
    public const string ID_KEY = "Record_ID";

    /// <summary>Static constant for Revision.</summary>
    public const string UUID_KEY = "UUID";

    /// <summary>Table Name.</summary>
    public const string TABLE_NAME_KEY = "TableName";

    /// <summary>Client Attributes.</summary>
    public const string CLIENT_VALUE_KEY = "AD_Client_Value";

    /// <summary>Client UUID attribute.</summary>
    public const string CLIENT_UUID_KEY = "AD_Client_UUID";

    /// <summary>Export Format.</summary>
    public const string EXPORT_FORMAT_VALUE_KEY = "EXP_Format_Value";

    /// <summary>Export format UUID attribute.</summary>
    public const string EXPORT_FORMAT_UUID_KEY = "EXP_Format_UUID";

    /// <summary>Export format description attribute.</summary>
    public const string EXPORT_FORMAT_DESCRIPTION_KEY = "EXP_Format_Description";

    /// <summary>Export format version attribute.</summary>
    public const string EXPORT_FORMAT_VERSION_KEY = "Version";

    /// <summary>Replication Mode.</summary>
    public const string REPLICATION_MODE_KEY = "ReplicationMode";

    /// <summary>Replication Event.</summary>
    public const string REPLICATION_EVENT_KEY = "ReplicationEvent";

    /// <summary>Replication Type.</summary>
    public const string REPLICATION_TYPE_KEY = "ReplicationType";

    /// <summary>Transaction Name.</summary>
    private string? transactionName;

    /// <summary>Context.</summary>
    private IDictionary<string, object?>? context;

    /// <summary>List of tables.</summary>
    private readonly Dictionary<string, bool> tablesMap = new();

    /// <summary>
    /// Set attributes for wrapper.
    /// </summary>
    /// <param name="exportFormat">Export format.</param>
    /// <param name="client">Client.</param>
    /// <param name="replicationMode">Replication mode.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="replicationEvent">Replication event.</param>
    public void SetAttributes(MEXPFormat exportFormat, MClient client, int replicationMode, string? replicationType,
        int replicationEvent)
    {
        SetExportFormatAttributes(exportFormat);
        SetClientAttributes(client);
        SetReplicationMode(replicationMode);
        SetReplicationType(replicationType);
        SetReplicationEvent(replicationEvent);
    }

    /// <summary>
    /// Set client attributes.
    /// </summary>
    /// <param name="client">Client.</param>
    public void SetClientAttributes(MClient client)
    {
        SetValue(CLIENT_VALUE_KEY, client.Value);
        SetValue(CLIENT_UUID_KEY, client.Get_UUID());
    }

    /// <summary>
    /// Set attributes from export format.
    /// </summary>
    /// <param name="exportFormat">Export format.</param>
    public void SetExportFormatAttributes(MEXPFormat exportFormat)
    {
        SetValue(EXPORT_FORMAT_VALUE_KEY, exportFormat.Value);
        SetValue(EXPORT_FORMAT_UUID_KEY, exportFormat.Get_UUID());
        if (!global::Compiere.Util.Util.IsEmpty(exportFormat.Description))
        {
            SetValue(EXPORT_FORMAT_DESCRIPTION_KEY, exportFormat.Description);
        }

        SetValue(EXPORT_FORMAT_VERSION_KEY, exportFormat.Version);
    }

    /// <summary>
    /// Get export format Value.
    /// </summary>
    /// <returns>The export format value.</returns>
    public string? GetExportFormatValue() => GetValueAsString(EXPORT_FORMAT_VALUE_KEY);

    /// <summary>
    /// Get export format UUID.
    /// </summary>
    /// <returns>The export format UUID.</returns>
    public string? GetExportFormatUuid() => GetValueAsString(EXPORT_FORMAT_UUID_KEY);

    /// <summary>
    /// Get export format Description.
    /// </summary>
    /// <returns>The export format description.</returns>
    public string? GetExportFormatDescription() => GetValueAsString(EXPORT_FORMAT_DESCRIPTION_KEY);

    /// <summary>
    /// Get export format Version.
    /// </summary>
    /// <returns>The export format version.</returns>
    public string? GetExportFormatVersion() => GetValueAsString(EXPORT_FORMAT_VERSION_KEY);

    /// <summary>
    /// Get client Value.
    /// </summary>
    /// <returns>The client value.</returns>
    public string? GetClientValue() => GetValueAsString(CLIENT_VALUE_KEY);

    /// <summary>
    /// Get client UUID.
    /// </summary>
    /// <returns>The client UUID.</returns>
    public string? GetClientUuid() => GetValueAsString(CLIENT_UUID_KEY);

    /// <summary>
    /// Set replication mode.
    /// </summary>
    /// <param name="replicationMode">Replication mode (Java's boxed <c>Integer</c>; a null is not stored).</param>
    public void SetReplicationMode(int? replicationMode)
    {
        if (replicationMode is not null)
        {
            SetValue(REPLICATION_MODE_KEY, replicationMode);
        }
    }

    /// <summary>
    /// Get Replication Mode.
    /// </summary>
    /// <returns>The replication mode, or 0.</returns>
    public int GetReplicationMode() => GetValueAsInt(REPLICATION_MODE_KEY);

    /// <summary>
    /// Set replication event.
    /// </summary>
    /// <param name="replicationEvent">Replication event (Java's boxed <c>Integer</c>; a null is not stored).</param>
    public void SetReplicationEvent(int? replicationEvent)
    {
        if (replicationEvent is not null)
        {
            SetValue(REPLICATION_EVENT_KEY, replicationEvent);
        }
    }

    /// <summary>
    /// Get Replication event.
    /// </summary>
    /// <returns>The replication event, or 0.</returns>
    public int GetReplicationEvent() => GetValueAsInt(REPLICATION_EVENT_KEY);

    /// <summary>
    /// Set replication type.
    /// </summary>
    /// <param name="replicationType">Replication type (a null is not stored).</param>
    public void SetReplicationType(string? replicationType)
    {
        if (replicationType is not null)
        {
            SetValue(REPLICATION_TYPE_KEY, replicationType);
        }
    }

    /// <summary>
    /// Get Replication Type.
    /// </summary>
    /// <returns>The replication type, or <see langword="null"/>.</returns>
    public string? GetReplicationType() => GetValueAsString(REPLICATION_TYPE_KEY);

    /// <summary>
    /// Add a child for entity.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <param name="child">Child wrapper.</param>
    public void AddChild(string? key, EntityWrapper child)
    {
        var childTableName = child.GetTableName();
        if (global::Compiere.Util.Util.IsEmpty(childTableName))
        {
            return;
        }

        List<EntityWrapper>? children;
        if (key is not null && attributes.ContainsKey(key))
        {
            children = GetChildren(key);
        }
        else
        {
            children = new List<EntityWrapper>();
        }

        //	Add new child; Java dereferences the list (a NullPointerException when the key holds a reference instead).
        children!.Add(child);
        PutAttribute(key, children);
        if (childTableName is not null)
        {
            tablesMap[childTableName] = true;
        }
    }

    /// <summary>
    /// Set reference.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <param name="reference">Referenced wrapper.</param>
    public void SetReference(string? key, EntityWrapper reference)
    {
        var referenceTableName = reference.GetTableName();
        if (global::Compiere.Util.Util.IsEmpty(referenceTableName))
        {
            return;
        }

        PutAttribute(key, reference);
        if (referenceTableName is not null)
        {
            tablesMap[referenceTableName] = true;
        }
    }

    /// <summary>
    /// Get reference.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <returns>The referenced wrapper, or <see langword="null"/>.</returns>
    public EntityWrapper? GetReference(string? key)
        => GetAttribute(key) is EntityWrapper reference ? reference : null;

    /// <summary>
    /// Get Map with key and values, used for save data.
    /// </summary>
    /// <returns>The live attribute map.</returns>
    public IDictionary<string, object?> GetMap() => attributes;

    /// <summary>
    /// Set Map (Used only for populate from DB).
    /// </summary>
    /// <param name="map">Attribute map.</param>
    public void SetMap(IDictionary<string, object?> map)
    {
        foreach (var entry in map)
        {
            PutAttribute(entry.Key, entry.Value);
        }
    }

    /// <summary>
    /// Get Identifier for this object.
    /// </summary>
    /// <returns>The record id, or 0.</returns>
    public int GetId() => GetValueAsInt(GetAttribute(ID_KEY));

    /// <summary>
    /// Set ID for entity.
    /// </summary>
    /// <param name="id">Record id.</param>
    public void SetId(int id) => PutAttribute(ID_KEY, id);

    /// <summary>
    /// Get UUID for this object.
    /// </summary>
    /// <returns>The UUID, or <see langword="null"/>.</returns>
    public string? GetUuid() => GetValueAsString(GetAttribute(UUID_KEY));

    /// <summary>
    /// Set UUID for entity.
    /// </summary>
    /// <param name="uuid">UUID.</param>
    public void SetUuid(string? uuid) => PutAttribute(UUID_KEY, uuid);

    /// <summary>
    /// Get Table Name for this object.
    /// </summary>
    /// <returns>The table name, or <see langword="null"/>.</returns>
    public string? GetTableName() => GetValueAsString(GetAttribute(TABLE_NAME_KEY));

    /// <summary>
    /// Set Table Name for entity.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    public void SetTableName(string? tableName)
    {
        PutAttribute(TABLE_NAME_KEY, tableName);
        if (tableName is not null)
        {
            tablesMap[tableName] = false;
        }
    }

    /// <summary>
    /// Get List of tables including children.
    /// </summary>
    /// <returns>The table names, in map order.</returns>
    public List<string> GetTablesList() => new(tablesMap.Keys);

    /**************************************************************
     * Helper Methods
     *************************************************************/

    /// <summary>
    /// Get a value from map.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <returns>The stored value, or <see langword="null"/>.</returns>
    public object? GetValueAsObject(string? key) => GetAttribute(key);

    /// <summary>
    /// Get Value as int.
    /// </summary>
    /// <param name="key">Key or column.</param>
    /// <returns>int value or 0.</returns>
    public int GetValueAsInt(string? key) => GetValueAsInt(GetAttribute(key));

    /// <summary>
    /// Get Column Value.
    /// </summary>
    /// <param name="key">Key name.</param>
    /// <returns>value or <see langword="null"/>.</returns>
    public string? GetValueAsString(string? key) => GetValueAsString(GetAttribute(key));

    /// <summary>
    /// Get value as Boolean.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <returns>boolean value.</returns>
    public bool GetValueAsBoolean(string? key) => GetValueAsBoolean(GetAttribute(key));

    /// <summary>
    /// Get value as Timestamp.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <returns>The timestamp, or <see langword="null"/>.</returns>
    public DateTime? GetValueAsTimestamp(string? key) => GetValueAsTimestamp(GetAttribute(key));

    /// <summary>
    /// For BigDecimal.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <returns>The amount, or 0.</returns>
    public decimal GetValueAsBigDecimal(string? key) => GetValueAsBigDecimal(GetAttribute(key));

    /// <summary>
    /// Get Database value as list.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="key">Attribute key.</param>
    /// <returns>The list, or <see langword="null"/>.</returns>
    public List<T>? GetValueAsList<T>(string? key) => GetValueAsList<T>(GetAttribute(key));

    /// <summary>
    /// Get the children of this wrapper.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <returns>The child wrappers, or <see langword="null"/>.</returns>
    public List<EntityWrapper>? GetChildren(string? key) => GetValueAsList<EntityWrapper>(GetAttribute(key));

    /// <summary>
    /// Set AD_Client.
    /// </summary>
    /// <param name="clientId">Client.</param>
    protected void SetClientId(int clientId) => SetValueNoCheck("AD_Client_ID", clientId);

    /// <summary>
    /// Get AD_Client.
    /// </summary>
    /// <returns>AD_Client_ID.</returns>
    public int GetClientId() => GetValueAsInt("AD_Client_ID");

    /// <summary>
    /// Set AD_Org.
    /// </summary>
    /// <param name="orgId">Organization.</param>
    public void SetOrgId(int orgId) => SetValueNoCheck("AD_Org_ID", orgId);

    /// <summary>
    /// Get AD_Org.
    /// </summary>
    /// <returns>AD_Org_ID.</returns>
    public int GetOrgId() => GetValueAsInt("AD_Org_ID");

    /// <summary>
    /// Overwrite Client Org if different.
    /// </summary>
    /// <param name="clientId">Client.</param>
    /// <param name="orgId">Organization.</param>
    protected void SetClientOrg(int clientId, int orgId)
    {
        if (clientId != GetClientId())
        {
            SetClientId(clientId);
        }

        if (orgId != GetOrgId())
        {
            SetOrgId(orgId);
        }
    }

    /// <summary>
    /// Overwrite Client Org if different.
    /// </summary>
    /// <param name="entity">Persistent object wrapper.</param>
    protected void SetClientOrg(EntityWrapper entity) => SetClientOrg(entity.GetClientId(), entity.GetOrgId());

    /// <summary>
    /// Set Active.
    /// </summary>
    /// <param name="active">Active.</param>
    public void SetIsActive(bool active) => SetValue("IsActive", active);

    /// <summary>
    /// Is Active.
    /// </summary>
    /// <returns>Is active.</returns>
    public bool IsActive() => GetValueAsBoolean("IsActive");

    /// <summary>
    /// Get Created.
    /// </summary>
    /// <returns>Created.</returns>
    public DateTime? GetCreated() => GetValueAsTimestamp("Created");

    /// <summary>
    /// Get Updated.
    /// </summary>
    /// <returns>Updated.</returns>
    public DateTime? GetUpdated() => GetValueAsTimestamp("Updated");

    /// <summary>
    /// Get CreatedBy.
    /// </summary>
    /// <returns>AD_User_ID.</returns>
    public int GetCreatedBy() => GetValueAsInt("CreatedBy");

    /// <summary>
    /// Get UpdatedBy.
    /// </summary>
    /// <returns>AD_User_ID.</returns>
    public int GetUpdatedBy() => GetValueAsInt("UpdatedBy");

    /// <summary>
    /// Set UpdatedBy.
    /// </summary>
    /// <param name="userId">User.</param>
    protected void SetUpdatedBy(int userId) => SetValueNoCheck("UpdatedBy", userId);

    /// <summary>
    /// Set Value and not check it.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <param name="value">Value.</param>
    protected void SetValueNoCheck(string? key, object? value) => PutAttribute(key, value);

    /// <summary>
    /// Set value for all.
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <param name="value">Value.</param>
    public void SetValue(string? key, object? value) => PutAttribute(key, value);

    /// <summary>
    /// Get value as Timestamp.
    /// </summary>
    /// <param name="value">Value for cast.</param>
    /// <returns>The timestamp, or <see langword="null"/>.</returns>
    public static DateTime? GetValueAsTimestamp(object? value)
    {
        if (value is not null)
        {
            if (value is DateTime timestamp)
            {
                return timestamp;
            }

            if (value is long millis)
            {
                return DateTimeOffset.FromUnixTimeMilliseconds(millis).LocalDateTime;
            }
        }

        return null;
    }

    /// <summary>
    /// Get the transaction name.
    /// </summary>
    /// <returns>The transaction name.</returns>
    public string? GetTransactionName() => transactionName;

    /// <summary>
    /// Set the transaction name.
    /// </summary>
    /// <param name="transactionName">Transaction name.</param>
    public void SetTransactionName(string? transactionName) => this.transactionName = transactionName;

    /// <summary>
    /// Get the context.
    /// </summary>
    /// <returns>The context.</returns>
    public IDictionary<string, object?>? GetContext() => context;

    /// <summary>
    /// Set the context.
    /// </summary>
    /// <param name="context">Context.</param>
    public void SetContext(IDictionary<string, object?>? context) => this.context = context;

    /// <summary>
    /// Java <c>toString</c>.
    /// </summary>
    /// <returns>The attribute dump.</returns>
    public override string ToString() => "EntityWrapper [attributes=" + attributes + "]";

    /// <summary>
    /// Java's <c>Map.get</c>; a null key reads as absent (see the type remarks).
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <returns>The stored value, or <see langword="null"/>.</returns>
    private object? GetAttribute(string? key)
        => key is not null && attributes.TryGetValue(key, out var value) ? value : null;

    /// <summary>
    /// Java's <c>Map.put</c>; a null key cannot be stored (see the type remarks).
    /// </summary>
    /// <param name="key">Attribute key.</param>
    /// <param name="value">Value.</param>
    private void PutAttribute(string? key, object? value)
    {
        if (key is not null)
        {
            attributes[key] = value;
        }
    }

    /// <summary>
    /// Get Value as int.
    /// </summary>
    /// <param name="value">Value for cast.</param>
    /// <returns>int value or 0.</returns>
    private static int GetValueAsInt(object? value)
    {
        if (value is int intValue)
        {
            return intValue;
        }

        if (value is null)
        {
            return 0;
        }

        try
        {
            return int.Parse(value.ToString()!, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            return 0;
        }
    }

    /// <summary>
    /// Get Column Value.
    /// </summary>
    /// <param name="value">Value for cast.</param>
    /// <returns>value or <see langword="null"/>.</returns>
    private static string? GetValueAsString(object? value) => value?.ToString();

    /// <summary>
    /// Get value as Boolean.
    /// </summary>
    /// <param name="value">Value for cast.</param>
    /// <returns>boolean value.</returns>
    private static bool GetValueAsBoolean(object? value)
    {
        if (value is not null)
        {
            if (value is bool boolValue)
            {
                return boolValue;
            }

            return "Y".Equals(value);
        }

        return false;
    }

    /// <summary>
    /// Get value as big decimal.
    /// </summary>
    /// <param name="value">Value for cast.</param>
    /// <returns>The amount, or 0.</returns>
    private static decimal GetValueAsBigDecimal(object? value)
    {
        var bigDecimalValue = 0m;
        if (value is not null)
        {
            if (value is decimal decimalValue)
            {
                return decimalValue;
            }

            if (value is double doubleValue)
            {
                bigDecimalValue = (decimal)doubleValue;
            }
            else if (value is float floatValue)
            {
                bigDecimalValue = (decimal)floatValue;
            }
            else if (value is int integerValue)
            {
                bigDecimalValue = integerValue;
            }
        }

        //  Default
        return bigDecimalValue;
    }

    /// <summary>
    /// Get Database value as list.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="value">Value for cast.</param>
    /// <returns>The list, or <see langword="null"/>.</returns>
    private static List<T>? GetValueAsList<T>(object? value) => value as List<T>;
}
