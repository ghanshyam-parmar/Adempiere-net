namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Persian/Farsi). Port of <c>org.compiere.apps.ALoginRes_fa</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_fa
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "اتصال"],
        ["Defaults", "مقادير پيش فرض"],
        ["Login", "ورود به سيستم"],
        ["File", "فايل"],
        ["Exit", "خروج"],
        ["Help", "راهنمائی"],
        ["About", "درباره"],
        ["Host", "سيستم ميزبان"],
        ["Database", "بانک اطلاعات"],
        ["User", "مشخصه استفاده کننده"],
        ["EnterUser", "مشخصه استفاده کننده را وارد کنيد"],
        ["Password", "کلمه عبور"],
        ["EnterPassword", "کلمه عبور را وارد کنيد"],
        ["Language", "زبان"],
        ["SelectLanguage", "زبان را انتخاب کنيد"],
        ["Role", "نقش"],
        ["Client", "مشتری"],
        ["Organization", "سازمان"],
        ["Date", "تاريخ"],
        ["Warehouse", "انبار کالا"],
        ["Printer", "چاپگر"],
        ["Connected", "متصل شده"],
        ["NotConnected", "متصل نشده"],
        ["DatabaseNotFound", "بانک اطلاعات پيدا نشد"],
        ["UserPwdError", "مشخصه استفاده کننده و کلمه عبور با هم تطابق ندارند"],
        ["RoleNotFound", "نقشی پيدا نشد"],
        ["Authorized", "مجوز دارد"],
        ["Ok", "تصويب"],
        ["Cancel", "لغو"],
        ["VersionConflict", "نسخه ها ناسازگاراند"],
        ["VersionInfo", "سرور <> مشتری"],
        ["PleaseUpgrade", "لطفا برنامه مربوط به تصيح نسخه برنامه را اجرا کنيد"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
