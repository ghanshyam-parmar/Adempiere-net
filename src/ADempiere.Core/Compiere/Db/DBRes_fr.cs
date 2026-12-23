namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_fr).
/// Port of <c>org.compiere.db.DBRes_fr</c>.
/// </summary>
public class DBRes_fr : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Connexion Adempiere" },
        { "Name", "Nom" },
        { "AppsHost", "Hote d'Application" },
        { "AppsPort", "Port de l'Application" },
        { "TestApps", "Application de Test" },
        { "DBHost", "Hote Base de Données" },
        { "DBPort", "Port Base de Données" },
        { "DBName", "Nom Base de Données" },
        { "DBUidPwd", "Utilisateur / Mot de Passe" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Hote Firewall" },
        { "FWPort", "Port Firewall" },
        { "TestConnection", "Test Base de Données" },
        { "Type", "Type Base de Données" },
        { "BequeathConnection", "Connexion dédiée" },
        { "Overwrite", "Ecraser" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Erreur Connexion" },
        { "ServerNotActive", "Serveur Non Actif" },
    };
}