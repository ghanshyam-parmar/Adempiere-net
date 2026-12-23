namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Persian). Port of <c>org.compiere.plaf.PlafRes_fa</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_fa
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "نوع رنگ زمينه"],
        ["BackColType_Flat", "مسطح"],
        ["BackColType_Gradient", "شيب دار"],
        ["BackColType_Lines", "خطوط"],
        ["BackColType_Texture", "شالوده"],
        //
        ["LookAndFeelEditor", "ويراستار مربوط به ظاهر و عمل"],
        ["LookAndFeel", "ظاهر و عمل"],
        ["Theme", "تم"],
        ["EditAdempiereTheme", "ويرايش تم کامپيره"],
        ["SetDefault", "زمينه پيش فرض"],
        ["SetDefaultColor", "رنگ زمينه"],
        ["ColorBlind", "نقص رنگ"],
        ["Example", "مثال"],
        ["Reset", "بازنشاندن"],
        ["OK", "تصويب"],
        ["Cancel", "لغو"],
        //
        ["AdempiereThemeEditor", "ويرايستار تم کامپيره"],
        ["MetalColors", "رنگهای متال"],
        ["AdempiereColors", "رنگهای کامپيره"],
        ["AdempiereFonts", "فونت کامپيره"],
        ["Primary1Info", "سايه، جداکننده"],
        ["Primary1", "اوليه 1"],
        ["Primary2Info", "خط مورد تاکيد، منوی انتخاب شده"],
        ["Primary2", "اوليه 2"],
        ["Primary3Info", "رديف جدول انتخاب شده، متن انتخاب شده، زمينه تولتيپ"],
        ["Primary3", "اوليه 3"],
        ["Secondary1Info", "خطوط مرزی"],
        ["Secondary1", "ثانويه 1"],
        ["Secondary2Info", "جداول عيرفعال، فيلدهای فشار داده شده، مرز غيرفعال و متن"],
        ["Secondary2", "ثانويه 2"],
        ["Secondary3Info", "زمينه"],
        ["Secondary3", "ثانويه 3"],
        //
        ["ControlFontInfo", "فونت کنترل"],
        ["ControlFont", "فونت برچسب"],
        ["SystemFontInfo", "تولتيپ، ندهای درخت"],
        ["SystemFont", "فونت سيستم"],
        ["UserFontInfo", "داده های وارد شده بوسيله استفاده کننده"],
        ["UserFont", "فونت فيلد"],
        ["SmallFont", "فونت کوچک"],
        ["WindowTitleFont", "فونت عنوان"],
        ["MenuFont", "فونت منو"],
        //
        ["MandatoryInfo", "زمينه فيلد الزامی"],
        ["Mandatory", "الزامی"],
        ["ErrorInfo", "زمينه فيلد خطا"],
        ["Error", "خطا"],
        ["InfoInfo", "زمينه فيلد اطلاعاتی"],
        ["Info", "اطلاعاتی"],
        ["WhiteInfo", "خطوط"],
        ["White", "سفيد"],
        ["BlackInfo", "خطوط، متن"],
        ["Black", "سياه"],
        ["InactiveInfo", "زمينه فيلد غيرفعال"],
        ["Inactive", "غيرفعال"],
        ["TextOKInfo", "رنگ متن تصويب"],
        ["TextOK", "متن - تصويب"],
        ["TextIssueInfo", "رنگ متن خطا"],
        ["TextIssue", "متن - خطا"],
        //
        ["FontChooser", "انتخاب کننده فونت"],
        ["Fonts", "فونتها"],
        ["Plain", "ساده"],
        ["Italic", "حروف کج"],
        ["Bold", "سياه"],
        ["BoldItalic", "سياه و کج"],
        ["Name", "نام"],
        ["Size", "اندازه"],
        ["Style", "سبک"],
        ["TestString", "اين يک تست است! روباه قهوه ای در حال انجام کاری است."],
        ["FontString", "فونت"],
        //
        ["AdempiereColorEditor", "ويراستار رنگ کامپيره"],
        ["AdempiereType", "نوع رنگ"],
        ["GradientUpperColor", "رنگ بالای شيب"],
        ["GradientLowerColor", "رنگ پايين شيب"],
        ["GradientStart", "شروع شيب"],
        ["GradientDistance", "مسافت شيب"],
        ["TextureURL", "يو آر آل بافت"],
        ["TextureAlpha", "بافت آلفا"],
        ["TextureTaintColor", "رنگ بافت لکه دار"],
        ["LineColor", "رنگ خط"],
        ["LineBackColor", "رنگ زمينه"],
        ["LineWidth", "پهنای خط"],
        ["LineDistance", "فاصله خط"],
        ["FlatColor", "رنگ مسطح"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
