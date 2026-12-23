using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo;

/// <summary>
/// Resolves dictionary record ids by name/value/uuid with caching.
/// Port of <c>org.adempiere.pipo.IDFinder</c>.
/// </summary>
/// <remarks>
/// The access-level constants used by <see cref="IsValidateClient"/> are declared here because the generator does not
/// emit them for <c>X_AD_Table</c>; the values match Java's <c>X_AD_Table.ACCESSLEVEL_*</c>.
/// </remarks>
public static class IDFinder
{
    /// <summary>Access level: system only.</summary>
    public const string ACCESSLEVEL_SystemOnly = "4";

    /// <summary>Access level: system plus client.</summary>
    public const string ACCESSLEVEL_SystemPlusClient = "6";

    /// <summary>Access level: all.</summary>
    public const string ACCESSLEVEL_All = "7";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(IDFinder));
    private static readonly Dictionary<string, int> idCache = [];
    private static readonly Dictionary<string, string> uuidCache = [];

    /// <summary>The id of a record by name (optionally client-scoped).</summary>
    public static int Get_ID(string tableName, string? name, int clientId, string? trxName)
    {
        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append(".Name=").Append(name);
        if (IsValidateClient(clientId, tableName))
        {
            key.Append(" and AD_Client_ID=").Append(clientId);
        }

        // Check cache.
        if (idCache.TryGetValue(key.ToString(), out var cached))
        {
            return cached;
        }

        var parameters = new List<object?> { name };
        var sql = "select " + tableName + "_ID from " + tableName + " where name=?";
        if (IsValidateClient(clientId, tableName))
        {
            sql += " and AD_Client_ID=?";
            parameters.Add(clientId);
        }

        return GetID(sql, parameters, key.ToString(), true, trxName);
    }

    /// <summary>Whether the table's access level requires a client filter.</summary>
    private static bool IsValidateClient(int clientId, string tableName)
    {
        var table = MTable.Get(Env.GetCtx(), tableName);
        if (clientId == 0)
        {
            return true;
        }

        var accessLevel = table?.GetAccessLevel();
        return accessLevel != ACCESSLEVEL_All
               && accessLevel != ACCESSLEVEL_SystemPlusClient
               && accessLevel != ACCESSLEVEL_SystemOnly;
    }

    /// <summary>The id of a record by its UUID.</summary>
    public static int GetIdFromUUID(IDictionary<string, object?> ctx, string tableName, string? uuid, int clientId,
        string? trxName)
        => Get_IDWithColumn(tableName, I_AD_Element.COLUMNNAME_UUID, uuid, clientId, trxName);

    /// <summary>The id of a record by an arbitrary column value.</summary>
    public static int Get_IDWithColumn(string tableName, string columnName, object? value, int adClientId,
        string? trxName)
        => Get_IDWithColumn(tableName, columnName, value, adClientId, true, trxName);

    /// <summary>The id of a record by an arbitrary column value.</summary>
    public static int Get_IDWithColumn(string tableName, string columnName, object? value, int clientId, bool strict,
        string? trxName)
    {
        if (value is null)
        {
            return 0;
        }

        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append('.').Append(columnName).Append('=').Append(value);
        if (IsValidateClient(clientId, tableName))
        {
            key.Append(" and AD_Client_ID=").Append(clientId);
        }

        var parameters = new List<object?> { value };
        var sql = "select " + tableName + "_ID from " + tableName + " where " + columnName + " = ?";
        if (IsValidateClient(clientId, tableName))
        {
            sql += " and AD_Client_ID=?";
            parameters.Add(clientId);
        }

        sql += " Order By " + tableName + "_ID";
        return GetID(sql, parameters, key.ToString(), strict, trxName);
    }

    /// <summary>The UUID of a record by id.</summary>
    public static string? GetUUIDFromId(string tableName, int value, int clientId, string? trxName)
    {
        if (value <= 0)
        {
            return null;
        }

        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append('.').Append(tableName).Append("_ID=").Append(value);
        if (IsValidateClient(clientId, tableName))
        {
            key.Append(" and AD_Client_ID=").Append(clientId);
        }

        var parameters = new List<object?> { value };
        var sql = "select " + I_AD_Element.COLUMNNAME_UUID + " from " + tableName
                  + " where " + tableName + "_ID = ?";
        if (IsValidateClient(clientId, tableName))
        {
            sql += " and AD_Client_ID=?";
            parameters.Add(clientId);
        }

        sql += " Order By " + tableName + "_ID";
        return GetUUID(sql, parameters, key.ToString(), trxName);
    }

    /// <summary>The UUID of a tree node.</summary>
    public static string? GetUUIDFromNodeId(string tableName, int treeId, int nodeId, string? trxName)
    {
        if (nodeId <= 0)
        {
            return null;
        }

        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append(".Node_ID=").Append(nodeId)
            .Append(" AND ").Append(tableName).Append(".AD_Tree_ID=").Append(treeId);

        var sql = "select " + I_AD_Element.COLUMNNAME_UUID + " from " + tableName
                  + " where Node_ID = ? and AD_Tree_ID = ?";
        return GetUUID(sql, [nodeId, treeId], key.ToString(), trxName);
    }

    /// <summary>The node id of a tree node by UUID.</summary>
    public static int GetIdFromNodeUUID(string tableName, string? value, string? trxName)
    {
        if (Compiere.Util.Util.IsEmpty(value))
        {
            return 0;
        }

        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append('.').Append(I_AD_Element.COLUMNNAME_UUID).Append('=').Append(value);

        var sql = "select " + I_AD_TreeNode.COLUMNNAME_Node_ID + " from " + tableName
                  + " where " + I_AD_Element.COLUMNNAME_UUID + " = ?";
        return GetID(sql, [value], key.ToString(), false, trxName);
    }

    private static string? GetUUID(string sql, List<object?> parameters, string key, string? trxName)
    {
        if (uuidCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var value = DB.GetSQLValueStringEx(trxName, sql, [.. parameters]);

        // Update cache.
        if (!Compiere.Util.Util.IsEmpty(value))
        {
            uuidCache[key] = value!;
        }

        return value;
    }

    /// <summary>The id of a record by name within a master table (by master name).</summary>
    public static int Get_IDWithMaster(string tableName, string? name, string tableNameMaster, string? nameMaster,
        string? trxName)
    {
        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append(".Name=").Append(name)
            .Append(" and ").Append(tableNameMaster).Append(".Name=").Append(nameMaster);

        var sql = "select " + tableName + "_ID from " + tableName
                  + " where name = ? and " + tableNameMaster + "_ID = (select " + tableNameMaster
                  + "_ID from " + tableNameMaster + " where name = ?)";

        return GetID(sql, [name, nameMaster], key.ToString(), true, trxName);
    }

    /// <summary>The id of a record by name within a master record (by master id).</summary>
    public static int Get_IDWithMaster(string tableName, string? name, string tableNameMaster, int masterId,
        string? trxName)
    {
        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append(".Name=").Append(name)
            .Append(" and ").Append(tableNameMaster).Append('.').Append(tableNameMaster)
            .Append("_ID=").Append(masterId);

        var sql = "select " + tableName + "_ID from " + tableName
                  + " where name=? and " + tableNameMaster + "_ID=?";
        return GetID(sql, [name, masterId], key.ToString(), true, trxName);
    }

    /// <summary>The id of a record by an arbitrary column within a master record.</summary>
    public static int Get_IDWithMasterAndColumn(string tableName, string columnName, string? name,
        string tableNameMaster, int masterId, string? trxName)
    {
        var key = tableName + "." + columnName + "=" + name + tableNameMaster + "=" + masterId;
        var sql = "select " + tableName + "_ID from " + tableName
                  + " where " + columnName + " = ? and " + tableNameMaster + "_ID =?";
        return GetID(sql, [name, masterId], key, true, trxName);
    }

    /// <summary>The id of a record by column value (optionally client-scoped).</summary>
    public static int GetIDbyColumn(string tableName, string column, string? name, int clientId, string? trxName)
    {
        // Construct cache key.
        var key = new System.Text.StringBuilder();
        key.Append(tableName).Append('.').Append(column).Append('=').Append(name);
        if (IsValidateClient(clientId, tableName))
        {
            key.Append(" AND AD_Client_ID=").Append(clientId);
        }

        var parameters = new List<object?> { name };
        var sql = "SELECT " + tableName + "_ID FROM " + tableName + " WHERE " + column + "=?";
        if (IsValidateClient(clientId, tableName))
        {
            sql += " AND AD_Client_ID=?";
            parameters.Add(clientId);
        }

        return GetID(sql, parameters, key.ToString(), true, trxName);
    }

    /// <summary>The id of a record by name.</summary>
    public static int GetIDbyName(string tableName, string? name, int adClientId, string? trxName)
        => GetIDbyColumn(tableName, "Name", name, adClientId, trxName);

    /// <summary>The id of a record by value.</summary>
    public static int GetIDbyValue(string tableName, string? name, int adClientId, string? trxName)
        => GetIDbyColumn(tableName, "Value", name, adClientId, trxName);

    /// <summary>Clears the id cache.</summary>
    public static void ClearIDCache() => idCache.Clear();

    /// <summary>Clears the UUID cache.</summary>
    public static void ClearUUIDCache() => uuidCache.Clear();

    private static int GetID(string sql, List<object?> parameters, string key, bool strict, string? trxName)
    {
        if (idCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var id = 0;
        try
        {
            using var statement = DB.PrepareStatement(sql, [.. parameters], trxName);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                id = reader.GetInt32(0);
            }

            if (reader.Read())
            {
                if (strict)
                {
                    throw new NonUniqueIDLookupException(key);
                }

                Log.Warning("Non Unique ID Lookup found for " + key);
            }
        }
        catch (NonUniqueIDLookupException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new DBException(ex, sql);
        }

        // Update cache.
        if (id > 0)
        {
            idCache[key] = id;
        }

        return id;
    }
}
