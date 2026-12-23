namespace Adempiere.Util;

/// <summary>
/// Provider class for the OAuth2 e-mail method: it registers the XOAUTH2 SASL client factory used for SMTP/IMAP.
/// Port of <c>org.adempiere.util.EMailOAuth2Provider</c> (44 Java lines), ported as a documented gap around JDK
/// <c>java.security.Provider</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.adempiere.util</c> → C# namespace <c>Adempiere.Util</c>, so its eventual home is
/// <c>Adempiere\Util\EMailOAuth2Provider.cs</c>.</para>
/// <para><b>Documented gap — <c>java.security.Provider</c> has no .NET equivalent (precise).</b> Java's class extends the
/// JCA/JCE service-provider class: the constructor calls
/// <c>super("ADempiere OAuth2 Provider", "1.0", "Provides the XOAUTH2 SASL Mechanism")</c> and then
/// <c>put("SaslClientFactory.XOAUTH2", "org.adempiere.util.EMailOAuth2SaslFactory")</c>, which registers a SASL client
/// factory inside the JVM so that the JVM SASL stack (<c>javax.security.sasl</c>) can create an XOAUTH2 client for
/// JavaMail. .NET has <b>none</b> of the pieces: there is no security-provider registry (no
/// <c>Security.addProvider</c>/<c>Security.getProvider</c>), no <c>Provider.put</c>/<c>getService</c> contract, and no
/// <c>SaslClientFactory</c> SPI — <see cref="System.Net.Mail.SmtpClient"/> authenticates with a user name and password
/// and does not expose a pluggable SASL mechanism list (the port's <c>Compiere.Util.EMail</c> therefore passes the OAuth
/// token as the SMTP password and documents exactly this gap). No registry is invented here: the class keeps the
/// provider identity and the registered-service mapping as plain data, i.e. Java's <c>super(...)</c> and <c>put(...)</c>
/// arguments verbatim, and exposes them as <see cref="Name"/>, <see cref="Version"/>, <see cref="Info"/> and
/// <see cref="Services"/> (the four Provider values the Java instance carries). Nothing is registered anywhere, because
/// there is no registry to register with.</para>
/// <para><b>Second absent type</b>: the registered implementation class
/// <c>org.adempiere.util.EMailOAuth2SaslFactory</c> (with its <c>EMailOAuth2SaslClient</c>) is not ported either. Java
/// registers only the class <b>name</b>, so the mapping value stays the Java class name; the class it names is the
/// remaining gap. When an XOAUTH2 SASL layer is ported, the factory — not this provider — becomes the implementation.</para>
/// <para><b>Rebase.</b> <c>Compiere.Util.EMail</c> documents this gap where Java's <c>getSession()</c> calls
/// <c>Security.addProvider(new EMailOAuth2Provider())</c> for the <c>MEMailConfig.AUTHMECHANISM_OAuth</c> branch
/// (Java <c>org.compiere.util.EMail</c> lines 285-287): there is no <c>addProvider</c> to call, so <c>EMail</c>
/// correctly stays unchanged, and this type is the reference for the provider name/version and the XOAUTH2 key if such a
/// layer ever lands. No other ported class can rebase onto it today.</para>
/// <para><b>Type substitutions</b>: the Java <c>String</c> constants → <see cref="string"/>; the inherited
/// <c>java.util.Properties</c>-backed service table → <see cref="IReadOnlyDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="string"/>. <b>Omitted Java member</b>: <c>serialVersionUID</c> (no Java
/// serialization).</para>
/// </remarks>
public class EMailOAuth2Provider
{
    /// <summary>Provider name (Java's first <c>super</c> argument).</summary>
    private const string NAME = "ADempiere OAuth2 Provider";

    /// <summary>Provider version (Java's second <c>super</c> argument).</summary>
    private const string VERSION = "1.0";

    /// <summary>Provider information (Java's third <c>super</c> argument).</summary>
    private const string INFO = "Provides the XOAUTH2 SASL Mechanism";

    /// <summary>The SASL client factory key Java registers (Java's <c>put</c> key).</summary>
    private const string SASL_CLIENT_FACTORY_KEY = "SaslClientFactory.XOAUTH2";

    /// <summary>The Java factory class name Java registers for the key (Java's <c>put</c> value).</summary>
    private const string SASL_CLIENT_FACTORY_CLASS = "org.adempiere.util.EMailOAuth2SaslFactory";

    /// <summary>
    /// Java's no-argument constructor: sets the provider identity and the single registered service (its
    /// <c>super(...)</c> and <c>put(...)</c> arguments). See the type remarks for why no registration happens.
    /// </summary>
    public EMailOAuth2Provider()
    {
        Services = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { SASL_CLIENT_FACTORY_KEY, SASL_CLIENT_FACTORY_CLASS },
        };
    }

    /// <summary>Gets the provider name (Java <c>Provider.getName()</c>).</summary>
    public string Name => NAME;

    /// <summary>Gets the provider version (Java <c>Provider.getVersion()</c>).</summary>
    public string Version => VERSION;

    /// <summary>Gets the provider information (Java <c>Provider.getInfo()</c>).</summary>
    public string Info => INFO;

    /// <summary>
    /// Gets the registered services (Java's <c>Provider.getService</c> lookup over the table that <c>put</c> fills):
    /// service key → Java class name. The only entry is the XOAUTH2 SASL client factory.
    /// </summary>
    public IReadOnlyDictionary<string, string> Services { get; }
}
