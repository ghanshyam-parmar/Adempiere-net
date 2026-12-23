namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Polish). Port of <c>org.compiere.install.SetupRes_pl</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_pl.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// The value of <c>DatabaseNameInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_pl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Konfiguracja serwera Adempiere"],
        ["Ok", "Ok"],
        ["File", "Plik"],
        ["Exit", "Wyjście"],
        ["Help", "Pomoc"],
        ["PleaseCheck", "Proszę sprawdzić"],
        ["UnableToConnect", "Nie można połączyć się ze stroną Adempiere w celu uzyskania pomocy"],
        ["AdempiereHomeInfo", "Folder Adempiere jest folderem głównym"],
        ["AdempiereHome", "Folder Adempiere"],
        ["WebPortInfo", "Web (HTML) Port"],
        ["WebPort", "Web Port"],
        ["AppsServerInfo", "Nazwa serwera aplikacji"],
        ["AppsServer", "Serwer bazy danych"],
        ["DatabaseTypeInfo", "Typ bazy danych"],
        ["DatabaseType", "Typ bazy danych"],
        ["DatabaseNameInfo", "Nazwa bazy danych "],
        ["DatabaseName", "Nazwa bazy danych (SID)"],
        ["DatabasePortInfo", "Port listenera bazy danych"],
        ["DatabasePort", "Port bazy danych"],
        ["DatabaseUserInfo", "Użytkownik Adempiere w bazie danych"],
        ["DatabaseUser", "Użytkownik bazy"],
        ["DatabasePasswordInfo", "Hasło użytkownika Adempiere"],
        ["DatabasePassword", "Hasło użytkownika"],
        ["TNSNameInfo", "TNS lub Globalna Nazwa Bazy (dla Oracle)"],
        ["TNSName", "Nazwa TNS"],
        ["SystemPasswordInfo", "Hasło dla użytkownika System w bazie danych"],
        ["SystemPassword", "Hasło System"],
        ["MailServerInfo", "Serwer pocztowy"],
        ["MailServer", "Serwer pocztowy"],
        ["AdminEMailInfo", "Adres email administartora Adempiere"],
        ["AdminEMail", "EMail administ."],
        ["DatabaseServerInfo", "Nazwa serwera bazy danych"],
        ["DatabaseServer", "Serwer bazy danych"],
        ["JavaHomeInfo", "Folder Javy"],
        ["JavaHome", "Folder Javy"],
        ["JNPPortInfo", "Application Server JNP Port"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Użytkownik poczty dla celów administracyjnych Adempiere"],
        ["MailUser", "Użytkownik poczty"],
        ["MailPasswordInfo", "Hasło dla konta pocztowego Adempiere"],
        ["MailPassword", "Hasło poczty"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Sprzedawca"],
        ["AppsType", "Rodzaj serwera"],
        ["AppsTypeInfo", "Typ serwera aplikacji J2EE"],
        ["ServerDir", "Katalog serwera aplikacji"],
        ["ServerDirInfo", "Katalog serwera aplikacji J2EE"],
        ["ErrorServerDir", "Błąd w katalogu serwera aplikacji"],
        ["DeployDir", "Rozlokowanie"],
        ["DeployDirInfo", "Katalog wdrażania J2EE"],
        ["ErrorDeployDir", "Katalog wdrażania błędów"],
        ["TestInfo", "Sprawdź ustawienia"],
        ["Test", "Testuj"],
        ["SaveInfo", "Zapisz ustawienia"],
        ["Save", "Zapisz"],
        ["HelpInfo", "Pomoc"],
        ["ServerError", "Błędne ustawienia"],
        ["ErrorJavaHome", "Niepoprawny folder Javy"],
        ["ErrorAdempiereHome", "Nie stwierdzono zainstalowanego systemu Adempiere w miescu wskazanym jako Folder Adempiere"],
        ["ErrorAppsServer", "Niepoprawny serwer aplikacji (nie może być localhost)"],
        ["ErrorWebPort", "Niepoprawny port WWW (być może inna aplikacja używa już tego portu)"],
        ["ErrorJNPPort", "Niepoprawny port JNP (być może inna aplikacja używa już tego portu)"],
        ["ErrorDatabaseServer", "Niepoprawny serwer bazy (nie może być localhost)"],
        ["ErrorDatabasePort", "Niepoprawny port serwer bazy"],
        ["ErrorJDBC", "Wystąpił błąd przy próbie połącznia się z bazą danych"],
        ["ErrorTNS", "Wystąpił błąd przy próbie połącznia się z bazą danych poprzez TNS"],
        ["ErrorMailServer", "Niepoprawny serwer pocztowy (nie może być localhost)"],
        ["ErrorMail", "Błąd poczty"],
        ["ErrorSave", "Błąd przy zapisywaniu konfiguracji"],
        ["EnvironmentSaved", "Ustawienia zapisany\nMusisz ponownie uruchomić serwer."],
        ["RMIoverHTTP", "Tunelowanie RMI over HTTP"],
        ["RMIoverHTTPInfo", "Tunelowanie RMI over HTTP pozwala używać Adempiere przez firewall"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
