using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Address location.
/// Port of <c>org.compiere.model.MLocation</c>.
/// </summary>
/// <remarks>
/// Complete except the account-description refresh inside <c>afterSave</c>, which calls
/// <c>MAccount.updateValueDescription</c>; that class is not ported yet, so the branch is marked rather than
/// faked. Everything else, including the map/route URL helpers and the display-sequence parser, is ported.
/// </remarks>
public class MLocation : X_C_Location
{
    /// <summary>Prefix for map URLs.</summary>
    public static readonly string LOCATION_MAPS_URL_PREFIX = MSysConfig.GetValue("LOCATION_MAPS_URL_PREFIX") ?? "";

    /// <summary>Prefix for route URLs.</summary>
    public static readonly string LOCATION_MAPS_ROUTE_PREFIX = MSysConfig.GetValue("LOCATION_MAPS_ROUTE_PREFIX") ?? "";

    /// <summary>Route source address marker.</summary>
    public static readonly string LOCATION_MAPS_SOURCE_ADDRESS = MSysConfig.GetValue("LOCATION_MAPS_SOURCE_ADDRESS") ?? "";

    /// <summary>Route destination address marker.</summary>
    public static readonly string LOCATION_MAPS_DESTINATION_ADDRESS = MSysConfig.GetValue("LOCATION_MAPS_DESTINATION_ADDRESS") ?? "";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MLocation));
    private static readonly CCache<int, MLocation> Cache = new("C_Location", 100, 30);

    private MCountry? m_c;
    private MRegion? m_r;

    /// <summary>Loads a location by ID.</summary>
    public MLocation(IDictionary<string, object?> ctx, int cLocationId, string? trxName = null)
        : base(ctx, cLocationId, trxName)
    {
        if (cLocationId == 0)
        {
            var defaultCountry = MCountry.GetDefault(GetCtx());
            SetCountry(defaultCountry);
            var defaultRegion = MRegion.GetDefault(GetCtx());
            if (defaultRegion is not null
                && defaultCountry is not null
                && defaultRegion.C_Country_ID == defaultCountry.C_Country_ID)
            {
                SetRegion(defaultRegion);
            }
        }
    }

    /// <summary>Creates a location from the current reader row.</summary>
    public MLocation(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a location for a country and optional region.</summary>
    public MLocation(MCountry country, MRegion? region)
        : base(country.GetCtx(), 0, country.Get_TrxName())
    {
        SetCountry(country);
        SetRegion(region);
    }

    /// <summary>Creates a location from country, region and city.</summary>
    public MLocation(IDictionary<string, object?> ctx, int cCountryId, int cRegionId, string? city, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        SetC_Country_ID(cCountryId);
        SetC_Region_ID(cRegionId);
        City = city;
    }

    /// <summary>Returns the map URL for a location.</summary>
    public static string GetMapUrl(MLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);

        var latitude = location.Latitude ?? 0m;
        var longitude = location.Longitude ?? 0m;
        var locationUrl = latitude != 0m && longitude != 0m
            ? location.Latitude!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + ","
              + location.Longitude!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : location.GetMapsLocation();

        return LOCATION_MAPS_URL_PREFIX + locationUrl;
    }

    /// <summary>Returns the route URL between two locations.</summary>
    public static string GetRouteUrl(MLocation from, MLocation to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        var locationFrom = to.Latitude is not null && to.Longitude is not null
                           && to.Latitude.Value != 0m && to.Longitude.Value != 0m
            ? to.Latitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + ","
              + to.Longitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : to.GetMapsLocation();

        var locationTo = from.Latitude is not null && from.Longitude is not null
                         && from.Latitude.Value != 0m && from.Longitude.Value != 0m
            ? from.Latitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + ","
              + from.Longitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : from.GetMapsLocation();

        return LOCATION_MAPS_ROUTE_PREFIX
               + LOCATION_MAPS_SOURCE_ADDRESS + locationFrom
               + LOCATION_MAPS_DESTINATION_ADDRESS + locationTo;
    }

    /// <summary>Returns the location, cached when no transaction is used.</summary>
    public static MLocation? Get(IDictionary<string, object?> ctx, int cLocationId, string? trxName)
    {
        // New.
        if (cLocationId == 0)
        {
            return new MLocation(ctx, cLocationId, trxName);
        }

        MLocation? retValue = null;
        if (trxName is null)
        {
            retValue = Cache.Get(cLocationId);
        }

        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MLocation(ctx, cLocationId, trxName);
        if (retValue.GetID() != 0) // Found
        {
            if (trxName is null)
            {
                Cache.Put(cLocationId, retValue);
            }

            return retValue;
        }

        return null; // Not found
    }

    /// <summary>Returns the location of a business-partner location, or <see langword="null"/>.</summary>
    public static MLocation? GetBPLocation(IDictionary<string, object?> ctx, int cBPartnerLocationId, string? trxName)
    {
        if (cBPartnerLocationId == 0)
        {
            return null; // Load default
        }

        const string Sql = "SELECT * FROM C_Location l "
                           + "WHERE C_Location_ID IN (SELECT C_Location_ID FROM C_BPartner_Location WHERE C_BPartner_Location_ID=?)";

        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { cBPartnerLocationId }, trxName);
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MLocation(ctx, reader, trxName) : null;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql + " - " + cBPartnerLocationId, ex);
            return null;
        }
    }

    /// <summary>Clears the location cache.</summary>
    public static void ResetCache() => Cache.Clear();

    /// <summary>Sets the country; a null country falls back to the default.</summary>
    public void SetCountry(MCountry? country)
    {
        m_c = country ?? MCountry.GetDefault(GetCtx());
        Set_ValueNoCheck("C_Country_ID", m_c?.C_Country_ID ?? 0);
    }

    /// <summary>Sets the country by ID, resetting the region when the country changes.</summary>
    public void SetC_Country_ID(int cCountryId)
    {
        if (Get_ValueAsInt(GetColumnIndex("C_Country_ID")) != cCountryId)
        {
            SetRegion(null);
        }

        SetCountry(MCountry.Get(GetCtx(), cCountryId));
    }

    /// <summary>The country of this location.</summary>
    public MCountry? GetCountry()
    {
        // Reset country if it does not match.
        if (m_c is not null && m_c.GetID() != Get_ValueAsInt(GetColumnIndex("C_Country_ID")))
        {
            m_c = null;
        }

        if (m_c is null)
        {
            var countryId = Get_ValueAsInt(GetColumnIndex("C_Country_ID"));
            m_c = countryId != 0 ? MCountry.Get(GetCtx(), countryId) : MCountry.GetDefault(GetCtx());
        }

        return m_c;
    }

    /// <summary>The country name, or <c>""</c>.</summary>
    public string? GetCountryName() => GetCountry()?.Name;

    /// <summary>Returns the country name, or <see langword="null"/> for the local country.</summary>
    public string? GetCountry(bool local)
    {
        if (local && Get_ValueAsInt(GetColumnIndex("C_Country_ID")) == (MCountry.GetDefault(GetCtx())?.C_Country_ID ?? -1))
        {
            return null;
        }

        return GetCountryName();
    }

    /// <summary>Returns the translated country name, or <see langword="null"/> for the local country.</summary>
    public string? GetCountry(bool local, string? language)
    {
        if (local && Get_ValueAsInt(GetColumnIndex("C_Country_ID")) == (MCountry.GetDefault(GetCtx())?.C_Country_ID ?? -1))
        {
            return null;
        }

        return GetCountry()?.GetTrlName(language);
    }

    /// <summary>Sets the region (or clears it), keeping the country consistent.</summary>
    public void SetRegion(MRegion? region)
    {
        m_r = region;
        if (region is null)
        {
            Set_ValueNoCheck("C_Region_ID", 0);
        }
        else
        {
            Set_ValueNoCheck("C_Region_ID", m_r!.C_Region_ID);
            RegionName = m_r.Name;
            if (m_r.C_Country_ID != Get_ValueAsInt(GetColumnIndex("C_Country_ID")))
            {
                Log.Info("Region(" + region + ") C_Country_ID=" + region.C_Country_ID
                         + " - From  C_Country_ID=" + Get_ValueAsInt(GetColumnIndex("C_Country_ID")));
                SetC_Country_ID(region.C_Country_ID);
            }
        }
    }

    /// <summary>Sets the region by ID, validating it against the country.</summary>
    public void SetC_Region_ID(int cRegionId)
    {
        if (cRegionId == 0)
        {
            SetRegion(null);
        }
        else if (Get_ValueAsInt(GetColumnIndex("C_Country_ID")) != 0)
        {
            var country = GetCountry();
            if (country is not null && country.IsValidRegion(cRegionId))
            {
                Set_ValueNoCheck("C_Region_ID", cRegionId);
            }
            else
            {
                SetRegion(null);
            }
        }
        else
        {
            SetRegion(MRegion.Get(GetCtx(), cRegionId));
        }
    }

    /// <summary>The region of this location, or <see langword="null"/>.</summary>
    public MRegion? GetRegion()
    {
        // Reset region if it does not match.
        if (m_r is not null && m_r.GetID() != Get_ValueAsInt(GetColumnIndex("C_Region_ID")))
        {
            m_r = null;
        }

        if (m_r is null && Get_ValueAsInt(GetColumnIndex("C_Region_ID")) != 0)
        {
            m_r = MRegion.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("C_Region_ID")));
        }

        return m_r;
    }

    /// <summary>The (local) region name, or <c>""</c>.</summary>
    public string? GetRegionName() => GetRegionName(false);

    /// <summary>The region name; when <paramref name="getFromRegion"/> is true it is read from the region.</summary>
    public string? GetRegionName(bool getFromRegion)
    {
        var country = GetCountry();
        var region = GetRegion();
        if (getFromRegion && country is not null && country.HasRegion == "Y" && region is not null)
        {
            Set_ValueNoCheck("RegionName", ""); // Avoid duplicates
            return region.Name;
        }

        return RegionName ?? "";
    }

    /// <summary>Compares this location with the given address parts.</summary>
    public bool Equals(int cCountryId, int cRegionId, string? postal, string? postalAdd,
        string? city, string? address1, string? address2)
    {
        if (cCountryId != 0 && Get_ValueAsInt(GetColumnIndex("C_Country_ID")) != cCountryId)
        {
            return false;
        }

        // Java temporarily removed the C_Region_ID criterion.
        if (!EqualsNull(postal, Postal)
            || !EqualsNull(postalAdd, Postal_Add)
            || !EqualsNull(city, City)
            || !EqualsNull(address1, Address1)
            || !EqualsNull(address2, Address2))
        {
            return false;
        }

        return true;
    }

    /// <summary>Compares two strings treating null as <c>""</c>, ignoring case.</summary>
    private static bool EqualsNull(string? c1, string? c2)
        => string.Equals(c1 ?? "", c2 ?? "", StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override bool Equals(object? cmp)
    {
        if (cmp is null)
        {
            return false;
        }

        if (cmp.GetType() == GetType())
        {
            return ((PO)cmp).GetID() == GetID();
        }

        return base.Equals(cmp);
    }

    /// <inheritdoc />
    public override int GetHashCode() => GetID();

    /// <summary>Whether the address lines print in reverse order for the country.</summary>
    public bool IsAddressLinesReverse()
    {
        var country = GetCountry();
        if (Get_ValueAsInt(GetColumnIndex("C_Country_ID")) == (MCountry.GetDefault(GetCtx())?.C_Country_ID ?? -1))
        {
            return country?.IsAddressLinesLocalReverse == "Y";
        }

        return country?.IsAddressLinesReverse == "Y";
    }

    /// <summary>The formatted city/region/postal line.</summary>
    public string GetCityRegionPostal() => ParseCRP(GetCountry());

    /// <summary>Parses city/region/postal according to the country's display sequence.</summary>
    private string ParseCRP(MCountry? c)
    {
        if (c is null)
        {
            return "CountryNotFound";
        }

        var local = Get_ValueAsInt(GetColumnIndex("C_Country_ID")) == (MCountry.GetDefault(GetCtx())?.C_Country_ID ?? -1);
        var inStr = local ? c.GetDisplaySequenceLocal() : c.GetDisplaySequence();
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@', StringComparison.Ordinal);
        while (i != -1)
        {
            outStr.Append(inStr[..i]);              // Up to @
            inStr = inStr[(i + 1)..];               // From first @

            var j = inStr.IndexOf('@', StringComparison.Ordinal); // Next @
            string token;
            if (j < 0)
            {
                token = "";                          // No second tag
                j = i + 1;
            }
            else
            {
                token = inStr[..j];
            }

            switch (token)
            {
                case "C":
                    if (City is not null)
                    {
                        outStr.Append(City);
                    }

                    break;
                case "R":
                    if (GetRegion() is not null)
                    {
                        outStr.Append(GetRegion()!.Name);
                    }
                    else if (!string.IsNullOrEmpty(RegionName))
                    {
                        outStr.Append(RegionName);
                    }

                    break;
                case "P":
                    if (Postal is not null)
                    {
                        outStr.Append(Postal);
                    }

                    break;
                case "A":
                    var add = Postal_Add;
                    if (!string.IsNullOrEmpty(add))
                    {
                        outStr.Append('-').Append(add);
                    }

                    break;
                default:
                    outStr.Append('@').Append(token).Append('@');
                    break;
            }

            inStr = inStr[(j + 1)..];               // From second @
            i = inStr.IndexOf('@', StringComparison.Ordinal);
        }

        outStr.Append(inStr);                       // Add the rest

        // Print region name if entered and not part of the pattern.
        if (!c.GetDisplaySequence().Contains("@R@", StringComparison.Ordinal)
            && !string.IsNullOrEmpty(RegionName))
        {
            outStr.Append(' ').Append(RegionName);
        }

        Log.Finest("parseCRP - " + c.GetDisplaySequence() + " -> " + outStr);
        return Compiere.Util.Util.Replace(outStr.ToString(), "\\n", "\n") ?? "";
    }

    /// <summary>The printable address.</summary>
    public override string ToString()
    {
        var retStr = new StringBuilder();
        if (IsAddressLinesReverse())
        {
            // City, Region, Postal
            retStr.Append(", ").Append(ParseCRP(GetCountry()));
            if (!string.IsNullOrEmpty(Address4))
            {
                retStr.Append(", ").Append(Address4);
            }

            if (!string.IsNullOrEmpty(Address3))
            {
                retStr.Append(", ").Append(Address3);
            }

            if (!string.IsNullOrEmpty(Address2))
            {
                retStr.Append(", ").Append(Address2);
            }

            if (Address1 is not null)
            {
                retStr.Append(Address1);
            }
        }
        else
        {
            if (Address1 is not null)
            {
                retStr.Append(Address1);
            }

            if (!string.IsNullOrEmpty(Address2))
            {
                retStr.Append(", ").Append(Address2);
            }

            if (!string.IsNullOrEmpty(Address3))
            {
                retStr.Append(", ").Append(Address3);
            }

            if (!string.IsNullOrEmpty(Address4))
            {
                retStr.Append(", ").Append(Address4);
            }

            // City, Region, Postal
            retStr.Append(", ").Append(ParseCRP(GetCountry()));
        }

        return retStr.ToString();
    }

    /// <summary>The printable address with CR line endings.</summary>
    public string ToStringCR()
    {
        var retStr = new StringBuilder();
        if (IsAddressLinesReverse())
        {
            retStr.Append(ParseCRP(GetCountry()));
            if (!string.IsNullOrEmpty(Address4))
            {
                retStr.Append('\n').Append(Address4);
            }

            if (!string.IsNullOrEmpty(Address3))
            {
                retStr.Append('\n').Append(Address3);
            }

            if (!string.IsNullOrEmpty(Address2))
            {
                retStr.Append('\n').Append(Address2);
            }

            if (Address1 is not null)
            {
                retStr.Append('\n').Append(Address1);
            }
        }
        else
        {
            if (Address1 is not null)
            {
                retStr.Append(Address1);
            }

            if (!string.IsNullOrEmpty(Address2))
            {
                retStr.Append('\n').Append(Address2);
            }

            if (!string.IsNullOrEmpty(Address3))
            {
                retStr.Append('\n').Append(Address3);
            }

            if (!string.IsNullOrEmpty(Address4))
            {
                retStr.Append('\n').Append(Address4);
            }

            retStr.Append('\n').Append(ParseCRP(GetCountry()));
        }

        return retStr.ToString();
    }

    /// <summary>The detailed representation.</summary>
    public string ToStringX()
        => "MLocation=[" + GetID() + ",C_Country_ID=" + Get_ValueAsInt(GetColumnIndex("C_Country_ID"))
           + ",C_Region_ID=" + Get_ValueAsInt(GetColumnIndex("C_Region_ID"))
           + ",Postal=" + Postal + "]";

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Org_ID")) != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        // Region check.
        if (Get_ValueAsInt(GetColumnIndex("C_Region_ID")) != 0 || RegionName is not null)
        {
            if (m_c is null || m_c.C_Country_ID != Get_ValueAsInt(GetColumnIndex("C_Country_ID")))
            {
                GetCountry();
            }

            if (m_c is not null && m_c.HasRegion != "Y")
            {
                SetC_Region_ID(0);
                Set_ValueNoCheck("RegionName", null);
            }
        }

        if (Get_ValueAsInt(GetColumnIndex("C_City_ID")) <= 0 && !string.IsNullOrEmpty(City))
        {
            var cityId = DB.GetSQLValue(Get_TrxName(),
                "SELECT C_City_ID FROM C_City WHERE C_Country_ID=? AND COALESCE(C_Region_ID,0)=? AND Name=?",
                Get_ValueAsInt(GetColumnIndex("C_Country_ID")),
                Get_ValueAsInt(GetColumnIndex("C_Region_ID")),
                City);

            if (cityId > 0)
            {
                Set_ValueNoCheck("C_City_ID", cityId);
            }
        }

        // Check city.
        if (m_c is not null && m_c.AllowCitiesOutOfList != "Y" && Get_ValueAsInt(GetColumnIndex("C_City_ID")) <= 0)
        {
            Log.SaveError("CityNotFound", Msg.Translate(GetCtx(), "CityNotFound"));
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // NOTE: Java refreshes the account description through MAccount.updateValueDescription here; that class is
        // not ported yet, so the call is intentionally absent rather than stubbed.
        return success;
    }

    /// <summary>The location as a map search string.</summary>
    public string GetMapsLocation()
    {
        var region = new MRegion(Env.GetCtx(), Get_ValueAsInt(GetColumnIndex("C_Region_ID")), Get_TrxName());
        var address = "";
        address += Address1 is not null ? Address1 + ", " : "";
        address += Address2 is not null ? Address2 + ", " : "";
        address += City is not null ? City + ", " : "";
        address += region.Name is not null ? region.Name + ", " : "";
        address += GetCountryName() ?? "";
        return address.Replace(" ", "+", StringComparison.Ordinal);
    }
}
