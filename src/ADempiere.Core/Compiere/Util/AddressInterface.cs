namespace Compiere.Util;

/// <summary>Address abstraction used by location lookups.</summary>
/// <remarks>Port of <c>org.compiere.util.AddressInterface</c>.</remarks>
public interface AddressInterface
{
    /// <summary>The number of address lines.</summary>
    int Size();

    /// <summary>Street line 1.</summary>
    string? GetStreet1();
    void SetStreet1(string? street1);

    /// <summary>Street line 2.</summary>
    string? GetStreet2();
    void SetStreet2(string? street2);

    /// <summary>Street line 3.</summary>
    string? GetStreet3();
    void SetStreet3(string? street3);

    /// <summary>Street line 4.</summary>
    string? GetStreet4();
    void SetStreet4(string? street4);

    /// <summary>City.</summary>
    string? GetCity();
    void SetCity(string? city);

    /// <summary>Region.</summary>
    string? GetRegion();
    void SetRegion(string? region);

    /// <summary>Postcode.</summary>
    string? GetPostcode();
    void SetPostcode(string? postcode);

    /// <summary>Country.</summary>
    string? GetCountry();
    void SetCountry(string? country);

    /// <summary>Country code.</summary>
    string? GetCountryCode();
    void SetCountryCode(string? countryCode);
}
