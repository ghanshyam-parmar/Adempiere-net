namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Danish). Port of <c>org.compiere.install.SetupRes_da</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_da.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// The value of <c>ServerError</c> contains Java's U+FFFD replacement character in the source and it is kept as U+FFFD.
/// The value of <c>DatabaseNameInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_da
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Adempiere: Opsætning af server"],
        ["Ok", "OK"],
        ["File", "Fil"],
        ["Exit", "Afslut"],
        ["Help", "Hjælp"],
        ["PleaseCheck", "Kontrollér"],
        ["UnableToConnect", "Kan ikke hente hjælp fra Adempieres web-sted"],
        ["AdempiereHomeInfo", "Adempiere Home er hovedmappen"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Web (HTML)-port"],
        ["WebPort", "Web-port"],
        ["AppsServerInfo", "Programserverens navn"],
        ["AppsServer", "Prog.-server"],
        ["DatabaseTypeInfo", "Databasetype"],
        ["DatabaseType", "Databasetype"],
        ["DatabaseNameInfo", "Databasenavn "],
        ["DatabaseName", "Databasenavn (SID)"],
        ["DatabasePortInfo", "Database Listener Port"],
        ["DatabasePort", "Databaseport"],
        ["DatabaseUserInfo", "Database: Bruger-ID til Adempiere"],
        ["DatabaseUser", "Database: Bruger"],
        ["DatabasePasswordInfo", "Database: Brugeradgangskode til Adempiere"],
        ["DatabasePassword", "Database: Adgangskode"],
        ["TNSNameInfo", "TNS eller Global Database Name"],
        ["TNSName", "TNS-navn"],
        ["SystemPasswordInfo", "System: Brugeradgangskode"],
        ["SystemPassword", "System-adgangskode"],
        ["MailServerInfo", "Mail-server"],
        ["MailServer", "Mail-server"],
        ["AdminEMailInfo", "Adempiere: Administrators e-mail"],
        ["AdminEMail", "Admin. e-mail"],
        ["DatabaseServerInfo", "Databaseservers navn"],
        ["DatabaseServer", "Databaseserver"],
        ["JavaHomeInfo", "Java Home-mappe"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Programservers JNP-port"],
        ["JNPPort", "JNP-port"],
        ["MailUserInfo", "Adempiere: Mail-bruger"],
        ["MailUser", "Mail: Bruger"],
        ["MailPasswordInfo", "Adempiere: Brugeradgangskode til mail"],
        ["MailPassword", "Adgangskode til mail"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Sælger"],
        ["AppsType", "Servertype"],
        ["AppsTypeInfo", "J2EE -applikationsservertype"],
        ["ServerDir", "Application Server Directory"],
        ["ServerDirInfo", "J2EE Application Server Directory"],
        ["ErrorServerDir", "Fejl Application Server Directory"],
        ["DeployDir", "Deployment"],
        ["DeployDirInfo", "J2EE Deployment Directory"],
        ["ErrorDeployDir", "Fejlimplementeringsmappe"],
        ["TestInfo", "Afprøv opsætning"],
        ["Test", "Afprøv"],
        ["SaveInfo", "Gem opsætning"],
        ["Save", "Gem"],
        ["HelpInfo", "Hjælp"],
        ["ServerError", "Fejl: Serverops�tning"],
        ["ErrorJavaHome", "Fejl: Java Home"],
        ["ErrorAdempiereHome", "Fejl: Adempiere Home"],
        ["ErrorAppsServer", "Fejl: Prog.-server (brug ikke localhost)"],
        ["ErrorWebPort", "Fejl: Web-port"],
        ["ErrorJNPPort", "Fejl: JNP-port"],
        ["ErrorDatabaseServer", "Fejl: Databaseserver (brug ikke localhost)"],
        ["ErrorDatabasePort", "Fejl: Databaseport"],
        ["ErrorJDBC", "Fejl: JDBC-forbindelse"],
        ["ErrorTNS", "Fejl: TNS-forbindelse"],
        ["ErrorMailServer", "Fejl: Mailserver (brug ikke localhost)"],
        ["ErrorMail", "Fejl: Mail"],
        ["ErrorSave", "Fejl: Swing-fil"],
        ["EnvironmentSaved", "Miljøet er gemt\nGenstart serveren."],
        ["RMIoverHTTP", "Tunnel Objects via HTTP"],
        ["RMIoverHTTPInfo", "RMI over HTTP allows to go through firewalls"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
