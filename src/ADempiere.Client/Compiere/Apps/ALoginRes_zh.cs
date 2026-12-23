namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Chinese, <c>zh</c> bundle — traditional). Port of <c>org.compiere.apps.ALoginRes_zh</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_zh
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "連線"],
        ["Defaults", "預設值"],
        ["Login", "ADempiere 登入"],
        ["File", "檔案"],
        ["Exit", "離開"],
        ["Help", "說明"],
        ["About", "關於"],
        ["Host", "主機"],
        ["Database", "資料庫"],
        ["User", "帳號"],
        ["EnterUser", "請鍵入帳號"],
        ["Password", "密碼"],
        ["EnterPassword", "請鍵入密碼"],
        ["Language", "語言"],
        ["SelectLanguage", "選擇語言"],
        ["Role", "角色"],
        ["Client", "實體"],
        ["Organization", "組織"],
        ["Date", "日期"],
        ["Warehouse", "倉庫"],
        ["Printer", "印表機"],
        ["Connected", "已連線"],
        ["NotConnected", "未連線"],
        ["DatabaseNotFound", "找不到資料庫"],
        ["UserPwdError", "帳號密碼不正確"],
        ["RoleNotFound", "沒有這角色"],
        ["Authorized", "已授權"],
        ["Ok", "確定"],
        ["Cancel", "取消"],
        ["VersionConflict", "版本衝突:"],
        ["VersionInfo", "伺服端 <> 客戶端"],
        ["PleaseUpgrade", "請執行升級程式"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
