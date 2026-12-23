namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_pt).
/// Port of <c>org.compiere.db.DBRes_pt</c>.
/// </summary>
public class DBRes_pt : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere Conexão" },
        { "Name", "Nome" },
        { "AppsHost", "Servidor de Aplicação" },
        { "AppsPort", "Porta TCP da Aplicação" },
        { "TestApps", "Testar Aplicação" },
        { "DBHost", "Servidor do Banco de Dado" },
        { "DBPort", "Porta TCP do Banco de Dados" },
        { "DBName", "Nome do Banco de Dados" },
        { "DBUidPwd", "Usuário / Senha" },
        { "ViaFirewall", "via Firewall" },
        { "FWHost", "Servidor de Firewall" },
        { "FWPort", "Porta TCP do Firewall" },
        { "TestConnection", "Testar Banco de Dados" },
        { "Type", "Tipo de Banco de Dados" },
        { "BequeathConnection", "Conexão Bequeath" },
        { "Overwrite", "Sobrescrever" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Erro de Conexão" },
        { "ServerNotActive", "Servidor não Ativo" },
    };
}