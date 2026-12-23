namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_ar).
/// Port of <c>org.compiere.db.DBRes_ar</c>.
/// </summary>
public class DBRes_ar : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "ربط كمبير" },
        { "Name", "الاِسم" },
        { "AppsHost", "مضيف التطبيقات" },
        { "AppsPort", "التطبيقات منفد" },
        { "TestApps", "جرب موزع التطبيقات" },
        { "DBHost", "مضيف قاعدة البيانات" },
        { "DBPort", "منفذ قاعدة البيانات" },
        { "DBName", "اِسم قاعدة البيانات" },
        { "DBUidPwd", "المستعملكلمة السر" },
        { "ViaFirewall", "عبر جدار ناري" },
        { "FWHost", "مضيف الجدار الناري" },
        { "FWPort", "منفذ الجدار الناري" },
        { "TestConnection", "منفذ بنك المعلومات" },
        { "Type", "نوع قاعدة البيانات" },
        { "BequeathConnection", "تركة الرَّبط" },
        { "Overwrite", "اسحق" },
        { "RMIoverHTTP", "HTTP مرّر الكائنات عبر نفق" },
        { "ConnectionError", "خطأ أثناء الربط" },
        { "ServerNotActive", "الموزع لا يعمل" },
    };
}