namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes).
/// Port of <c>org.compiere.db.DBRes</c>.
/// </summary>
public class DBRes : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "ADempiere Connection" },
        { "Name", "Name" },
        { "AppsHost", "Application Host" },
        { "AppsPort", "Application Port" },
        { "TestApps", "Test Application Server" },
        { "DBHost", "Database Host" },
        { "DBPort", "Database Port" },
        { "DBName", "Database Name" },
        { "DBUidPwd", "User / Password" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Firewall Host" },
        { "FWPort", "Firewall Port" },
        { "TestConnection", "Test Database" },
        { "Type", "Database Type" },
        { "BequeathConnection", "Bequeath Connection" },
        { "Overwrite", "Overwrite" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Connection Error" },
        { "ServerNotActive", "Server Not Active" },
    };
}