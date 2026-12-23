namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Chinese, <c>zh_CN</c> bundle — simplified). Port of
/// <c>org.compiere.apps.ALoginRes_zh_CN</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_zh_CN
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "连机"],
        ["Defaults", "默认设置"],
        ["Login", "ADempiere 登录"],
        ["File", "文件"],
        ["Exit", "退出"],
        ["Help", "帮助"],
        ["About", "关于"],
        ["Host", "主机"],
        ["Database", "数据库"],
        ["User", "用户号"],
        ["EnterUser", "请输入用户号"],
        ["Password", "口令"],
        ["EnterPassword", "请输入口令"],
        ["Language", "语言"],
        ["SelectLanguage", "选择语言"],
        ["Role", "角色"],
        ["Client", "实体"],
        ["Organization", "组织"],
        ["Date", "日期"],
        ["Warehouse", "仓库"],
        ["Printer", "打印机"],
        ["Connected", "已在线"],
        ["NotConnected", "未在线"],
        ["DatabaseNotFound", "未找到数据库"],
        ["UserPwdError", "用户号口令不正确"],
        ["RoleNotFound", "没有此角色"],
        ["Authorized", "已授权"],
        ["Ok", "确定"],
        ["Cancel", "撤消"],
        ["VersionConflict", "版本冲突："],
        ["VersionInfo", "服务器端 <> 客户端"],
        ["PleaseUpgrade", "请升级程序"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
