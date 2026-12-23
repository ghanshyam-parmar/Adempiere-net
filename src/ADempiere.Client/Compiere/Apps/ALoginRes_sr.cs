namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Serbian). Port of <c>org.compiere.apps.ALoginRes_sr</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_sr
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Веза"],
        ["Defaults", "Уобичајено"],
        ["Login", "ADempiere логовање"],
        ["File", "Датотека"],
        ["Exit", "Излаз"],
        ["Help", "Помоћ"],
        ["About", "О програму"],
        ["Host", "Host"],
        ["Database", "База података"],
        ["User", "Корисник"],
        ["EnterUser", "Унос корисника"],
        ["Password", "Лозинка"],
        ["EnterPassword", "Унос лозинке"],
        ["Language", "Језик"],
        ["SelectLanguage", "Избор језика"],
        ["Role", "Улога"],
        ["Client", "Клијент"],
        ["Organization", "Организација"],
        ["Date", "Датум"],
        ["Warehouse", "Складиште"],
        ["Printer", "Штампач"],
        ["Connected", "Повезано"],
        ["NotConnected", "Није повезано"],
        ["DatabaseNotFound", "База података није откривена"],
        ["UserPwdError", "Погрешна лозинка"],
        ["RoleNotFound", "Не постојећа улога"],
        ["Authorized", "Ауторизован"],
        ["Ok", "У реду"],
        ["Cancel", "Откажи"],
        ["VersionConflict", "Конфликт на верзији"],
        ["VersionInfo", "Сервер <> Клијент"],
        ["PleaseUpgrade", "Молимо, покрените надоградњу програма"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
