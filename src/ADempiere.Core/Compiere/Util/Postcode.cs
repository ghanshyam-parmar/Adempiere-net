using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// UK postcode/address value object.
/// Port of <c>org.compiere.util.Postcode</c>.
/// </summary>
public class Postcode : AddressInterface
{
    private string? street1;
    private string? street2;
    private string? street3;
    private string? street4;
    private string? city;
    private string? region;
    private string? postcode;
    private string? country;

    // UK postcode specific.
    private string? addr; // full address in one variable
    private string? countryCode; // two-letter ISO country code
    private string? tradCounty; // traditional county (region)
    private string? adminCounty; // administrative county
    private string? lonLocation; // London location

    /// <inheritdoc />
    public int Size() => 1;

    /// <summary>The full address.</summary>
    public string? GetAddr() => addr;

    /// <summary>Sets the full address.</summary>
    public void SetAddr(string? newAddr) => addr = newAddr;

    /// <inheritdoc />
    public string? GetStreet1() => street1;

    /// <inheritdoc />
    public void SetStreet1(string? newStreet1) => street1 = newStreet1;

    /// <inheritdoc />
    public string? GetStreet2() => street2;

    /// <inheritdoc />
    public void SetStreet2(string? newStreet2) => street2 = newStreet2;

    /// <inheritdoc />
    public string? GetStreet3() => street3;

    /// <inheritdoc />
    public void SetStreet3(string? newStreet3) => street3 = newStreet3;

    /// <inheritdoc />
    public string? GetStreet4() => street4;

    /// <inheritdoc />
    public void SetStreet4(string? newStreet4) => street4 = newStreet4;

    /// <inheritdoc />
    public string? GetCity() => city;

    /// <inheritdoc />
    public void SetCity(string? newCity) => city = newCity;

    /// <inheritdoc />
    public string? GetRegion() => region;

    /// <inheritdoc />
    public void SetRegion(string? newRegion) => region = newRegion;

    /// <inheritdoc />
    public string? GetPostcode() => postcode;

    /// <inheritdoc />
    public void SetPostcode(string? newPostcode) => postcode = newPostcode;

    /// <inheritdoc />
    public string? GetCountry() => country;

    /// <inheritdoc />
    public void SetCountry(string? newCountry) => country = newCountry;

    /// <inheritdoc />
    public string? GetCountryCode() => countryCode;

    /// <inheritdoc />
    public void SetCountryCode(string? newCountryCode) => countryCode = newCountryCode;

    /// <summary>The traditional county.</summary>
    public string? GetTradCounty() => tradCounty;

    /// <summary>Sets the traditional county.</summary>
    public void SetTradCounty(string? newTradCounty) => tradCounty = newTradCounty;

    /// <summary>The administrative county.</summary>
    public string? GetAdminCounty() => adminCounty;

    /// <summary>Sets the administrative county.</summary>
    public void SetAdminCounty(string? newAdminCounty) => adminCounty = newAdminCounty;

    /// <summary>The London location.</summary>
    public string? GetLonLocation() => lonLocation;

    /// <summary>Sets the London location.</summary>
    public void SetLonLocation(string? newLonLocation) => lonLocation = newLonLocation;
}
