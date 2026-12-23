namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_ms).
/// Port of <c>org.compiere.db.DBRes_ms</c>.
/// </summary>
public class DBRes_ms : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Kotak Sambungan" },
        { "Name", "Nama" },
        { "AppsHost", "Aplikasi Induk" },
        { "AppsPort", "Port Aplikasi" },
        { "TestApps", "Uji Aplikasi" },
        { "DBHost", "Hos Pengkalan Data" },
        { "DBPort", "Port Pengkalan Data" },
        { "DBName", "Nama Pengkalan Data" },
        { "DBUidPwd", "Pengguna / Kata-laluan" },
        { "ViaFirewall", "menerusi Pendinding" },
        { "FWHost", "Hos Pendinding" },
        { "FWPort", "Port Pendinding" },
        { "TestConnection", "Uji Pengkalan Data" },
        { "Type", "Jenis Pengkalan Data" },
        { "BequeathConnection", "Memberi Sambungan" },
        { "Overwrite", "Mengatasi" },
        { "ConnectionProfile", "Sambungan" },
        { "LAN", "Rangkaian Dalaman" },
        { "TerminalServer", "Pelayan Terminal" },
        { "VPN", "Rangkaian Maya" },
        { "WAN", "Rangkaian Luar" },
        { "ConnectionError", "Kesilapan Sambungan" },
        { "ServerNotActive", "Pelayan Tidak Aktif" },
    };
}