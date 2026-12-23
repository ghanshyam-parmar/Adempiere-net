namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Japanese). Port of <c>org.compiere.plaf.PlafRes_ja</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_ja
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "背景のスタイル"],
        ["BackColType_Flat", "単色"],
        ["BackColType_Gradient", "グラデーション"],
        ["BackColType_Lines", "ライン"],
        ["BackColType_Texture", "テキスチャー"],
        //
        ["LookAndFeelEditor", "外観修正"],
        ["LookAndFeel", "外観"],
        ["Theme", "テーマ"],
        ["EditAdempiereTheme", "アデンピエーレのテーマ修正"],
        ["SetDefault", "デフォルトを設定"],
        ["SetDefaultColor", "デフォルト色を設定"],
        ["ColorBlind", "背景色"],
        ["Example", "例"],
        ["Reset", "リセット"],
        ["OK", "OK"],
        ["Cancel", "キャンセル"],
        //
        ["AdempiereThemeEditor", "アデンピエーレテーマ修正"],
        ["MetalColors", "メタル調"],
        ["AdempiereColors", "アデンピエーレの色"],
        ["AdempiereFonts", "アデンピエーレのフォント"],
        ["Primary1Info", "影、セパレータ"],
        ["Primary1", "一番目の1"],
        ["Primary2Info", "フォーカスが有るライン、選択したメニュー"],
        ["Primary2", "一番目の2"],
        ["Primary3Info", "選択したテーブルの行、選択したテキスト、ツール・チップの背景"],
        ["Primary3", "一番目の3"],
        ["Secondary1Info", "境界線"],
        ["Secondary1", "二番目の1"],
        ["Secondary2Info", "不活性タブ、押下したフィールド、不活性境界とテキスト"],
        ["Secondary2", "二番目の2"],
        ["Secondary3Info", "背景"],
        ["Secondary3", "二番目の3"],
        //
        ["ControlFontInfo", "コントロールのフォント"],
        ["ControlFont", "ラベルのフォント"],
        ["SystemFontInfo", "ツール・チップ、ツリー"],
        ["SystemFont", "システムフォント"],
        ["UserFontInfo", "ユーザが入力したデータ"],
        ["UserFont", "フィールドフォント"],
        ["SmallFont", "小フォント"],
        ["WindowTitleFont", "タイトルフォント"],
        ["MenuFont", "メニューフォント"],
        //
        ["MandatoryInfo", "必須フィールドの背景"],
        ["Mandatory", "必須"],
        ["ErrorInfo", "エラー・フィールドの背景"],
        ["Error", "エラー"],
        ["InfoInfo", "情報・フィールドの背景"],
        ["Info", "情報"],
        ["WhiteInfo", "ライン"],
        ["White", "白"],
        ["BlackInfo", "ラインとテキスト"],
        ["Black", "黒"],
        ["InactiveInfo", "不活性フィールドの背景"],
        ["Inactive", "不活性"],
        ["TextOKInfo", "OK・テキストの前景"],
        ["TextOK", "テキスト - OK"],
        ["TextIssueInfo", "エラー・テキストの前景"],
        ["TextIssue", "テキスト - エラー"],
        //
        ["FontChooser", "フォントの選択"],
        ["Fonts", "フォント"],
        ["Plain", "普通"],
        ["Italic", "斜体"],
        ["Bold", "太字"],
        ["BoldItalic", "太字と斜体"],
        ["Name", "ファミリ"],
        ["Size", "サイズ"],
        ["Style", "スタイル"],
        ["TestString", "This is just a Test! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "フォント"],
        //
        ["AdempiereColorEditor", "アデンピエーレ色修正"],
        ["AdempiereType", "色型"],
        ["GradientUpperColor", "グラデーションの上の色"],
        ["GradientLowerColor", "グラデーションの下の色"],
        ["GradientStart", "グラデーションの"],
        ["GradientDistance", "グラデーションの距離"],
        ["TextureURL", "テキスチャーのURL"],
        ["TextureAlpha", "テキスチャーのα値"],
        ["TextureTaintColor", "テキスチャーの汚れ色"],
        ["LineColor", "ラインの色"],
        ["LineBackColor", "ラインの背景色"],
        ["LineWidth", "ラインの幅"],
        ["LineDistance", "ラインの距離"],
        ["FlatColor", "単色"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
