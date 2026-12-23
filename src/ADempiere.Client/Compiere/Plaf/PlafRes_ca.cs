namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Catalan). Port of <c>org.compiere.plaf.PlafRes_ca</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_ca
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Tipus Color de Fons"],
        ["BackColType_Flat", "Pla"],
        ["BackColType_Gradient", "Pendent"],
        ["BackColType_Lines", "Línies"],
        ["BackColType_Texture", "Textura"],
        //
        ["LookAndFeelEditor", "Editor Look & Feel"],
        ["LookAndFeel", "Look & Feel"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Editar Tema Adempiere"],
        ["SetDefault", "Fons Per Defecte"],
        ["SetDefaultColor", "Color de Fons"],
        ["ColorBlind", "Deficiéncia de Color"],
        ["Example", "Exemple"],
        ["Reset", "Reiniciar"],
        ["OK", "Acceptar"],
        ["Cancel", "Cancel.lar"],
        //
        ["AdempiereThemeEditor", "Editor Tema Adempiere"],
        ["MetalColors", "Colors Metàl.lics"],
        ["AdempiereColors", "Colors Adempiere"],
        ["AdempiereFonts", "Fonts Adempiere"],
        ["Primary1Info", "Ombra, Separador"],
        ["Primary1", "Primari 1"],
        ["Primary2Info", "Línia Enfocada, Menú Seleccionat"],
        ["Primary2", "Primari 2"],
        ["Primary3Info", "Taula Fila Seleccionada, Texte Seleccionat, Indicador de Fons"],
        ["Primary3", "Primari 3"],
        ["Secondary1Info", "Línies Marc"],
        ["Secondary1", "Secondari 1"],
        ["Secondary2Info", "Pestanyes Inactives, Camps Premuts, Texte + Marc Inactius"],
        ["Secondary2", "Secondari 2"],
        ["Secondary3Info", "Fons"],
        ["Secondary3", "Secondari 3"],
        //
        ["ControlFontInfo", "Font de Control"],
        ["ControlFont", "Font d'Etiqueta"],
        ["SystemFontInfo", "Indicador, Arbres Node"],
        ["SystemFont", "Font de Sistema"],
        ["UserFontInfo", "Dades Entrades Per l'Usuari"],
        ["UserFont", "Font de Camp"],
        ["SmallFont", "Font Petita"],
        ["WindowTitleFont", "Font de Títol"],
        ["MenuFont", "Font del Menú"],
        //
        ["MandatoryInfo", "Camp de Fons Obligatori"],
        ["Mandatory", "Obligatori"],
        ["ErrorInfo", "Error al Camp de Fons"],
        ["Error", "Error"],
        ["InfoInfo", "Informació Camp de Fons"],
        ["Info", "Informació"],
        ["WhiteInfo", "Línies"],
        ["White", "Blanc"],
        ["BlackInfo", "Línies, Text"],
        ["Black", "Negre"],
        ["InactiveInfo", "Camp de Fons Inactiu"],
        ["Inactive", "Inactiu"],
        ["TextOKInfo", "Texte Superior OK"],
        ["TextOK", "Texte - OK"],
        ["TextIssueInfo", "Error al Texte Superior"],
        ["TextIssue", "Texte - Error"],
        //
        ["FontChooser", "Seleccionador de Font"],
        ["Fonts", "Fonts"],
        ["Plain", "Plana"],
        ["Italic", "Itàlica"],
        ["Bold", "Negreta"],
        ["BoldItalic", "Negreta & Itàlica"],
        ["Name", "Nom"],
        ["Size", "Tamany"],
        ["Style", "Estil"],
        ["TestString", "Això és només una Prova! La Guineu marró ràpida està fent quelcom. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Font"],
        //
        ["AdempiereColorEditor", "Editor Color Adempiere"],
        ["AdempiereType", "Tipus Color"],
        ["GradientUpperColor", "Color Superior Degradat"],
        ["GradientLowerColor", "Color Inferior Degradat"],
        ["GradientStart", "Inici Degradat"],
        ["GradientDistance", "Distància Degradat"],
        ["TextureURL", "Textura URL"],
        ["TextureAlpha", "Textura Alfa"],
        ["TextureTaintColor", "Textura Color Empanyat"],
        ["LineColor", "Color de Línia"],
        ["LineBackColor", "Color de Fons"],
        ["LineWidth", "Amplada Línia"],
        ["LineDistance", "Distància Línia"],
        ["FlatColor", "Color Plà"],
        ["UITheme", "Tema Interface d'Usuari"],
        ["Preview", "Pre-visualitzar"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
