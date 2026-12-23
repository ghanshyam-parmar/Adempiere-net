namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Indonesian). Port of <c>org.compiere.plaf.PlafRes_in</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_in
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Tipe Warna Latar Belakang"],
        ["BackColType_Flat", "Rata"],
        ["BackColType_Gradient", "Gradien"],
        ["BackColType_Lines", "Garis"],
        ["BackColType_Texture", "Textur"],
        //
        ["LookAndFeelEditor", "Editor Look & Feel"],
        ["LookAndFeel", "Look & Feel"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Ubah Tema Adempiere"],
        ["SetDefault", "Latar Belakang Asal"],
        ["SetDefaultColor", "Warna Latar Belakang"],
        ["ColorBlind", "Defisiensi Warna"],
        ["Example", "Contoh"],
        ["Reset", "Reset"],
        ["OK", "OK"],
        ["Cancel", "Batal"],
        //
        ["AdempiereThemeEditor", "Adempiere Tema Editor"],
        ["MetalColors", "Warna Metal"],
        ["AdempiereColors", "Warna Adempiere"],
        ["AdempiereFonts", "Adempiere Fonts"],
        ["Primary1Info", "Bayangan, Pemisah"],
        ["Primary1", "Utama 1"],
        ["Primary2Info", "Baris Fokus, Menu yang Dipilih"],
        ["Primary2", "Utama 2"],
        ["Primary3Info", "Table Selected Row, Selected Text, ToolTip Background"],
        ["Primary3", "Utama 3"],
        ["Secondary1Info", "Border Lines"],
        ["Secondary1", "Sekunder 1"],
        ["Secondary2Info", "Inactive Tabs, Pressed Fields, Inactive Border + Text"],
        ["Secondary2", "Sekunder 2"],
        ["Secondary3Info", "Background"],
        ["Secondary3", "Sekunder 3"],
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
        ["MandatoryInfo", "Mandatory Field Background"],
        ["Mandatory", "Mandatory"],
        ["ErrorInfo", "Error Field Background"],
        ["Error", "Error"],
        ["InfoInfo", "Info Field Background"],
        ["Info", "Info"],
        ["WhiteInfo", "Lines"],
        ["White", "Putih"],
        ["BlackInfo", "Lines, Text"],
        ["Black", "Hitam"],
        ["InactiveInfo", "Inactive Field Background"],
        ["Inactive", "Inactive"],
        ["TextOKInfo", "OK Text Foreground"],
        ["TextOK", "Text - OK"],
        ["TextIssueInfo", "Error Text Foreground"],
        ["TextIssue", "Text - Error"],
        //
        ["FontChooser", "Font Chooser"],
        ["Fonts", "Fonts"],
        ["Plain", "Plain"],
        ["Italic", "Italic"],
        ["Bold", "Bold"],
        ["BoldItalic", "Bold & Italic"],
        ["Name", "Nama"],
        ["Size", "Ukuran"],
        ["Style", "Gaya"],
        ["TestString", "This is just a Test! The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Font"],
        //
        ["AdempiereColorEditor", "Editor Warna Adempiere"],
        ["AdempiereType", "Tipe Warna"],
        ["GradientUpperColor", "Warna Atas Gradien"],
        ["GradientLowerColor", "Warna Bawah Gradien"],
        ["GradientStart", "Mulai Gradien"],
        ["GradientDistance", "Jarak Gradien"],
        ["TextureURL", "Textur URL"],
        ["TextureAlpha", "Textur Alpha"],
        ["TextureTaintColor", "Textur Warna Taint"],
        ["LineColor", "Warna Baris"],
        ["LineBackColor", "Warna Latar Belakang"],
        ["LineWidth", "Lebar Baris"],
        ["LineDistance", "Jarak Baris"],
        ["FlatColor", "Warna Flat"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
