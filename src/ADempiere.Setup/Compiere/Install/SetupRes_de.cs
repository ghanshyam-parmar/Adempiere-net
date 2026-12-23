namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (German). Port of <c>org.compiere.install.SetupRes_de</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_de.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>DatabaseRestrictedInfo</c> and <c>DatabaseRestricted</c>, which the base bundle does not have.
/// The value of <c>JavaHomeInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_de
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "ADempiere Server-Einrichtung"],
        ["Ok", "Ok"],
        ["File", "Datei"],
        ["Exit", "Ende"],
        ["Help", "Hilfe"],
        ["PleaseCheck", "Bitte prüfen"],
        ["UnableToConnect", "Keine Verbindung zur ADempiere-Webseite"],
        ["AdempiereHomeInfo", "ADempiere-Hauptverzeichnis"],
        ["AdempiereHome", "ADempiere-Home"],
        ["WebPortInfo", "Web-Port (HTML)"],
        ["WebPort", "Web-Port"],
        ["AppsServerInfo", "Name des Applikations-Servers"],
        ["AppsServer", "Applikations-Server"],
        ["DatabaseTypeInfo", "Bezeichnung Datenbank-Typ"],
        ["DatabaseType", "Datenbank-Typ"],
        ["DatabaseNameInfo", "Name der Datenbank (Service)"],
        ["DatabaseName", "Datenbank-Name"],
        ["DatabasePortInfo", "Listener-Port Datenbank"],
        ["DatabasePort", "Datenbank-Port"],
        ["DatabaseUserInfo", "Name ADempiere-DB-User"],
        ["DatabaseUser", "ADempiere-DB-User"],
        ["DatabasePasswordInfo", "Passwort ADempiere-DB-User"],
        ["DatabasePassword", "DB-User-Passwort"],
        ["DatabaseRestrictedInfo", "Einstellung: DB-Zugriff ist eingeschränkt"],
        ["DatabaseRestricted", "Zugriff eingeschränkt"],
        ["TNSNameInfo", "Ermittelte Datenbanken"],
        ["TNSName", "Datenbanken"],
        ["SystemPasswordInfo", "Passwort Datenbank-Administrator"],
        ["SystemPassword", "DB-Admin-Passwort"],
        ["MailServerInfo", "Name E-Mail-Server"],
        ["MailServer", "E-Mail-Server"],
        ["AdminEMailInfo", "ADempiere Administrator-E-Mail"],
        ["AdminEMail", "Admin-E-Mail"],
        ["DatabaseServerInfo", "Name Datenbank-Server"],
        ["DatabaseServer", "Datenbank-Server"],
        ["JavaHomeInfo", "Java-Hauptverzeichnis "],
        ["JavaHome", "Java-Home"],
        ["JNPPortInfo", "JNP-Port Applikations-Server"],
        ["JNPPort", "JNP-Port"],
        ["MailUserInfo", "Name ADempiere-Mail-User"],
        ["MailUser", "Mail-User"],
        ["MailPasswordInfo", "Passwort ADempiere-Mail-User"],
        ["MailPassword", "Mail-Password"],
        ["KeyStorePassword", "KeyStore-Passwort"],
        ["KeyStorePasswordInfo", "Passwort SSL-Key-Store"],
        ["JavaType", "Java-VM"],
        ["JavaTypeInfo", "Typ Java-VM"],
        ["AppsType", "Server-Typ"],
        ["AppsTypeInfo", "J2EE-Applikations-Server-Typ"],
        ["ServerDir", "Anwendungsserververzeichnis"],
        ["ServerDirInfo", "J2EE-Anwendungsserververzeichnis"],
        ["ErrorServerDir", "Fehler im Anwendungsserververzeichnis"],
        ["DeployDir", "Deployment"],
        ["DeployDirInfo", "Verzeichnis J2EE-Deployment"],
        ["ErrorDeployDir", "Error-Deployment-Directory"],
        ["TestInfo", "Konfiguration testen"],
        ["Test", "Test"],
        ["SaveInfo", "Konfiguration speichern"],
        ["Save", "Speichern"],
        ["HelpInfo", "Hilfe"],
        ["ServerError", "Fehler bei Server-Konfiguration"],
        ["ErrorJavaHome", "Fehler bei Java-Home"],
        ["ErrorAdempiereHome", "Fehler bei ADempiere-Home"],
        ["ErrorAppsServer", "Fehler bei Applikations-Server (verwenden Sie NICHT localhost)"],
        ["ErrorWebPort", "Fehler bei Web-Port"],
        ["ErrorJNPPort", "Fehler bei JNP-Port"],
        ["ErrorDatabaseServer", "Fehler bei Datenbank-Server (verwenden Sie NICHT localhost)"],
        ["ErrorDatabasePort", "Fehler bei Datenbank-Port"],
        ["ErrorJDBC", "Fehler bei JDBC-Verbindung"],
        ["ErrorTNS", "Fehler bei TNS-Verbindung"],
        ["ErrorMailServer", "Fehler bei Mail-Server (verwenden Sie NICHT localhost)"],
        ["ErrorMail", "Fehler bei Mail"],
        ["ErrorSave", "Fehler bei Datei speichern"],
        ["EnvironmentSaved", "Environment-Datei gespeichert .... starte Deployment\nSie können den Applikations-Server nach Beendigung des Programmes neu starten.\nAchten Sie auf Fehlermeldungen in der Ausgabe.\n"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
