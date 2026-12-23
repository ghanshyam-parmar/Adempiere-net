namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Italian). Port of <c>org.compiere.plaf.PlafRes_it</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_it
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Tipo Colore di Sfondo"],
        ["BackColType_Flat", "Piatto"],
        ["BackColType_Gradient", "Gradiente"],
        ["BackColType_Lines", "Linee"],
        ["BackColType_Texture", "Texture"],
        //
        ["LookAndFeelEditor", "Editor aspetto"],
        ["LookAndFeel", "Aspetto"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Modifica Tema di Adempiere"],
        ["SetDefault", "Sfondo di Default"],
        ["SetDefaultColor", "Colore di Sfondo"],
        ["ColorBlind", "Mancanza di Colore"],
        ["Example", "Esempio"],
        ["Reset", "Resetta"],
        ["OK", "OK"],
        ["Cancel", "Cancella"],
        //
        ["AdempiereThemeEditor", "Editor di Tema Adempiere"],
        ["MetalColors", "Colori Metallici"],
        ["AdempiereColors", "Colori di Adempiere"],
        ["AdempiereFonts", "Caratteri di Adempiere"],
        ["Primary1Info", "Ombra, Separatore"],
        ["Primary1", "Primario 1"],
        ["Primary2Info", "Linea di Selezione, Menu Selezionato"],
        ["Primary2", "Primario 2"],
        ["Primary3Info", "Riga di Tabella Selezionata, Testo Selezionato, Sfondo ToolTip "],
        ["Primary3", "Primario 3"],
        ["Secondary1Info", "Linee di Bordo"],
        ["Secondary1", "Secondario 1"],
        ["Secondary2Info", "Tab inattive, Campi selezionati, Bordo + Testo inattivo"],
        ["Secondary2", "Secondario 2"],
        ["Secondary3Info", "Sfondo"],
        ["Secondary3", "Secondario 3"],
        //
        ["ControlFontInfo", "Font di Controllo"],
        ["ControlFont", "Font di Etichetta"],
        ["SystemFontInfo", "Tool Tip, Nodi ad Albero"],
        ["SystemFont", "Carattere di Sistema"],
        ["UserFontInfo", "Dati immessi dall'utente"],
        ["UserFont", "Carattere del Campo"],
        ["SmallFont", "Carattere piccolo"],
        ["WindowTitleFont", "Carattere Titolo"],
        ["MenuFont", "Carattere Menu"],
        //
        ["MandatoryInfo", "Sfondo Campo Obbligatorio"],
        ["Mandatory", "Obbligatorio"],
        ["ErrorInfo", "Sfondo Campo di Errore"],
        ["Error", "Errore"],
        ["InfoInfo", "Sfondo Campo Informazione"],
        ["Info", "Informazione"],
        ["WhiteInfo", "Linee"],
        ["White", "Bianco"],
        ["BlackInfo", "Linee, Testo"],
        ["Black", "Nero"],
        ["InactiveInfo", "Sfondo Campo Inattivo"],
        ["Inactive", "Inattivo"],
        ["TextOKInfo", "Colore Testo OK"],
        ["TextOK", "Testo - OK"],
        ["TextIssueInfo", "Colore Testo di Errore"],
        ["TextIssue", "Testo - Error"],
        //
        ["FontChooser", "Selezionatore Carattere"],
        ["Fonts", "Caratteri"],
        ["Plain", "Normale"],
        ["Italic", "Corsivo"],
        ["Bold", "Grassetto"],
        ["BoldItalic", "Grassetto & Corsivo"],
        ["Name", "Nome"],
        ["Size", "Dimensione"],
        ["Style", "Stile"],
        ["TestString", "Questo � solo un Test! La veloce volpe marrone st� facendo qualcosa. 12,3456.78 LetteraLUno = l1 LetteraOZero = O0"],
        ["FontString", "Carattere"],
        //
        ["AdempiereColorEditor", "Editor di Colori Adempiere"],
        ["AdempiereType", "Tipo Colore"],
        ["GradientUpperColor", "Colore Gradiente Superiore"],
        ["GradientLowerColor", "Colore Gradiente Inferiore"],
        ["GradientStart", "Inizio Gradiente"],
        ["GradientDistance", "Distanza Gradiente"],
        ["TextureURL", "URL Texture"],
        ["TextureAlpha", "Texture Alpha"],
        ["TextureTaintColor", "Texture Taint Color"],
        ["LineColor", "Colore Linea"],
        ["LineBackColor", "Colore Sfondo"],
        ["LineWidth", "Spessore Linea"],
        ["LineDistance", "Distanza Linea"],
        ["FlatColor", "Colore Piatto"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
