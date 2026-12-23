using System.Globalization;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// System configuration values (<c>AD_SysConfig</c>), cached.
/// Partial port of <c>org.compiere.model.MSysConfig</c>.
/// </summary>
/// <remarks>
/// Java's class extends the generated <c>X_AD_SysConfig</c> (a <c>PO</c>), so the instance side
/// (constructors, <c>get</c> via <c>Query</c>) is not ported yet. The static value API — which is what the rest of
/// ADempiere uses, including <c>DB.getNextID</c>, <c>MSequence</c> and <c>PO</c> — is complete, including the
/// "cache the miss" behaviour so a missing name is not re-queried.
/// </remarks>
public static class MSysConfig
{
    /// <summary>Table name.</summary>
    public const string Table_Name = "AD_SysConfig";

    /// <summary>Column <c>Name</c>.</summary>
    public const string COLUMNNAME_Name = "Name";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MSysConfig));

    private static readonly CCache<string, string?> Cache = new(Table_Name, 40, 0);

    /// <summary>Resets the configuration cache.</summary>
    public static void ResetCache() => Cache.Clear();

    /// <summary>Returns the configuration value, or <paramref name="defaultValue"/>.</summary>
    public static string? GetValue(string name, string? defaultValue) => GetValue(name, defaultValue, 0, 0);

    /// <summary>Returns the configuration value, or <see langword="null"/>.</summary>
    public static string? GetValue(string name) => GetValue(name, null);

    /// <summary>Returns the configuration value, or <paramref name="defaultValue"/>.</summary>
    public static string? GetValue(string name, string? defaultValue, int adClientId) => GetValue(name, defaultValue, adClientId, 0);

    /// <summary>Returns the configuration value for a client, or <see langword="null"/>.</summary>
    public static string? GetValue(string name, int adClientId) => GetValue(name, null, adClientId);

    /// <summary>Returns the configuration value for a client and organization.</summary>
    public static string? GetValue(string name, int adClientId, int adOrgId) => GetValue(name, null, adClientId, adOrgId);

    /// <summary>Returns the configuration value for a client and organization, or <paramref name="defaultValue"/>.</summary>
    public static string? GetValue(string name, string? defaultValue, int adClientId, int adOrgId)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        var key = adClientId.ToString(CultureInfo.InvariantCulture) + "_"
                  + adOrgId.ToString(CultureInfo.InvariantCulture) + "_" + name;

        var cached = Cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        if (Cache.ContainsKey(key))
        {
            // Found a cached miss.
            return defaultValue;
        }

        string? value = null;
        try
        {
            const string Sql = "SELECT Value FROM AD_SysConfig"
                               + " WHERE Name=? AND AD_Client_ID IN (0, ?) AND AD_Org_ID IN (0, ?) AND IsActive='Y'"
                               + " ORDER BY AD_Client_ID DESC, AD_Org_ID DESC";

            value = DB.GetSQLValueStringEx(null, Sql, name, adClientId, adOrgId);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "getValue", ex);
        }

        if (value is not null)
        {
            value = value.Trim();
            Cache.Put(key, value);
            return value;
        }

        // Cache the miss as well, so a missing name is not queried again.
        Cache.Put(key, null);
        return defaultValue;
    }

    /// <summary>Returns the configuration value as an integer.</summary>
    public static int GetIntValue(string name, int defaultValue) => GetIntValue(name, defaultValue, 0, 0);

    /// <summary>Returns the configuration value as an integer.</summary>
    public static int GetIntValue(string name, int defaultValue, int adClientId) => GetIntValue(name, defaultValue, adClientId, 0);

    /// <summary>Returns the configuration value as an integer.</summary>
    public static int GetIntValue(string name, int defaultValue, int adClientId, int adOrgId)
    {
        var s = GetValue(name, null, adClientId, adOrgId);
        if (string.IsNullOrEmpty(s))
        {
            return defaultValue;
        }

        try
        {
            return int.Parse(s!, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            Log.Log(LogLevel.Severe, name + "=" + s, ex);
        }

        return defaultValue;
    }

    /// <summary>Returns the configuration value as a double.</summary>
    public static double GetDoubleValue(string name, double defaultValue) => GetDoubleValue(name, defaultValue, 0, 0);

    /// <summary>Returns the configuration value as a double.</summary>
    public static double GetDoubleValue(string name, double defaultValue, int adClientId) => GetDoubleValue(name, defaultValue, adClientId, 0);

    /// <summary>Returns the configuration value as a double.</summary>
    public static double GetDoubleValue(string name, double defaultValue, int adClientId, int adOrgId)
    {
        var s = GetValue(name, null, adClientId, adOrgId);
        if (string.IsNullOrEmpty(s))
        {
            return defaultValue;
        }

        try
        {
            return double.Parse(s!, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            Log.Log(LogLevel.Severe, name + "=" + s, ex);
        }

        return defaultValue;
    }

    /// <summary>Returns the configuration value as a boolean.</summary>
    public static bool GetBooleanValue(string name, bool defaultValue) => GetBooleanValue(name, defaultValue, 0, 0);

    /// <summary>Returns the configuration value as a boolean.</summary>
    public static bool GetBooleanValue(string name, bool defaultValue, int adClientId) => GetBooleanValue(name, defaultValue, adClientId, 0);

    /// <summary>Returns the configuration value as a boolean.</summary>
    public static bool GetBooleanValue(string name, bool defaultValue, int adClientId, int adOrgId)
    {
        var s = GetValue(name, null, adClientId, adOrgId);
        if (string.IsNullOrEmpty(s))
        {
            return defaultValue;
        }

        if (string.Equals(s, "Y", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(s, "N", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return bool.TryParse(s, out var parsed) && parsed;
    }
}
