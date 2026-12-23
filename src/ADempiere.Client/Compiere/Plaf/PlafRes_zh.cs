namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Chinese). Port of <c>org.compiere.plaf.PlafRes_zh</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_zh
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "背景顏色"],
        ["BackColType_Flat", "單色"],
        ["BackColType_Gradient", "漸層"],
        ["BackColType_Lines", "條紋"],
        ["BackColType_Texture", "圖案"],
        //
        ["LookAndFeelEditor", "外觀編輯器"],
        ["LookAndFeel", "外觀"],
        ["Theme", "佈景"],
        ["EditAdempiereTheme", "編輯 Adempiere 佈景"],
        ["SetDefault", "設成預設背景"],
        ["SetDefaultColor", "背景顏色"],
        ["ColorBlind", "色差"],
        ["Example", "範例"],
        ["Reset", "重置"],
        ["OK", "確定"],
        ["Cancel", "取消"],
        //
        ["AdempiereThemeEditor", "Adempiere 佈景編輯器"],
        ["MetalColors", "金屬色系"],
        ["AdempiereColors", "Adempiere 顏色"],
        ["AdempiereFonts", "Adempiere 字型"],
        ["Primary1Info", "陰影, 分隔"],
        ["Primary1", "主要色 1"],
        ["Primary2Info", "焦點線框, 選單焦點"],
        ["Primary2", "主要色 2"],
        ["Primary3Info", "選取的行, 選取的字, 工具提示背景"],
        ["Primary3", "主要色 3"],
        ["Secondary1Info", "邊框"],
        ["Secondary1", "次要色 1"],
        ["Secondary2Info", "非活動 Tabs, 按下的按鈕邊緣, 非活動區邊框 + 文字"],
        ["Secondary2", "次要色 2"],
        ["Secondary3Info", "背景"],
        ["Secondary3", "次要色 3"],
        //
        ["ControlFontInfo", "控制訊息字型"],
        ["ControlFont", "標籤字型"],
        ["SystemFontInfo", "工具提示, 樹狀目錄"],
        ["SystemFont", "系統字型"],
        ["UserFontInfo", "使用者輸入資料"],
        ["UserFont", "欄位字型"],
        ["SmallFont", "小字型"],
        ["WindowTitleFont", "標題字型"],
        ["MenuFont", "選單字型"],
        //
        ["MandatoryInfo", "選項欄位背景"],
        ["Mandatory", "選項"],
        ["ErrorInfo", "錯誤訊息背景"],
        ["Error", "錯誤訊息"],
        ["InfoInfo", "一般訊息欄位背景"],
        ["Info", "一般訊息"],
        ["WhiteInfo", "線條"],
        ["White", "白"],
        ["BlackInfo", "線條, 文字"],
        ["Black", "黑"],
        ["InactiveInfo", "非活動欄位背景"],
        ["Inactive", "非活動"],
        ["TextOKInfo", "確定項前景色"],
        ["TextOK", "文字 - 確定"],
        ["TextIssueInfo", "錯誤項前景色"],
        ["TextIssue", "文字 - 錯誤"],
        //
        ["FontChooser", "字型設定"],
        ["Fonts", "字體"],
        ["Plain", "一般"],
        ["Italic", "斜體"],
        ["Bold", "粗體"],
        ["BoldItalic", "粗斜體"],
        ["Name", "名稱"],
        ["Size", "大小"],
        ["Style", "風格"],
        ["TestString", "這是測試! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "字體"],
        //
        ["AdempiereColorEditor", "Adempiere 顏色編輯器"],
        ["AdempiereType", "顏色種類"],
        ["GradientUpperColor", "漸層色 1"],
        ["GradientLowerColor", "漸層色 2"],
        ["GradientStart", "漸層方向"],
        ["GradientDistance", "間距"],
        ["TextureURL", "圖案 URL"],
        ["TextureAlpha", "圖案透明度"],
        ["TextureTaintColor", "圖案著色"],
        ["LineColor", "線條顏色"],
        ["LineBackColor", "背景顏色"],
        ["LineWidth", "線條寬度"],
        ["LineDistance", "線條間距"],
        ["FlatColor", "單色"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
