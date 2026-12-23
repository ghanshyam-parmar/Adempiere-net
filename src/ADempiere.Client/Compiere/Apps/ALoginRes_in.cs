namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Indonesian). Port of <c>org.compiere.apps.ALoginRes_in</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_in
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Koneksi"],
        ["Defaults", "Konfigurasi Dasar"],
        ["Login", "Login ADempiere"],
        ["File", "File"],
        ["Exit", "Keluar"],
        ["Help", "Tolong"],
        ["About", "Tentang"],
        ["Host", "Pusat"],
        ["Database", "Database"],
        ["User", "ID Pengguna"],
        ["EnterUser", "Masukkan ID pengguna"],
        ["Password", "Kata Sandi"],
        ["EnterPassword", "Masukkan kata sandi applikasi"],
        ["Language", "Pilihan Bahasa"],
        ["SelectLanguage", "Pilihlah bahasa yang disukai"],
        ["Role", "Jabatan"],
        ["Client", "Klien"],
        ["Organization", "Organisasi"],
        ["Date", "Tanggal"],
        ["Warehouse", "Gudang"],
        ["Printer", "Pencetak"],
        ["Connected", "Sistem telah terkoneksi"],
        ["NotConnected", "Sistem tidak terkoneksi!"],
        ["DatabaseNotFound", "Database tidak ditemukan!"],
        ["UserPwdError", "Nama ID pengguna anda tidak sesuai dengan kata sandi"],
        ["RoleNotFound", "Jabatan tidak ditemukan"],
        ["Authorized", "Anda telah diotorisasi"],
        ["Ok", "Ok"],
        ["Cancel", "Batal"],
        ["VersionConflict", "Konflik Versi"],
        ["VersionInfo", "Info Versi"],
        ["PleaseUpgrade", "Mohon hubungi partner ADempiere anda untuk upgrade"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
