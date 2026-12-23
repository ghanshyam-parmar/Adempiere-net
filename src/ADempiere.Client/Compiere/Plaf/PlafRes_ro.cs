namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Romanian). Port of <c>org.compiere.plaf.PlafRes_ro</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_ro
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Tip al culorii de fundal"],
        ["BackColType_Flat", "Plin"],
        ["BackColType_Gradient", "Gradient"],
        ["BackColType_Lines", "Linii"],
        ["BackColType_Texture", "Haşură"],
        //
        ["LookAndFeelEditor", "Editor de aspect grafic"],
        ["LookAndFeel", "Aspect grafic"],
        ["Theme", "Temă"],
        ["EditAdempiereTheme", "Editare a temei Adempiere"],
        ["SetDefault", "Fundal implicit"],
        ["SetDefaultColor", "Culoare de fundal"],
        ["ColorBlind", "Deficienţă cromatică"],
        ["Example", "Exemplu"],
        ["Reset", "Reiniţializare"],
        ["OK", "OK"],
        ["Cancel", "Anulare"],
        //
        ["AdempiereThemeEditor", "Editor de temă grafică"],
        ["MetalColors", "Culori metalice"],
        ["AdempiereColors", "Culori Adempiere"],
        ["AdempiereFonts", "Font-uri Adempiere"],
        ["Primary1Info", "Umbră, separator"],
        ["Primary1", "Principal 1"],
        ["Primary2Info", "Linie curentă, meniu selectat"],
        ["Primary2", "Principal 2"],
        ["Primary3Info", "Rând de tabel selectat, text selectat, fundal pentru indicaţii"],
        ["Primary3", "Principal 3"],
        ["Secondary1Info", "Margini"],
        ["Secondary1", "Secundar 1"],
        ["Secondary2Info", "File inactive, butoane apăsate, margini şi text inactive"],
        ["Secondary2", "Secundar 2"],
        ["Secondary3Info", "Fundal"],
        ["Secondary3", "Secundar 3"],
        //
        ["ControlFontInfo", "Font pentru obiecte grafice"],
        ["ControlFont", "Font pentru etichete"],
        ["SystemFontInfo", "Indicaţii, noduri în arborescenţe"],
        ["SystemFont", "Font de sistem"],
        ["UserFontInfo", "Date introduse de utilizator"],
        ["UserFont", "Font pentru câmpuri"],
        ["SmallFont", "Font de dimensiune mică"],
        ["WindowTitleFont", "Font pentru titluri"],
        ["MenuFont", "Font de meniuri"],
        //
        ["MandatoryInfo", "Fundal pentru câmpuri obligatorii"],
        ["Mandatory", "Obligatoriu"],
        ["ErrorInfo", "Fundal pentru câmpuri cu valori eronate"],
        ["Error", "Erori"],
        ["InfoInfo", "Fundal pentru câmpuri de informare"],
        ["Info", "Informare"],
        ["WhiteInfo", "Rânduri goale"],
        ["White", "\"Alb\""],
        ["BlackInfo", "Linii, text"],
        ["Black", "\"Negru\""],
        ["InactiveInfo", "Fundal pentru câmpuri inactive"],
        ["Inactive", "Inactiv"],
        ["TextOKInfo", "Culoare pentru mesaje de confirmare"],
        ["TextOK", "Text de confirmare"],
        ["TextIssueInfo", "Culoare pentru mesaje de eroare"],
        ["TextIssue", "Text de eroare"],
        //
        ["FontChooser", "Selector de font-uri"],
        ["Fonts", "Font-uri"],
        ["Plain", "Normal"],
        ["Italic", "Cursiv"],
        ["Bold", "Aldin"],
        ["BoldItalic", "Aldin şi cursiv"],
        ["Name", "Nume"],
        ["Size", "Dimensiune"],
        ["Style", "Stil"],
        ["TestString", "Acesta este un test! Ziua bună se cunoaşte de dimineaţă. 123.456,78 Lunu = l1 Ozero = O0"],
        ["FontString", "Font"],
        //
        ["AdempiereColorEditor", "Editor de culoare "],
        ["AdempiereType", "Tip de culoare"],
        ["GradientUpperColor", "Culoare superioară pentru gradient"],
        ["GradientLowerColor", "Culoare inferioară pentru gradient"],
        ["GradientStart", "Început de gradient"],
        ["GradientDistance", "Distanţă de gradient"],
        ["TextureURL", "URL pentru haşură"],
        ["TextureAlpha", "Mască alpha pentru haşură"],
        ["TextureTaintColor", "Nuanţă a haşurii"],
        ["LineColor", "Culoare de desenare"],
        ["LineBackColor", "Culoare de fundal"],
        ["LineWidth", "Lăţimea liniei"],
        ["LineDistance", "Distanţa între linii"],
        ["FlatColor", "Culoare plină"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
