namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (German). Port of <c>org.compiere.plaf.PlafRes_de</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_de
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Hintergrund Farbtyp"],
        ["BackColType_Flat", "Flach"],
        ["BackColType_Gradient", "Gradient"],
        ["BackColType_Lines", "Linie"],
        ["BackColType_Texture", "Textur"],
        //
        ["LookAndFeelEditor", "Benutzeroberflächen Editor"],
        ["LookAndFeel", "Oberfläche"],
        ["Theme", "Thema"],
        ["EditAdempiereTheme", "Adempiere Thema bearbeiten"],
        ["SetDefault", "Standard Hintergrund"],
        ["SetDefaultColor", "Hintergrund Farbe"],
        ["ColorBlind", "Farbblindheit"],
        ["Example", "Beispiel"],
        ["Reset", "Zurücksetzen"],
        ["OK", "Ja"],
        ["Cancel", "Abbruch"],
        //
        ["AdempiereThemeEditor", "Adempiere Thema Editor"],
        ["MetalColors", "Metal Farben"],
        ["AdempiereColors", "Adempiere Farben"],
        ["AdempiereFonts", "Adempiere Schriften"],
        ["Primary1Info", "Schatten, Separator"],
        ["Primary1", "Primär 1"],
        ["Primary2Info", "Fokuslinien, Aktives Men�"],
        ["Primary2", "Primär 2"],
        ["Primary3Info", "Tabelle Selected Row, Selected Text, Tool Tip Hintergrund"],
        ["Primary3", "Primär 3"],
        ["Secondary1Info", "Rahmen Lines"],
        ["Secondary1", "Sekundär 1"],
        ["Secondary2Info", "Inaktive Tabs, Pressed Felder, Inaktive Rahmen + Text"],
        ["Secondary2", "Sekundär 2"],
        ["Secondary3Info", "Hintergrund"],
        ["Secundary3", "Sekundär 3"],
        //
        ["ControlFontInfo", "Labels"],
        ["ControlFont", "Standard Schrift"],
        ["SystemFontInfo", "Tool Tip"],
        ["SystemFont", "System Schrift"],
        ["UserFontInfo", "Entered Data"],
        ["UserFont", "Nutzer Schrift"],
        ["SmallFont", "Kleine Schrift"],
        ["WindowTitleFont", "Titel Schrift"],
        ["MenuFont", "Menü Schrift"],
        //
        ["MandatoryInfo", "Erforderliches Feld Hintergrund"],
        ["Mandatory", "Erforderlich"],
        ["ErrorInfo", "Fehler Feld Hintergrund"],
        ["Error", "Fehler"],
        ["InfoInfo", "Info Feld Hintergrund"],
        ["Info", "Info"],
        ["WhiteInfo", "Linien"],
        ["White", "Weiß"],
        ["BlackInfo", "Linien, Text"],
        ["Black", "Schwarz"],
        ["InactiveInfo", "Inaktiv Feld Hintergrund"],
        ["Inactive", "Inaktiv"],
        ["TextOKInfo", "OK Text Fordergrund"],
        ["TextOK", "Text - OK"],
        ["TextIssueInfo", "Fehler Text Fordergrund"],
        ["TextIssue", "Text - Fehler"],
        //
        ["FontChooser", "Schrift Auswahl"],
        ["Fonts", "Schriften"],
        ["Plain", "Normal"],
        ["Italic", "Italic"],
        ["Bold", "Fett"],
        ["BoldItalic", "Fett & Italic"],
        ["Name", "Name"],
        ["Size", "Größe"],
        ["Style", "Stil"],
        ["TestString", "Dies ist nur ein Test! The quick brown Fox is doing something. 12,3456.78 BuchstabeLEins = l1 BuchstabeONull = O0"],
        ["FontString", "Schrift"],
        //
        ["AdempiereColorEditor", "Adempiere Farben Auswahl"],
        ["AdempiereType", "Farbtyp"],
        ["GradientUpperColor", "Gradient obere Farbe"],
        ["GradientLowerColor", "Gradient untere Farbe"],
        ["GradientStart", "Gradient Start"],
        ["GradientDistance", "Gradient Distanz"],
        ["TextureURL", "Textur URL"],
        ["TextureAlpha", "Textur Alpha"],
        ["TextureTaintColor", "Textur Tönung Farbe"],
        ["LineColor", "Linie Farbe"],
        ["LineBackColor", "Hintergrund Farbe"],
        ["LineWidth", "Linie Breite"],
        ["LineDistance", "Linie Distanz"],
        ["FlatColor", "Flache Farbe"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
