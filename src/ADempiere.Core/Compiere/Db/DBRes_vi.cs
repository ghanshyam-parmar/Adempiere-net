namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_vi).
/// Port of <c>org.compiere.db.DBRes_vi</c>.
/// </summary>
public class DBRes_vi : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Kết nối" },
        { "Name", "T�n" },
        { "AppsHost", "M�y chủ ứng dụng" },
        { "AppsPort", "Cổng ứng dụng" },
        { "TestApps", "Thử nghiệm ứng dụng" },
        { "DBHost", "M�y chủ CSDL" },
        { "DBPort", "Cổng CSDL" },
        { "DBName", "T�n CSDL" },
        { "DBUidPwd", "Người d�ng / Mật khẩu" },
        { "ViaFirewall", "Qua bức tường lửa" },
        { "FWHost", "M�y chủ bức tường lửa" },
        { "FWPort", "Cổng v�o bức tường lửa" },
        { "TestConnection", "Kiểm tra CSDL" },
        { "Type", "Loại CSDL" },
        { "BequeathConnection", "Truyền lại kết nối" },
        { "Overwrite", "Ghi đ�" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Lỗi kết nối" },
        { "ServerNotActive", "M�y chủ hiện kh�ng hoạt động" },
    };
}