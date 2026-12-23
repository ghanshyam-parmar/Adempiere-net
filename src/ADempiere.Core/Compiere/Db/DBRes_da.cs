namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_da).
/// Port of <c>org.compiere.db.DBRes_da</c>.
/// </summary>
public class DBRes_da : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere forbindelse" },
        { "Name", "Navn" },
        { "AppsHost", "Programvært" },
        { "AppsPort", "Programport" },
        { "TestApps", "Test programserver" },
        { "DBHost", "Databasevært" },
        { "DBPort", "Databaseport" },
        { "DBName", "Databasenavn" },
        { "DBUidPwd", "Bruger/adgangskode" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Firewall-vært" },
        { "FWPort", "Firewall-port" },
        { "TestConnection", "Test database" },
        { "Type", "Databasetype" },
        { "BequeathConnection", "Nedarv forbindelse" },
        { "Overwrite", "Overskriv" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Fejl i forbindelse" },
        { "ServerNotActive", "Server er ikke aktiv" },
    };
}