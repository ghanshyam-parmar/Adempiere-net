namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Arabic). Port of <c>org.compiere.plaf.PlafRes_ar</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_ar
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "نوع لون الخلفيَّة"],
        ["BackColType_Flat", "مسطَّح"],
        ["BackColType_Gradient", "تدرُّج"],
        ["BackColType_Lines", "أسطر"],
        ["BackColType_Texture", "نسيج"],
        //
        ["LookAndFeelEditor", "معِد أنظر و أحس"],
        ["LookAndFeel", "أنظر و أحس"],
        ["Theme", "سمة"],
        ["EditAdempiereTheme", "أعد سمة كمبير"],
        ["SetDefault", "الخلفيَّة الاِفتراضيَّة"],
        ["SetDefaultColor", "لون الخلفيَّة"],
        ["ColorBlind", "عمى الألوان"],
        ["Example", "مثال"],
        ["Reset", "إعادة ضبط"],
        ["OK", "نعم"],
        ["Cancel", "إلغاء"],
        //
        ["AdempiereThemeEditor", "معد سمة كمبير"],
        ["MetalColors", "ألوان معدنيَّة"],
        ["AdempiereColors", "ألوان كمبير"],
        ["AdempiereFonts", "خطوط كمبير"],
        ["Primary1Info", "ظل، فاصل"],
        ["Primary1", "أوَّلي 1"],
        ["Primary2Info", "سطر مركَّز عليه، قائمة مختارة"],
        ["Primary2", "أوَّلي 2"],
        ["Primary3Info", "سطر مختار من جدول، نص مختار، خلفيَّة نص عرضي"],
        ["Primary3", "أوَّلي 3"],
        ["Secondary1Info", "أسطر حد"],
        ["Secondary1", "ثانوي 1"],
        ["Secondary2Info", "جدولات خاملة، خانات مضغوطة، حد خامل +نص"],
        ["Secondary2", "ثانوي 2"],
        ["Secondary3Info", "خلفيَّة"],
        ["Secondary3", "ثانوي 3"],
        //
        ["ControlFontInfo", "خط مراقبة"],
        ["ControlFont", "خط جذاذة"],
        ["SystemFontInfo", "نص عرضي، عقد شجرة"],
        ["SystemFont", "خط النظام"],
        ["UserFontInfo", "بيانات مدخلة من المستعمل"],
        ["UserFont", "خط حقل"],
        ["SmallFont", "خط صغير"],
        ["WindowTitleFont", "خط عنوان"],
        ["MenuFont", "خط قائمة"],
        //
        ["MandatoryInfo", "خلفيَّة حقل إجباري"],
        ["Mandatory", "إجباري"],
        ["ErrorInfo", "خلفيَّة حقل خاطئ"],
        ["Error", "خطأ"],
        ["InfoInfo", "خلفيَّة حقل بيانات"],
        ["Info", "بيانات"],
        ["WhiteInfo", "أسطر"],
        ["White", "أبيض"],
        ["BlackInfo", "أسطر، نص"],
        ["Black", "أسود"],
        ["InactiveInfo", "خلفيَّة حقل خامل"],
        ["Inactive", "خامل"],
        ["TextOKInfo", "أماميَّة نص صحيح"],
        ["TextOK", "نص - صحيح"],
        ["TextIssueInfo", "أماميَّة نص خاطئ"],
        ["TextIssue", "نص - خطأ"],
        //
        ["FontChooser", "مختار الخط"],
        ["Fonts", "خطوط"],
        ["Plain", "ملآن"],
        ["Italic", "مائل"],
        ["Bold", "سميك"],
        ["BoldItalic", "سميك و مائل"],
        ["Name", "اِسم"],
        ["Size", "حجم"],
        ["Style", "مظهر"],
        ["TestString", "هذا اِختبار فقط، الثعلب البني السريع أكل شيئا ما. 12,3456789"],
        ["FontString", "خط"],
        //
        ["AdempiereColorEditor", "معد ألوان كمبير"],
        ["AdempiereType", "نوع اللَّون"],
        ["GradientUpperColor", "لون التدرُّج العلوي"],
        ["GradientLowerColor", "لون التدرُّج السُّفلي"],
        ["GradientStart", "بداية التدرُّج"],
        ["GradientDistance", "تباعد التدرُّج"],
        ["TextureURL", "عنوان النسيج"],
        ["TextureAlpha", "شفافيَّة النسيج"],
        ["TextureTaintColor", "لون صبغة النسيج"],
        ["LineColor", "لون السَّطر"],
        ["LineBackColor", "لون الخلفيَّة"],
        ["LineWidth", "عرض السطر"],
        ["LineDistance", "تباعد السطر"],
        ["FlatColor", "لون مسطَّح"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
