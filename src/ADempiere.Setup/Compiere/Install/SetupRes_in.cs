namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Indonesian). Port of <c>org.compiere.install.SetupRes_in</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_in.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// </remarks>
public static class SetupRes_in
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Setup Adempiere Server"],
        ["Ok", "Ok"],
        ["File", "File"],
        ["Exit", "Keluar"],
        ["Help", "Bantuan"],
        ["PleaseCheck", "Mohon diperiksa"],
        ["UnableToConnect", "Koneksi gagal. Saat ini bantuan tidak bisa didapatkan dari situs web Adempiere"],
        ["AdempiereHomeInfo", "Adempiere Home adalah direktori utama"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Port Web (HTML)"],
        ["WebPort", "Port Web"],
        ["AppsServerInfo", "Nama Server Aplikasi"],
        ["AppsServer", "Server Aplikasi"],
        ["DatabaseTypeInfo", "Tipe Database"],
        ["DatabaseType", "Tipe Database"],
        ["DatabaseNameInfo", "Nama Database (Service)"],
        ["DatabaseName", "Nama Database"],
        ["DatabasePortInfo", "Port Database Listener"],
        ["DatabasePort", "Port Database"],
        ["DatabaseUserInfo", "ID Pengguna untuk database Adempiere"],
        ["DatabaseUser", "Pengguna Database"],
        ["DatabasePasswordInfo", "Kata sandi pengguna untuk database Adempiere"],
        ["DatabasePassword", "Kata Sandi Database"],
        ["TNSNameInfo", "Database-database yang ditemukan"],
        ["TNSName", "Pilih Database"],
        ["SystemPasswordInfo", "Kata Sandi Pengguna Sistem"],
        ["SystemPassword", "Kata Sandi Sistem"],
        ["MailServerInfo", "Server Mail"],
        ["MailServer", "Server Mail"],
        ["AdminEMailInfo", "Email Adempiere Administrator"],
        ["AdminEMail", "EMail Admin"],
        ["DatabaseServerInfo", "Nama Database Server"],
        ["DatabaseServer", "Server Database"],
        ["JavaHomeInfo", "Java Home Folder"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Port JNP untuk Server Aplikasi"],
        ["JNPPort", "Port JNP"],
        ["MailUserInfo", "Pengguna Adempiere Mail"],
        ["MailUser", "Pengguna Mail"],
        ["MailPasswordInfo", "Adempiere Mail User Password"],
        ["MailPassword", "Kata Sandi Mail"],
        ["KeyStorePassword", "Kata Sandi KeyStore"],
        ["KeyStorePasswordInfo", "Kata Sandi untuk SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Penjaja Java VM"],
        ["AppsType", "Tipe Server"],
        ["AppsTypeInfo", "Tipe Server Aplikasi J2EE"],
        ["ServerDir", "ADirektori Server Aplikasi"],
        ["ServerDirInfo", "Direktori Server Aplikasi J2EE"],
        ["ErrorServerDir", "Kesalahan dalam Direktori Server Aplikasi"],
        ["DeployDir", "Direktori"],
        ["DeployDirInfo", "Direktori sebar aplikasi J2EE"],
        ["ErrorDeployDir", "Error direktori sebar aplikasi J2EE"],
        ["TestInfo", "Uji Setup"],
        ["Test", "Uji"],
        ["SaveInfo", "Simpan Setup"],
        ["Save", "Simpan"],
        ["HelpInfo", "Cari Bantuan"],
        ["ServerError", "Error Setup Server"],
        ["ErrorJavaHome", "Error Java Home"],
        ["ErrorAdempiereHome", "Error Adempiere Home"],
        ["ErrorAppsServer", "Error Server Aplikasi (jangan gunakan localhost)"],
        ["ErrorWebPort", "Error Web Port"],
        ["ErrorJNPPort", "Error JNP Port"],
        ["ErrorDatabaseServer", "Error Database Server (jangan gunakan localhost)"],
        ["ErrorDatabasePort", "Error Port Database"],
        ["ErrorJDBC", "Error Koneksi JDBC"],
        ["ErrorTNS", "Error Koneksi TNS"],
        ["ErrorMailServer", "Error Mail Server (jangan gunakan localhost)"],
        ["ErrorMail", "Error Mail"],
        ["ErrorSave", "Error Simpan File"],
        ["EnvironmentSaved", "File environment tersimpan .... Penyebaran dimulai\nAnda dapat me-restart Server Aplikasi setelah program selesai.\nMohon periksa layar trace untuk error.\n"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
