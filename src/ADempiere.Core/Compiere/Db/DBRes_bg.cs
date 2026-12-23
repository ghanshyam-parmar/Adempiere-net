namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_bg).
/// Port of <c>org.compiere.db.DBRes_bg</c>.
/// </summary>
public class DBRes_bg : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Връзка" },
        { "Name", "Име" },
        { "AppsHost", "Сървер на приложението" },
        { "AppsPort", "Порт на приложението" },
        { "TestApps", "Тест на приложението" },
        { "DBHost", "Сървер на базата данни" },
        { "DBPort", "Порт на базата данни" },
        { "DBName", "Име на базата данни" },
        { "DBUidPwd", "Потребител / Парола" },
        { "ViaFirewall", "Зад защитна стена" },
        { "FWHost", "Сървер на защитната стена" },
        { "FWPort", "Порт на защитната стена" },
        { "TestConnection", "Тест на базата данни" },
        { "Type", "Вид на базата данни" },
        { "BequeathConnection", "Локална връзка" },
        { "Overwrite", "Замяна" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Грешка при свързване" },
        { "ServerNotActive", "Сърверът не е активен" },
    };
}