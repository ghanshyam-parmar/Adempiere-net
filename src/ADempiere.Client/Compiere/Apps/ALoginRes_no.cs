namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Norwegian). Port of <c>org.compiere.apps.ALoginRes_no</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it. The Java source already contains U+FFFD replacement characters instead of the
/// Norwegian letters å/ø (the file lost them when it was saved); they are copied verbatim, so the port shows exactly what
/// the Java client showed.
/// </remarks>
public static class ALoginRes_no
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Forbindelse"],
        ["Defaults", "Vanlige"],
        ["Login", "ADempiere Loginn"],
        ["File", "Fil"],
        ["Exit", "Avslutt"],
        ["Help", "Hjelp"],
        ["About", "Om"],
        ["Host", "Maskin"],
        ["Database", "Database"],
        ["User", "Bruker ID"],
        ["EnterUser", "Skriv  Applikasjon Bruker ID"],
        ["Password", "Passord"],
        ["EnterPassword", "Skriv Applikasjon Passordet"],
        ["Language", "Spr\uFFFdk"],
        ["SelectLanguage", "Velg \uFFFDnsket Spr\uFFFdk"],
        ["Role", "Rolle"],
        ["Client", "Klient"],
        ["Organization", "Organisasjon"],
        ["Date", "Dato"],
        ["Warehouse", "Varehus"],
        ["Printer", "Skriver"],
        ["Connected", "Oppkoblett"],
        ["NotConnected", "Ikke Oppkoblet"],
        ["DatabaseNotFound", "Database ikke funnet"],
        ["UserPwdError", "Bruker passer ikke til passordet"],
        ["RoleNotFound", "Role not found/complete"],
        ["Authorized", "Autorisert"],
        ["Ok", "Ok"],
        ["Cancel", "Avbryt"],
        ["VersionConflict", "Versions Konflikt:"],
        ["VersionInfo", "Server <> Klient"],
        ["PleaseUpgrade", "Vennligst kj\uFFFDr oppdaterings programet"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
