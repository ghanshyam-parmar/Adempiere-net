using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request group.
/// Port of <c>org.compiere.model.MGroup</c>.
/// </summary>
public class MGroup : X_R_Group
{
    private static readonly CCache<int, MGroup> s_cache = new("R_Group", 20);

    /// <summary>Loads a request group by ID.</summary>
    public MGroup(IDictionary<string, object?> ctx, int rGroupId, string? trxName = null)
        : base(ctx, rGroupId, trxName)
    {
    }

    /// <summary>Creates a request group from the current reader row.</summary>
    public MGroup(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached request group, loading it when needed.</summary>
    public static MGroup Get(IDictionary<string, object?> ctx, int rGroupId)
    {
        var cached = s_cache.Get(rGroupId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MGroup(ctx, rGroupId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(rGroupId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_cache.Clear();
}
