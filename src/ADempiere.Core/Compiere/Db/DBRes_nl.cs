namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_nl).
/// Port of <c>org.compiere.db.DBRes_nl</c>.
/// </summary>
public class DBRes_nl : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Verbinding met Adempiere" },
        { "Name", "Naam" },
        { "AppsHost", "Applicatie Server" },
        { "AppsPort", "Applicatie Poort" },
        { "TestApps", "Test Applicatie" },
        { "DBHost", "Database Server" },
        { "DBPort", "Database Poort" },
        { "DBName", "Database Naam" },
        { "DBUidPwd", "Gebruikersnaam / Wachtwoord" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Firewall" },
        { "FWPort", "Firewall Poort" },
        { "TestConnection", "Test Database" },
        { "Type", "Database Type" },
        { "BequeathConnection", "Lokale Connectie" },
        { "Overwrite", "Overschrijven" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Fout bij verbinden" },
        { "ServerNotActive", "Server Niet Actief" },
    };
}