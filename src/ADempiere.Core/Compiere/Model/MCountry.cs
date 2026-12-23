using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Country model (value object).
/// Port of <c>org.compiere.model.MCountry</c>.
/// </summary>
/// <remarks>
/// Ported: the whole country cache and its default resolution (<c>get</c> by ID and by ISO code, <c>getDefault</c>,
/// <c>getCountries</c>), both constructors, the display-sequence fallbacks and <c>compare</c>.
/// <para>Not ported: <c>getTrlName</c> (needs <c>PO.get_Translation</c>, which reads the <c>_Trl</c> table) and
/// <c>isValidRegion</c> (needs <c>MRegion</c>). <c>toString</c> therefore returns the base name.</para>
/// </remarks>
public sealed class MCountry : X_C_Country, IComparer<object?>
{
    /// <summary>Default display sequence.</summary>
    private const string DefaultDisplaySequence = "@C@, @P@";

    private static string? s_AD_Language;
    private static CCache<string, MCountry>? s_countries;
    private string? m_trlName;
    private static MCountry? s_default;
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MCountry));

    /// <summary>Loads a country by ID.</summary>
    public MCountry(IDictionary<string, object?> ctx, int cCountryId, string? trxName = null)
        : base(ctx, cCountryId, trxName)
    {
        if (cCountryId == 0)
        {
            DisplaySequence = DefaultDisplaySequence;
            HasRegion = "N";
            HasPostal_Add = "N";
            IsAddressLinesLocalReverse = "N";
            IsAddressLinesReverse = "N";
        }
    }

    /// <summary>Creates a country from the current reader row.</summary>
    public MCountry(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached country with <paramref name="cCountryId"/>, or <see langword="null"/>.</summary>
    public static MCountry? Get(IDictionary<string, object?> ctx, int cCountryId)
    {
        if (s_countries is null || s_countries.Size() == 0)
        {
            LoadAllCountries(ctx);
        }

        var key = cCountryId.ToString(CultureInfo.InvariantCulture);
        var cached = s_countries!.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var country = new MCountry(ctx, cCountryId, null);
        if (country.C_Country_ID == cCountryId)
        {
            s_countries.Put(key, country);
            return country;
        }

        return null;
    }

    /// <summary>Returns the country with <paramref name="isoCode"/>, or <see langword="null"/>.</summary>
    public static MCountry? Get(IDictionary<string, object?> ctx, string? isoCode)
        => new Query(ctx, Table_Name, "CountryCode=?", null)
            .SetParameters(isoCode)
            .First<MCountry>();

    /// <summary>Returns the default country (the client language's country, else the USA entry).</summary>
    public static MCountry? GetDefault(IDictionary<string, object?> ctx)
    {
        if (s_countries is null || s_countries.Size() == 0)
        {
            LoadAllCountries(ctx);
        }

        return s_default;
    }

    /// <summary>Returns all active countries, sorted by name.</summary>
    public static MCountry[] GetCountries(IDictionary<string, object?> ctx)
    {
        if (s_countries is null || s_countries.Size() == 0)
        {
            LoadAllCountries(ctx);
        }

        var countries = s_countries!.Values().ToArray();
        Array.Sort(countries, new MCountry(ctx, 0, null));
        return countries;
    }

    /// <summary>Clears the country cache.</summary>
    public static void ResetCache()
    {
        s_countries = null;
        s_default = null;
    }

    /// <summary>Loads all active countries and picks the default from the client language.</summary>
    private static void LoadAllCountries(IDictionary<string, object?> ctx)
    {
        var client = MClient.Get(ctx);
        var language = MLanguage.Get(ctx, client.GetAD_Language());
        MCountry? usa = null;

        s_countries = new CCache<string, MCountry>("C_Country", 250);
        const string Sql = "SELECT * FROM C_Country WHERE IsActive='Y'";

        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var country = new MCountry(ctx, reader, null);
                s_countries.Put(country.C_Country_ID.ToString(CultureInfo.InvariantCulture), country);

                // Country code of the client language.
                if (language is not null && language.CountryCode == country.CountryCode)
                {
                    s_default = country;
                }

                if (country.C_Country_ID == 100) // USA
                {
                    usa = country;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        s_default ??= usa;
        Log.Fine("#" + s_countries.Size() + " - Default=" + s_default);
    }

    /// <summary>The display sequence, falling back to the default.</summary>
    public string GetDisplaySequence()
    {
        var ds = DisplaySequence;
        return string.IsNullOrEmpty(ds) ? DefaultDisplaySequence : ds!;
    }

    /// <summary>The local display sequence, falling back to the display sequence.</summary>
    public string GetDisplaySequenceLocal()
    {
        var ds = DisplaySequenceLocal;
        return string.IsNullOrEmpty(ds) ? GetDisplaySequence() : ds!;
    }

    /// <summary>The translated name for the current context language, or the base name.</summary>
    public string? GetTrlName()
    {
        if (m_trlName is null && GetEnvLanguage() is { } language)
        {
            m_trlName = Get_Translation(COLUMNNAME_Name, language);
            m_trlName ??= Name;
        }

        return m_trlName;
    }

    /// <summary>The translated name for <paramref name="language"/>.</summary>
    public string? GetTrlName(string? language)
    {
        if (language is not null)
        {
            m_trlName = Get_Translation(COLUMNNAME_Name, language);
        }

        return m_trlName;
    }

    /// <summary>Sets the display language used by <see cref="ToString"/> (deprecated in Java).</summary>
    public static void SetDisplayLanguage(string? adLanguage)
    {
        s_AD_Language = Language.IsBaseLanguage(adLanguage) ? null : adLanguage;
    }

    /// <summary>The context language, or <see langword="null"/> for the base language.</summary>
    private string? GetEnvLanguage()
    {
        var lang = s_AD_Language ?? Env.GetAD_Language(Env.GetCtx());
        return Language.IsBaseLanguage(lang) ? null : lang;
    }

    /// <summary>Compares two countries by their string representation.</summary>
    public override int Compare(object? x, object? y)
        => string.CompareOrdinal(x?.ToString() ?? "", y?.ToString() ?? "");

    /// <summary>Returns whether <paramref name="cRegionId"/> belongs to this country.</summary>
    public bool IsValidRegion(int cRegionId)
    {
        if (cRegionId == 0 || C_Country_ID == 0 || HasRegion != "Y")
        {
            return false;
        }

        var regions = MRegion.GetRegions(GetCtx(), C_Country_ID);
        foreach (var region in regions)
        {
            if (cRegionId == region.C_Region_ID)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The country name, translated when a non-base context language is set.</summary>
    public override string ToString() => GetTrlName() ?? Name ?? "";
}
