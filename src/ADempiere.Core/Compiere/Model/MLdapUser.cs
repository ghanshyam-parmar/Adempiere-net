namespace Compiere.Model;

/// <summary>
/// LDAP-authenticated user details.
/// Port of <c>org.compiere.model.MLdapUser</c>.
/// </summary>
public class MLdapUser
{
    private string? org;
    private string? orgUnit;
    private string? passwd;
    private string? userId;
    private string? errStr;

    /// <summary>Creates an empty LDAP user.</summary>
    public MLdapUser()
    {
    }

    /// <summary>Clears all fields.</summary>
    public void Reset()
    {
        org = null;
        orgUnit = null;
        passwd = null;
        userId = null;
        errStr = null;
    }

    /// <summary>Sets the organization.</summary>
    public void SetOrg(string? value) => org = value;

    /// <summary>Sets the organizational unit.</summary>
    public void SetOrgUnit(string? value) => orgUnit = value;

    /// <summary>Sets the password.</summary>
    public void SetPassword(string? value) => passwd = value;

    /// <summary>Sets the user id.</summary>
    public void SetUserId(string? value) => userId = value;

    /// <summary>Sets the error message.</summary>
    public void SetErrorString(string? value) => errStr = value;

    /// <summary>The organization.</summary>
    public string? GetOrg() => org;

    /// <summary>The organizational unit.</summary>
    public string? GetOrgUnit() => orgUnit;

    /// <summary>The password.</summary>
    public string? GetPassword() => passwd;

    /// <summary>The user id.</summary>
    public string? GetUserId() => userId;

    /// <summary>The error message.</summary>
    public string? GetErrorMsg() => errStr;
}
