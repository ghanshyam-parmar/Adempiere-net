namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Croatian). Port of <c>org.compiere.install.SetupRes_hr</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_hr.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// The values of <c>UnableToConnect</c> and the <c>@author</c> line contain mojibake literal characters ("Å¡") exactly as in
/// the Java source; they are transcribed unchanged. Java escapes (<c>\u0107</c>, <c>\u010d</c>) are also kept verbatim.
/// </remarks>
public static class SetupRes_hr
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Postavke Adempiere servera"],
        ["Ok", "U redu"],
        ["File", "Datoteka"],
        ["Exit", "Izlaz"],
        ["Help", "Pomo\u0107"],
        ["PleaseCheck", "Molim provjeriti"],
        ["UnableToConnect", "GreÅ¡ka u spajanju na Adempiere web pomo\u0107"],
        ["AdempiereHomeInfo", "Adempiere Home je glavni direktorij"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Web (HTML) Port"],
        ["WebPort", "Web Port"],
        ["AppsServerInfo", "Naziv servera aplikacije"],
        ["AppsServer", "Server aplikacije"],
        ["DatabaseTypeInfo", "Tip baze podataka"],
        ["DatabaseType", "Tip baze podataka"],
        ["DatabaseNameInfo", "Naziv baze "],
        ["DatabaseName", "Naziv baze (SID)"],
        ["DatabasePortInfo", "Database Listener Port"],
        ["DatabasePort", "Port baze"],
        ["DatabaseUserInfo", "Database Adempiere User ID"],
        ["DatabaseUser", "Korisnik baze"],
        ["DatabasePasswordInfo", "Lozinka korisnika baze"],
        ["DatabasePassword", "Lozinka baze"],
        ["TNSNameInfo", "TNS or Global Database Name"],
        ["TNSName", "TNS Name"],
        ["SystemPasswordInfo", "Lozinka korisnika Sytem"],
        ["SystemPassword", "System lozinka"],
        ["MailServerInfo", "Mail Server"],
        ["MailServer", "Mail Server"],
        ["AdminEMailInfo", "Adempiere Administrator EMail"],
        ["AdminEMail", "Admin EMail"],
        ["DatabaseServerInfo", "Naziv servera baze"],
        ["DatabaseServer", "Server baze"],
        ["JavaHomeInfo", "Java Home Folder"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Application Server JNP Port"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Adempiere Mail korisnik"],
        ["MailUser", "Mail korisnik"],
        ["MailPasswordInfo", "Adempiere Mail lozinka korisnika"],
        ["MailPassword", "Mail lozinka"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "Vrsta poslužitelja aplikacija J2EE"],
        ["ServerDir", "Imenik poslužitelja aplikacija"],
        ["ServerDirInfo", "Imenik poslužitelja aplikacija J2EE"],
        ["ErrorServerDir", "Pogreška u direktoriju poslužitelja aplikacija"],
        ["DeployDir", "Raspoređivanje"],
        ["DeployDirInfo", "J2EE direktorij implementacije"],
        ["ErrorDeployDir", "Pogreška u imeniku implementacije"],
        ["TestInfo", "Test postavki"],
        ["Test", "Test"],
        ["SaveInfo", "Sa\u010duvati postavke"],
        ["Save", "Sa\u010duvati"],
        ["HelpInfo", "Pomo\u0107"],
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
        ["ErrorSave", "Error Sving File"],
        ["EnvironmentSaved", "Environment saved\nYou can now start the Application Server."],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
