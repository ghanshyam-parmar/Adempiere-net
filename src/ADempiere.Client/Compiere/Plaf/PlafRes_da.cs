namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Danish). Port of <c>org.compiere.plaf.PlafRes_da</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_da
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Baggrund: Farvetype"],
        ["BackColType_Flat", "Fast"],
        ["BackColType_Gradient", "Farveforløb"],
        ["BackColType_Lines", "Linjer"],
        ["BackColType_Texture", "Struktur"],
        //
        ["LookAndFeelEditor", "Redigér & udseende"],
        ["LookAndFeel", "Udseende"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Redigér Adempiere tema"],
        ["SetDefault", "Baggrund: Standard"],
        ["SetDefaultColor", "Baggrundsfarve"],
        ["ColorBlind", "Farvereduktion"],
        ["Example", "Eksempel"],
        ["Reset", "Gendan"],
        ["OK", "OK"],
        ["Cancel", "Annullér"],
        //
        ["AdempiereThemeEditor", "Adempiere-tema: Redigér"],
        ["MetalColors", "Metal-farver"],
        ["AdempiereColors", "Adempiere-farver"],
        ["AdempiereFonts", "Adempiere-skrifttyper"],
        ["Primary1Info", "Skygge, Separator"],
        ["Primary1", "Primær 1"],
        ["Primary2Info", "Markeret element, Markeret menu"],
        ["Primary2", "Primær 2"],
        ["Primary3Info", "Markeret række i tabel, Markeret tekst, Værktøjstip - baggr."],
        ["Primary3", "Prim�r 3"],
        ["Secondary1Info", "Rammelinjer"],
        ["Secondary1", "Sekundær 1"],
        ["Secondary2Info", "Ikke-aktive faner, Markerede felter, Ikke-aktiv ramme + tekst"],
        ["Secondary2", "Sekundær 2"],
        ["Secondary3Info", "Baggrund"],
        ["Secondary3", "Sekundær 3"],
        //
        ["ControlFontInfo", "Skrifttype: Knapper"],
        ["ControlFont", "Skrifttype: Etiket"],
        ["SystemFontInfo", "Værktøjstip, Strukturknuder"],
        ["SystemFont", "Skrifttype: System"],
        ["UserFontInfo", "Anvend"],
        ["UserFont", "Skrifttype: Felt"],
        ["SmallFont", "Lille"],
        ["WindowTitleFont", "Skrifttype: Titellinje"],
        ["MenuFont", "Skrifttype: Menu"],
        //
        ["MandatoryInfo", "Tvungen feltbaggrund"],
        ["Mandatory", "Tvungen"],
        ["ErrorInfo", "Fejl: Feltbaggrund"],
        ["Error", "Fejl"],
        ["InfoInfo", "Info: Feltbaggrund"],
        ["Info", "Info"],
        ["WhiteInfo", "Linjer"],
        ["White", "Hvid"],
        ["BlackInfo", "Linjer, Tekst"],
        ["Black", "Sort"],
        ["InactiveInfo", "Inaktiv feltbaggrund"],
        ["Inactive", "Inaktiv"],
        ["TextOKInfo", "OK: Tekstforgrund"],
        ["TextOK", "Tekst: OK"],
        ["TextIssueInfo", "Fejl: Tekstforgrund"],
        ["TextIssue", "Tekst: Fejl"],
        //
        ["FontChooser", "Skriftype"],
        ["Fonts", "Skrifttyper"],
        ["Plain", "Normal"],
        ["Italic", "Kursiv"],
        ["Bold", "Fed"],
        ["BoldItalic", "Fed & kursiv"],
        ["Name", "Navn"],
        ["Size", "Størrelse"],
        ["Style", "Type"],
        ["TestString", "Dette er en prøve! 12.3456,78 BogstavLEn = l1 BogstavONul = O0"],
        ["FontString", "Skrifttype"],
        //
        ["AdempiereColorEditor", "Adempiere-farveeditor"],
        ["AdempiereType", "Farvetype"],
        ["GradientUpperColor", "Farveforløb: Farve 1"],
        ["GradientLowerColor", "Farveforløb: Farve 2"],
        ["GradientStart", "Farveforløb: Start"],
        ["GradientDistance", "Farveforløb: Afstand"],
        ["TextureURL", "Struktur: URL"],
        ["TextureAlpha", "Struktur: Alpha"],
        ["TextureTaintColor", "Struktur: Pletvis"],
        ["LineColor", "Linjefarve"],
        ["LineBackColor", "Baggrundsfarve"],
        ["LineWidth", "Linjebredde"],
        ["LineDistance", "Linjeafstand"],
        ["FlatColor", "Fast farve"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
