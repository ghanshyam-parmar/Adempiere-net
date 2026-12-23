namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Vietnamese). Port of <c>org.compiere.apps.ALoginRes_vi</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it. The Java source already contains U+FFFD replacement characters where the accented
/// vowels were lost when the file was saved; they are copied verbatim (<c>\uFFFD</c>), so the port shows exactly what the
/// Java client showed.
/// </remarks>
public static class ALoginRes_vi
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Kết nối"],
        ["Defaults", "Mặc nhi\uFFFDn"],
        ["Login", "Đăng nhập"],
        ["File", "Hệ thống"],
        ["Exit", "Tho\uFFFDt"],
        ["Help", "Gi\uFFFDp đỡ"],
        ["About", "Giới thiệu"],
        ["Host", "M\uFFFDy chủ"],
        ["Database", "Cơ sở dữ liệu"],
        ["User", "T\uFFFDn người d\uFFFEng"],
        ["EnterUser", "H\uFFFDy nhập t\uFFFDn người d\uFFFEng"],
        ["Password", "Mật khẩu"],
        ["EnterPassword", "H\uFFFDy nhập mật khẩu"],
        ["Language", "Ng\uFFFDn ngữ"],
        ["SelectLanguage", "H\uFFFDy chọn ng\uFFFDn ngữ"],
        ["Role", "Vai tr\uFFFD"],
        ["Client", "C\uFFFDng ty"],
        ["Organization", "Đơn vị"],
        ["Date", "Ng\uFFFDy"],
        ["Warehouse", "Kho h\uFFFDng"],
        ["Printer", "M\uFFFDy in"],
        ["Connected", "Đ\uFFFD kết nối"],
        ["NotConnected", "Chưa kết nối được"],
        ["DatabaseNotFound", "Kh\uFFFDng t\uFFFDm thấy CSDL"],
        ["UserPwdError", "Người d\uFFFDng v\uFFFD mật khẩu kh\uFFFDng khớp nhau"],
        ["RoleNotFound", "Kh\uFFFDng t\uFFFDm thấy vai tr\uFFFD n\uFFFDy"],
        ["Authorized", "Đ\uFFFD được ph\uFFFDp"],
        ["Ok", "Đồng \uFFFD"],
        ["Cancel", "Hủy"],
        ["VersionConflict", "Xảy ra tranh chấp phi\uFFFDn bản:"],
        ["VersionInfo", "Th\uFFFDng tin về phi\uFFFDn bản"],
        ["PleaseUpgrade", "Vui l\uFFFDng n\uFFFDng cấp chương tr\uFFFDnh"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
