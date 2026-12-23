namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Slovenian). Port of <c>org.compiere.apps.ALoginRes_sl</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_sl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Povezava"],
        ["Defaults", "Privzete vrednosti"],
        ["Login", "Prijava"],
        ["File", "Datoteka"],
        ["Exit", "Izhod"],
        ["Help", "Pomoč"],
        ["About", "O programu"],
        ["Host", "Strežnik"],
        ["Database", "Baza podatkov"],
        ["User", "Uporabnik"],
        ["EnterUser", "Vpiši uporabnika"],
        ["Password", "Geslo"],
        ["EnterPassword", "Vpiši geslo"],
        ["Language", "Jezik"],
        ["SelectLanguage", "Izbira jezika"],
        ["Role", "Vloga"],
        ["Client", "Podjetje"],
        ["Organization", "Organizacija"],
        ["Date", "Datum"],
        ["Warehouse", "Skladišče"],
        ["Printer", "Tiskalnik"],
        ["Connected", "Povezano"],
        ["NotConnected", "Ni povezano"],
        ["DatabaseNotFound", "Ne najdem baze podatkov"],
        ["UserPwdError", "Geslo ni pravilno"],
        ["RoleNotFound", "Ne najdem izbrane vloge"],
        ["Authorized", "Avtoriziran"],
        ["Ok", "V redu"],
        ["Cancel", "Prekliči"],
        ["VersionConflict", "Konflikt verzij"],
        ["VersionInfo", "Strežnik <> Odjemalec"],
        ["PleaseUpgrade", "Prosim nadgradite program"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
