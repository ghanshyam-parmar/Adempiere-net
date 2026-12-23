namespace Adempiere.As;

/// <summary>
/// Application-server abstraction (naming-service environment and default port).
/// Port of <c>org.adempiere.as.IApplicationServer</c>.
/// </summary>
public interface IApplicationServer
{
    /// <summary>The JNDI initial-context environment for the application server.</summary>
    Dictionary<string, string> GetInitialContextEnvironment(string? appsHost, int appsPort, string? principal,
        string? credential);

    /// <summary>The default naming-service port.</summary>
    int GetDefaultNamingServicePort();
}
