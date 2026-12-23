namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Slovenian). Port of <c>org.compiere.install.SetupRes_sl</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_sl.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// The value of <c>DatabaseNameInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_sl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Namestavitve Adempiere strežnika"],
        ["Ok", "V redu"],
        ["File", "Datoteka"],
        ["Exit", "Izhod"],
        ["Help", "Pomoč"],
        ["PleaseCheck", "Prosim preverite"],
        ["UnableToConnect", "Napaka pri povezavi na Adempiere web pomoč"],
        ["AdempiereHomeInfo", "Adempiere Home je glavni imenik"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Web (HTML) vrata"],
        ["WebPort", "Web vrata"],
        ["AppsServerInfo", "Ime programskega strežnika"],
        ["AppsServer", "Programski strežnik"],
        ["DatabaseTypeInfo", "Tip baze podatkov"],
        ["DatabaseType", "Tip baze podatakov"],
        ["DatabaseNameInfo", "Ime baze podatkov "],
        ["DatabaseName", "Ime baze (SID)"],
        ["DatabasePortInfo", "Vrata Listener programa"],
        ["DatabasePort", "Vrata baze podatkov"],
        ["DatabaseUserInfo", "Uporabniško ime Adempiere baze podatkov"],
        ["DatabaseUser", "Uporabnik baze podatkov"],
        ["DatabasePasswordInfo", "Geslo uporabnika baze podatkov"],
        ["DatabasePassword", "Geslo baze podatkov"],
        ["TNSNameInfo", "TNS ali globalno ime baze podatkov"],
        ["TNSName", "TNS Ime"],
        ["SystemPasswordInfo", "Geslo uporabnika System"],
        ["SystemPassword", "System geslo"],
        ["MailServerInfo", "Strežnik elektronske pošte"],
        ["MailServer", "Strežnik elektronske pošte"],
        ["AdminEMailInfo", "Elektronski naslov Adempiere Skrbnika"],
        ["AdminEMail", "Elektronski naslov Skrbnika"],
        ["DatabaseServerInfo", "Ime strežnika baze podatkov"],
        ["DatabaseServer", "Strežnik baze podatkov"],
        ["JavaHomeInfo", "Domač imenik Jave"],
        ["JavaHome", "Java imenik"],
        ["JNPPortInfo", "JNP vrata programskega strežnika"],
        ["JNPPort", "JNP vrata"],
        ["MailUserInfo", "Uporabnik elektronske pošte za Adempiere"],
        ["MailUser", "Uporabnik elektronske pošte"],
        ["MailPasswordInfo", "Geslo uporabnika elektronske pošte Adempiere"],
        ["MailPassword", "Geslo uporabnika elektronske pošte"],
        ["KeyStorePassword", "Geslo shrambe ključev"],
        ["KeyStorePasswordInfo", "Geslo za shrambo SSL ključev"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Dobavitelj"],
        ["AppsType", "Tip strežnika"],
        ["AppsTypeInfo", "Tip J2EE aplikacijskega strežnika"],
        ["ServerDir", "Imenik strežnika aplikacij"],
        ["ServerDirInfo", "Imenik strežnika aplikacij J2EE"],
        ["ErrorServerDir", "Napaka v imeniku strežnika aplikacij"],
        ["DeployDir", "Namestitveni imenik"],
        ["DeployDirInfo", "Namestitveni imenik ya J2EE"],
        ["ErrorDeployDir", "Napaka namestitveni imenik"],
        ["TestInfo", "Test informacije"],
        ["Test", "Test"],
        ["SaveInfo", "Shrani informacije"],
        ["Save", "Shrani"],
        ["HelpInfo", "Pomoč"],
        ["ServerError", "Napaka v nastavitvah programskega strežnika"],
        ["ErrorJavaHome", "Error napačen domač imenik Java"],
        ["ErrorAdempiereHome", "Error napačen Adempiere Home imenik"],
        ["ErrorAppsServer", "Error programski strežnik (ne uporabljaj imena localhost)"],
        ["ErrorWebPort", "Error napačna Web vrata"],
        ["ErrorJNPPort", "Error napačna JNP vrata"],
        ["ErrorDatabaseServer", "Error strežnik baze podatkov (ne uporabljaj imena localhost)"],
        ["ErrorDatabasePort", "Error napačna vrata baze podatkov"],
        ["ErrorJDBC", "Error napaka v JDBC povezavi"],
        ["ErrorTNS", "Error napaka v TNS povezavi"],
        ["ErrorMailServer", "Error strežnik elektronske pošte (ne uporabljaj imena localhost)"],
        ["ErrorMail", "Error napaka elektronska pošta"],
        ["ErrorSave", "Error napaka pri shranjevanju datoteke"],
        ["EnvironmentSaved", "Nastavitve so shranjene\nSedaj lahko poženete programski strežnik."],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
