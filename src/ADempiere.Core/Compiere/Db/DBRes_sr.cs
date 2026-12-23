namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_sr).
/// Port of <c>org.compiere.db.DBRes_sr</c>.
/// </summary>
public class DBRes_sr : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Адемпиере веза" },
        { "Name", "Назив" },
        { "AppsHost", "Хост апликације" },
        { "AppsPort", "Порт апликације" },
        { "TestApps", "Тестирање сервера" },
        { "DBHost", "Хост базе" },
        { "DBPort", "Порт базе" },
        { "DBName", "Назив базе" },
        { "DBUidPwd", "Корисник / лозинка" },
        { "ViaFirewall", "Путем Firewall-a" },
        { "FWHost", "Firewall Хост" },
        { "FWPort", "Firewall Порт" },
        { "TestConnection", "Тестирање базе" },
        { "Type", "Тип базе" },
        { "BequeathConnection", "Bequeath веза" },
        { "Overwrite", "Пребрисати" },
        { "ConnectionProfile", "Веза" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal сервер" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Грешка у вези" },
        { "ServerNotActive", "Сервер није активиран" },
    };
}