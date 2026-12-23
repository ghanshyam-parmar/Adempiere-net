using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// POS key layout.
/// Port of <c>org.compiere.model.MPOSKeyLayout</c>.
/// </summary>
public class MPOSKeyLayout : X_C_POSKeyLayout
{
    private static readonly CCache<int, MPOSKeyLayout> s_cache = new("C_POSKeyLayout", 3);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPOSKeyLayout));

    private MPOSKey[]? m_keys;

    /// <summary>Returns the cached key layout, loading it when needed.</summary>
    public static MPOSKeyLayout Get(IDictionary<string, object?> ctx, int cPosKeyLayoutId)
    {
        var cached = s_cache.Get(cPosKeyLayoutId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MPOSKeyLayout(ctx, cPosKeyLayoutId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cPosKeyLayoutId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a key layout by ID.</summary>
    public MPOSKeyLayout(IDictionary<string, object?> ctx, int cPosKeyLayoutId, string? trxName = null)
        : base(ctx, cPosKeyLayoutId, trxName)
    {
    }

    /// <summary>Creates a key layout from the current reader row.</summary>
    public MPOSKeyLayout(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The active keys of the layout, ordered by sequence.</summary>
    public MPOSKey[] GetKeys(bool requery)
    {
        if (m_keys is not null && !requery)
        {
            return m_keys;
        }

        var list = new List<MPOSKey>();
        const string Sql = "SELECT * FROM C_POSKey WHERE C_POSKeyLayout_ID=? AND IsActive = 'Y' ORDER BY SeqNo";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("C_POSKeyLayout_ID")) }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MPOSKey(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        m_keys = [.. list];
        return m_keys;
    }

    /// <summary>The number of keys.</summary>
    public int GetNoOfKeys() => GetKeys(false).Length;
}
