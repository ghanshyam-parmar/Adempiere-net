namespace Compiere.Util;

/// <summary>
/// Credentials holder for SMTP authorization.
/// Port of <c>org.compiere.util.EMailAuthenticator</c>.
/// </summary>
/// <remarks>
/// Java extends <c>javax.mail.Authenticator</c> and overrides <c>getPasswordAuthentication()</c>; .NET has no such base
/// class, so the port keeps the same data and accessor and the mail client is supplied with a
/// <see cref="System.Net.NetworkCredential"/> by <see cref="EMail"/>.
/// </remarks>
public class EMailAuthenticator
{
    private readonly string? m_username;
    private readonly string? m_password;

    /// <summary>Creates an authenticator.</summary>
    public EMailAuthenticator(string? username, string? password)
    {
        m_username = username;
        m_password = password;
    }

    /// <summary>The user name.</summary>
    public string? GetUserName() => m_username;

    /// <summary>The password.</summary>
    public string? GetPassword() => m_password;

    /// <summary>The passwords as a credential pair for the mail client.</summary>
    public System.Net.NetworkCredential? GetPasswordAuthentication()
        => m_username is null ? null : new System.Net.NetworkCredential(m_username, m_password);

    /// <inheritdoc />
    public override string ToString() => "EMailAuthenticator[" + m_username + "]";
}
