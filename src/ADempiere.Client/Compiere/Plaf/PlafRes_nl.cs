namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Dutch). Port of <c>org.compiere.plaf.PlafRes_nl</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_nl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Achtergrond Kleur Type"],
        ["BackColType_Flat", "Egaal"],
        ["BackColType_Gradient", "Verloop"],
        ["BackColType_Lines", "Lijnen"],
        ["BackColType_Texture", "Reli�f"],
        //
        ["LookAndFeelEditor", "Look & Feel Editor"],
        ["LookAndFeel", "Look & Feel"],
        ["Theme", "Thema"],
        ["EditAdempiereTheme", "Adempiere Theme Bewerken"],
        ["SetDefault", "Standaard Achtergrond"],
        ["SetDefaultColor", "Achtergrond Kleur"],
        ["ColorBlind", "Kleur Verloop"],
        ["Example", "Voorbeeld"],
        ["Reset", "Ongedaan maken"],
        ["OK", "OK"],
        ["Cancel", "Annuleren"],
        //
        ["AdempiereThemeEditor", "Adempiere Thema Editor"],
        ["MetalColors", "Metaal Kleuren"],
        ["AdempiereColors", "Adempiere Kleuren"],
        ["AdempiereFonts", "Adempiere Lettertypen"],
        ["Primary1Info", "Shaduw, Schijdingsteken"],
        ["Primary1", "Primair 1"],
        ["Primary2Info", "Schijdingslijn, Geselecteerd Menu"],
        ["Primary2", "Primair 2"],
        ["Primary3Info", "Tabel Geselecteerde Rij, Geselecteerde Tekst, ToolTip Achtergrond"],
        ["Primary3", "Primair 3"],
        ["Secondary1Info", "Begrenzing Lijnen"],
        ["Secondary1", "Secundair 2"],
        ["Secondary2Info", "Inactieve Tabs, Geselecteerde Velden, Inactieve Begrenzing + Tekst"],
        ["Secondary2", "Secundait 2"],
        ["Secondary3Info", "Achtergrond"],
        ["Secondary3", "Secondair 3"],
        //
        ["ControlFontInfo", "Beheer Lettertype"],
        ["ControlFont", "Label Lettertype"],
        ["SystemFontInfo", "Tool Tip, Boom Iconen"],
        ["SystemFont", "Systeem Letterype"],
        ["UserFontInfo", "Door Gebruiker ingevoerde gegevens"],
        ["UserFont", "Veld Lettertype"],
        ["SmallFont", "Klein Lettertype"],
        ["WindowTitleFont", "Titel Lettertype"],
        ["MenuFont", "Menu Lettertype"],
        //
        ["MandatoryInfo", "Verplicht Veld Achtergrond"],
        ["Mandatory", "Verplicht"],
        ["ErrorInfo", "Foutief Veld Achtergrond"],
        ["Error", "Foutief"],
        ["InfoInfo", "Informatie Veld Achtergrond"],
        ["Info", "Informatie"],
        ["WhiteInfo", "Lijnen"],
        ["White", "Wit"],
        ["BlackInfo", "Lijnen, Tekst"],
        ["Black", "Zwart"],
        ["InactiveInfo", "Inactief Veld Achtergrond"],
        ["Inactive", "Inactief"],
        ["TextOKInfo", "OK Tekst Voorgrond"],
        ["TextOK", "Tekst - OK"],
        ["TextIssueInfo", "Foutief Tekst Voorgrond"],
        ["TextIssue", "Tekst - Foutief"],
        //
        ["FontChooser", "Lettertype Selecteren"],
        ["Fonts", "Lettertypen"],
        ["Plain", "Normaal"],
        ["Italic", "Schuin"],
        ["Bold", "Vet"],
        ["BoldItalic", "Vet & Schuin"],
        ["Name", "Naam"],
        ["Size", "Formaat"],
        ["Style", "Stijl"],
        ["TestString", "Dit is een test! De thema brwoser is bezig. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Lettertype"],
        //
        ["AdempiereColorEditor", "Adempiere Kleur Editor"],
        ["AdempiereType", "Kleur Type"],
        ["GradientUpperColor", "Verloop Bovenste Kleur"],
        ["GradientLowerColor", "Verloop Onderste Kleur"],
        ["GradientStart", "Verloop Start"],
        ["GradientDistance", "Verloop Afstand"],
        ["TextureURL", "Textuur URL"],
        ["TextureAlpha", "Textuur Alpha"],
        ["TextureTaintColor", "Textuur Taint Kleur"],
        ["LineColor", "Lijn Kleur"],
        ["LineBackColor", "Achtergrond Kleur"],
        ["LineWidth", "Lijn Breedte"],
        ["LineDistance", "Lijn Reikwijdte"],
        ["FlatColor", "Egale Kleur"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
