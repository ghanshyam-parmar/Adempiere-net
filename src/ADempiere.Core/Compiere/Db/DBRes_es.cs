namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_es).
/// Port of <c>org.compiere.db.DBRes_es</c>.
/// </summary>
public class DBRes_es : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Conexión ADempiere" },
        { "Name", "Nombre" },
        { "AppsHost", "Servidor de Aplicaciones" },
        { "AppsPort", "Puerto de Aplicación" },
        { "TestApps", "Prueba Servidor de Aplicaciones" },
        { "DBHost", "Servidor de Base de Datos" },
        { "DBPort", "Puerto de Base de Datos" },
        { "DBName", "Nombre de Base de datos" },
        { "DBUidPwd", "Usuario / Contraseña" },
        { "ViaFirewall", "vía Firewall" },
        { "FWHost", "Servidor de Firewall" },
        { "FWPort", "Puerto de Firewall" },
        { "TestConnection", "Prueba de Base de Datos" },
        { "Type", "Tipo de Base de Datos" },
        { "BequeathConnection", "Conexión Delegada" },
        { "Overwrite", "Sobreescribir" },
        { "ConnectionProfile", "Conexión" },
        { "LAN", "Red de Area Local" },
        { "TerminalServer", "Servidor de Terminales" },
        { "VPN", "Red Privada Virtual" },
        { "WAN", "Red de Area Amplia" },
        { "ConnectionError", "Error de Conexión" },
        { "ServerNotActive", "Servidor no Activo" },
    };
}