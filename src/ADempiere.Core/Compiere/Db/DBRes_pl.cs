namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_pl).
/// Port of <c>org.compiere.db.DBRes_pl</c>.
/// </summary>
public class DBRes_pl : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Połączenie z Adempiere" },
        { "Name", "Nazwa" },
        { "AppsHost", "Host Aplikacji" },
        { "AppsPort", "Port Aplikacji" },
        { "TestApps", "Test Aplikacji" },
        { "DBHost", "Host Bazy Danych" },
        { "DBPort", "Port Bazy Danych" },
        { "DBName", "Nazwa Bazy Danych" },
        { "DBUidPwd", "Użytkownik / Hasło" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Host Firewall-a" },
        { "FWPort", "Port Firewall-a" },
        { "TestConnection", "Test Bazy Danych" },
        { "Type", "Typ Bazy Danych" },
        { "BequeathConnection", "Zapisuj Połączenie" },
        { "Overwrite", "Nadpisuj" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Błąd połączenia" },
        { "ServerNotActive", "Serwer nie jest aktywny" },
    };
}