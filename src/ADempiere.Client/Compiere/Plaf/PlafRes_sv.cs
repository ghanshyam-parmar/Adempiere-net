namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Swedish). Port of <c>org.compiere.plaf.PlafRes_sv</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_sv
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Bakgrundsf�rgtyp"],
        ["BackColType_Flat", "Platt"],
        ["BackColType_Gradient", "Toning"],
        ["BackColType_Lines", "Linjer"],
        ["BackColType_Texture", "Struktur"],
        //
        ["LookAndFeelEditor", "Utseenderedigeringsprogram"],
        ["LookAndFeel", "Utseendet"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Redigera adempiere tema"],
        ["SetDefault", "Standardbakgrund"],
        ["SetDefaultColor", "Bakgrundsf�rg"],
        ["ColorBlind", "Bristf�lligf�rg"],
        ["Example", "Exempel"],
        ["Reset", "�terst�lla"],
        ["OK", "OK"],
        ["Cancel", "Avbryt"],
        //
        ["AdempiereThemeEditor", "Adempiere temaredigeringsprogram"],
        ["MetalColors", "Metal f�rg"],
        ["AdempiereColors", "Adempiere f�rger"],
        ["AdempiereFonts", "Adempiere teckensnitt"],
        ["Primary1Info", "Skugga, avskiljare"],
        ["Primary1", "Prim�r 1"],
        ["Primary2Info", "Fokus linje, vald meny"],
        ["Primary2", "Prim�r 2"],
        ["Primary3Info", "Tabel vald rad, vald text, knappbeskrivning bakgrund"],
        ["Primary3", "Prim�r 3"],
        ["Secondary1Info", "Ram linjer"],
        ["Secondary1", "Sekund�r 1"],
        ["Secondary2Info", "Inactiv tabbar, nedtrycktf�lt, inactive ram + text"],
        ["Secondary2", "Sekund�r 2"],
        ["Secondary3Info", "Bakgrund"],
        ["Secondary3", "Sekund�r 3"],
        //
        ["ControlFontInfo", "Kontrolteckensnitt"],
        ["ControlFont", "Textetiketter teckensnitt"],
        ["SystemFontInfo", "Knappbeskrivning, Tr�d gren"],
        ["SystemFont", "System teckensnitt"],
        ["UserFontInfo", "Anv�ndare angiven data"],
        ["UserFont", "F�lt teckensnitt"],
        ["SmallFont", "Liten teckensnitt"],
        ["WindowTitleFont", "Rubrik teckensnitt"],
        ["MenuFont", "Meny teckensnitt"],
        //
        ["MandatoryInfo", "Obligatoriskt f�lt bakgrund"],
        ["Mandatory", "Obligatorisk"],
        ["ErrorInfo", "Fel f�lt bakgrund"],
        ["Error", "Fel"],
        ["InfoInfo", "Information f�lt bakgrund"],
        ["Info", "Information"],
        ["WhiteInfo", "Linjer"],
        ["White", "Vit"],
        ["BlackInfo", "Linjer, text"],
        ["Black", "Svart"],
        ["InactiveInfo", "Inactiv f�lt bakgrund"],
        ["Inactive", "Inactiv"],
        ["TextOKInfo", "OK text f�rgrund"],
        ["TextOK", "Text - OK"],
        ["TextIssueInfo", "Fel text f�rgrund"],
        ["TextIssue", "Text - Fel"],
        //
        ["FontChooser", "Teckensnittv�ljare"],
        ["Fonts", "Teckensnitt"],
        ["Plain", "Oformaterad"],
        ["Italic", "Kursiv"],
        ["Bold", "Fet"],
        ["BoldItalic", "Fet & kursiv"],
        ["Name", "Namn"],
        ["Size", "Storlek"],
        ["Style", "Stil"],
        ["TestString", "Denna �r en test! ABCDEFG abcdefg ������. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Teckensnitt"],
        //
        ["AdempiereColorEditor", "Adempiere f�rgredigeringsprogram"],
        ["AdempiereType", "F�rgtyp"],
        ["GradientUpperColor", "Toning �verf�rg"],
        ["GradientLowerColor", "Toning underf�rg"],
        ["GradientStart", "Toning start"],
        ["GradientDistance", "Toning l�ngd"],
        ["TextureURL", "Struktur URL"],
        ["TextureAlpha", "Struktur Alpha"],
        ["TextureTaintColor", "Struktur fl�ckf�rg"],
        ["LineColor", "Linje f�rg"],
        ["LineBackColor", "Bakgrundsf�rg"],
        ["LineWidth", "Linje bred"],
        ["LineDistance", "Linje l�ngd"],
        ["FlatColor", "Mattf�rg"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
