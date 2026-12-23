namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_th).
/// Port of <c>org.compiere.db.DBRes_th</c>.
/// </summary>
public class DBRes_th : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere Connection" },
        { "Name", "ชื่อ" },
        { "AppsHost", "แอ็พพลิเคชั่น โฮส" },
        { "AppsPort", "แอ็พพลิเคชั่น พอร์ต" },
        { "TestApps", "ทดสอบแอ็พพลิเคชั่น" },
        { "DBHost", "โฮสของฐานข้อมูล" },
        { "DBPort", "พอร์ตของฐานข้อมูล" },
        { "DBName", "ชื่อฐานข้อมูล" },
        { "DBUidPwd", "ชื่อผู้ใช้ / รหัสผ่าน" },
        { "ViaFirewall", "ผ่านไฟรวอล" },
        { "FWHost", "ไฟรวอล โฮส" },
        { "FWPort", "พอร์ตไฟรวอล" },
        { "TestConnection", "ทดสอบฐานข้อมูล" },
        { "Type", "ประเภทฐานข้อมูล" },
        { "BequeathConnection", "Bequeath Connection" },
        { "Overwrite", "บันทึกทับ" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "การเชื่อมต่อผิดพลาด" },
        { "ServerNotActive", "เชิร์ฟเวอร์ไม่แอ็คทีฟ" },
    };
}