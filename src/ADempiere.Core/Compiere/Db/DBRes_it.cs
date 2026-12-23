namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_it).
/// Port of <c>org.compiere.db.DBRes_it</c>.
/// </summary>
public class DBRes_it : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Connessione a Adempiere" },
        { "Name", "Nome" },
        { "AppsHost", "Host dell'Applicativo" },
        { "AppsPort", "Porta dell'Applicativo" },
        { "TestApps", "Applicazione di Test" },
        { "DBHost", "Host del Database" },
        { "DBPort", "Porta del Database" },
        { "DBName", "Nome del Database" },
        { "DBUidPwd", "Utente / Password" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Host del Firewall" },
        { "FWPort", "Porta del Firewall" },
        { "TestConnection", "Database di Test" },
        { "Type", "Tipo di Database" },
        { "BequeathConnection", "Connessione Dedicata" },
        { "Overwrite", "Sovrascri" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Errore di Connessione" },
        { "ServerNotActive", "Server non Attivo" },
    };
}