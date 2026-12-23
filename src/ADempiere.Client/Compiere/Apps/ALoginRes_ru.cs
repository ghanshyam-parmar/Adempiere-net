namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Russian). Port of <c>org.compiere.apps.ALoginRes_ru</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_ru
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Соединение"],
        ["Defaults", "Значения по умолчанию"],
        ["Login", "Вход в ADempiere"],
        ["File", "Файл"],
        ["Exit", "Выход"],
        ["Help", "Помощь"],
        ["About", "О программе"],
        ["Host", "Хост"],
        ["Database", "База данных"],
        ["User", "Пользователь"],
        ["EnterUser", "Введите пользователя"],
        ["Password", "Пароль"],
        ["EnterPassword", "Введите пароль"],
        ["Language", "Язык"],
        ["SelectLanguage", "Выберите ваш язык"],
        ["Role", "Роль"],
        ["Client", "Клиент"],
        ["Organization", "Организация"],
        ["Date", "Дата"],
        ["Warehouse", "Склад"],
        ["Printer", "Принтер"],
        ["Connected", "Соединено"],
        ["NotConnected", "Не соединено"],
        ["DatabaseNotFound", "База данных не найдена"],
        ["UserPwdError", "Не верный пароль"],
        ["RoleNotFound", "Не найдена роль"],
        ["Authorized", "Авторизован"],
        ["Ok", "Да"],
        ["Cancel", "Отмена"],
        ["VersionConflict", "Конфликт версий:"],
        ["VersionInfo", "Сервер <> Клиент"],
        ["PleaseUpgrade", "Пожалуйста запустите программу обновления"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
