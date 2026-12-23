namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Norwegian). Port of <c>org.compiere.install.SetupRes_no</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_no.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// The values of <c>UnableToConnect</c> and <c>EnvironmentSaved</c> contain Java's U+FFFD replacement character in the source
/// and it is kept as U+FFFD. <c>DatabaseNameInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_no
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Adempiere Server Oppsett"],
        ["Ok", "Ok"],
        ["File", "Fil"],
        ["Exit", "Avslutt"],
        ["Help", "Hjelp"],
        ["PleaseCheck", "Vennligst Sjekk"],
        ["UnableToConnect", "Umulig � hente hjelp fra Adempiere Web Side"],
        ["AdempiereHomeInfo", "Adempiere Hjem er i hoved Mappen"],
        ["AdempiereHome", "Adempiere Hjem"],
        ["WebPortInfo", "Web (HTML) Port"],
        ["WebPort", "Web Port"],
        ["AppsServerInfo", "Applikasion Server Navn"],
        ["AppsServer", "App. Server"],
        ["DatabaseTypeInfo", "Database Type"],
        ["DatabaseType", "Database Type"],
        ["DatabaseNameInfo", "Database Navn "],
        ["DatabaseName", "Database Navn (SID)"],
        ["DatabasePortInfo", "Database Listener Port"],
        ["DatabasePort", "Database Port"],
        ["DatabaseUserInfo", "Database Adempiere Bruker ID"],
        ["DatabaseUser", "Database Bruker"],
        ["DatabasePasswordInfo", "Database Adempiere Bruker Passord"],
        ["DatabasePassword", "Database Passord"],
        ["TNSNameInfo", "TNS eller Global Database Navn"],
        ["TNSName", "TNS Navn"],
        ["SystemPasswordInfo", "System Bruker Passord"],
        ["SystemPassword", "System Passord"],
        ["MailServerInfo", "Epost Server"],
        ["MailServer", "Epost Server"],
        ["AdminEMailInfo", "Adempiere Administrator EPost"],
        ["AdminEMail", "Admin EPost"],
        ["DatabaseServerInfo", "Database Server Navn"],
        ["DatabaseServer", "Database Server"],
        ["JavaHomeInfo", "Java Hjem Katalog"],
        ["JavaHome", "Java Hjem"],
        ["JNPPortInfo", "Aplikasions Server JNP Port"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Adempiere EPost User"],
        ["MailUser", "EPost User"],
        ["MailPasswordInfo", "Adempiere EPost Bruker Passord"],
        ["MailPassword", "EPost Passord"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Leverandør"],
        ["AppsType", "Servertype"],
        ["AppsTypeInfo", "J2EE Application Server Type"],
        ["ServerDir", "Katalog for applikasjonsserver"],
        ["ServerDirInfo", "J2EE Application Server Directory"],
        ["ErrorServerDir", "Feil i Application Server Directory"],
        ["DeployDir", "Utplassering"],
        ["DeployDirInfo", "J2EE Deployment Directory"],
        ["ErrorDeployDir", "Feilimplementeringskatalog"],
        ["TestInfo", "Test Oppsettet"],
        ["Test", "Test"],
        ["SaveInfo", "Lagre Oppsett"],
        ["Save", "Lagre"],
        ["HelpInfo", "Hent Hjelp"],
        ["ServerError", "Server Oppsett Feil"],
        ["ErrorJavaHome", "Feil Java Hjem"],
        ["ErrorAdempiereHome", "Feil Adempiere Hjem"],
        ["ErrorAppsServer", "Feil App. Server (ikke bruk localhost)"],
        ["ErrorWebPort", "Feil Web Port"],
        ["ErrorJNPPort", "Feil JNP Port"],
        ["ErrorDatabaseServer", "Feil Database Server (ikke bruk localhost)"],
        ["ErrorDatabasePort", "Feil Database Port"],
        ["ErrorJDBC", "Feil ved JDBC Oppkobling"],
        ["ErrorTNS", "Feil ved TNS Oppkobling"],
        ["ErrorMailServer", "Feil EPost Server (ikke bruk localhost)"],
        ["ErrorMail", "Feil EPost"],
        ["ErrorSave", "Feil Sving Fil"],
        ["EnvironmentSaved", "Oppsett lagret\nDu trenger � restarte serveren."],
        ["RMIoverHTTP", "Tunnel Objects via HTTP"],
        ["RMIoverHTTPInfo", "RMI over HTTP allows to go through firewalls"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
