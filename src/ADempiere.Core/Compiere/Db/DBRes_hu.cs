namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_hu).
/// Port of <c>org.compiere.db.DBRes_hu</c>.
/// </summary>
public class DBRes_hu : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere szerver kapcsolat" },
        { "Name", "Név" },
        { "AppsHost", "Alkalmazás szerver" },
        { "AppsPort", "Alkalmazás port" },
        { "TestApps", "Teszt alkalmazás szerver" },
        { "DBHost", "Adatbázis szerver" },
        { "DBPort", "Adatbázis port" },
        { "DBName", "Adatbázis név" },
        { "DBUidPwd", "Felhasználó / Jelszó" },
        { "ViaFirewall", "Firewallon keresztül" },
        { "FWHost", "Firewall cím" },
        { "FWPort", "Firewall port" },
        { "TestConnection", "Test Adatbázis" },
        { "Type", "Adatbázis típus" },
        { "BequeathConnection", "Kapcsolat hagyományozása" },
        { "Overwrite", "Felülír" },
        { "ConnectionProfile", "Kapcsolat profil" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminál szerver" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Kapcsolat hiba" },
        { "ServerNotActive", "Szerver nem aktív" },
    };
}