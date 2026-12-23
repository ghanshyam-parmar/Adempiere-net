namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Vietnamese). Port of <c>org.compiere.plaf.PlafRes_vi</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_vi
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Loại m�u nền"],
        ["BackColType_Flat", "Phẳng"],
        ["BackColType_Gradient", "Dốc"],
        ["BackColType_Lines", "Đường thẳng"],
        ["BackColType_Texture", "Đan ch�o"],
        //
        ["LookAndFeelEditor", "C�ng cụ thay đổi Vẻ ngo�i v� Cảm nhận"],
        ["LookAndFeel", "Vẻ ngo�i v� Cảm nhận"],
        ["Theme", "Chủ đề"],
        ["EditAdempiereTheme", "Hiệu chỉnh chủ đề Cămpia-ơ"],
        ["SetDefault", "Nền mặc nhi�n"],
        ["SetDefaultColor", "M�u nền"],
        ["ColorBlind", "M� m�u"],
        ["Example", "V� dụ"],
        ["Reset", "Cấu h�nh lại"],
        ["OK", "Đồng �"],
        ["Cancel", "Hủy"],
        //
        ["AdempiereThemeEditor", "C�ng cụ thay đổi chủ đề Cămpia-ơ"],
        ["MetalColors", "Bộ m�u �nh kim"],
        ["AdempiereColors", "Bộ m�u Cămpia-ơ"],
        ["AdempiereFonts", "Bộ Font Cămpia-ơ"],
        ["Primary1Info", "B�ng, T�ch biệt"],
        ["Primary1", "Chủ đạo 1"],
        ["Primary2Info", "Đường ti�u điểm, Thực đơn được chọn"],
        ["Primary2", "Chủ đạo 2"],
        ["Primary3Info", "Table Selected Row, Selected Text, ToolTip Background"],
        ["Primary3", "Primary 3"],
        ["Secondary1Info", "Đường bi�n"],
        ["Secondary1", "Phụ 1"],
        ["Secondary2Info", "Inactive Tabs, Pressed Fields, Inactive Border + Text"],
        ["Secondary2", "Phụ 2"],
        ["Secondary3Info", "Nền"],
        ["Secondary3", "Phụ 3"],
        //
        ["ControlFontInfo", "Control Font"],
        ["ControlFont", "Label Font"],
        ["SystemFontInfo", "Tool Tip, Tree nodes"],
        ["SystemFont", "System Font"],
        ["UserFontInfo", "User Entered Data"],
        ["UserFont", "Field Font"],
        ["SmallFont", "Small Font"],
        ["WindowTitleFont", "Title Font"],
        ["MenuFont", "Menu Font"],
        //
        ["MandatoryInfo", "Nền của trường bắt buộc"],
        ["Mandatory", "Bắt buộc"],
        ["ErrorInfo", "Nền của trường bị lỗi"],
        ["Error", "Lỗi"],
        ["InfoInfo", "Nền của trường th�ng tin"],
        ["Info", "Th�ng tin"],
        ["WhiteInfo", "Đường thẳng"],
        ["White", "Trắng"],
        ["BlackInfo", "Đường thẳng, Đoạn văn"],
        ["Black", "Black"],
        ["InactiveInfo", "Inactive Field Background"],
        ["Inactive", "Inactive"],
        ["TextOKInfo", "OK Text Foreground"],
        ["TextOK", "Text - OK"],
        ["TextIssueInfo", "Error Text Foreground"],
        ["TextIssue", "Text - Error"],
        //
        ["FontChooser", "Chọn Font"],
        ["Fonts", "Fonts"],
        ["Plain", "Plain"],
        ["Italic", "Italic"],
        ["Bold", "Bold"],
        ["BoldItalic", "Bold & Italic"],
        ["Name", "T�n"],
        ["Size", "K�ch thước"],
        ["Style", "Kiểu"],
        ["TestString", "Đ�y chỉ l� phần thử nghiệm"],
        ["FontString", "Font"],
        //
        ["AdempiereColorEditor", "C�ng cụ thay đổi m�u Cămpia-ơ"],
        ["AdempiereType", "Loại m�u"],
        ["GradientUpperColor", "Gradient Upper Color"],
        ["GradientLowerColor", "Gradient Lower Color"],
        ["GradientStart", "Gradient Start"],
        ["GradientDistance", "Gradient Distance"],
        ["TextureURL", "Texture URL"],
        ["TextureAlpha", "Texture Alpha"],
        ["TextureTaintColor", "Texture Taint Color"],
        ["LineColor", "Line Color"],
        ["LineBackColor", "Background Color"],
        ["LineWidth", "Chiều rộng đường"],
        ["LineDistance", "Chiều xa đường"],
        ["FlatColor", "M�u phẳng"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
