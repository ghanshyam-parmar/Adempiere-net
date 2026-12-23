namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_ca).
/// Port of <c>org.compiere.db.DBRes_ca</c>.
/// </summary>
public class DBRes_ca : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Connexió Adempiere" },
        { "Name", "Nom" },
        { "AppsHost", "Servidor Aplicació" },
        { "AppsPort", "Port Aplicació" },
        { "TestApps", "Provar Servidor Aplicació" },
        { "DBHost", "Servidor Base de Dades" },
        { "DBPort", "Port Base de Dades" },
        { "DBName", "Nom Base de Dades" },
        { "DBUidPwd", "Usuari / Contrasenya" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Servidor Firewall" },
        { "FWPort", "Port Firewall" },
        { "TestConnection", "Provar Base de Dades" },
        { "Type", "Tipus Base de Dades" },
        { "BequeathConnection", "Delegar Connexió" },
        { "Overwrite", "Sobrescriure" },
        { "ConnectionProfile", "Connexió" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Error Connexió" },
        { "ServerNotActive", "Servidor no Actiu" },
    };
}