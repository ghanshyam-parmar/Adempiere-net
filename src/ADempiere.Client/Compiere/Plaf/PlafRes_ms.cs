namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Malay). Port of <c>org.compiere.plaf.PlafRes_ms</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_ms
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Jenis Warna Latar Belakang"],
        ["BackColType_Flat", "Leper"],
        ["BackColType_Gradient", "Gradient"],
        ["BackColType_Lines", "Garisan"],
        ["BackColType_Texture", "Texture"],
        //
        ["LookAndFeelEditor", "Bentuk Paparan Editor"],
        ["LookAndFeel", "Bentuk Paparan"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Edit Tema Adempiere"],
        ["SetDefault", "Default LatarBelakang"],
        ["SetDefaultColor", "Warna LatarBelankang"],
        ["ColorBlind", "Kecacatan Warna"],
        ["Example", "Contoh"],
        ["Reset", "Reset"],
        ["OK", "OK"],
        ["Cancel", "Batal"],
        //
        ["AdempiereThemeEditor", "Tema Adempiere Editor"],
        ["MetalColors", "Warna Metal"],
        ["AdempiereColors", "Warna Adempiere"],
        ["AdempiereFonts", "Adempiere Fonts"],
        ["Primary1Info", "Bayang, Pemisah"],
        ["Primary1", "Primary 1"],
        ["Primary2Info", "Garisan Fokus, Menu Terpilih"],
        ["Primary2", "Primary 2"],
        ["Primary3Info", "Table Selected Row, Selected Text, ToolTip Background"],
        ["Primary3", "Primary 3"],
        ["Secondary1Info", "Garis Sempadan"],
        ["Secondary1", "Menengah 1"],
        ["Secondary2Info", "Tab Tak Aktif, Medan Tertekan, Sempadan Tak Aktif + Teks"],
        ["Secondary2", "Menengah 2"],
        ["Secondary3Info", "LatarBelakang"],
        ["Secondary3", "Menengah 3"],
        //
        ["ControlFontInfo", "Fon Kawalan"],
        ["ControlFont", "Fon Label"],
        ["SystemFontInfo", "Tool Tip, Tree nodes"],
        ["SystemFont", "Fon Sistem"],
        ["UserFontInfo", "User Entered Data"],
        ["UserFont", "Fon Medan"],
        ["SmallFont", "Fon Kecil"],
        ["WindowTitleFont", "Fon Tajuk"],
        ["MenuFont", "Fon Menu"],
        //
        ["MandatoryInfo", "Medan LatarBelakang Wajib"],
        ["Mandatory", "Wajib"],
        ["ErrorInfo", "Error Field LatarBelakang"],
        ["Error", "Error"],
        ["InfoInfo", "Info Field Background"],
        ["Info", "Info"],
        ["WhiteInfo", "Garisan"],
        ["White", "Putih"],
        ["BlackInfo", "Garisan, Teks"],
        ["Black", "Hitam"],
        ["InactiveInfo", "Inactive Field Background"],
        ["Inactive", "Tak Aktif"],
        ["TextOKInfo", "OK Text Foreground"],
        ["TextOK", "Teks - OK"],
        ["TextIssueInfo", "Error Text Foreground"],
        ["TextIssue", "Teks - Error"],
        //
        ["FontChooser", "Pemilih Fon"],
        ["Fonts", "Fon"],
        ["Plain", "Biasa"],
        ["Italic", "Italic"],
        ["Bold", "Bold"],
        ["BoldItalic", "Bold & Italic"],
        ["Name", "Nama"],
        ["Size", "Saiz"],
        ["Style", "Stail"],
        ["TestString", "Ini cuma ujian! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Fon"],
        //
        ["AdempiereColorEditor", "Adempiere Color Editor"],
        ["AdempiereType", "Jenis Warna"],
        ["GradientUpperColor", "Gradient Upper Color"],
        ["GradientLowerColor", "Gradient Lower Color"],
        ["GradientStart", "Gradient Start"],
        ["GradientDistance", "Gradient Distance"],
        ["TextureURL", "Texture URL"],
        ["TextureAlpha", "Texture Alpha"],
        ["TextureTaintColor", "Texture Taint Color"],
        ["LineColor", "Warna Garisan"],
        ["LineBackColor", "Warna LatarBelakang"],
        ["LineWidth", "Lebar Garisan"],
        ["LineDistance", "Jarak Garisan"],
        ["FlatColor", "Warna Leper"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
