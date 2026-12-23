namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Italian). Port of <c>org.compiere.apps.ALoginRes_it</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it. The Java file repeats every entry twice (the original English row commented out,
/// the translation below it); only the active rows are carried over.
/// </remarks>
public static class ALoginRes_it
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Connessione"],
        ["Defaults", "Defaults"],
        ["Login", "ADempiere Login"],
        ["File", "File"],
        ["Exit", "Esci"],
        ["Help", "Aiuto"],
        ["About", "Informazioni"],
        ["Host", "Host"],
        ["Database", "Database"],
        ["User", "Identificativo Utente"],
        ["EnterUser", "Identificativo Utente Applicazione"],
        ["Password", "Password"],
        ["EnterPassword", "Inserimento password Applicazione"],
        ["Language", "Linguaggio"],
        ["SelectLanguage", "Selezionate il vostro linguaggio"],
        ["Role", "Ruolo"],
        ["Client", "Mandante"],
        ["Organization", "Organizzazione"],
        ["Date", "Data"],
        ["Warehouse", "Magazzino"],
        ["Printer", "Stampante"],
        ["Connected", "Connesso"],
        ["NotConnected", "Non Connesso"],
        ["DatabaseNotFound", "Database non trovato"],
        ["UserPwdError", "L'Utente non corrisponde alla password"],
        ["RoleNotFound", "Ruolo non trovato"],
        ["Authorized", "Authorizzato"],
        ["Ok", "Ok"],
        ["Cancel", "Cancella"],
        ["VersionConflict", "Conflitto di Versione:"],
        ["VersionInfo", "Server <> Client"],
        ["PleaseUpgrade", "Prego lanciare il programma di update"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
