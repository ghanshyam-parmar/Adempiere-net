namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Swedish). Port of <c>org.compiere.apps.ALoginRes_sv</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_sv
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Anslutning"],
        ["Defaults", "Standardinställningar"],
        ["Login", "ADempiere inloggning"],
        ["File", "Fil"],
        ["Exit", "Avsluta"],
        ["Help", "Hjälp"],
        ["About", "Om"],
        ["Host", "Värddator"],
        ["Database", "Databas"],
        ["User", "Användarnamn"],
        ["EnterUser", "Ange användarnamn"],
        ["Password", "Lösenord"],
        ["EnterPassword", "Ange lösenord"],
        ["Language", "Språk"],
        ["SelectLanguage", "Välj språk"],
        ["Role", "Roll"],
        ["Client", "Klient"],
        ["Organization", "Organisation"],
        ["Date", "Datum"],
        ["Warehouse", "Lager"],
        ["Printer", "Skrivare"],
        ["Connected", "Ansluten"],
        ["NotConnected", "Ej ansluten"],
        ["DatabaseNotFound", "Hittade inte databasen"],
        ["UserPwdError", "Felaktig användare/lösenord"],
        ["RoleNotFound", "Hittade inte rollen"],
        ["Authorized", "Auktoriserad"],
        ["Ok", "Ok"],
        ["Cancel", "Avbryt"],
        ["VersionConflict", "Versionskonflikt:"],
        ["VersionInfo", "Server <> Klient"],
        ["PleaseUpgrade", "Uppgradering nödvändig"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
