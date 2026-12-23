namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Hungarian). Port of <c>org.compiere.install.SetupRes_hu</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java left the file largely untranslated: only the first seven entries are Hungarian, every other value is the
/// English base text (with the slightly different <c>SystemPasswordInfo</c>/<c>SystemPassword</c> wording).
/// Java file <c>SetupRes_hu.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// </remarks>
public static class SetupRes_hu
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Adempiere Szerver Beállítása"],
        ["Ok", "Ok"],
        ["File", "Fájl"],
        ["Exit", "Kilépés"],
        ["Help", "Súgó"],
        ["PleaseCheck", "Kérem ellenőrizze"],
        ["UnableToConnect", "Nem sikerült elérni a súgót az Adempiere web oldalán"],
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
        ["SystemPasswordInfo", "Database System User Password"],
        ["SystemPassword", "System Password"],
        ["MailServerInfo", "Mail Server"],
        ["MailServer", "Mail Server"],
        ["AdminEMailInfo", "Adempiere Administrator EMail"],
        ["AdminEMail", "Admin EMail"],
        ["DatabaseServerInfo", "Database Server Name"],
        ["DatabaseServer", "Database Server"],
        ["JavaHomeInfo", "Java Home Folder"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Application Server JNP Port"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Adempiere Mail User"],
        ["MailUser", "Mail User"],
        ["MailPasswordInfo", "Adempiere Mail User Password"],
        ["MailPassword", "Mail Password"],
        ["KeyStorePassword", "KeyStore Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "J2EE Application Server Type"],
        ["ServerDir", "Application Server Directory"],
        ["ServerDirInfo", "J2EE Application Server Directory"],
        ["ErrorServerDir", "Error Application Server Directory"],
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
        ["EnvironmentSaved", "Environment file saved .... starting Deployment\nYou can re-start the Application Server after program completes.\nPlease check Trace for errors.\n"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
