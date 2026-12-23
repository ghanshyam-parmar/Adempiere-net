namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Dutch). Port of <c>org.compiere.apps.ALoginRes_nl</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_nl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Verbinding"],
        ["Defaults", "Standaard"],
        ["Login", "Aanmelden bij ADempiere"],
        ["File", "Bestand"],
        ["Exit", "Afsluiten"],
        ["Help", "Help"],
        ["About", "Info"],
        ["Host", "Server"],
        ["Database", "Database"],
        ["User", "Gebruikersnaam"],
        ["EnterUser", "Voer uw gebruikersnaam in"],
        ["Password", "Wachtwoord"],
        ["EnterPassword", "Voer uw wachtwoord in"],
        ["Language", "Taal"],
        ["SelectLanguage", "Selecteer uw taal"],
        ["Role", "Rol"],
        ["Client", "Client"],
        ["Organization", "Organisatie"],
        ["Date", "Datum"],
        ["Warehouse", "Magazijn"],
        ["Printer", "Printer"],
        ["Connected", "Verbonden"],
        ["NotConnected", "Niet verbonden"],
        ["DatabaseNotFound", "Database niet gevonden"],
        ["UserPwdError", "Foute gebruikersnaam of wachtwoord"],
        ["RoleNotFound", "Rol niet gevonden of incompleet"],
        ["Authorized", "Geautoriseerd"],
        ["Ok", "Ok"],
        ["Cancel", "Annuleren"],
        ["VersionConflict", "Versie Conflict:"],
        ["VersionInfo", "Server <> Client"],
        ["PleaseUpgrade", "Uw ADempiere installatie dient te worden bijgewerkt."],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
