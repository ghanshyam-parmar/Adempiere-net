using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request resolution.
/// Port of <c>org.compiere.model.MResolution</c>.
/// </summary>
public class MResolution : X_R_Resolution
{
    private static readonly CCache<int, MResolution> s_cache = new("R_Resolution", 10);

    /// <summary>Loads a resolution by ID.</summary>
    public MResolution(IDictionary<string, object?> ctx, int rResolutionId, string? trxName = null)
        : base(ctx, rResolutionId, trxName)
    {
    }

    /// <summary>Creates a resolution from the current reader row.</summary>
    public MResolution(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached resolution, loading it when needed.</summary>
    public static MResolution Get(IDictionary<string, object?> ctx, int rResolutionId)
    {
        var cached = s_cache.Get(rResolutionId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MResolution(ctx, rResolutionId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(rResolutionId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_cache.Clear();
}
