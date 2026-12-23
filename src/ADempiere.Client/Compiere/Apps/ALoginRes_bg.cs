namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Bulgarian). Port of <c>org.compiere.apps.ALoginRes_bg</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_bg
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Връзка"],
        ["Defaults", "По подразбиране"],
        ["Login", "Свързване и оторизация"],
        ["File", "Файл"],
        ["Exit", "Изход"],
        ["Help", "Помощ"],
        ["About", "За .."],
        ["Host", "Сървер"],
        ["Database", "База данни"],
        ["User", "Потребител"],
        ["EnterUser", "Въведете потребител на приложението"],
        ["Password", "Парола"],
        ["EnterPassword", "Въведете парола за потребителя на приложението"],
        ["Language", "Език"],
        ["SelectLanguage", "Изберете Вашия език"],
        ["Role", "Привилегии"],
        ["Client", "Клиент(холдинг)"],
        ["Organization", "Организация(фирма)"],
        ["Date", "Дата"],
        ["Warehouse", "Склад"],
        ["Printer", "Принтер"],
        ["Connected", "Връзката е осъществена"],
        ["NotConnected", "Връзката не е осъществена"],
        ["DatabaseNotFound", "Липсва база данни"],
        ["UserPwdError", "Потребителя и/или паролата са грешни"],
        ["RoleNotFound", "Липсващи привилегии"],
        ["Authorized", "Оторизацията е успешна"],
        ["Ok", "Да"],
        ["Cancel", "Отказ"],
        ["VersionConflict", "Конфликт на версиите:"],
        ["VersionInfo", "Сървер <> Клиент"],
        ["PleaseUpgrade", "Моля стартирайте програма за обновяване на версията"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
