using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Reference list entry (e.g. document status), with translated lookups.
/// Port of <c>org.compiere.model.MRefList</c>.
/// </summary>
public class MRefList : X_AD_Ref_List
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRefList));
    private static readonly CCache<string, string> Cache = new(Table_Name, 20);
    private static readonly CCache<string, MRefList> ReferenceListCache = new("MRefList", 50);

    /// <summary>Loads a reference list entry by ID.</summary>
    public MRefList(IDictionary<string, object?> ctx, int adRefListId, string? trxName = null)
        : base(ctx, adRefListId, trxName)
    {
        if (adRefListId == 0)
        {
            EntityType = "U"; // UserMaintained, as X_AD_Ref_List.ENTITYTYPE_UserMaintained in Java.
        }
    }

    /// <summary>Creates an entry from the current reader row.</summary>
    public MRefList(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the reference list entry for a reference and value.</summary>
    public static MRefList? Get(IDictionary<string, object?> ctx, int referenceId, string? value, string? trxName)
    {
        var key = referenceId.ToString(CultureInfo.InvariantCulture) + "-" + value;
        var cached = ReferenceListCache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var referenceList = new Query(ctx, Table_Name, "AD_Reference_ID=? AND Value=?", trxName)
            .SetParameters(referenceId, value)
            .First<MRefList>();

        if (referenceList is not null)
        {
            referenceList.Set_TrxName(null);
            ReferenceListCache.Put(key, referenceList);
        }

        return referenceList;
    }

    /// <summary>Returns the translated name of a list value (cached).</summary>
    public static string GetListName(IDictionary<string, object?> ctx, int adReferenceId, string? value)
    {
        var adLanguage = Env.GetAD_Language(ctx);
        var key = adLanguage + "_" + adReferenceId.ToString(CultureInfo.InvariantCulture) + "_" + value;
        var cached = Cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var isBaseLanguage = Env.IsBaseLanguage(adLanguage, "AD_Ref_List");
        var sql = isBaseLanguage
            ? "SELECT Name FROM AD_Ref_List WHERE AD_Reference_ID=? AND Value=?"
            : "SELECT t.Name FROM AD_Ref_List_Trl t"
              + " INNER JOIN AD_Ref_List r ON (r.AD_Ref_List_ID=t.AD_Ref_List_ID) "
              + "WHERE r.AD_Reference_ID=? AND r.Value=? AND t.AD_Language=?";

        string? retValue = null;
        try
        {
            retValue = isBaseLanguage
                ? DB.GetSQLValueStringEx(null, sql, adReferenceId, value)
                : DB.GetSQLValueStringEx(null, sql, adReferenceId, value, adLanguage);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql + " -- " + key, ex);
        }

        // Save into cache.
        if (retValue is null)
        {
            retValue = "";
            Log.Warning("Not found " + key);
        }

        Cache.Put(key, retValue);
        return retValue;
    }

    /// <summary>Returns the translated description of a list value (cached).</summary>
    public static string GetListDescription(IDictionary<string, object?> ctx, string? listName, string? value)
    {
        var adLanguage = Env.GetAD_Language(ctx);
        var key = adLanguage + "_" + listName + "_" + value;
        var cached = Cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var isBaseLanguage = Env.IsBaseLanguage(adLanguage, "AD_Ref_List");
        var sql = isBaseLanguage
            ? "SELECT a.Description FROM AD_Ref_List a, AD_Reference b"
              + " WHERE b.Name=? AND a.Value=?"
              + " AND a.AD_Reference_ID = b.AD_Reference_ID"
            : "SELECT t.Description FROM AD_Reference r"
              + " INNER JOIN AD_Ref_List rl ON (r.AD_Reference_ID=rl.AD_Reference_ID)"
              + " INNER JOIN AD_Ref_List_Trl t ON (t.AD_Ref_List_ID=rl.AD_Ref_List_ID)"
              + " WHERE r.Name=? AND rl.Value=? AND t.AD_Language=?";

        string? retValue = null;
        try
        {
            retValue = isBaseLanguage
                ? DB.GetSQLValueStringEx(null, sql, listName, value)
                : DB.GetSQLValueStringEx(null, sql, listName, value, adLanguage);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql + " -- " + key, ex);
        }

        // Save into cache.
        if (retValue is null)
        {
            retValue = "";
            Log.Info("getListDescription - Not found " + key);
        }

        Cache.Put(key, retValue);
        return retValue;
    }

    /// <summary>Returns the translated list values; optionally prefixed with an empty entry.</summary>
    public static ValueNamePair[] GetList(IDictionary<string, object?> ctx, int adReferenceId, bool optional)
    {
        var adLanguage = Env.GetAD_Language(ctx);
        var isBaseLanguage = Env.IsBaseLanguage(adLanguage, "AD_Ref_List");
        var sql = isBaseLanguage
            ? "SELECT Value, Name FROM AD_Ref_List WHERE AD_Reference_ID=? AND IsActive='Y' ORDER BY Name"
            : "SELECT r.Value, t.Name FROM AD_Ref_List_Trl t"
              + " INNER JOIN AD_Ref_List r ON (r.AD_Ref_List_ID=t.AD_Ref_List_ID)"
              + " WHERE r.AD_Reference_ID=? AND t.AD_Language=? AND r.IsActive='Y'"
              + " ORDER BY t.Name";

        var list = new List<ValueNamePair>();
        if (optional)
        {
            list.Add(new ValueNamePair("", ""));
        }

        try
        {
            using var statement = isBaseLanguage
                ? DB.PrepareStatement(sql, new object?[] { adReferenceId })
                : DB.PrepareStatement(sql, new object?[] { adReferenceId, adLanguage });

            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new ValueNamePair(reader.GetString(0), reader.GetString(1)));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    }

    /// <summary>Clears the value cache.</summary>
    public static void ResetCache()
    {
        Cache.Clear();
        ReferenceListCache.Clear();
    }

    /// <summary>The entry name.</summary>
    public override string ToString() => Name ?? "";
}
