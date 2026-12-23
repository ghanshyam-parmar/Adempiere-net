namespace Adempiere.Apps;

/// <summary>
/// Contract of an application-support implementation (a storage/API adapter).
/// Port of <c>org.spin.util.IAppSupport</c>.
/// </summary>
public interface IAppSupport
{
    /// <summary>Tests the connection.</summary>
    string? TestConnection();

    /// <summary>Sets the application registration id.</summary>
    void SetAppRegistrationId(int registrationId);

    /// <summary>The application registration id.</summary>
    int GetAppRegistrationId();
}
