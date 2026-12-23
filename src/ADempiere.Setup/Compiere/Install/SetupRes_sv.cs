namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Swedish). Port of <c>org.compiere.install.SetupRes_sv</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_sv.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// The Java values spell <c>ä</c>, <c>å</c> and <c>ö</c> as the two-character sequences <c>Ã¤</c>, <c>Ã¥</c> and <c>Ã¶</c>
/// (UTF-8 read as Latin-1); that mojibake is transcribed unchanged, as is the trailing space of <c>DatabaseNameInfo</c>.
/// </remarks>
public static class SetupRes_sv
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Adempiere server installationsprogram"],
        ["Ok", "Ok"],
        ["File", "Fil"],
        ["Exit", "Avsluta"],
        ["Help", "HjÃ¤lp"],
        ["PleaseCheck", "Kolla"],
        ["UnableToConnect", "Kan inte fÃ¥ hjÃ¤lp frÃ¥n Adempiere Web Site"],
        ["AdempiereHomeInfo", "Adempiere hem Ã¤r huvudkatalog"],
        ["AdempiereHome", "Adempiere hem"],
        ["WebPortInfo", "Web (HTML) port"],
        ["WebPort", "Web port"],
        ["AppsServerInfo", "Program server name"],
        ["AppsServer", "Program server"],
        ["DatabaseTypeInfo", "Databastyp"],
        ["DatabaseType", "Databastyp"],
        ["DatabaseNameInfo", "Databas namn "],
        ["DatabaseName", "Databas namn (SID)"],
        ["DatabasePortInfo", "Databas avlyssningsport"],
        ["DatabasePort", "Databas port"],
        ["DatabaseUserInfo", "Databas Adempiere anvÃ¤ndarnamn"],
        ["DatabaseUser", "Databas anvÃ¤ndarnamn"],
        ["DatabasePasswordInfo", "Databas Adempiere anvÃ¤ndare lÃ¶senord"],
        ["DatabasePassword", "Databas lÃ¶senord"],
        ["TNSNameInfo", "TNS eller global databas namn"],
        ["TNSName", "TNS namn"],
        ["SystemPasswordInfo", "System anvÃ¤ndare lÃ¶senord"],
        ["SystemPassword", "System lÃ¶senord"],
        ["MailServerInfo", "Post server"],
        ["MailServer", "Post server"],
        ["AdminEMailInfo", "Adempiere administratÃ¶r e-post"],
        ["AdminEMail", "Admin e-post"],
        ["DatabaseServerInfo", "Databas server namn"],
        ["DatabaseServer", "Databas server"],
        ["JavaHomeInfo", "Java hemkatalog"],
        ["JavaHome", "Java hem"],
        ["JNPPortInfo", "Program server JNP port"],
        ["JNPPort", "JNP port"],
        ["MailUserInfo", "Adempiere post anvÃ¤ndare"],
        ["MailUser", "Post anvÃ¤ndare"],
        ["MailPasswordInfo", "Adempiere post anvÃ¤ndare lÃ¶senord"],
        ["MailPassword", "Post lÃ¶senord"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "J2EE Application Server Type"],
        ["ServerDir", "Application Server Directory"],
        ["ServerDirInfo", "J2EE Application Server Directory"],
        ["ErrorServerDir", "Fel i applikationsserverkatalogen"],
        ["DeployDir", "Spridning"],
        ["DeployDirInfo", "J2EE -distributionskatalog"],
        ["ErrorDeployDir", "Felinstallationskatalog"],
        ["TestInfo", "Testa instÃ¤llningar"],
        ["Test", "Testa"],
        ["SaveInfo", "Spara instÃ¤llningar"],
        ["Save", "Spara"],
        ["HelpInfo", "HjÃ¤lp"],
        ["ServerError", "Server instÃ¤llningsfel"],
        ["ErrorJavaHome", "Fel Java hem"],
        ["ErrorAdempiereHome", "Fel Adempiere hem"],
        ["ErrorAppsServer", "Fel applikationsserver (anvÃ¤nd ej localhost)"],
        ["ErrorWebPort", "Fel web port"],
        ["ErrorJNPPort", "Fel JNP port"],
        ["ErrorDatabaseServer", "Fel databas server (anvÃ¤nd ej localhost)"],
        ["ErrorDatabasePort", "Fel databas port"],
        ["ErrorJDBC", "Fel JDBC anslutning"],
        ["ErrorTNS", "Fel TNS anslutning"],
        ["ErrorMailServer", "Fel post server (anvÃ¤nd ej localhost)"],
        ["ErrorMail", "Fel post"],
        ["ErrorSave", "Fel swing fil"],
        ["EnvironmentSaved", "InstÃ¤llningar sparade\nDu mÃ¥ste starta om servern."],
        ["RMIoverHTTP", "Tunnla objects via HTTP"],
        ["RMIoverHTTPInfo", "RMI via HTTP allows to go through firewalls"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
