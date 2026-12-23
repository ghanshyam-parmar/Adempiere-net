namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_ru).
/// Port of <c>org.compiere.db.DBRes_ru</c>.
/// </summary>
public class DBRes_ru : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Соединение с Adempiere" },
        { "Name", "Имя" },
        { "AppsHost", "Сервер приложения" },
        { "AppsPort", "Порт" },
        { "TestApps", "Тестовое приложение" },
        { "DBHost", "Сервер базы данных" },
        { "DBPort", "Порт сервера базы данных" },
        { "DBName", "Имя базы данных" },
        { "DBUidPwd", "Пользователь / Пароль" },
        { "ViaFirewall", "через Firewall" },
        { "FWHost", "Сервер Firewall" },
        { "FWPort", "Порт сервера Firewall" },
        { "TestConnection", "Тестовая база данных" },
        { "Type", "Тип базы данных" },
        { "BequeathConnection", "Bequeath соединение" },
        { "Overwrite", "Переписать" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Ошибка соединения" },
        { "ServerNotActive", "Сервер не активен" },
    };
}