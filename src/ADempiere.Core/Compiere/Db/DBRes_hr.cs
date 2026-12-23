namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_hr).
/// Port of <c>org.compiere.db.DBRes_hr</c>.
/// </summary>
public class DBRes_hr : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere veza" },
        { "Name", "Naziv" },
        { "AppsHost", "Host aplikacije" },
        { "AppsPort", "Port aplikacije" },
        { "TestApps", "Testiranje servera" },
        { "DBHost", "Host baze" },
        { "DBPort", "Port baze" },
        { "DBName", "Naziv baze" },
        { "DBUidPwd", "Korisnik / lozinka" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Firewall Host" },
        { "FWPort", "Firewall Port" },
        { "TestConnection", "Tesiranje baze" },
        { "Type", "Tip baze" },
        { "BequeathConnection", "Bequeath Connection" },
        { "Overwrite", "Prebrisati" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Gre�ka u vezi" },
        { "ServerNotActive", "Server nije aktivan" },
    };
}