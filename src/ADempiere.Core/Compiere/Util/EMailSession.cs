namespace Compiere.Util;

/// <summary>
/// Mail-session settings (host, protocol, encryption, timeouts, authorization).
/// Substitute for <c>javax.mail.Session</c>: .NET builds a <see cref="System.Net.Mail.SmtpClient"/> per send instead of a
/// long-lived session, so the port keeps the same property bag and hands it to the client.
/// </summary>
public class EMailSession
{
    private readonly Dictionary<string, string> properties;
    private readonly EMailAuthenticator? authenticator;
    private bool debug;

    /// <summary>Creates a session over a property bag and optional authenticator.</summary>
    public EMailSession(Dictionary<string, string> properties, EMailAuthenticator? authenticator)
    {
        this.properties = properties;
        this.authenticator = authenticator;
    }

    /// <summary>The session properties (JavaMail <c>mail.*</c> names).</summary>
    public Dictionary<string, string> GetProperties() => properties;

    /// <summary>The authenticator, if any.</summary>
    public EMailAuthenticator? GetAuthenticator() => authenticator;

    /// <summary>Enables or disables debug logging.</summary>
    public void SetDebug(bool value) => debug = value;

    /// <summary>Whether debug logging is enabled.</summary>
    public bool GetDebug() => debug;

    /// <summary>Reads a property, or <see langword="null"/>.</summary>
    public string? GetProperty(string name) => properties.TryGetValue(name, out var value) ? value : null;

    /// <inheritdoc />
    public override string ToString() => "EMailSession[" + properties.Count + " properties]";
}
