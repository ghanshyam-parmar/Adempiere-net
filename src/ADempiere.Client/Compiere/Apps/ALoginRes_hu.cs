namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Hungarian). Port of <c>org.compiere.apps.ALoginRes_hu</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_hu
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Kapcsolat"],
        ["Defaults", "Alapértelmezés"],
        ["Login", "ADempiere Belépés"],
        ["File", "Fájl"],
        ["Exit", "Kilépés"],
        ["Help", "Súgó"],
        ["About", "Névjegy"],
        ["Host", "Szerver"],
        ["Database", "Adatbázis"],
        ["User", "Felhasználó ID"],
        ["EnterUser", "Írja be a felhasználó ID-t"],
        ["Password", "Jelszó"],
        ["EnterPassword", "Írja be a jelszavát"],
        ["Language", "Nyelv"],
        ["SelectLanguage", "Válasszon nyelvet"],
        ["Role", "Szerepkör"],
        ["Client", "Vállalat"],
        ["Organization", "Szervezet"],
        ["Date", "Dátum"],
        ["Warehouse", "Raktár"],
        ["Printer", "Nyomtató"],
        ["Connected", "Csatlakoztatva"],
        ["NotConnected", "Nincs csatlakoztatva"],
        ["DatabaseNotFound", "Az adatbázis nem található"],
        ["UserPwdError", "A felhasználó vagy jelszó hibás"],
        ["RoleNotFound", "A szerepkör nem található"],
        ["Authorized", "Jogosultság ellenőrizve"],
        ["Ok", "Ok"],
        ["Cancel", "Mégsem"],
        ["VersionConflict", "Verzió ütközés:"],
        ["VersionInfo", "Szerver <> Kliens"],
        ["PleaseUpgrade", "Töltse le a program új verzióját a szerverről"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
