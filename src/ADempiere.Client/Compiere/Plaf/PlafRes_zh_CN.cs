namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Chinese, China). Port of <c>org.compiere.plaf.PlafRes_zh_CN</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_zh_CN
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "背景颜色"],
        ["BackColType_Flat", "单色"],
        ["BackColType_Gradient", "渐变"],
        ["BackColType_Lines", "条纹"],
        ["BackColType_Texture", "图文"],
        //
        ["LookAndFeelEditor", "外观编辑器"],
        ["LookAndFeel", "外观"],
        ["Theme", "布景"],
        ["EditAdempiereTheme", "编辑 Adempiere 布景"],
        ["SetDefault", "设成预定背景"],
        ["SetDefaultColor", "背景颜色"],
        ["ColorBlind", "色差"],
        ["Example", "范例"],
        ["Reset", "重设"],
        ["OK", "确认"],
        ["Cancel", "撤消"],
        //
        ["AdempiereThemeEditor", "Adempiere 布景编辑器"],
        ["MetalColors", "金属色系"],
        ["AdempiereColors", "Adempiere 颜色"],
        ["AdempiereFonts", "Adempiere 字体"],
        ["Primary1Info", "阴影, 分隔"],
        ["Primary1", "主要色 1"],
        ["Primary2Info", "焦点线框, 菜单焦点"],
        ["Primary2", "主要色 2"],
        ["Primary3Info", "选择的行, 选择的文字, 工具提示背景"],
        ["Primary3", "主要色 3"],
        ["Secondary1Info", "边框"],
        ["Secondary1", "次要色 1"],
        ["Secondary2Info", "非活动标签, 按下的按钮边缘, 非活动区边框 + 文字"],
        ["Secondary2", "次要色 2"],
        ["Secondary3Info", "背景"],
        ["Secondary3", "次要色 3"],
        //
        ["ControlFontInfo", "控制信息字体"],
        ["ControlFont", "标签字体"],
        ["SystemFontInfo", "工具提示, 树状目录"],
        ["SystemFont", "系统字体"],
        ["UserFontInfo", "使用者输入数据"],
        ["UserFont", "字段字体"],
        ["SmallFont", "小字体"],
        ["WindowTitleFont", "标题字体"],
        ["MenuFont", "菜单字体"],
        //
        ["MandatoryInfo", "选项字段背景"],
        ["Mandatory", "选项"],
        ["ErrorInfo", "错误字段背景"],
        ["Error", "错误信息"],
        ["InfoInfo", "一般信息字段背景"],
        ["Info", "一般信息"],
        ["WhiteInfo", "线条"],
        ["White", "白"],
        ["BlackInfo", "线条, 文字"],
        ["Black", "黑"],
        ["InactiveInfo", "非活动字段背景"],
        ["Inactive", "非活动"],
        ["TextOKInfo", "确认 - 前景色"],
        ["TextOK", "文字 - 确认"],
        ["TextIssueInfo", "错误文字前景色"],
        ["TextIssue", "文字 - 错误"],
        //
        ["FontChooser", "字体选择"],
        ["Fonts", "字体"],
        ["Plain", "普通"],
        ["Italic", "斜体"],
        ["Bold", "粗体"],
        ["BoldItalic", "粗斜体"],
        ["Name", "名称"],
        ["Size", "大小"],
        ["Style", "类型"],
        ["TestString", "这是测试! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "字体"],
        //
        ["AdempiereColorEditor", "Adempiere 颜色编辑器"],
        ["AdempiereType", "颜色种类"],
        ["GradientUpperColor", "渐增色 1"],
        ["GradientLowerColor", "渐减色 2"],
        ["GradientStart", "渐增方向"],
        ["GradientDistance", "间距"],
        ["TextureURL", "图案 URL"],
        ["TextureAlpha", "图案透明度"],
        ["TextureTaintColor", "图案着色"],
        ["LineColor", "线条颜色"],
        ["LineBackColor", "背景颜色"],
        ["LineWidth", "线条宽度"],
        ["LineDistance", "线条间距"],
        ["FlatColor", "单色"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
