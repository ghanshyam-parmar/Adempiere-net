namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Romanian). Port of <c>org.compiere.install.SetupRes_ro</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_ro.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// Its <c>EnvironmentSaved</c> value is a three-line string, written here with <c>\n</c> escapes as in the Java source.
/// </remarks>
public static class SetupRes_ro
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Configurarea serverului Adempiere"],
        ["Ok", "OK"],
        ["File", "Aplicaţie"],
        ["Exit", "Ieşire"],
        ["Help", "Ajutor"],
        ["PleaseCheck", "Consultaţi"],
        ["UnableToConnect", "Nu s-a putut obţine ajutor de pe site-ul web al Adempiere"],
        ["AdempiereHomeInfo", "Locaţia Adempiere reprezintă directorul său de instalare"],
        ["AdempiereHome", "Locaţie Adempiere"],
        ["WebPortInfo", "Portul de web (HTML)"],
        ["WebPort", "Port de web"],
        ["AppsServerInfo", "Numele serverului de aplicaţie"],
        ["AppsServer", "Server de aplicaţie"],
        ["DatabaseTypeInfo", "Tipul bazei de date"],
        ["DatabaseType", "Tip de bază de date"],
        ["DatabaseNameInfo", "Numele (serviciului) bazei de date"],
        ["DatabaseName", "Nume de bază de date"],
        ["DatabasePortInfo", "Portul rezevat serviciului bazei de date"],
        ["DatabasePort", "Port de bază de date"],
        ["DatabaseUserInfo", "Utilizatorul Adempiere pentru baza de date"],
        ["DatabaseUser", "Utilizator de bază de date"],
        ["DatabasePasswordInfo", "Parola utilizatorului Adempiere pentru baza de date"],
        ["DatabasePassword", "Parola pentru baza de date"],
        ["TNSNameInfo", "Baze de date găsite"],
        ["TNSName", "Căutare de baze de date"],
        ["SystemPasswordInfo", "Parola utilizatorului System"],
        ["SystemPassword", "Parolă pentru System"],
        ["MailServerInfo", "Server de poştă electronică"],
        ["MailServer", "Server de poştă electronică"],
        ["AdminEMailInfo", "Adresa de poştă electronică a administratorului Adempiere"],
        ["AdminEMail", "Adresă de e-mail a administratorului"],
        ["DatabaseServerInfo", "Numele serverului de bază de date"],
        ["DatabaseServer", "Server de bază de date"],
        ["JavaHomeInfo", "Locaţia de instalare a Java"],
        ["JavaHome", "Locaţie Java"],
        ["JNPPortInfo", "Portul JNP al serverului de aplicaţie"],
        ["JNPPort", "Port JNP"],
        ["MailUserInfo", "Utilizatorul Adempiere pentru poşta electronică"],
        ["MailUser", "Utilizator de poştă electronică"],
        ["MailPasswordInfo", "Parola utilizatorului Adempiere pentru poşta electronică"],
        ["MailPassword", "Parolă de poştă electronică"],
        ["KeyStorePassword", "Parolă de keystore"],
        ["KeyStorePasswordInfo", "Parola de pentru arhiva de chei SSL"],
        ["JavaType", "Maşina virtuală Java"],
        ["JavaTypeInfo", "Furnizorul maşinii virtuale Java"],
        ["AppsType", "Tip de server"],
        ["AppsTypeInfo", "Tipul serverului de aplicaţie J2EE"],
        ["ServerDir", "Directorul serverului de aplicații"],
        ["ServerDirInfo", "Director server de aplicații J2EE"],
        ["ErrorServerDir", "Eroare în directorul serverului de aplicații"],
        ["DeployDir", "Director de instalare"],
        ["DeployDirInfo", "Directorul J2EE de instalare"],
        ["ErrorDeployDir", "Director de instalare incorect"],
        ["TestInfo", "Testarea configurării"],
        ["Test", "Testare"],
        ["SaveInfo", "Salvarea configurării"],
        ["Save", "Salvare"],
        ["HelpInfo", "Obţinere de ajutor"],
        ["ServerError", "Eroare de configurare a serverului"],
        ["ErrorJavaHome", "Eroare de locaţie Java"],
        ["ErrorAdempiereHome", "Eroare de locaţie Adempiere"],
        ["ErrorAppsServer", "Eroare de server de aplicaţie (nu folosiţi 'localhost')"],
        ["ErrorWebPort", "Eroare de port de web"],
        ["ErrorJNPPort", "Eroare de port JNP"],
        ["ErrorDatabaseServer", "Eroare de server de bază de date (nu folosiţi 'localhost')"],
        ["ErrorDatabasePort", "Eroare de port de bază de date"],
        ["ErrorJDBC", "Eroare de conexiune JDBC"],
        ["ErrorTNS", "Eroare de conexiune TNS"],
        ["ErrorMailServer", "Eroare de server de poştă electronică (nu folosiţi 'localhost')"],
        ["ErrorMail", "Eroare de poştă electronică"],
        ["ErrorSave", "Eroare la salvarea fişierului"],
        ["EnvironmentSaved", "Configurarea a fost salvată... se începe instalarea.\nPuteţi (re)porni serverul de aplicaţie după terminarea programului curent.\nVerificaţi apoi dacă apar erori în jurnal."],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
