namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Arabic). Port of <c>org.compiere.apps.ALoginRes_ar</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_ar
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "ربط"],
        ["Defaults", "اِفتراضي"],
        ["Login", "عبور كمبير"],
        ["File", "ملف"],
        ["Exit", "خروج"],
        ["Help", "مساعدة"],
        ["About", "نبذة"],
        ["Host", "موزع"],
        ["Database", "قاعدة بيانات"],
        ["User", "معرّف المستعمل"],
        ["EnterUser", "أدخل معرّف مستعمل التطبيق"],
        ["Password", "كلمة السر"],
        ["EnterPassword", "أدخل كلمة سر التطبيق"],
        ["Language", "اللُّغة"],
        ["SelectLanguage", "اِختر لغتك"],
        ["Role", "الدَّور"],
        ["Client", "وكيل"],
        ["Organization", "المؤسَّسة"],
        ["Date", "التاريخ"],
        ["Warehouse", "المخزن"],
        ["Printer", "الآلة الطَّابعة"],
        ["Connected", "مرتبط"],
        ["NotConnected", "غير مرتبط"],
        ["DatabaseNotFound", "قاعدة البيانات مفقودة"],
        ["UserPwdError", "المستعمل لا يوائم كلمة السر"],
        ["RoleNotFound", "الدَّور مفقود"],
        ["Authorized", "مسموح له"],
        ["Ok", "نعم"],
        ["Cancel", "إلغاء"],
        ["VersionConflict", "تضارب صيغ"],
        ["VersionInfo", "موزع <> حريف"],
        ["PleaseUpgrade", "الرَّجاء أجر برنامج التحيين"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
