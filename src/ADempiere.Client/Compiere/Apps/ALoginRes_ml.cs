namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Malay, <c>ml</c> bundle). Port of <c>org.compiere.apps.ALoginRes_ml</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_ml
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Sambungan"],
        ["Defaults", "Sedia-ada"],
        ["Login", "Laluan Masuk"],
        ["File", "Fail"],
        ["Exit", "Keluar"],
        ["Help", "Bantuan"],
        ["About", "Maklumat"],
        ["Host", "Host"],
        ["Database", "Pengkalan Data"],
        ["User", "Pengguna"],
        ["EnterUser", "Masuk Pengguna"],
        ["Password", "Kata Laluan"],
        ["EnterPassword", "Masuk Kata Laluan"],
        ["Language", "Bahasa"],
        ["SelectLanguage", "Pilih Bahasa Anda"],
        ["Role", "Peranan"],
        ["Client", "Klien"],
        ["Organization", "Organisasi"],
        ["Date", "Tarikh"],
        ["Warehouse", "Tempat Simpanan"],
        ["Printer", "Pencetak"],
        ["Connected", "Dapat dihubungi"],
        ["NotConnected", "Tidak dapat dihubungi"],
        ["DatabaseNotFound", "Pangkalan Data tidak terjumpa"],
        ["UserPwdError", "Kata laluan tidak tepat"],
        ["RoleNotFound", "Peranan tidak terjumpa/lengkap"],
        ["Authorized", "Mendapat Kelulusan"],
        ["Ok", "Ok"],
        ["Cancel", "Batal"],
        ["VersionConflict", "Versi Bercanggah:"],
        ["VersionInfo", "Pelayan <> Pengguna"],
        ["PleaseUpgrade", "Sila gunakan program upgrade"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
