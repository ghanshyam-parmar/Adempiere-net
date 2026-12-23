namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Traditional Chinese). Port of <c>org.compiere.install.SetupRes_zh</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_zh.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// The value of <c>DatabaseNameInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_zh
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Adempiere 伺服器設定"],
        ["Ok", "確定"],
        ["File", "檔案"],
        ["Exit", "離開"],
        ["Help", "說明"],
        ["PleaseCheck", "請檢查"],
        ["UnableToConnect", "無法自 Adempiere 網站得到說明"],
        ["AdempiereHomeInfo", "Adempiere 主目錄"],
        ["AdempiereHome", "Adempiere Home"],
        ["WebPortInfo", "網頁伺服器連接埠"],
        ["WebPort", "Web Port"],
        ["AppsServerInfo", "應用伺服器名稱"],
        ["AppsServer", "Apps Server"],
        ["DatabaseTypeInfo", "資料庫種類"],
        ["DatabaseType", "Database Type"],
        ["DatabaseNameInfo", "資料庫名稱 "],
        ["DatabaseName", "Database Name (SID)"],
        ["DatabasePortInfo", "資料庫連接埠"],
        ["DatabasePort", "Database Port"],
        ["DatabaseUserInfo", "Adempiere 使用資料庫的帳號"],
        ["DatabaseUser", "Database User"],
        ["DatabasePasswordInfo", "Adempiere 使用資料庫的密碼"],
        ["DatabasePassword", "Database Password"],
        ["TNSNameInfo", "TNS or Global Database Name"],
        ["TNSName", "TNS Name"],
        ["SystemPasswordInfo", "系統密碼"],
        ["SystemPassword", "System Password"],
        ["MailServerInfo", "郵件伺服器"],
        ["MailServer", "Mail Server"],
        ["AdminEMailInfo", "Adempiere 管理者 EMail"],
        ["AdminEMail", "Admin EMail"],
        ["DatabaseServerInfo", "資料庫名稱"],
        ["DatabaseServer", "Database Server"],
        ["JavaHomeInfo", "Java 主目錄"],
        ["JavaHome", "Java Home"],
        ["JNPPortInfo", "應用伺服器的 JNP 連接埠"],
        ["JNPPort", "JNP Port"],
        ["MailUserInfo", "Adempiere Mail 帳號"],
        ["MailUser", "Mail User"],
        ["MailPasswordInfo", "Adempiere Mail 帳號的密碼"],
        ["MailPassword", "Mail Password"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "J2EE 應用服務器類型"],
        ["ServerDir", "應用服務器目錄"],
        ["ServerDirInfo", "J2EE 應用服務器目錄"],
        ["ErrorServerDir", "應用服務器目錄錯誤"],
        ["DeployDir", "部署"],
        ["DeployDirInfo", "J2EE 部署目錄"],
        ["ErrorDeployDir", "錯誤部署目錄"],
        ["TestInfo", "設定測試"],
        ["Test", "Test"],
        ["SaveInfo", "儲存設定"],
        ["Save", "Save"],
        ["HelpInfo", "取得說明"],
        ["ServerError", "伺服器設定錯誤"],
        ["ErrorJavaHome", "Java 主目錄錯誤"],
        ["ErrorAdempiereHome", "Adempiere 主目錄錯誤"],
        ["ErrorAppsServer", "應用伺服器錯誤 (do not use localhost)"],
        ["ErrorWebPort", "網頁伺服器連接埠錯誤"],
        ["ErrorJNPPort", "JNP 連接埠錯誤"],
        ["ErrorDatabaseServer", "資料庫錯誤 (do not use localhost)"],
        ["ErrorDatabasePort", "資料庫 Port 錯誤"],
        ["ErrorJDBC", "JDBC 連接錯誤"],
        ["ErrorTNS", "TNS 連接錯誤"],
        ["ErrorMailServer", "郵件伺服器錯誤 (do not use localhost)"],
        ["ErrorMail", "郵件錯誤"],
        ["ErrorSave", "存檔錯誤"],
        ["EnvironmentSaved", "環境設定儲存成功\n請將伺服器重新啟動."],
        ["RMIoverHTTP", "Tunnel Objects via HTTP"],
        ["RMIoverHTTPInfo", "RMI over HTTP allows to go through firewalls"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
