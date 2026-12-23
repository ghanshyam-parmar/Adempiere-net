using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request category.
/// Port of <c>org.compiere.model.MRequestCategory</c>.
/// </summary>
public class MRequestCategory : X_R_Category
{
    private static readonly CCache<int, MRequestCategory> s_cache = new("R_Category", 20);

    /// <summary>Loads a request category by ID.</summary>
    public MRequestCategory(IDictionary<string, object?> ctx, int rCategoryId, string? trxName = null)
        : base(ctx, rCategoryId, trxName)
    {
    }

    /// <summary>Creates a request category from the current reader row.</summary>
    public MRequestCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached request category, loading it when needed.</summary>
    public static MRequestCategory Get(IDictionary<string, object?> ctx, int rCategoryId)
    {
        var cached = s_cache.Get(rCategoryId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MRequestCategory(ctx, rCategoryId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(rCategoryId, retValue);
        }

        return retValue;
    }
}
