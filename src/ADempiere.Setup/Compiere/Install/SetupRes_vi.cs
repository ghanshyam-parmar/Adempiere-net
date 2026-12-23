namespace Compiere.Install;

/// <summary>
/// Setup resource bundle (Vietnamese). Port of <c>org.compiere.install.SetupRes_vi</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart.
/// Java file <c>SetupRes_vi.java</c> omits the mail protocol/port keys and the mail auth/encryption keys of the base bundle;
/// it adds <c>RMIoverHTTP</c> and <c>RMIoverHTTPInfo</c>, which the base bundle does not have.
/// Its text contains 64 literal U+FFFD replacement characters where diacritics were lost in the Java encoding; they are kept
/// unchanged here. The value of <c>DatabaseNameInfo</c> also carries a trailing space exactly as in the Java source.
/// </remarks>
public static class SetupRes_vi
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["AdempiereServerSetup", "Setup m�y chủ Cămpia-ơ"],
        ["Ok", "Đồng �"],
        ["File", "Tệp"],
        ["Exit", "Tho�t"],
        ["Help", "Gi�p đỡ"],
        ["PleaseCheck", "Vui l�ng kiểm tra"],
        ["UnableToConnect", "Kh�ng thể t�m thấy hỗ trợ từ trang WEB Cămpia-ơ"],
        ["AdempiereHomeInfo", "Thư mục chứa Cămpia-ơ"],
        ["AdempiereHome", "Thư mục chứa Cămpia-ơ"],
        ["WebPortInfo", "Cổng Web (HTML)"],
        ["WebPort", "Web Cổng"],
        ["AppsServerInfo", "T�n m�y chủ chạy ứng dụng"],
        ["AppsServer", "M�y chủ c�c ứng dụng"],
        ["DatabaseTypeInfo", "Loại CSDL"],
        ["DatabaseType", "Loại CSDL"],
        ["DatabaseNameInfo", "T�n CSDL "],
        ["DatabaseName", "T�n CSDL (SID)"],
        ["DatabasePortInfo", "Cổng nghe CSDL"],
        ["DatabasePort", "Cổng CSDL"],
        ["DatabaseUserInfo", "Người d�ng CSDL Cămpia-ơ"],
        ["DatabaseUser", "Người d�ng CSDL"],
        ["DatabasePasswordInfo", "Mật khẩu d�ng CSDL Cămpia-ơ"],
        ["DatabasePassword", "Mật khẩu CSDL"],
        ["TNSNameInfo", "TNS hoặc Global Database Name"],
        ["TNSName", "T�n theo TNS"],
        ["SystemPasswordInfo", "Mật khẩu của người d�ng Hệ thống"],
        ["SystemPassword", "Mật khẩu của người d�ng Hệ thống"],
        ["MailServerInfo", "M�y chủ thư điện tử"],
        ["MailServer", "M�y chủ thư điện tử"],
        ["AdminEMailInfo", "Email của người quản trị Cămpia-ơ"],
        ["AdminEMail", "Email của người quản trị"],
        ["DatabaseServerInfo", "T�n m�y chủ CSDL"],
        ["DatabaseServer", "M�y chủ CSDL"],
        ["JavaHomeInfo", "Thư mục chứa Java"],
        ["JavaHome", "Thư mục chứa Java"],
        ["JNPPortInfo", "Cổng JNP của m�y chủ ứng dụng"],
        ["JNPPort", "Cổng JNP"],
        ["MailUserInfo", "Người d�ng thư điện tử"],
        ["MailUser", "Người d�ng thư điện tử"],
        ["MailPasswordInfo", "Mật khẩu của người d�ng thư điện tử"],
        ["MailPassword", "Mật khẩu của người d�ng thư điện tử"],
        ["KeyStorePassword", "Key Store Password"],
        ["KeyStorePasswordInfo", "Password for SSL Key Store"],
        ["JavaType", "Java VM"],
        ["JavaTypeInfo", "Java VM Vendor"],
        ["AppsType", "Server Type"],
        ["AppsTypeInfo", "Loại máy chủ ứng dụng J2EE"],
        ["ServerDir", "Thư mục Máy chủ Ứng dụng"],
        ["ServerDirInfo", "Thư mục máy chủ ứng dụng J2EE"],
        ["ErrorServerDir", "Lỗi trong Thư mục Máy chủ Ứng dụng"],
        ["DeployDir", "Triển khai"],
        ["DeployDirInfo", "Thư mục triển khai J2EE"],
        ["ErrorDeployDir", "Thư mục triển khai lỗi"],
        ["TestInfo", "Thử nghiệm c�c cấu h�nh n�y"],
        ["Test", "Thử nghiệm"],
        ["SaveInfo", "Lưu c�c cấu h�nh n�y"],
        ["Save", "Lưu"],
        ["HelpInfo", "Nhận gi�p đỡ"],
        ["ServerError", "SLỗi khi c�i đặt phần mềm n�y ở m�y chủ"],
        ["ErrorJavaHome", "T�n thư mục chứa Java kh�ng đ�ng"],
        ["ErrorAdempiereHome", "T�n thư mục chứa Cămpia-ơ kh�ng đ�ng"],
        ["ErrorAppsServer", "Lỗi li�n quan đến m�y chủ ứng dụng (đừng d�ng localhost)"],
        ["ErrorWebPort", "Cổng Web kh�ng đ�ng"],
        ["ErrorJNPPort", "Cổng JNP kh�ng đ�ng"],
        ["ErrorDatabaseServer", "Lỗi li�n quan đến m�y chủ CSDL (đừng d�ng localhost)"],
        ["ErrorDatabasePort", "Cổng CSDL kh�ng đ�ng"],
        ["ErrorJDBC", "Lỗi li�n quan đến kết nối JDBC"],
        ["ErrorTNS", "Lỗi li�n quan đến kết nối TNS"],
        ["ErrorMailServer", "Lỗi li�n quan đến Mail Server (đừng d�ng localhost)"],
        ["ErrorMail", "Lỗi li�n quan đến Mail"],
        ["ErrorSave", "Lỗi khi lưu file"],
        ["EnvironmentSaved", "M�i trường đ� được lưu\nBạn cần khởi động lại Server."],
        ["RMIoverHTTP", "Tunnel Objects via HTTP"],
        ["RMIoverHTTPInfo", "RMI over HTTP allows to go through firewalls"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
