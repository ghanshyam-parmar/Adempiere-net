using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// City.
/// Port of <c>org.compiere.model.MCity</c>.
/// </summary>
/// <remarks>
/// Java implements <c>Comparator</c>; the port implements <see cref="IComparer{T}"/> over <see cref="object"/>, which is
/// the C# equivalent used by the same call sites.
/// </remarks>
public sealed class MCity : X_C_City, IComparer<object?>
{
    private static readonly CCache<int, MCity> s_Cities = new("C_City", 20);

    /// <summary>Returns the cached city, or <see langword="null"/> when the id does not resolve.</summary>
    public static MCity? Get(IDictionary<string, object?> ctx, int cCityId)
    {
        var cached = s_Cities.Get(cCityId);
        if (cached is not null)
        {
            return cached;
        }

        var r = new MCity(ctx, cCityId, null);
        if (r.Get_ValueAsInt(r.GetColumnIndex("C_City_ID")) == cCityId)
        {
            s_Cities.Put(cCityId, r);
            return r;
        }

        return null;
    }

    /// <summary>Loads a city by ID.</summary>
    public MCity(IDictionary<string, object?> ctx, int cCityId, string? trxName = null)
        : base(ctx, cCityId, trxName)
    {
    }

    /// <summary>Creates a city from the current reader row.</summary>
    public MCity(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a city in a region.</summary>
    public MCity(MRegion region, string? cityName)
        : base(region.GetCtx(), 0, region.Get_TrxName())
    {
        Set_ValueNoCheck("C_Region_ID", region.Get_ValueAsInt(region.GetColumnIndex("C_Region_ID")));
        Name = cityName;
    }

    /// <inheritdoc />
    public override string ToString() => Name ?? "";

    /// <summary>Compares two objects by their string representation.</summary>
    public override int Compare(object? x, object? y)
    {
        var s1 = x?.ToString() ?? "";
        var s2 = y?.ToString() ?? "";
        return string.CompareOrdinal(s1, s2);
    }
}
