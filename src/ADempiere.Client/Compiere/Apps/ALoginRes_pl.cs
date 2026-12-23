namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Polish). Port of <c>org.compiere.apps.ALoginRes_pl</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_pl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Połączenie"],
        ["Defaults", "Domyślne"],
        ["Login", "Logowanie"],
        ["File", "Plik"],
        ["Exit", "Zakończ"],
        ["Help", "Pomoc"],
        ["About", "O aplikacji"],
        ["Host", "Host"],
        ["Database", "Baza danych"],
        ["User", "Użytkownik"],
        ["EnterUser", "Wprowadź Identyfikator Użytkownika Aplikacji"],
        ["Password", "Hasło"],
        ["EnterPassword", "Wprowadź Hasło Aplikacji"],
        ["Language", "Język"],
        ["SelectLanguage", "Wybierz język"],
        ["Role", "Funkcja"],
        ["Client", "Klient"],
        ["Organization", "Organizacja"],
        ["Date", "Data"],
        ["Warehouse", "Magazyn"],
        ["Printer", "Drukarka"],
        ["Connected", "Połączony"],
        ["NotConnected", "Nie Połączony"],
        ["DatabaseNotFound", "Nie znaleziono bazy danych"],
        ["UserPwdError", "Hasło nie odpowiada Użytkownikowi"],
        ["RoleNotFound", "Nie znaleziono zasady"],
        ["Authorized", "Autoryzowany"],
        ["Ok", "Ok"],
        ["Cancel", "Anuluj"],
        ["VersionConflict", "Konflikt wersji:"],
        ["VersionInfo", "Serwer <> Klienta"],
        ["PleaseUpgrade", "Uruchom nową wersję programu !"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
