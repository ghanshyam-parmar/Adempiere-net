namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Danish). Port of <c>org.compiere.apps.ALoginRes_da</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_da
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Forbindelse"],
        ["Defaults", "Basis"],
        ["Login", "ADempiere: Log på"],
        ["File", "Fil"],
        ["Exit", "Afslut"],
        ["Help", "Hjælp"],
        ["About", "Om"],
        ["Host", "Vært"],
        ["Database", "Database"],
        ["User", "Bruger-ID"],
        ["EnterUser", "Angiv bruger-ID til program"],
        ["Password", "Adgangskode"],
        ["EnterPassword", "Angiv adgangskode til program"],
        ["Language", "Sprog"],
        ["SelectLanguage", "Vælg sprog"],
        ["Role", "Rolle"],
        ["Client", "Firma"],
        ["Organization", "Organisation"],
        ["Date", "Dato"],
        ["Warehouse", "Lager"],
        ["Printer", "Printer"],
        ["Connected", "Forbindelse OK"],
        ["NotConnected", "Ingen forbindelse"],
        ["DatabaseNotFound", "Database blev ikke fundet"],
        ["UserPwdError", "Forkert bruger til adgangskode"],
        ["RoleNotFound", "Rolle blev ikke fundet/afsluttet"],
        ["Authorized", "Tilladelse OK"],
        ["Ok", "OK"],
        ["Cancel", "Annullér"],
        ["VersionConflict", "Konflikt:"],
        ["VersionInfo", "Server <> Klient"],
        ["PleaseUpgrade", "Kør opdateringsprogram"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
