using Adempiere.Apps;

namespace Adempiere.Apps;

/// <summary>
/// Generic application-support implementation that accepts any connection.
/// Port of <c>org.adempiere.apps.GenericAppSupport</c>.
/// </summary>
public class GenericAppSupport : IAppSupport
{
    /// <inheritdoc />
    public string? TestConnection() => "Ok";

    /// <inheritdoc />
    public void SetAppRegistrationId(int registrationId)
    {
        // Java deliberately does nothing here.
    }

    /// <inheritdoc />
    public int GetAppRegistrationId() => 0;
}
