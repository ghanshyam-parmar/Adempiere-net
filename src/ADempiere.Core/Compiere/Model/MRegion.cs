using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Region (state/province) model.
/// Port of <c>org.compiere.model.MRegion</c>.
/// </summary>
/// <remarks>
/// The cache, lookups, sorting and constructors are complete; Java's <c>main</c> test harness is omitted.
/// </remarks>
public sealed class MRegion : X_C_Region, IComparer<object?>
{
    private static CCache<string, MRegion>? s_regions;
    private static MRegion? s_default;
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRegion));

    /// <summary>Loads a region by ID.</summary>
    public MRegion(IDictionary<string, object?> ctx, int cRegionId, string? trxName = null)
        : base(ctx, cRegionId, trxName)
    {
    }

    /// <summary>Creates a region from the current reader row.</summary>
    public MRegion(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a region for a country.</summary>
    public MRegion(MCountry country, string? regionName)
        : base(country.GetCtx(), 0, country.Get_TrxName())
    {
        // C_Country_ID is read-only in the generated class (not updateable in the dictionary), so set it directly.
        Set_ValueNoCheck("C_Country_ID", country.C_Country_ID);
        Name = regionName;
    }

    /// <summary>Returns the cached region with <paramref name="cRegionId"/>, or <see langword="null"/>.</summary>
    public static MRegion? Get(IDictionary<string, object?> ctx, int cRegionId)
    {
        if (s_regions is null || s_regions.Size() == 0)
        {
            LoadAllRegions(ctx);
        }

        var key = cRegionId.ToString(CultureInfo.InvariantCulture);
        var cached = s_regions!.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var region = new MRegion(ctx, cRegionId, null);
        if (region.C_Region_ID == cRegionId)
        {
            s_regions.Put(key, region);
            return region;
        }

        return null;
    }

    /// <summary>Returns the default region, or <see langword="null"/>.</summary>
    public static MRegion? GetDefault(IDictionary<string, object?> ctx)
    {
        if (s_regions is null || s_regions.Size() == 0)
        {
            LoadAllRegions(ctx);
        }

        return s_default;
    }

    /// <summary>Returns all regions, sorted by name.</summary>
    public static MRegion[] GetRegions(IDictionary<string, object?> ctx)
    {
        if (s_regions is null || s_regions.Size() == 0)
        {
            LoadAllRegions(ctx);
        }

        var regions = s_regions!.Values().ToArray();
        Array.Sort(regions, new MRegion(ctx, 0, null));
        return regions;
    }

    /// <summary>Returns the regions of <paramref name="cCountryId"/>, sorted by name.</summary>
    public static MRegion[] GetRegions(IDictionary<string, object?> ctx, int cCountryId)
    {
        if (s_regions is null || s_regions.Size() == 0)
        {
            LoadAllRegions(ctx);
        }

        var list = s_regions!.Values().Where(r => r.C_Country_ID == cCountryId).ToArray();
        Array.Sort(list, new MRegion(ctx, 0, null));
        return list;
    }

    /// <summary>Clears the region cache.</summary>
    public static void ResetCache()
    {
        s_regions = null;
        s_default = null;
    }

    /// <summary>Loads all active regions and remembers the default one.</summary>
    private static void LoadAllRegions(IDictionary<string, object?> ctx)
    {
        s_regions = new CCache<string, MRegion>("C_Region", 100);
        const string Sql = "SELECT * FROM C_Region WHERE IsActive='Y'";

        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var region = new MRegion(ctx, reader, null);
                s_regions.Put(region.C_Region_ID.ToString(CultureInfo.InvariantCulture), region);
                if (region.IsDefault == "Y")
                {
                    s_default = region;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        Log.Fine(s_regions.Size() + " - default=" + s_default);
    }

    /// <summary>Compares two regions by their string representation.</summary>
    public override int Compare(object? x, object? y)
        => string.CompareOrdinal(x?.ToString() ?? "", y?.ToString() ?? "");

    /// <summary>The region name.</summary>
    public override string ToString() => Name ?? "";
}
