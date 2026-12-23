namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Italian). Port of <c>org.compiere.install.SetupRes_it</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_it.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// The value of <c>ErrorAppsServer</c> still carries a Spanish leftover with a Java <c>\u00f3</c> escape, transcribed verbatim;
/// <c>DatabasePortInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_it
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Configurazione Server Adempiere"],
        ["Ok", "Ok"],
        ["File", "File"],
        ["Exit", "Uscire"],
        ["Help", "Help"],
        ["PleaseCheck", "Controllare"],
        ["UnableToConnect", "Impossibile Connettersi"],
        ["AdempiereHomeInfo", "Adempiere Home:variabile di ambiente di Adempiere"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Porta Web (HTML): Se esiste Apache server utilizzare la porta 8080 o 8088"],
        ["WebPort", "Porta Web"],
        ["AppsServerInfo", "Application Server: Nome dell'Host sul quale si installa Adempiere"],
        ["AppsServer", "Application Server"],
        ["DatabaseTypeInfo", "Tipo DataBase"],
        ["DatabaseType", "Tipo DataBase"],
        ["DatabaseNameInfo", "Nome DataBase: Servizio del database"],
        ["DatabaseName", "Nome DataBase"],
        ["DatabasePortInfo", "Porta DataBase: Oracle standard 1521 "],
        ["DatabasePort", "Porta DataBase"],
        ["DatabaseUserInfo", "Utente del DataBase: Nome di creazione dello schema Adempiere"],
        ["DatabaseUser", "Utente del DataBase"],
        ["DatabasePasswordInfo", "Password del Database: dello schema Adempiere"],
        ["DatabasePassword", "Password del Database"],
        ["TNSNameInfo", "SID DataBase: o nome del servizio di ricerca dello schema dati"],
        ["TNSName", "SID DataBase"],
        ["SystemPasswordInfo", "System Password del Database"],
        ["SystemPassword", "System Password"],
        ["MailServerInfo", "Server della posta: host del server di posta dove è l'SMTP"],
        ["MailServer", "Server della posta"],
        ["AdminEMailInfo", "Email Amministratore Adempiere"],
        ["AdminEMail", "Email Amministratore"],
        ["DatabaseServerInfo", "Server DataBase:host della macchina dove si trova la basedati"],
        ["DatabaseServer", "Server DataBase"],
        ["JavaHomeInfo", "Java Home"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Porta JNP dell'Application Server: solitamente 1099"],
        ["JNPPort", "Porta JNP"],
        ["MailUserInfo", "Utente EMail: Responsabile dell'installazione"],
        ["MailUser", "Email Utente"],
        ["MailPasswordInfo", "Password della casella email dell'utente responsabile"],
        ["MailPassword", "Password della casella email"],
        ["KeyStorePassword", "KeyStorePassword"],
        ["KeyStorePasswordInfo", "KeyStorePassword per SSL"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Installazione della Java VM"],
        ["AppsType", "Tipo Server"],
        ["AppsTypeInfo", "Tipo Server dell'Aplicazione J2EE"],
        ["ServerDir", "Directory del server delle applicazioni"],
        ["ServerDirInfo", "Directory server applicazioni J2EE"],
        ["ErrorServerDir", "Errore nella directory del server delle applicazioni"],
        ["DeployDir", "Cartella Deploy"],
        ["DeployDirInfo", "Directory Deploy dell'applicazione J2EE"],
        ["ErrorDeployDir", "Errore directory di Deploy: potrebbe non esistere controllare"],
        ["TestInfo", "Testare la Configurazione Corrente"],
        ["Test", "Test Configurazione"],
        ["SaveInfo", "Salva la configurazione Corrente sul file properties"],
        ["Save", "Salva"],
        ["HelpInfo", "Help: contattare Fornitore"],
        ["ServerError", "Errore Configurazione Server"],
        ["ErrorJavaHome", "Errore Java Home"],
        ["ErrorAdempiereHome", "Errore Adempiere Home"],
        ["ErrorAppsServer", "Errore Servidor Aplicaci\u00f3n (no utilizar localhost)"],
        ["ErrorWebPort", "Errore Porta Web: potrebbe essere occupata dall'apache server o dal server Adempiere utilizzare 8080"],
        ["ErrorJNPPort", "Errore Porta JNP potrebbe essere occupata da un'altra istanza del server adempiere"],
        ["ErrorDatabaseServer", "Errore Server DataBase (non utilizzare localhost)"],
        ["ErrorDatabasePort", "Errore Porta DataBase"],
        ["ErrorJDBC", "Errore connessione JDBC"],
        ["ErrorTNS", "Errore Connessione al TNS"],
        ["ErrorMailServer", "Errore Connessione server Posta: Deve essere un server che risponde a chiamate SMTP sulla porta 25 (non utilizzare localhost)"],
        ["ErrorMail", "Errore Email"],
        ["ErrorSave", "Errore Salvataggio"],
        ["EnvironmentSaved", "Archivio delle proprietà salvato .... avvio del deploy\nPotete riavviare il Server dell'applicazione al termine del programma\nControllare l'archivio degli errori.\n"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
