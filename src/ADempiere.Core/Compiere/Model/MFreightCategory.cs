using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Freight category.
/// Port of <c>org.compiere.model.MFreightCategory</c>.
/// </summary>
public class MFreightCategory : X_M_FreightCategory
{
    private static readonly CCache<int, MFreightCategory> freightCategoryCacheIds = new(Table_Name, 30);

    /// <summary>Loads a freight category by ID.</summary>
    public MFreightCategory(IDictionary<string, object?> ctx, int freightCategoryId, string? trxName = null)
        : base(ctx, freightCategoryId, trxName)
    {
    }

    /// <summary>Creates a freight category from the current reader row.</summary>
    public MFreightCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached freight category by ID, or <see langword="null"/>.</summary>
    public static MFreightCategory? GetById(IDictionary<string, object?> ctx, int freightCategoryId, string? trxName)
    {
        if (freightCategoryId <= 0)
        {
            return null;
        }

        var cached = freightCategoryCacheIds.Get(freightCategoryId);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var category = new Query(ctx, Table_Name, COLUMNNAME_M_FreightCategory_ID + "=?", trxName)
            .SetParameters(freightCategoryId)
            .First<MFreightCategory>();

        if (category is not null && category.GetID() > 0)
        {
            freightCategoryCacheIds.Put(category.GetID(), category);
        }

        return category;
    }

    /// <summary>Returns the freight category with the given value, or <see langword="null"/>.</summary>
    public static MFreightCategory? GetByValue(IDictionary<string, object?> ctx, string? value, string? trxName)
        => new Query(ctx, Table_Name, "Value=?", trxName)
            .SetClient_ID()
            .SetParameters(value)
            .First<MFreightCategory>();

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => freightCategoryCacheIds.Clear();
}
