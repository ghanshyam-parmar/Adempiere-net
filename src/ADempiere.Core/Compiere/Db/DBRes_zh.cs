namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_zh).
/// Port of <c>org.compiere.db.DBRes_zh</c>.
/// </summary>
public class DBRes_zh : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere 連線" },
        { "Name", "名稱" },
        { "AppsHost", "應用程式主機" },
        { "AppsPort", "應用程式埠" },
        { "TestApps", "測試" },
        { "DBHost", "資料庫主機" },
        { "DBPort", "資料庫連接埠" },
        { "DBName", "資料庫名稱" },
        { "DBUidPwd", "帳號 / 密碼" },
        { "ViaFirewall", "經過防火牆" },
        { "FWHost", "防火牆主機" },
        { "FWPort", "防火牆埠" },
        { "TestConnection", "測試資料庫" },
        { "Type", "資料庫種類" },
        { "BequeathConnection", "遺留連線" },
        { "Overwrite", "覆寫" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "連線錯誤" },
        { "ServerNotActive", "伺服器未動作" },
    };
}