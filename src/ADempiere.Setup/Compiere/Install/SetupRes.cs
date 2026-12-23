namespace Compiere.Install;

/// <summary>
/// Base setup resource bundle. Port of <c>org.compiere.install.SetupRes</c>.
/// </summary>
/// <remarks>
/// Java extends <c>ListResourceBundle</c> (one subclass per language). The port keeps the same
/// <c>GetContents()</c> shape and a <c>GetString(key)</c> accessor, so the setup panels read their labels through the
/// same contract. The translated subclasses (<c>SetupRes_&lt;lang&gt;</c>) carry only their own matrix.
/// <para>The setup wizard runs on <b>this base bundle only</b>: <c>ConfigurationPanel</c> instantiates
/// <see cref="SetupRes"/> directly, so every label the panel shows comes from the matrix below. The translated
/// <c>SetupRes_&lt;lang&gt;</c> matrices are kept unchanged as the ported reference data (and for the translation
/// comparison in <c>SetupCheck</c>); they are not selected at install time. The .NET retarget of the installer therefore
/// only needs the English additions below — the translated bundles intentionally stay as they are.</para>
/// <para>Keys that describe settings the .NET wizard no longer shows (<c>JavaHome</c>/<c>JavaHomeInfo</c>,
/// <c>JavaType</c>/<c>JavaTypeInfo</c>, <c>JNPPort</c>/<c>JNPPortInfo</c>, <c>DeployDir</c>/<c>DeployDirInfo</c>,
/// <c>ServerDir</c>/<c>ServerDirInfo</c>, <c>WebPort</c>/<c>WebPortInfo</c> and the matching <c>Error*</c> keys) stay
/// for compatibility with the ported translated matrices.</para>
/// </remarks>
public class SetupRes
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    protected static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Adempiere Server Setup"],
        ["Ok", "Ok"],
        ["File", "File"],
        ["Exit", "Exit"],
        ["Help", "Help"],
        ["PleaseCheck", "Please Check"],
        ["UnableToConnect", "Unable get help from Adempiere Web Site"],
        ["AdempiereHomeInfo", "Adempiere Home is the main Folder"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Web (HTML) Port"],
        ["WebPort", "Web Port"],
        ["AppsServerInfo", "Application Server Name"],
        ["AppsServer", "Application Server"],
        ["DatabaseTypeInfo", "Database Type"],
        ["DatabaseType", "Database Type"],
        ["DatabaseNameInfo", "Database (Service) Name"],
        ["DatabaseName", "Database Name"],
        ["DatabasePortInfo", "Database Listener Port"],
        ["DatabasePort", "Database Port"],
        ["DatabaseUserInfo", "Database Adempiere User ID"],
        ["DatabaseUser", "Database User"],
        ["DatabasePasswordInfo", "Database Adempiere User Password"],
        ["DatabasePassword", "Database Password"],
        ["TNSNameInfo", "Discovered Databases"],
        ["TNSName", "Database Search"],
        ["SystemPasswordInfo", "Database Administrator User Password"],
        ["SystemPassword", "DB Admin Password"],
        ["MailServerInfo", "Mail Server"],
        ["MailServer", "Mail Server"],
        ["AdminEMailInfo", "Adempiere Administrator EMail"],
        ["AdminEMail", "Admin EMail"],
        ["DatabaseServerInfo", "Database Server Name"],
        ["DatabaseServer", "Database Server"],
        ["JavaHomeInfo", "Java Home Folder"],
        ["JavaHome", "Java Home"],
        ["DotNetRoot", ".NET Root"],
        ["DotNetRootInfo", ".NET runtime folder"],
        ["DotNetVersion", ".NET Version"],
        ["JNPPortInfo", "Application Server JNP Port"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Adempiere Mail User"],
        ["MailUser", "Mail User"],
        ["MailPasswordInfo", "Adempiere Mail User Password"],
        ["MailPassword", "Mail Password"],
        ["KeyStorePassword", "KeyStore Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["MailProtocolInfo", "EMail Protocol"],
        ["MailEncryptionTypeInfo", "Encryption Type"],
        ["MailAuthMechanismInfo", "Authentication Mechanism"],
        ["MailPortInfo", "Mail Port"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "Application Server Type"],
        ["ServerDir", "Application Server Directory"],
        ["ServerDirInfo", "J2EE Application Server Directory"],
        ["ErrorServerDir", "Error Application Server Directory"],
        ["AppsDir", "Application Server Folder"],
        ["AppsDirInfo", "ASP.NET Application Folder"],
        ["ErrorAppsDir", "Error Application Server Folder"],
        ["HttpPort", "HTTP Port"],
        ["HttpPortInfo", "HTTP (Kestrel) Port"],
        ["SslPort", "HTTPS Port"],
        ["SslPortInfo", "HTTPS (SSL) Port"],
        ["DeployDir", "Deployment"],
        ["DeployDirInfo", "J2EE Deployment Directory"],
        ["ErrorDeployDir", "Error Deployment Directory"],
        ["TestInfo", "Test the Setup"],
        ["Test", "Test"],
        ["SaveInfo", "Save the Setup"],
        ["Save", "Save"],
        ["HelpInfo", "Get Help"],
        ["ServerError", "Server Setup Error"],
        ["ErrorJavaHome", "Error Java Home"],
        ["ErrorDotNetRoot", "Error .NET Root"],
        ["ErrorAdempiereHome", "Error Adempiere Home"],
        ["ErrorAppsServer", "Error Apps Server (do not use localhost)"],
        ["ErrorWebPort", "Error Web Port"],
        ["ErrorJNPPort", "Error JNP Port"],
        ["ErrorDatabaseServer", "Error Database Server (do not use localhost)"],
        ["ErrorDatabasePort", "Error Database Port"],
        ["ErrorJDBC", "Error JDBC Connection"],
        ["ErrorTNS", "Error TNS Connection"],
        ["ErrorMailServer", "Error Mail Server (do not use localhost)"],
        ["ErrorMail", "Error Mail"],
        ["ErrorSave", "Error Saving File"],
        ["MailProtocol", "Protocol"],
        ["MailEncryptionType", "Encryption Type"],
        ["MailAuthMechanism", "Auth. Mechanism"],
        ["MailPort", "Port"],
        ["EnvironmentSaved", "Environment file saved .... starting Deployment\nYou can re-start the Application Server after program completes.\nPlease check Trace for errors.\n"],
    ];

    private readonly Dictionary<string, string> m_map = new(StringComparer.Ordinal);

    /// <summary>Creates the bundle.</summary>
    public SetupRes()
    {
        foreach (var entry in Contents)
        {
            if (entry is [string key, string value])
            {
                m_map[key] = value;
            }
        }
    }

    /// <summary>Returns the translated string for <paramref name="key"/> (empty when missing).</summary>
    /// <param name="key">resource key.</param>
    /// <returns>the text.</returns>
    public string GetString(string key) => m_map.TryGetValue(key, out var value) ? value : string.Empty;

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    protected object?[][] GetContents() => Contents;

    /// <summary>Enumerates the keys (a convenience accessor; the bundle itself is a dictionary).</summary>
    /// <returns>the keys.</returns>
    public IEnumerable<string> Keys => m_map.Keys;
}
