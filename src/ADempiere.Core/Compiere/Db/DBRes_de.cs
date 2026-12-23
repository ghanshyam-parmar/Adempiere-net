namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_de).
/// Port of <c>org.compiere.db.DBRes_de</c>.
/// </summary>
public class DBRes_de : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere-Verbindung" },
        { "Name", "Name" },
        { "AppsHost", "Applikations-Server" },
        { "AppsPort", "Applikations-Port" },
        { "TestApps", "Teste Verbindung zur Applikation" },
        { "DBHost", "Datenbank-Server" },
        { "DBPort", "Datenbank-Port" },
        { "DBName", "Datenbank-Name" },
        { "DBUidPwd", "Nutzer / Passwort" },
        { "ViaFirewall", "über Firewall" },
        { "FWHost", "Firewall-Server" },
        { "FWPort", "Firewall-Port" },
        { "TestConnection", "Teste Verbindung zur Datenbank" },
        { "Type", "Datenbank-Typ" },
        { "BequeathConnection", "Bequeath-Verbindung" },
        { "Overwrite", "überschreiben" },
        { "ConnectionProfile", "Verbindungsprofil" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Verbindungsfehler" },
        { "ServerNotActive", "Server nicht erreichbar" },
    };
}