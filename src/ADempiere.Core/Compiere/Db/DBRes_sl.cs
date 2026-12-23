namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_sl).
/// Port of <c>org.compiere.db.DBRes_sl</c>.
/// </summary>
public class DBRes_sl : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere povezava" },
        { "Name", "Ime" },
        { "AppsHost", "Programski strežnik" },
        { "AppsPort", "Vrata programskega strežnika" },
        { "TestApps", "Test programskega strežnika" },
        { "DBHost", "Strežnik baze podatkov" },
        { "DBPort", "Vrata baze podatkov" },
        { "DBName", "Ime baze podatkov" },
        { "DBUidPwd", "Uporabnik / geslo" },
        { "ViaFirewall", "Skozi požarni zid" },
        { "FWHost", "Požarni zid" },
        { "FWPort", "Vrata požarnega zidu" },
        { "TestConnection", "Testiranje baze podatkov" },
        { "Type", "Tip baze podatkov" },
        { "BequeathConnection", "Bequeath Connection" },
        { "Overwrite", "Prepiši" },
        { "ConnectionProfile", "Povezava" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Napaka na povezavi" },
        { "ServerNotActive", "Strežnik ni aktiven" },
    };
}