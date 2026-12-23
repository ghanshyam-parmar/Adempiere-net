namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Romanian). Port of <c>org.compiere.apps.ALoginRes_ro</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_ro
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Conexiune"],
        ["Defaults", "Valori implicite"],
        ["Login", "Autentificare"],
        ["File", "Aplicaţie"],
        ["Exit", "Ieşire"],
        ["Help", "Ajutor"],
        ["About", "Despre..."],
        ["Host", "Server"],
        ["Database", "Bază de date"],
        ["User", "Utilizator"],
        ["EnterUser", "Introduceţi identificatorul utilizatorului"],
        ["Password", "Parolă"],
        ["EnterPassword", "Introduceţi parola"],
        ["Language", "Limbă"],
        ["SelectLanguage", "Alegeţi limba dumneavoastră"],
        ["Role", "Rol"],
        ["Client", "Titular"],
        ["Organization", "Organizaţie"],
        ["Date", "Dată"],
        ["Warehouse", "Depozit"],
        ["Printer", "Imprimantă"],
        ["Connected", "Conectat"],
        ["NotConnected", "Neconectat"],
        ["DatabaseNotFound", "Baza de date nu a fost găsită"],
        ["UserPwdError", "Parola nu se potriveşte cu utilizatorul"],
        ["RoleNotFound", "Rolul nu a fost găsit sau este incomplet"],
        ["Authorized", "Autorizat"],
        ["Ok", "OK"],
        ["Cancel", "Anulare"],
        ["VersionConflict", "Conflict de versiune:"],
        ["VersionInfo", "server <> client"],
        ["PleaseUpgrade", "Rulaţi programul de actualizare"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
