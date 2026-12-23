namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_zh_CN).
/// Port of <c>org.compiere.db.DBRes_zh_CN</c>.
/// </summary>
public class DBRes_zh_CN : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere 连机" },
        { "Name", "名称" },
        { "AppsHost", "应用服务器主机" },
        { "AppsPort", "应用服务器端口" },
        { "TestApps", "测试应用服务器" },
        { "DBHost", "数据库主机" },
        { "DBPort", "数据库端口" },
        { "DBName", "数据库名" },
        { "DBUidPwd", "用户号 / 口令" },
        { "ViaFirewall", "通过防火墙" },
        { "FWHost", "防火墙主机" },
        { "FWPort", "防火墙端口" },
        { "TestConnection", "测试数据库" },
        { "Type", "数据库类型" },
        { "BequeathConnection", "遗留连线" },
        { "Overwrite", "覆写" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "连机错误" },
        { "ServerNotActive", "服务器没反应" },
    };
}