namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (German). Port of <c>org.compiere.apps.ALoginRes_de</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_de
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Anmeldung"],
        ["Defaults", "Standardwerte"],
        ["Login", "ADempiere-Anmeldung"],
        ["File", "Datei"],
        ["Exit", "Beenden"],
        ["Help", "Hilfe"],
        ["About", "Über"],
        ["Host", "Server"],
        ["Database", "Datenbank"],
        ["User", "Nutzer"],
        ["EnterUser", "Nutzer eingeben"],
        ["Password", "Passwort"],
        ["EnterPassword", "Passwort eingeben"],
        ["Language", "Sprache"],
        ["SelectLanguage", "Sprache auswählen"],
        ["Role", "Rolle"],
        ["Client", "Mandant"],
        ["Organization", "Organisation"],
        ["Date", "Datum"],
        ["Warehouse", "Lager"],
        ["Printer", "Drucker"],
        ["Connected", "Verbunden"],
        ["NotConnected", "Nicht verbunden"],
        ["DatabaseNotFound", "Datenbank nicht gefunden"],
        ["UserPwdError", "Nutzer oder Passwort nicht korrekt"],
        ["RoleNotFound", "Rolle nicht gefunden/komplett"],
        ["Authorized", "Nutzer ist angemeldet"],
        ["Ok", "Ok"],
        ["Cancel", "Abbruch"],
        ["VersionConflict", "Versions-Konflikt:"],
        ["VersionInfo", "Versions-Information"],
        ["PleaseUpgrade", "Bitte eine Versions-Aktualisierung veranlassen"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
