namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Simplified Chinese). Port of <c>org.compiere.install.SetupRes_zh_CN</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_zh_CN.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// The value of <c>DatabaseNameInfo</c> carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_zh_CN
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Adempiere 服务器设置"],
        ["Ok", "确定"],
        ["File", "文件"],
        ["Exit", "退出"],
        ["Help", "帮助"],
        ["PleaseCheck", "请检查"],
        ["UnableToConnect", "无法从 Adempiere 网站获得帮助信息"],
        ["AdempiereHomeInfo", "Adempiere 主目录"],
        ["AdempiereHome", "Adempiere 主目录"],
        ["WebPortInfo", "Web (HTML) 连接端口"],
        ["WebPort", "Web 端口"],
        ["AppsServerInfo", "应用服务器名称"],
        ["AppsServer", "应用服务器"],
        ["DatabaseTypeInfo", "数据库类型"],
        ["DatabaseType", "数据库类型"],
        ["DatabaseNameInfo", "数据库名称 "],
        ["DatabaseName", "数据库名称 (SID)"],
        ["DatabasePortInfo", "数据库连接端口"],
        ["DatabasePort", "数据库端口"],
        ["DatabaseUserInfo", "Adempiere 数据库用户帐号"],
        ["DatabaseUser", "数据库帐号"],
        ["DatabasePasswordInfo", "Adempiere 数据库用户帐号的口令"],
        ["DatabasePassword", "数据库口令"],
        ["TNSNameInfo", "TNS 或 全局数据库名(Global Database Name)"],
        ["TNSName", "TNS 名"],
        ["SystemPasswordInfo", "系统用户口令"],
        ["SystemPassword", "系统用户口令"],
        ["MailServerInfo", "电子邮件服务器"],
        ["MailServer", "电子邮件服务器"],
        ["AdminEMailInfo", "Adempiere 管理员 EMail"],
        ["AdminEMail", "管理员的电子邮件"],
        ["DatabaseServerInfo", "数据库服务器名称"],
        ["DatabaseServer", "数据库服务器"],
        ["JavaHomeInfo", "Java 主目录"],
        ["JavaHome", "Java 主目录"],
        ["JNPPortInfo", "应用服务器的 JNP 连接端口"],
        ["JNPPort", "JNP 端口"],
        ["MailUserInfo", "Adempiere 电子邮件帐号"],
        ["MailUser", "电子邮件帐号"],
        ["MailPasswordInfo", "Adempiere 电子邮件账号的口令"],
        ["MailPassword", "电子邮件口令"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "J2EE 应用服务器类型"],
        ["ServerDir", "应用服务器目录"],
        ["ServerDirInfo", "J2EE 应用服务器目录"],
        ["ErrorServerDir", "应用服务器目录错误"],
        ["DeployDir", "部署"],
        ["DeployDirInfo", "J2EE 部署目录"],
        ["ErrorDeployDir", "错误部署目录"],
        ["TestInfo", "测试设置"],
        ["Test", "测试"],
        ["SaveInfo", "保存设置"],
        ["Save", "保存"],
        ["HelpInfo", "获取帮助"],
        ["ServerError", "服务器设置错误"],
        ["ErrorJavaHome", "Java 主目录设置错误"],
        ["ErrorAdempiereHome", "Adempiere 主目录设置错误"],
        ["ErrorAppsServer", "应用服务器设置错误 (不能使用本机-localhost)"],
        ["ErrorWebPort", "Web 服务器连接端口设置错误"],
        ["ErrorJNPPort", "JNP 连接端口设置错误"],
        ["ErrorDatabaseServer", "数据库服务器设置错误 (不能使用本机-localhost)"],
        ["ErrorDatabasePort", "数据库端口设置错误"],
        ["ErrorJDBC", "JDBC 连接错误"],
        ["ErrorTNS", "TNS 连接错误"],
        ["ErrorMailServer", "邮件服务器设置错误 (不能使用本机-localhost)"],
        ["ErrorMail", "电子邮件错误"],
        ["ErrorSave", "存档错误"],
        ["EnvironmentSaved", "环境设置保存成功\n请重新启动服务器。"],
        ["RMIoverHTTP", "Tunnel Objects via HTTP"],
        ["RMIoverHTTPInfo", "RMI over HTTP allows to go through firewalls"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
