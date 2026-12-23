namespace Compiere.Util;

/// <summary>Address/postcode lookup service contract.</summary>
/// <remarks>Port of <c>org.compiere.util.AddressLookupInterface</c>.</remarks>
public interface AddressLookupInterface
{
    /// <summary>Looks up a postcode, returning the status.</summary>
    int LookupPostcode(string? postcode);

    /// <summary>Sets the service password.</summary>
    void SetPassword(string? password);

    /// <summary>Sets the client id.</summary>
    void SetClientID(string? clientId);

    /// <summary>Sets the server URL.</summary>
    void SetServerUrl(string? serverUrl);

    /// <summary>The returned address data.</summary>
    Dictionary<string, object?> GetAddressData();

    /// <summary>A new instance of the lookup.</summary>
    AddressLookupInterface NewInstance();
}
