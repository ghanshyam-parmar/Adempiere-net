namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_fa).
/// Port of <c>org.compiere.db.DBRes_fa</c>.
/// </summary>
public class DBRes_fa : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "اتصال به کامپيره" },
        { "Name", "نام" },
        { "AppsHost", "سيستم ميزبان کاربرد" },
        { "AppsPort", "درگاه کاربرد" },
        { "TestApps", "سرور کاربرد آزمايشی" },
        { "DBHost", "ميزبان بانک اطلاعاتی" },
        { "DBPort", "درگاه بانک اطلاعاتی" },
        { "DBName", "نام بانک اطلاعات" },
        { "DBUidPwd", "مشخصه استفاده کننده و کلمه عبور" },
        { "ViaFirewall", "از طرِيق فايروال" },
        { "FWHost", "ميزبان فايروال" },
        { "FWPort", "درگاه فايروال" },
        { "TestConnection", "بانک اطلاعات آزمايش" },
        { "Type", "نوع بانک اطلاعات" },
        { "BequeathConnection", "اتصال تخصيص داده شده" },
        { "Overwrite", "بازنويسی" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "خطا در اتصال" },
        { "ServerNotActive", "سرور فعال نيست" },
    };
}