using Compiere.Util;

namespace Compiere.Db.Core;

/// <summary>
/// LDAP authentication helper.
/// Port of <c>org.compiere.db.LDAP</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java performs the bind through JNDI
/// (<c>javax.naming.directory.InitialDirContext</c> with provider URL, simple authentication, principal and
/// credentials). .NET has no LDAP client in the base class library — the counterpart is the
/// <c>System.DirectoryServices.Protocols</c> NuGet package, which this project deliberately does not reference
/// (the repository is Npgsql-only and builds offline).
/// <para>
/// The Java flow is therefore kept up to the point where the bind would occur: the provider URL is parsed, the
/// simple-authentication environment is assembled and the principal (<c>user@domain</c>) is built. The bind itself
/// is a documented gap: it logs and reports failure, which is exactly Java's own
/// <c>AuthenticationException</c>/<c>NamingException</c> path — the caller (<see cref="Compiere.Util.Login"/>) then
/// falls back to the AD_User password check. To enable real LDAP authentication, add
/// <c>&lt;PackageReference Include="System.DirectoryServices.Protocols" Version="8.0.0" /&gt;</c> and replace the
/// single gap block in <see cref="Validate"/> with an <c>LdapConnection</c> bind.
/// </para>
/// <para>
/// Java's debug-only members (<c>dump</c>, <c>testNT</c>, <c>testKerberos</c>, <c>main</c>) are not reproduced:
/// they are unreachable (<c>if (false)</c>) or developer entry points, following the repository rule that console
/// harnesses are out of scope.
/// </para>
/// </remarks>
public class LDAP
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(LDAP));

    /// <summary>JNDI context keys used by Java (kept as local constants).</summary>
    private static class Context
    {
        /// <summary>Provider URL key (<c>java.naming.provider.url</c>).</summary>
        public const string PROVIDER_URL = "java.naming.provider.url";
    }

    /// <summary>JNDI security keys used by Java (kept as local constants).</summary>
    private static class Security
    {
        /// <summary>Security authentication (<c>java.naming.security.authentication</c>).</summary>
        public const string AUTHENTICATION = "java.naming.security.authentication";

        /// <summary>Security principal (<c>java.naming.security.principal</c>).</summary>
        public const string PRINCIPAL = "java.naming.security.principal";

        /// <summary>Security credentials (<c>java.naming.security.credentials</c>).</summary>
        public const string CREDENTIALS = "java.naming.security.credentials";
    }

    /// <summary>
    /// Validates the user against an LDAP server (Java's <c>validate</c>).
    /// </summary>
    /// <param name="ldapURL">Server URL, e.g. <c>ldap://dc.compiere.org</c>.</param>
    /// <param name="domain">Domain, e.g. <c>compiere.org</c>.</param>
    /// <param name="userName">User name.</param>
    /// <param name="password">Password.</param>
    /// <returns><see langword="true"/> when the credentials were accepted.</returns>
    public static bool Validate(string ldapURL, string domain, string userName, string password)
    {
        Log.Info(ldapURL + " - " + domain + " - " + userName);
        // No environment / no authentication
        if (global::Compiere.Util.Util.IsEmpty(ldapURL) || global::Compiere.Util.Util.IsEmpty(domain))
        {
            return false;
        }

        if (global::Compiere.Util.Util.IsEmpty(userName) || global::Compiere.Util.Util.IsEmpty(password))
        {
            return false;
        }

        // Build the JNDI environment exactly as Java does (ldap://dc.compiere.org, simple auth, principal).
        var env = new Dictionary<string, string?>
        {
            [Context.PROVIDER_URL] = ldapURL,
            [Security.AUTHENTICATION] = "simple"
        };
        // jjanke@compiere.org
        // For OpenLDAP uncomment the next line:
        // var principal = new StringBuilder("uid=").Append(userName).Append(',').Append(domain);
        var principal = new System.Text.StringBuilder(userName).Append('@').Append(domain);
        env[Security.PRINCIPAL] = principal.ToString();
        env[Security.CREDENTIALS] = password;

        // Documented gap: the LDAP bind needs System.DirectoryServices.Protocols, which this project does not
        // reference. Java's AuthenticationException/NamingException path is reproduced (log and report failure), so
        // the caller falls back to the AD_User check.
        var identity = ParseProviderUrl(env[Context.PROVIDER_URL]);
        Log.Log(LogLevel.Severe,
            "LDAP bind is not available in this port (" + identity.Host + ":" + identity.Port + ") - "
            + principal);
        return false;
    }

    /// <summary>
    /// Extracts the host and port from the JNDI provider URL.
    /// </summary>
    /// <param name="providerUrl">Provider URL, e.g. <c>ldap://dc.compiere.org</c>.</param>
    /// <returns>Host and port (389 when the URL has no port).</returns>
    /// <remarks>
    /// Java hands the provider URL to <c>LdapCtxFactory</c>, which parses host and port itself. The port keeps the
    /// parsed values so the gap log reports the same target Java would have connected to.
    /// </remarks>
    private static (string Host, int Port) ParseProviderUrl(string? providerUrl)
    {
        if (global::Compiere.Util.Util.IsEmpty(providerUrl))
        {
            return ("", 389);
        }

        var value = providerUrl!.Trim();
        var schemeIndex = value.IndexOf("://", StringComparison.Ordinal);
        if (schemeIndex >= 0)
        {
            value = value[(schemeIndex + 3)..];
        }

        var slash = value.IndexOf('/');
        if (slash >= 0)
        {
            value = value[..slash];
        }

        var colon = value.LastIndexOf(':');
        if (colon > 0 && int.TryParse(value[(colon + 1)..], out var port))
        {
            return (value[..colon], port);
        }

        return (value, 389);
    }
}
