namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Thai). Port of <c>org.compiere.apps.ALoginRes_th</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_th
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "การเชื่อมต่อ"],
        ["Defaults", "ค่าโดยปริยาย"],
        ["Login", "ADempiere Login"],
        ["File", "แฟ้มข้อมูล"],
        ["Exit", "ออกจากระบบ"],
        ["Help", "ระบบช่วยเหลือ"],
        ["About", "เกี่ยวกับโปรแกรม"],
        ["Host", "โฮส"],
        ["Database", "ระบบฐานข้อมูล"],
        ["User", "รหัสผู้ใช้"],
        ["EnterUser", "กรุณาใส่รหัสผู้ใช้"],
        ["Password", "รหัสผ่าน"],
        ["EnterPassword", "กรุณาใส่รหัสผ่าน"],
        ["Language", "ภาษา"],
        ["SelectLanguage", "โปรดเลือกภาษา"],
        ["Role", "บทบาท/หน้าที่"],
        ["Client", "บริษัท"],
        ["Organization", "สาขา"],
        ["Date", "วันที่"],
        ["Warehouse", "คลังสินค้า"],
        ["Printer", "เครื่องพิมพ์"],
        ["Connected", "เชื่อมต่อแล้ว"],
        ["NotConnected", "ไม่สามารถเชื่อมต่อได้"],
        ["DatabaseNotFound", "ไม่พบฐานข้อมูล"],
        ["UserPwdError", "รหัสผู้ใช้ไม่ตรงกับรหัสผ่าน"],
        ["RoleNotFound", "ไม่พบบทบาท/หน้าที่นี้"],
        ["Authorized", "อนุมัติแล้ว"],
        ["Ok", "ตกลง"],
        ["Cancel", "ยกเลิก"],
        ["VersionConflict", "เวอร์ชั่นไม่ตรงกัน:"],
        ["VersionInfo", "เซิร์ฟเวอร์ <> ไคลแอนท์"],
        ["PleaseUpgrade", "กรุณารันอัพเดทโปรแกรม"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
