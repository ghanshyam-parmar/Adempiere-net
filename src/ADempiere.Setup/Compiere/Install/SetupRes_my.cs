namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Malay). Port of <c>org.compiere.install.SetupRes_my</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_my.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle.
/// The values of <c>DatabaseNameInfo</c> and <c>MailPassword</c> carry a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_my
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Pemasangan Pelayan"],
        ["Ok", "Ok"],
        ["File", "Fail"],
        ["Exit", "Keluar"],
        ["Help", "Bantuan"],
        ["PleaseCheck", "Sila Periksa"],
        ["UnableToConnect", "Tidak mendapat bantuan dari laman projek ADempiere"],
        ["AdempiereHomeInfo", "Adempiere Home adalah folder utama"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "Web (HTML) Port"],
        ["WebPort", "Web Port"],
        ["AppsServerInfo", "Nama Pelayan ADempiere"],
        ["AppsServer", "Pelayan Aplikasi"],
        ["DatabaseTypeInfo", "Jenis Database"],
        ["DatabaseType", "Jenis Database"],
        ["DatabaseNameInfo", "Nama Database "],
        ["DatabaseName", "Nama Database (SID)"],
        ["DatabasePortInfo", "Database Listener Port"],
        ["DatabasePort", "Database Port"],
        ["DatabaseUserInfo", "Database Adempiere ID Pengguna Database Adempiere"],
        ["DatabaseUser", "Pengguna Database"],
        ["DatabasePasswordInfo", "Kata-Laluan Pengguna"],
        ["DatabasePassword", "Kata-Laluan Jenis Database"],
        ["TNSNameInfo", "TNS atau Nama Database Global"],
        ["TNSName", "Nama TNS"],
        ["SystemPasswordInfo", "Kata-Laluan Pengguna Sistem"],
        ["SystemPassword", "Kata-Laluan Pengguna Sistem"],
        ["MailServerInfo", "Pelayan Mel"],
        ["MailServer", "Pelayan Mel"],
        ["AdminEMailInfo", "Emel Pentadbiran ADempiere"],
        ["AdminEMail", "Emel Pentadbiran"],
        ["DatabaseServerInfo", "Nama Pelayan Database"],
        ["DatabaseServer", "Pelayan Database"],
        ["JavaHomeInfo", "Java Home Folder"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "Application Server JNP Port"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Pengguna Emel Adempiere"],
        ["MailUser", "Pengguna Emel"],
        ["MailPasswordInfo", "Kata-Laluan Pengguna Emel ADempiere"],
        ["MailPassword", "Kata-Laluan Emel "],
        ["KeyStorePassword", "Kata-laluan Stor Kunci"],
        ["KeyStorePasswordInfo", "Kata-laluan Stor Kunci SSL"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Pembekal Java VM"],
        ["AppsType", "Jenis Pelayan"],
        ["AppsTypeInfo", "Jenis Pelayan Aplikasi J2EE"],
        ["ServerDir", "Direktori Server Aplikasi"],
        ["ServerDirInfo", "Direktori Server Aplikasi J2EE"],
        ["ErrorServerDir", "Kesalahan dalam Direktori Server Aplikasi"],
        ["DeployDir", "Pelaksanaan"],
        ["DeployDirInfo", "Direktori Pelaksanaan J2EE"],
        ["ErrorDeployDir", "Error Deployment Directory"],
        ["TestInfo", "Uji Setup"],
        ["Test", "Uji"],
        ["SaveInfo", "Simpan Info Setup"],
        ["Save", "Simpan"],
        ["HelpInfo", "Dapatkan Bantuan"],
        ["ServerError", "Server Setup Error"],
        ["ErrorJavaHome", "Error Java Home"],
        ["ErrorAdempiereHome", "Error Adempiere Home"],
        ["ErrorAppsServer", "Error Apps Server (jangan guna localhost)"],
        ["ErrorWebPort", "Error Web Port"],
        ["ErrorJNPPort", "Error JNP Port"],
        ["ErrorDatabaseServer", "Error Database Server (jangan guna localhost)"],
        ["ErrorDatabasePort", "Error Database Port"],
        ["ErrorJDBC", "Error sambungan JDBC"],
        ["ErrorTNS", "Error sambungan TNS"],
        ["ErrorMailServer", "Error Mail Server (jangan guna localhost)"],
        ["ErrorMail", "Error Mail"],
        ["ErrorSave", "Error Simpan Fail"],
        ["EnvironmentSaved", "Environment saved\nAnda perlu ON semula pelayan."],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
