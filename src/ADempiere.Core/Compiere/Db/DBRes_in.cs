namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_in).
/// Port of <c>org.compiere.db.DBRes_in</c>.
/// </summary>
public class DBRes_in : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Koneksi Ke Adempiere" },
        { "Name", "Nama" },
        { "AppsHost", "Pusat Aplikasi" },
        { "AppsPort", "Port Aplikasi" },
        { "TestApps", "Uji Server Aplikasi" },
        { "DBHost", "Pusat Database" },
        { "DBPort", "Port Database" },
        { "DBName", "Nama Database" },
        { "DBUidPwd", "ID Pengguna / Kata Sandi" },
        { "ViaFirewall", "lewat Firewall" },
        { "FWHost", "Pusat Firewall" },
        { "FWPort", "Port Firewall" },
        { "TestConnection", "Uji Koneksi" },
        { "Type", "Tipe Database" },
        { "BequeathConnection", "Koneksi Warisan" },
        { "Overwrite", "Timpakan" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Kesalahan Koneksi" },
        { "ServerNotActive", "Server tidak aktif" },
    };
}