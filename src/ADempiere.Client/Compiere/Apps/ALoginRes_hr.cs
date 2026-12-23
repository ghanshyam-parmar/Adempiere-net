namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Croatian). Port of <c>org.compiere.apps.ALoginRes_hr</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_hr
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Veza"],
        ["Defaults", "Uobičajeno"],
        ["Login", "ADempiere Login"],
        ["File", "Datoteka"],
        ["Exit", "Izlaz"],
        ["Help", "Pomoć"],
        ["About", "O programu"],
        ["Host", "Host"],
        ["Database", "Baza podataka"],
        ["User", "Korisnik"],
        ["EnterUser", "Unos korisnika"],
        ["Password", "Lozinka"],
        ["EnterPassword", "Unos lozinke"],
        ["Language", "Jezik"],
        ["SelectLanguage", "Izbor jezika"],
        ["Role", "Uloga"],
        ["Client", "Klijent"],
        ["Organization", "Organizacija"],
        ["Date", "Datum"],
        ["Warehouse", "Skladište"],
        ["Printer", "Pisač"],
        ["Connected", "Spojeno"],
        ["NotConnected", "Nije spojeno"],
        ["DatabaseNotFound", "Baza podataka nije pronađena"],
        ["UserPwdError", "Lozinka ne odgovara korisniku"],
        ["RoleNotFound", "Uloga nije pronađena"],
        ["Authorized", "Autoriziran"],
        ["Ok", "U redu"],
        ["Cancel", "Otkazati"],
        ["VersionConflict", "Konflikt verzija"],
        ["VersionInfo", "Server <> Klijent"],
        ["PleaseUpgrade", "Molim pokrenite nadogradnju programa"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
