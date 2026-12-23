namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_ro).
/// Port of <c>org.compiere.db.DBRes_ro</c>.
/// </summary>
public class DBRes_ro : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Conexiune Adempiere" },
        { "Name", "Nume" },
        { "AppsHost", "Server de aplicaţie" },
        { "AppsPort", "Port de aplicaţie" },
        { "TestApps", "Testare a serverului de aplicaţie" },
        { "DBHost", "Server de bază de date" },
        { "DBPort", "Port de bază de date" },
        { "DBName", "Numele bazei de date" },
        { "DBUidPwd", "Utilizator / parolă" },
        { "ViaFirewall", "Prin firewall" },
        { "FWHost", "Gazdă de firewall" },
        { "FWPort", "Port de firewall" },
        { "TestConnection", "Testare a bazei de date" },
        { "Type", "Tip al bazei de date" },
        { "BequeathConnection", "Cedare de conexiune" },
        { "Overwrite", "Suprascriere" },
        { "ConnectionProfile", "Profil conexiune" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Eroare de conexiune" },
        { "ServerNotActive", "Serverul este inactiv" },
    };
}